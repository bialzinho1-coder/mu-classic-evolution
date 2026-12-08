using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Golpe Furioso (Rageful Blow, id 907), ficha 11 de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md (elemento terra).
/// Nasce no instante do golpe, no ponto do chão onde a arma bate:
///   0 s         clarão pequeno e baixo no ponto do golpe (não cobre o corpo) e uma onda fina e rápida no chão;
///   0 a 0,3 s   fendas escuras correm pelo chão desse ponto até o raio da área, com brasa no fundo;
///   0,1 a 0,9 s labaredas (shader de chama procedural) nascem ao longo das fendas, sobem e somem;
///               lascas de pedra irregulares pulam, giram e caem com gravidade;
///   0,8 a 1,3 s a brasa esfria (laranja, vermelho escuro, preto) e a fenda apaga.
/// Em cada monstro atingido, um estouro pequeno no instante do dano. As pontas das fendas ficam no raio da regra.
/// Forma diferente do Giratório: linhas quebradas no chão e fogo subindo, nada girando.
/// </summary>
public static class RagefulBlowVfx
{
    public static readonly Color Hot = new(1f, 0.62f, 0.25f);
    public static readonly Color Ember = new(1f, 0.36f, 0.05f);
    public static readonly Color Cold = new(0.45f, 0.06f, 0.01f);

    /// <summary>Fases (s): fendas chegam à borda, começam a esfriar, fim.</summary>
    public const double Crack = 0.3, CoolFrom = 0.8, Total = 1.3;

    private const int MaxTargets = 12;
    private const float Gravity = 16f;

    /// <param name="parent">quem guarda o efeito (o Game).</param>
    /// <param name="caster">os pés do herói (centro da área).</param>
    /// <param name="strike">onde a arma bate no chão (as fendas nascem aqui).</param>
    /// <param name="radius">o raio da área da regra, em metros.</param>
    /// <param name="targets">os pés dos monstros atingidos.</param>
    public static VfxNode Play(Node parent, Vector3 caster, Vector3 strike, float radius, IEnumerable<Vector3>? targets = null, int seed = 0)
    {
        var origin = (strike - caster) with { Y = 0 };
        if (origin.Length() > radius * 0.8f) origin = origin.Normalized() * radius * 0.8f;
        var forward = origin.LengthSquared() > 0.01f ? origin.Normalized() : Vector3.Forward;
        // As fendas são desenhadas olhando para +X e giradas para o lado do golpe. Os desenhos ficam guardados
        // (quatro variações por distância do golpe): criar o efeito não refaz a malha a cada golpe.
        var variant = (seed == 0 ? System.Environment.TickCount : seed) & 3;
        var pattern = PatternFor(radius, Snap(origin.Length()), variant);
        var turn = -Mathf.Atan2(forward.Z, forward.X);
        var rng = new Random(seed == 0 ? System.Environment.TickCount : seed);

        var hits = (targets ?? Enumerable.Empty<Vector3>()).Take(MaxTargets).Select(h => (h - caster) with { Y = 0 }).ToArray();
        MeshInstance3D fissure = null!, flash = null!, shock = null!, edge = null!;
        MultiMeshInstance3D embersView = null!;
        CpuParticles3D rising = null!;
        var sparked = false;
        MeshInstance3D[] pops = null!;
        OmniLight3D? light = null;

        // labaredas: uma MultiMesh, vida de cada uma pelos dados da instância (ver Shaders/vfx_chama)
        var flames = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = Vfx.FlameQuad, InstanceCount = pattern.Flames.Length,
        };
        var flameSeed = new float[pattern.Flames.Length];
        for (var i = 0; i < pattern.Flames.Length; i++)
        {
            flames.SetInstanceTransform(i, new Transform3D(pattern.Flames[i].Lean, pattern.Flames[i].At));
            flameSeed[i] = (float)rng.NextDouble();
        }

