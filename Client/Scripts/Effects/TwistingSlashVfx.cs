using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Golpe Giratório (Twisting Slash, id 906), ficha 8 de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md.
/// Nasce no instante do golpe: um redemoinho denso de lâminas azuis (miolo branco fino) em volta do herói, a maioria entre ~1,5 e
/// ~4 m, rareando até a borda da área. As lâminas de fora (pontas mais claras) acabam exatamente no raio da regra;
/// riscos de vento correm no chão perto da borda. Nada de linha no chão nem de véu sobre o herói: o que passa da
/// altura da cintura fica longe do corpo, e o vento perto dele fica abaixo de 0,6 m.
/// Abre em ~0,3 s, gira (as de dentro mais rápido) e some em 0,3 s (1,8 s ao todo). Anda junto com o herói;
/// um golpe novo reinicia o redemoinho em vez de pôr um segundo por cima.
/// Lâminas de desenho nosso e genérico (não a arma do herói).
/// </summary>
public static class TwistingSlashVfx
{
    public static readonly Color Wind = new(0.25f, 0.6f, 1f);

    /// <summary>Fases (s): abrir, girar até, sumir até (= duração total).</summary>
    public const double Open = 0.3, SpinUntil = 1.5, Total = 1.8;

    /// <summary>Lâminas no Alto/Ultra (Médio e Baixo usam a fração de <see cref="Vfx.Amount"/>, no mínimo 36).</summary>
    public const int FullBlades = 72;

    /// <summary>Ponta de dentro da lâmina nunca chega mais perto que isso do centro (não cobre o herói).</summary>
    private const float InnerClear = 0.8f;

    private const int MaxTargets = 12;

    private readonly record struct Blade(float Angle, float Middle, float Length, float Width, float Turns, float Height, float Pitch, float Roll, float OpenBy, bool Edge, float Alpha);

    /// <summary>Nenhuma parte de lâmina passa desta altura (m): fica abaixo da faixa dos números de dano.</summary>
    private const float MaxTop = 1.2f;

    /// <summary>Quanto as lâminas sobem no fim (m), já contado no limite de altura.</summary>
    private const float EndRise = 0.3f;

    private static readonly Dictionary<(float, int), Blade[]> Layouts = new();

