using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Rastro da arma (VFX, 2026-12-08): uma fita que segue a lâmina durante a janela do golpe e some atrás dela.
/// A cada quadro guarda onde estavam a base e a ponta da lâmina (no mundo); a fita liga essas posições e cada uma
/// apaga em <c>keep</c> segundos. Fica no mundo (TopLevel), então o rastro não anda junto com o herói depois.
/// Se apaga sozinho no fim da janela; se a arma sumir da cena, também.
/// </summary>
public partial class WeaponTrail : MeshInstance3D
{
    private readonly List<(Vector3 Base, Vector3 Tip, double At)> _samples = new();
    private readonly ImmediateMesh _mesh = new();
    private Node3D _weapon = null!;
    private Vector3 _baseLocal, _tipLocal;
    private Color _color;
    private double _age, _start, _end, _keep;
    private (AnimationPlayer Player, string Clip)? _whileClip;

    /// <summary>
    /// Liga o rastro na arma. <paramref name="start"/> e <paramref name="end"/>: segundos a partir de agora em que a
    /// lâmina deixa rastro (a parte do golpe que corta). <paramref name="keep"/>: quanto tempo cada pedaço demora a sumir.
    /// <paramref name="from"/>: fração da lâmina (a partir do cabo) onde a fita começa.
    /// <paramref name="whileClip"/>: se dado, o rastro para de crescer e some rápido quando esse clipe deixa de tocar
    /// (o golpe foi trocado por outro).
    /// <paramref name="saturated"/>: cor do golpe mais pura (mais saturada, miolo branco quase nenhum, força 1,0 em vez de 1,6): os
    /// golpes de arma do lote 1 e 2, cujas cores claras saíam quase brancas. Giratório e Furioso ficam como estavam.
    /// <paramref name="power"/>: força do brilho (quanto a cor passa de 1); sem ela, a de sempre (1,6, ou 1,0 no saturado).
    /// </summary>
    public static WeaponTrail? Follow(Node parent, Node3D weapon, Color color, double start, double end, double keep = 0.14, float from = 0.35f,
        (AnimationPlayer Player, string Clip)? whileClip = null, bool saturated = false, float? power = null)
    {
        if (!weapon.IsInsideTree() || end <= start) return null;
        var (grip, tip) = BladeAxis(weapon);
        var trail = new WeaponTrail
        {
            Name = Vfx.Prefix + "Trail", TopLevel = true, CastShadow = ShadowCastingSetting.Off,
            _weapon = weapon, _baseLocal = grip.Lerp(tip, from), _tipLocal = tip, _color = saturated ? Vivid(color) : color,
            _start = start, _end = end, _keep = keep, _whileClip = whileClip,
        };
        trail.Mesh = trail._mesh;
        // UV.x 0 no cabo, 0,5 na ponta: a ponta é a parte mais forte. Miolo branco fraco e cor forte (acima de 1 o
        // brilho da tela pega): o rastro tem a cor da habilidade, não sai branco.
        trail.MaterialOverride = Vfx.Glow(1f, saturated ? 0.05f : 0.3f);
        parent.AddChild(trail);
        var strength = power ?? (saturated ? 1.0f : 1.6f);
        Vfx.Tint(trail, new Color(strength, strength, strength, 1f));
        trail.GlobalTransform = Transform3D.Identity;
        return trail;
    }

    /// <summary>
    /// A mesma cor com mais saturação (o aditivo soma o chão: em cima da grama verde um azul claro vira quase branco e
    /// um laranja vira bege). Só no rastro; a forma do golpe continua na cor do estilo.
    /// </summary>
    public static Color Vivid(Color color)
    {
        color.ToHsv(out var h, out var sat, out var v);
        return Color.FromHsv(h, Math.Min(1f, sat * 1.6f + 0.1f), v, color.A);
    }