        // lascas: pulam do chão, giram e caem (simuladas aqui: poucas, e cada uma com o seu formato pela escala)
        var chipCount = pattern.Chips.Length;
        var chips = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = Vfx.StoneMesh(variant), InstanceCount = chipCount,
        };
        var chipPos = new Vector3[chipCount];
        var chipVel = new Vector3[chipCount];
        var chipAxis = new Vector3[chipCount];
        var chipSpin = new float[chipCount];
        var chipSize = new Vector3[chipCount];
        var chipStart = new float[chipCount];
        var chipLanded = new bool[chipCount];
        for (var i = 0; i < chipCount; i++)
        {
            var (at, delay, size) = pattern.Chips[i];
            chipPos[i] = at;
            var outward = (at - new Vector3(Snap(origin.Length()), 0, 0)) with { Y = 0 }; // no desenho, o golpe fica em +X
            outward = outward.LengthSquared() > 0.01f ? outward.Normalized() : new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f).Normalized();
            chipVel[i] = outward * (0.6f + 1.6f * (float)rng.NextDouble()) + Vector3.Up * (3.2f + 3f * (float)rng.NextDouble());
            chipAxis[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).Normalized();
            chipSpin[i] = 6f + 10f * (float)rng.NextDouble();
            chipSize[i] = size * 1.4f * new Vector3(0.8f + 0.5f * (float)rng.NextDouble(), 0.7f + 0.6f * (float)rng.NextDouble(), 0.8f + 0.5f * (float)rng.NextDouble());
            chipStart[i] = delay;
            var shade = 0.75f + 0.45f * (float)rng.NextDouble();
            chips.SetInstanceColor(i, new Color(shade * 1.25f, shade, shade * 0.8f));
            chips.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.Zero), at));
        }

        var embers = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = Vfx.Spark, InstanceCount = pattern.Embers.Length,
        };
        for (var i = 0; i < pattern.Embers.Length; i++)
            embers.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * pattern.Embers[i].Size), pattern.Embers[i].At));

        double last = 0;
        var root = Vfx.Spawn(parent, "RagefulBlow", caster, Total, (node, t) =>
        {
            var dt = (float)Math.Max(0, t - last);
            last = t;
            var reveal = Vfx.EaseOut(Vfx.Ramp(t, 0, Crack)) * 1.02f;
            var cool = Vfx.Ramp(t, CoolFrom, Total);
            // a brasa pulsa enquanto está viva e depois esfria
            var pulse = 0.82f + 0.18f * Mathf.Sin((float)t * 22f);
            var heat = (1f - Vfx.Ramp(t, 0.55, Total - 0.05)) * pulse;
            Vfx.Reveal(fissure, reveal);
            Vfx.Tint(fissure, cool > 0 ? Ember.Lerp(Cold, cool) : Hot.Lerp(Ember, 0.6f + 0.4f * Vfx.Ramp(t, 0.05, 0.3)));
            fissure.SetInstanceShaderParameter("heat", heat);
            Vfx.Fade(fissure, 1f - Vfx.Ramp(t, Total - 0.25, Total));

            for (var i = 0; i < pattern.Embers.Length; i++)
            {
                var e = pattern.Embers[i];
                var on = t >= e.Along * Crack ? 1f : 0f;
                var flicker = 0.6f + 0.4f * Mathf.Sin((float)t * (9f + 7f * e.Size * 20f) + i * 1.7f);
                var c = (cool > 0 ? Ember.Lerp(Cold, cool) : Ember) * (flicker * on * (1f - cool)); // laranja, sem passar de 1 (não fica branca)
                embers.SetInstanceColor(i, c with { A = on * (1f - cool) });
            }

            if (!sparked && t >= 0.2) { rising.Emitting = true; sparked = true; }
            for (var i = 0; i < pattern.Flames.Length; i++)
            {
                var f = pattern.Flames[i];
                var life = (float)((t - f.Start) / f.Duration);
                flames.SetInstanceCustomData(i, new Color(life < 0 ? -1f : life, flameSeed[i], f.Height, f.Width));
            }

            for (var i = 0; i < chipCount; i++)
            {
                if (t < chipStart[i]) continue;
                var age = (float)(t - chipStart[i]);
                if (!chipLanded[i])
                {
                    chipVel[i] += Vector3.Down * Gravity * dt;
                    chipPos[i] += chipVel[i] * dt;
                    if (chipPos[i].Y <= 0.03f && chipVel[i].Y < 0)
                    {
                        chipPos[i].Y = 0.03f;
                        if (chipVel[i].Y > -2.5f) chipLanded[i] = true; // assenta
                        chipVel[i] = new Vector3(chipVel[i].X * 0.45f, -chipVel[i].Y * 0.3f, chipVel[i].Z * 0.45f); // quica uma vez, fraco
                        chipSpin[i] *= 0.4f;
                    }
                }
                var shrink = 1f - Vfx.Ramp(t, Total - 0.35, Total);
                var basis = new Basis(chipAxis[i], age * chipSpin[i]).Scaled(chipSize[i] * shrink);
                chips.SetInstanceTransform(i, new Transform3D(basis, chipPos[i]));
            }

            var s = Vfx.EaseOut(Vfx.Ramp(t, 0, 0.22));
            shock.Scale = new Vector3(Mathf.Lerp(0.05f, 1f, s), 1, Mathf.Lerp(0.05f, 1f, s));
            Vfx.Fade(shock, (1f - Vfx.Ramp(t, 0.1, 0.28)) * 0.4f);
            Vfx.Fade(edge, Vfx.Envelope(t, 0.2, 0.35, CoolFrom, Total) * 0.3f);

            var fl = Vfx.Ramp(t, 0, 0.14);
            flash.Scale = new Vector3(1f, 0.35f, 1f) * Mathf.Lerp(0.5f, 1.15f, Vfx.EaseOut(fl));
            Vfx.Fade(flash, (1f - fl) * 0.7f);
            if (light is not null) light.LightEnergy = 3f * (1f - Vfx.Ramp(t, 0, 0.5)) + 1.2f * heat * (1f - cool);

            for (var i = 0; i < pops.Length; i++)
            {
                var c = Vfx.Ramp(t, 0, 0.3);
                pops[i].Scale = Vector3.One * Mathf.Lerp(0.3f, 1.2f, Vfx.EaseOut(c));
                Vfx.Fade(pops[i], (1f - c) * 0.55f);
            }
        });

        var turned = new Node3D { Name = "Pattern", Rotation = new Vector3(0, turn, 0) };
        root.AddChild(turned);
        fissure = new MeshInstance3D { Name = "Fissure", Mesh = pattern.Fissure, MaterialOverride = Vfx.Crack, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        turned.AddChild(fissure);
        embersView = new MultiMeshInstance3D { Name = "Embers", Multimesh = embers, MaterialOverride = Vfx.Glow(0f, 0f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        turned.AddChild(embersView);

        // faíscas subindo das labaredas (a quantidade segue a qualidade)
        var sparksUp = Vfx.Particles(turned, pattern.Flames.Length * 2, 0.8f, Vfx.Spark, Vfx.Glow(0f, 0f),
            Vfx.CachedRamp("furia-faisca", (0f, new Color(1f, 0.75f, 0.3f, 1f)), (0.5f, new Color(1f, 0.4f, 0.06f, 0.9f)), (1f, new Color(0.5f, 0.05f, 0f, 0f))),
            default, pattern.Flames.Select(f => f.At + Vector3.Up * 0.3f).ToArray());
        sparksUp.Explosiveness = 0.35f;
        sparksUp.Direction = Vector3.Up;
        sparksUp.Spread = 25;
        sparksUp.InitialVelocityMin = 1.8f;
        sparksUp.InitialVelocityMax = 3.6f;
        sparksUp.Gravity = new Vector3(0, -1.5f, 0);
        sparksUp.ScaleAmountMin = 0.35f;
        sparksUp.ScaleAmountMax = 0.6f;
        rising = sparksUp;
        turned.AddChild(new MultiMeshInstance3D { Name = "Flames", Multimesh = flames, MaterialOverride = Vfx.Flame, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // as labaredas mudam de tamanho no shader: caixa folgada para a câmera não cortá-las
            CustomAabb = new Aabb(new Vector3(-radius - 1, -1, -radius - 1), new Vector3(radius * 2 + 2, 4, radius * 2 + 2)) });
        turned.AddChild(new MultiMeshInstance3D { Name = "Chips", Multimesh = chips, MaterialOverride = Vfx.Stone,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-radius - 2, -1, -radius - 2), new Vector3(radius * 2 + 4, 5, radius * 2 + 4)) });

        shock = Vfx.Piece(root, Vfx.Ring(radius, 0.16f, 96), new Color(0.9f, 0.55f, 0.28f), new Vector3(0, 0.06f, 0), Vfx.Glow(1f, 0.2f));
        edge = Vfx.Piece(root, Vfx.Ring(radius, 0.1f, 96), Ember, new Vector3(0, 0.05f, 0), Vfx.Glow(0.9f, 0.3f));
        flash = Vfx.Piece(root, Vfx.Sphere(0.25f), Hot, origin + Vector3.Up * 0.05f, Vfx.Glow(0f, 0.8f));
        light = Vfx.Flash(root, origin + Vector3.Up * 0.4f, Ember, 6f);

        pops = new MeshInstance3D[hits.Length];
        for (var i = 0; i < hits.Length; i++)
            pops[i] = Vfx.Piece(root, Vfx.Sphere(0.32f), Ember, hits[i] + Vector3.Up * 0.8f, Vfx.Glow(0f, 0.4f));
        if (hits.Length > 0)
        {
            var sparks = Vfx.Particles(root, hits.Length * 8, 0.45f, Vfx.Spark, Vfx.Glow(0f, 0.8f),
                Vfx.CachedRamp("furia-brasa", (0f, new Color(1f, 0.7f, 0.25f, 1f)), (0.4f, new Color(1f, 0.36f, 0.05f, 0.85f)), (1f, new Color(0.4f, 0.04f, 0f, 0f))), default,
                hits.Select(h => h + Vector3.Up * 0.8f).ToArray());
            sparks.Spread = 180;
            sparks.InitialVelocityMin = 2f;
            sparks.InitialVelocityMax = 4f;
            sparks.Gravity = new Vector3(0, -5, 0);
            sparks.Emitting = true;
        }

        root.Tick?.Invoke(root, 0);
        return root;
    }

    /// <summary>Deixa prontos os desenhos (as quatro variações) para um raio e uma distância do golpe.</summary>
    public static void Prepare(float radius, float reach)
    {
        for (var v = 0; v < 4; v++) PatternFor(radius, Snap(reach), v);
    }

    private static float Snap(float reach) => MathF.Round(reach * 4f) / 4f;

    private readonly record struct Flame(Vector3 At, float Start, float Duration, float Height, float Width, Basis Lean);

    private readonly record struct Spot(Vector3 At, float Along, float Size);

    private sealed record Pattern(ArrayMesh Fissure, Flame[] Flames, (Vector3 At, float Delay, float Size)[] Chips, Spot[] Embers);

    private static readonly Dictionary<(float, float, int, int), Pattern> Patterns = new();

    /// <summary>Fendas saindo do ponto (<paramref name="reach"/>, 0, 0) até o círculo de raio <paramref name="radius"/> em volta do herói (na origem).</summary>
    private static Pattern PatternFor(float radius, float reach, int variant)
    {
        var quality = GraphicsSettings.Quality;
        var count = quality == GraphicsQuality.Low ? 6 : 8;
        // labaredas a mais (em grupo) pela qualidade: nenhuma no Baixo, em 1/4 das fendas no Médio, na metade no Alto
        var clusterEvery = quality switch { GraphicsQuality.Low => 0, GraphicsQuality.Medium => 4, _ => 2 };
        var key = (radius, reach, variant, (int)quality);
        if (Patterns.TryGetValue(key, out var cached)) return cached;
        var rng = new Random(1000 + variant);
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        var flames = new List<Flame>();
        // uma labareda: tamanho de 0,5 a 1,6 vez o de base, largura própria e um pouco torta para um lado
        Flame Make(Vector3 at, float start, float duration, float height, float width)
        {
            var size = R(0.5f, 1.6f);
            var tilt = new Vector3(R(-1f, 1f), 0, R(-1f, 1f));
            var lean = tilt.LengthSquared() < 1e-4f ? Basis.Identity : new Basis(tilt.Normalized(), R(0f, 0.3f));
            return new Flame(at, start, duration * Mathf.Lerp(0.85f, 1.15f, size - 0.5f), height * size, width * Mathf.Sqrt(size) * R(0.8f, 1.2f), lean);
        }
        void Cluster(Vector3 at, float start, float duration, float height, float width, bool group)
        {
            flames.Add(Make(at, start, duration, height, width));
            if (!group) return;
            for (var k = rng.Next(1, 3); k > 0; k--) // mais uma ou duas grudadas, menores e um pouco depois
                flames.Add(Make(at + new Vector3(R(-0.18f, 0.18f), 0, R(-0.18f, 0.18f)), start + R(0.02f, 0.1f), duration * 0.85f, height * 0.7f, width * 0.8f));
        }
        var origin = new Vector3(reach, 0, 0);
        var lines = new List<(Vector3[] Points, float[] Widths, float[] Along, float Alpha)>();
        var chips = new List<(Vector3, float, float)>();
        var embers = new List<Spot>();
        var paths = new List<(Vector3[] P, float[] D)>();
        var back = Mathf.Pi; // de onde o golpe bate, o herói fica para trás (-X)
        var maxLength = 0f;
        for (var i = 0; i < count; i++)
        {
            // espalhadas em volta, sem nenhuma passar por baixo do herói (o lado de trás do ponto do golpe fica de fora)
            var angle = back + Mathf.DegToRad(32) + i * Mathf.DegToRad(296) / (count - 1) + R(-0.12f, 0.12f);
            var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var path = Jagged(origin, EdgeAlong(origin, dir, radius), 0.38f, 0.22f, rng);
            paths.Add(path);
            maxLength = Math.Max(maxLength, path.D[^1]);
        }

        // largura: grossa perto do golpe, fina na ponta, e cada pedaço com a sua (a fenda abre e fecha)
        float[] Widths(float[] d, float start, float end)
        {
            var w = d.Select(x => Mathf.Lerp(start, end, x / Math.Max(0.01f, d[^1])) * R(0.65f, 1.35f)).ToArray();
            w[^1] = 0.02f; // a ponta fecha: a fenda acaba no raio da regra, sem sobrar a largura
            return w;
        }

        void Fill(Vector3[] p, float[] d, float dOffset, float[] widths)
        {
            var along = d.Select(x => (x + dOffset) / maxLength).ToArray();
            lines.Add((Lift(p, 0.04f), widths, along, 1f));
            // brasas paradas dentro da fenda, uma a cada ~0,45 m
            for (var x = R(0.1f, 0.4f); x < d[^1]; x += R(0.3f, 0.6f))
            {
                var (at, k) = PointAt(p, d, x / d[^1]);
                var side = Vector3.Up.Cross((p[Math.Min(k, p.Length - 1)] - p[Math.Max(0, k - 1)]).Normalized());
                var w = widths[Math.Min(k, widths.Length - 1)];
                embers.Add(new Spot(at + side * R(-0.18f, 0.18f) * w + Vector3.Up * 0.05f, (x + dOffset) / maxLength, R(0.2f, 0.38f)));
            }
        }

        for (var i = 0; i < paths.Count; i++)
        {
            var (p, d) = paths[i];
            Fill(p, d, 0, Widths(d, 0.6f, 0.16f));

            // um galho em cada fenda, saindo do meio em ângulo duro
            var k = Math.Clamp(p.Length / 2 + rng.Next(-1, 2), 1, p.Length - 2);
            var turnBy = (rng.Next(2) == 0 ? -1f : 1f) * R(0.55f, 0.95f);
            var dir = (p[k] - p[k - 1]).Normalized().Rotated(Vector3.Up, turnBy);
            var branchEnd = p[k] + dir * Math.Min((d[^1] - d[k]) * 0.45f, 2.2f);
            if (branchEnd.Length() > radius - 0.2f) branchEnd = branchEnd.Normalized() * (radius - 0.2f);
            var branch = Jagged(p[k], branchEnd, 0.32f, 0.14f, rng);
            Fill(branch.P, branch.D, d[k], Widths(branch.D, 0.32f, 0.1f));

            // labaredas: acendem logo atrás da fenda que corre (perto, longe e na ponta do galho)
            var group = clusterEvery > 0 && i % clusterEvery == 0;
            foreach (var at in new[] { 0.3f, 0.72f })
            {
                var (point, _) = PointAt(p, d, at);
                var reached = (float)Crack * d[^1] * at / maxLength;
                Cluster(point, reached + R(0.03f, 0.12f), R(0.45f, 0.65f), 1.05f, 0.55f, group);
            }
            if (quality != GraphicsQuality.Low) flames.Add(Make(branch.P[^1], 0.35f + R(0f, 0.15f), R(0.4f, 0.55f), 0.85f, 0.45f));

            chips.Add((PointAt(p, d, 0.15f).At + Vector3.Up * 0.05f, R(0f, 0.05f), R(0.12f, 0.2f)));
            chips.Add((PointAt(p, d, 0.45f).At + Vector3.Up * 0.05f, (float)Crack * 0.45f * d[^1] / maxLength, R(0.09f, 0.16f)));
        }
        // no ponto do golpe: o fogo mais alto e as lascas maiores
        for (var i = 0; i < 3; i++)
        {
            var near = origin + new Vector3(R(-0.25f, 0.25f), 0, R(-0.25f, 0.25f));
            flames.Add(Make(near, R(0.02f, 0.1f), R(0.55f, 0.75f), 1.35f, 0.65f));
            chips.Add((near + Vector3.Up * 0.05f, 0f, R(0.16f, 0.26f)));
            chips.Add((origin + new Vector3(R(-0.4f, 0.4f), 0.05f, R(-0.4f, 0.4f)), 0f, R(0.1f, 0.18f)));
        }

        return Patterns[key] = new Pattern(Vfx.Ribbons(lines), flames.ToArray(), chips.ToArray(), embers.ToArray());
    }

    /// <summary>Onde a reta que sai de <paramref name="from"/> na direção <paramref name="dir"/> cruza o círculo de raio <paramref name="radius"/> em volta da origem.</summary>
    private static Vector3 EdgeAlong(Vector3 from, Vector3 dir, float radius)
    {
        var b = from.Dot(dir);
        var c = from.LengthSquared() - radius * radius;
        var t = -b + Mathf.Sqrt(Math.Max(0, b * b - c));
        return from + dir * t;
    }

    /// <summary>Linha quebrada de <paramref name="a"/> a <paramref name="b"/>: pedaços curtos de ~<paramref name="step"/> m, desviando até <paramref name="jitter"/> m para os lados (ângulos duros).</summary>
    private static (Vector3[] P, float[] D) Jagged(Vector3 a, Vector3 b, float step, float jitter, Random rng)
    {
        var length = a.DistanceTo(b);
        var n = Math.Max(2, (int)MathF.Ceiling(length / step));
        var dir = (b - a) / length;
        var side = Vector3.Up.Cross(dir);
        var p = new Vector3[n + 1];
        for (var i = 0; i <= n; i++)
        {
            var f = i / (float)n;
            var off = i == 0 || i == n ? 0f : (float)(rng.NextDouble() * 2 - 1) * jitter;
            p[i] = a.Lerp(b, f + (i == 0 || i == n ? 0 : (float)(rng.NextDouble() - 0.5) * 0.4f / n)) + side * off;
        }
        var d = new float[p.Length];
        for (var i = 1; i < p.Length; i++) d[i] = d[i - 1] + p[i - 1].DistanceTo(p[i]);
        return (p, d);
    }

    private static (Vector3 At, int Index) PointAt(Vector3[] p, float[] d, float fraction)
    {
        var want = d[^1] * fraction;
        for (var i = 1; i < p.Length; i++)
            if (d[i] >= want) return (p[i - 1].Lerp(p[i], (want - d[i - 1]) / Math.Max(1e-4f, d[i] - d[i - 1])), i);
        return (p[^1], p.Length - 1);
    }

    private static Vector3[] Lift(Vector3[] p, float y) => p.Select(v => v with { Y = y }).ToArray();
}