    /// <param name="parent">quem guarda o efeito (o Game).</param>
    /// <param name="center">os pés do herói.</param>
    /// <param name="radius">o raio da área da regra, em metros.</param>
    /// <param name="targets">onde estão os monstros atingidos (os pés); recebem o corte no instante do dano.</param>
    /// <param name="color">a cor (padrão: azul saturado do vento).</param>
    /// <param name="follow">o herói: o redemoinho anda com ele e um golpe novo dele reinicia o efeito.</param>
    public static VfxNode Play(Node parent, Vector3 center, float radius, IEnumerable<Vector3>? targets = null, Color? color = null, Node3D? follow = null)
    {
        var tint = color ?? Wind;
        var layout = Layout(radius, Math.Max(36, Vfx.Count(FullBlades)));
        // Duas MultiMesh (uma chamada de desenho cada): as do miolo, transparentes e sem passar de 1,0 de cor, e as da
        // borda, opacas e com a ponta mais forte (acima de 1: a borda se lê pela ponta, não por uma linha no chão).
        var inner = layout.Where(b => !b.Edge).ToArray();
        var outer = layout.Where(b => b.Edge).ToArray();
        MultiMesh Group(Blade[] group)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Vfx.Blade(1f, 0.6f), InstanceCount = group.Length };
            for (var i = 0; i < group.Length; i++) mm.SetInstanceColor(i, new Color(1f, 1f, 1f, group[i].Alpha));
            return mm;
        }
        var innerBlades = Group(inner);
        var outerBlades = Group(outer);

        var hits = (targets ?? Enumerable.Empty<Vector3>()).Take(MaxTargets).ToArray();
        var views = new List<MultiMeshInstance3D>();
        MeshInstance3D[] streaks = null!, wind = null!, cuts = null!;
        float[] streakSpeed = null!;
        OmniLight3D? light = null;

        var root = Vfx.Spawn(parent, "TwistingSlash", center, Total, (node, t) =>
        {
            var alpha = Vfx.Envelope(t, 0, 0.05, SpinUntil, Total);
            var rise = Vfx.Ramp(t, SpinUntil, Total);
            foreach (var (group, mm) in new[] { (inner, innerBlades), (outer, outerBlades) })
                for (var i = 0; i < group.Length; i++)
                {
                    var b = group[i];
                    var open = Vfx.EaseOut(Vfx.Ramp(t, 0, b.OpenBy));
                    var a = b.Angle + (float)(t * b.Turns) * Mathf.Tau;
                    var length = b.Length * Mathf.Lerp(0.45f, 1f, open);
                    var middle = Mathf.Lerp(InnerClear + length / 2, b.Middle, open);
                    mm.SetInstanceTransform(i, BladeAt(a, middle, length, b.Width, b.Height + EndRise * rise, b.Pitch, b.Roll));
                }
            foreach (var v in views) Vfx.Fade(v, alpha);

            var streakAlpha = Vfx.Envelope(t, 0.12, 0.3, SpinUntil - 0.2, Total - 0.1);
            for (var i = 0; i < streaks.Length; i++)
            {
                streaks[i].Rotation = new Vector3(0, -(float)(t * streakSpeed[i]) * Mathf.Tau + i * 2.1f, 0);
                Vfx.Fade(streaks[i], streakAlpha);
            }

            var windAlpha = Vfx.Envelope(t, 0, 0.05, 0.3, 0.6);
            for (var i = 0; i < wind.Length; i++)
            {
                wind[i].Rotation = new Vector3(0, -(float)(t * 2.2 * Mathf.Tau) + i * Mathf.Pi, 0);
                wind[i].Scale = Vector3.One * (1f + 0.5f * Vfx.Ramp(t, 0, 0.6));
                Vfx.Fade(wind[i], windAlpha * 0.4f);
            }

            if (light is not null) light.LightEnergy = 2f * (1f - Vfx.Ramp(t, 0, 0.45));

            for (var i = 0; i < cuts.Length; i++)
            {
                var c = Vfx.Ramp(t, 0, 0.28);
                cuts[i].Scale = Vector3.One * Mathf.Lerp(0.5f, 1.25f, Vfx.EaseOut(c));
                Vfx.Fade(cuts[i], 1f - c);
            }
        });
        if (follow is not null)
        {
            root.Follow = follow;
            root.Claim(follow, "TwistingSlash");
        }

        // MultiMesh: todas as lâminas numa chamada de desenho só. Por baixo, as mesmas lâminas em escuro dão contraste
        // em chão claro (grama, pedra), onde só o brilho se perde.
        foreach (var (name, mm, material) in new[] { ("", innerBlades, Vfx.Glow(0.7f, 0.3f)), ("Edge", outerBlades, Vfx.Glow(0.7f, 0.3f, 1.2f)) })
        {
            var shade = new MultiMeshInstance3D { Name = "BladeShade" + name, Multimesh = mm, MaterialOverride = Vfx.Dark(new Color(0.01f, 0.04f, 0.1f, 0.4f)),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, -0.03f, 0), SortingOffset = -1 };
            root.AddChild(shade);
            var view = new MultiMeshInstance3D { Name = "Blades" + name, Multimesh = mm, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(view);
            Vfx.Tint(view, tint); // cor base saturada, sem passar de 1 (só a ponta das de fora passa, pelo material)
            views.Add(shade);
            views.Add(view);
        }

        // riscos de vento no chão perto da borda (a borda se lê pelo movimento, não por uma linha parada)
        var arcs = new (float Radius, float Width, float Degrees, float Speed)[]
        {
            (radius - 0.3f, 0.14f, 55f, 1.0f), (radius - 0.3f, 0.14f, 55f, 1.0f), (radius - 0.3f, 0.14f, 55f, 1.0f),
            (radius - 1.1f, 0.1f, 40f, 1.15f), (radius - 1.1f, 0.1f, 40f, 1.15f),
        };
        streaks = arcs.Select(a => Vfx.Piece(root, Vfx.Arc(a.Radius, a.Width, a.Degrees), tint * 1.3f, new Vector3(0, 0.07f, 0), Vfx.Glow(0.9f, 0.5f))).ToArray();
        streakSpeed = arcs.Select(a => a.Speed).ToArray();

        // vento baixo em volta das pernas só no começo (abaixo de 0,6 m: não cobre o corpo nem o número de dano)
        wind = new[]
        {
            Vfx.Piece(root, Vfx.Band(0.95f, 0.2f, 200f), tint with { A = 0.9f }, new Vector3(0, 0.1f, 0), Vfx.Glow(0.9f, 0.4f)),
            Vfx.Piece(root, Vfx.Band(1.15f, 0.16f, 160f), tint with { A = 0.7f }, new Vector3(0, 0.36f, 0), Vfx.Glow(0.9f, 0.4f)),
        };
        light = Vfx.Flash(root, new Vector3(0, 0.4f, 0), tint, 6f);

        var burst = Vfx.Particles(root, 20, 0.4f, Vfx.Streak, Vfx.Glow(0f, 0.6f),
            Vfx.CachedRamp($"giro-risco{tint}", (0f, tint.Lerp(Colors.White, 0.4f)), (0.6f, tint with { A = 0.7f }), (1f, tint with { A = 0f })), new Vector3(0, 0.35f, 0));
        burst.Direction = Vector3.Right;
        burst.Spread = 180;
        burst.Flatness = 1f;
        burst.Gravity = Vector3.Zero;
        burst.InitialVelocityMin = 7f;
        burst.InitialVelocityMax = 12f;
        burst.DampingMin = 6f;
        burst.DampingMax = 10f;
        burst.ParticleFlagAlignY = true;
        burst.Emitting = true;

        // cortes nos monstros atingidos: ficam no mundo (não andam com o herói)
        cuts = new MeshInstance3D[hits.Length];
        for (var i = 0; i < hits.Length; i++)
        {
            cuts[i] = Vfx.Piece(root, Vfx.Band(0.55f, 0.07f, 120f), new Color(0.85f, 0.95f, 1f), Vector3.Zero, Vfx.Glow(0.9f, 1f));
            cuts[i].TopLevel = true;
            cuts[i].GlobalPosition = hits[i] + new Vector3(0, 1.0f, 0);
            var away = hits[i] - center;
            cuts[i].Rotation = new Vector3(Mathf.DegToRad(-35), Mathf.Atan2(away.X, away.Z), Mathf.DegToRad(20));
        }
        if (hits.Length > 0)
        {
            var sparks = Vfx.Particles(root, hits.Length * 8, 0.35f, Vfx.Spark, Vfx.Glow(0f, 0.8f),
                Vfx.CachedRamp($"giro-faisca{tint}", (0f, Colors.White), (1f, tint with { A = 0f })), default,
                hits.Select(h => h - center + new Vector3(0, 1.0f, 0)).ToArray());
            sparks.Spread = 180;
            sparks.InitialVelocityMin = 2f;
            sparks.InitialVelocityMax = 4f;
            sparks.Gravity = new Vector3(0, -6, 0);
            sparks.Emitting = true;
        }

        // Pose do primeiro quadro (antes do primeiro _Process).
        root.Tick?.Invoke(root, 0);
        return root;
    }

    /// <summary>
    /// Onde fica cada lâmina (guardado por raio e quantidade). Densidade: ~2/3 com o meio entre 1,6 e 4 m, ~1/5 entre
    /// 4 e 5,8 m, e o resto com a ponta exatamente no raio. Alturas, inclinações e giros variados; ~1/3 meio em pé.
    /// </summary>
    private static Blade[] Layout(float radius, int count)
    {
        if (Layouts.TryGetValue((radius, count), out var cached)) return cached;
        var rng = new Random(7);
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        var list = new Blade[count];
        var edgeCount = Math.Max(6, count * 13 / 100);
        var midCount = count * 22 / 100;
        for (var i = 0; i < count; i++)
        {
            float length, middle;
            if (i < edgeCount)
            {
                length = R(1.9f, 2.4f);
                middle = radius - length / 2; // a ponta acaba no raio da regra
            }
            else if (i < edgeCount + midCount)
            {
                length = R(1.8f, 2.4f);
                middle = Math.Min(R(4f, 5.8f), radius - length / 2 - 0.15f);
            }
            else
            {
                length = R(1.5f, 2.3f);
                middle = Math.Max(R(1.6f, 4f), InnerClear + length / 2);
            }
            // ângulos espalhados por igual (proporção áurea) para não abrir buracos no redemoinho
            var angle = (i * 0.618034f % 1f) * Mathf.Tau + R(-0.12f, 0.12f);
            var edge = i < edgeCount;
            var upright = !edge && rng.NextDouble() < 0.15;
            var width = R(0.85f, 1.2f);
            var roll = upright ? R(0.75f, 1.15f) * (rng.Next(2) == 0 ? 1 : -1) : R(-0.2f, 0.2f);
            var height = R(0.12f, 0.5f);
            // a ponta (e a meia largura de uma lâmina em pé) nunca passa de MaxTop, contando a subida do fim
            var room = MaxTop - EndRise - height - 0.3f * width * MathF.Abs(MathF.Sin(roll));
            var pitch = edge ? R(0.03f, 0.08f) : Math.Min(R(0.04f, 0.28f), MathF.Asin(Math.Clamp(room / length, 0f, 1f)));
            list[i] = new Blade(
                angle, middle, length, width,
                Turns: Mathf.Lerp(1.3f, 0.85f, middle / radius) + R(-0.08f, 0.08f),
                Height: height, Pitch: pitch, Roll: roll,
                OpenBy: (float)Open * (0.6f + 0.55f * middle / radius),
                Edge: edge,
                // miolo transparente (o chão, os monstros e os números aparecem através), o anel de fora mais cheio
                Alpha: edge ? 1f : middle <= 4f ? R(0.45f, 0.6f) : R(0.65f, 0.8f));
        }
        return Layouts[(radius, count)] = list;
    }

    /// <summary>
    /// Lâmina apontando para fora: o meio a <paramref name="middle"/> m do centro no ângulo <paramref name="angle"/>,
    /// a ponta erguida <paramref name="pitch"/> rad e girada <paramref name="roll"/> rad em volta do próprio comprimento
    /// (0 = deitada, ~1 = meio em pé).
    /// </summary>
    private static Transform3D BladeAt(float angle, float middle, float length, float width, float height, float pitch, float roll)
    {
        var d = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        var along = (d * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch)).Normalized();
        var up = (-d * Mathf.Sin(pitch) + Vector3.Up * Mathf.Cos(pitch)).Normalized();
        var side = along.Cross(up);
        var rolledUp = up * Mathf.Cos(roll) + side * Mathf.Sin(roll);
        var rolledSide = side * Mathf.Cos(roll) - up * Mathf.Sin(roll);
        var start = d * (middle - length / 2) + Vector3.Up * height;
        return new Transform3D(new Basis(along * length, rolledUp, rolledSide * width), start);
    }
}