    /// <summary>
    /// Onde estão o cabo e a ponta da arma no espaço dela: o eixo mais comprido da caixa da malha, com a ponta no
    /// lado positivo (as armas do herói vêm com o comprimento em +Y e o pomo em -Y).
    /// </summary>
    public static (Vector3 Grip, Vector3 Tip) BladeAxis(Node3D weapon)
    {
        var box = new Aabb();
        var found = false;
        if (weapon is MeshInstance3D { Mesh: not null } self)
        {
            box = self.GetAabb();
            found = true;
        }
        else
        {
            foreach (var child in weapon.FindChildren("*", "MeshInstance3D", true, false))
            {
                var mi = (MeshInstance3D)child;
                if (mi.Mesh is null) continue;
                var local = weapon.GlobalTransform.AffineInverse() * mi.GlobalTransform * mi.GetAabb();
                box = found ? box.Merge(local) : local;
                found = true;
            }
        }
        if (!found || box.Size.LengthSquared() < 1e-6f) return (new Vector3(0, 0.1f, 0), new Vector3(0, 1.0f, 0));
        var c = box.GetCenter();
        var s = box.Size;
        if (s.Y >= s.X && s.Y >= s.Z) return (c with { Y = box.Position.Y }, c with { Y = box.End.Y });
        if (s.X >= s.Z) return (c with { X = box.Position.X }, c with { X = box.End.X });
        return (c with { Z = box.Position.Z }, c with { Z = box.End.Z });
    }

    /// <summary>
    /// Corta o rastro agora: não desenha mais e o que já tinha some logo. Sem efeito se a janela já acabou (aí o que
    /// resta some no tempo normal). É o que acontece quando o clipe do golpe é trocado; quem começa outro golpe com o
    /// MESMO clipe (que o <c>whileClip</c> não vê) chama por conta própria.
    /// </summary>
    public void Cut()
    {
        _whileClip = null;
        if (_end <= _age) return;
        _end = _age;
        _keep = Math.Min(_keep, 0.06);
    }

    public override void _Process(double delta)
    {
        _age += delta;
        if (_whileClip is { } w && _end > _age
            && (!IsInstanceValid(w.Player) || !w.Player.IsPlaying() || (string)w.Player.CurrentAnimation != w.Clip))
            Cut(); // o golpe foi trocado
        if (!IsInstanceValid(_weapon) || !_weapon.IsInsideTree() || _age > _end + _keep)
        {
            QueueFree();
            return;
        }
        if (_age >= _start && _age <= _end && _weapon.IsVisibleInTree())
        {
            var t = _weapon.GlobalTransform;
            _samples.Add((t * _baseLocal, t * _tipLocal, _age));
        }
        while (_samples.Count > 0 && _age - _samples[0].At > _keep) _samples.RemoveAt(0);
        Rebuild();
    }

    private void Rebuild()
    {
        _mesh.ClearSurfaces();
        if (_samples.Count < 2) return;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        // Entre dois quadros a lâmina pode girar muito (o Giratório dá ~25° por quadro): curva suave entre as amostras.
        const int Steps = 3;
        for (var i = 0; i + 1 < _samples.Count; i++)
        {
            var p0 = _samples[Math.Max(0, i - 1)];
            var p1 = _samples[i];
            var p2 = _samples[i + 1];
            var p3 = _samples[Math.Min(_samples.Count - 1, i + 2)];
            for (var k = 0; k < Steps; k++)
            {
                var f = k / (float)Steps;
                Add(Spline(p0.Base, p1.Base, p2.Base, p3.Base, f), Spline(p0.Tip, p1.Tip, p2.Tip, p3.Tip, f), Mathf.Lerp((float)p1.At, (float)p2.At, f));
            }
        }
        var last = _samples[^1];
        Add(last.Base, last.Tip, (float)last.At);
        _mesh.SurfaceEnd();
    }

    private void Add(Vector3 grip, Vector3 tip, float at)
    {
        var life = Math.Clamp(1f - (float)((_age - at) / _keep), 0f, 1f);
        var alpha = life * life;
        _mesh.SurfaceSetColor(_color with { A = _color.A * alpha * 0.25f });
        _mesh.SurfaceSetUV(new Vector2(0f, 0.5f));
        _mesh.SurfaceAddVertex(grip);
        _mesh.SurfaceSetColor(_color with { A = _color.A * alpha });
        _mesh.SurfaceSetUV(new Vector2(0.5f, 0.5f));
        _mesh.SurfaceAddVertex(tip);
    }

    private static Vector3 Spline(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) =>
        0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
}
