using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// O rastro de uma composição da bancada: a fita entre duas âncoras, desenhada a partir da lista de amostras do instante
/// pedido (<see cref="EffectComposition.Ribbon"/>, função do tempo do clipe). Segue a lei da bancada (rastro.js): um
/// SEGMENTO RETO entre amostras vizinhas, opacidade = vida², a base com 25% da opacidade da ponta. Não é a curva do
/// <see cref="WeaponTrail"/> do jogo, que guarda o que viu a cada quadro da tela e alisa.
/// Fica no mundo (TopLevel): depois de desenhada a fita não anda com o herói. Material e força como o WeaponTrail
/// (Vfx.Glow, a força no tint); cor, opacidade e força vêm da composição.
/// Some sozinha: no primeiro <see cref="Show"/> com t depois de <see cref="End"/> o nó sai da cena.
/// Tempo: t é s do clipe; a persistência é s de tempo real. Com o golpe a v× (<see cref="StrikeSpeed"/>, padrão 1) ela
/// cobre persistência·v segundos do clipe: quem monta as amostras passa a MESMA velocidade ao
/// <see cref="EffectComposition.Ribbon"/>.
/// O JOGO NÃO USA ESTA MALHA: o rastro do ataque normal (#213) é o WeaponTrail, com os parâmetros que o
/// <see cref="AttackTrailTable"/> tira da composição. Quem a desenha é o ajudante de teste
/// (Tools/Efeitos/AjudanteComposicao.cs), para comparar com a bancada.
/// </summary>
public partial class ComposedTrailMesh : MeshInstance3D
{
    /// <summary>A base da fita com esta fração da opacidade da ponta (o mesmo do WeaponTrail).</summary>
    public const float BaseAlpha = 0.25f;

    private readonly ImmediateMesh _mesh = new();
    private readonly List<(double S, Vector3 Base, Vector3 Tip, double Alpha)> _drawn = new();
    private Color _color;

    public string TrailId { get; private set; } = "";

    /// <summary>A velocidade do golpe com que a fita foi criada (1 = o clipe a 1×).</summary>
    public double StrikeSpeed { get; private set; } = CompositionMath.DefaultStrikeSpeed;

    /// <summary>s do clipe em que a fita já apagou toda: fim da janela + persistência·v (a persistência é tempo real).</summary>
    public double End { get; private set; }

    /// <summary>O que está desenhado agora: instante, base e ponta NO MUNDO (os vértices da malha) e a opacidade da ponta.</summary>
    public IReadOnlyList<(double S, Vector3 Base, Vector3 Tip, double Alpha)> Drawn => _drawn;

    /// <summary>
    /// <paramref name="strikeSpeed"/>: a velocidade do golpe (o SpeedScale com que o clipe toca); tem de ser finita e
    /// maior que 0. Sem dizer, 1×: o desenho de sempre.
    /// </summary>
    public static ComposedTrailMesh Create(Node parent, TrailDef trail, double duration, double strikeSpeed = CompositionMath.DefaultStrikeSpeed)
    {
        strikeSpeed = CompositionMath.CheckSpeed(strikeSpeed); // antes de criar o nó: velocidade que não serve não deixa nó solto
        var view = new ComposedTrailMesh
        {
            Name = Vfx.Prefix + "ComposedTrail_" + trail.Id, TopLevel = true, CastShadow = ShadowCastingSetting.Off,
            TrailId = trail.Id, StrikeSpeed = strikeSpeed, End = EffectComposition.TrailEnd(trail, duration, strikeSpeed),
            _color = new Color((float)trail.R, (float)trail.G, (float)trail.B, (float)trail.Opacity),
        };
        view.Mesh = view._mesh;
        view.MaterialOverride = Vfx.Glow(1f, 0.3f);
        parent.AddChild(view);
        var power = (float)trail.Power;
        Vfx.Tint(view, new Color(power, power, power, 1f));
        view.GlobalTransform = Transform3D.Identity;
        return view;
    }

    /// <summary>
    /// Desenha a fita do instante t (s do clipe). <paramref name="points"/>: as amostras nos eixos da composição, em
    /// ordem de instante (<see cref="EffectComposition.Ribbon"/> com a velocidade desta fita); menos de duas = nada na
    /// tela. Devolve falso quando o rastro já acabou (o nó sai da cena).
    /// </summary>
    public bool Show(double t, IReadOnlyList<RibbonPoint>? points, CompositionSpace space)
    {
        _mesh.ClearSurfaces();
        _drawn.Clear();
        if (t > End)
        {
            Visible = false;
            QueueFree();
            return false;
        }
        if (points is null || points.Count < 2) return true;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        foreach (var p in points)
        {
            var (grip, tip, alpha) = (space.ToWorld(p.Base), space.ToWorld(p.Tip), (float)p.Alpha);
            // UV.x 0 na base e 0,5 na ponta (a ponta é a parte forte), como o WeaponTrail
            _mesh.SurfaceSetColor(_color with { A = _color.A * alpha * BaseAlpha });
            _mesh.SurfaceSetUV(new Vector2(0f, 0.5f));
            _mesh.SurfaceAddVertex(grip);
            _mesh.SurfaceSetColor(_color with { A = _color.A * alpha });
            _mesh.SurfaceSetUV(new Vector2(0.5f, 0.5f));
            _mesh.SurfaceAddVertex(tip);
            _drawn.Add((p.S, grip, tip, p.Alpha));
        }
        _mesh.SurfaceEnd();
        return true;
    }
}
