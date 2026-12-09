using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Golpe Mortal (Death Stab, 908; lote 2, ficha 10 de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md): a estocada
/// mais forte do Dark Knight, com vento. Arte própria, sem textura. Nasce no quadro em que a arma acerta (#126, quem
/// chama espera o 32% do clipe) e segue a direção herói→alvo, não a pose (o movimento do Mortal vai ser refeito).
/// <list type="bullet">
/// <item>forma: um fio de luz fino (o eixo) com uma espiral dupla em volta (0,4 m de diâmetro, como a ficha) que corre
/// da altura da arma até passar um pouco do alvo e gira: broca de vento, não dardo (Estocada) nem lança (Empalar);</item>
/// <item>impacto: um cata-vento de três lâminas no peito do alvo, de frente para a câmera, que gira e abre; faíscas em leque;</item>
/// <item>vizinhos (só os que a regra atinge; hoje a regra é alvo único, ver D3): de cada um, um fio curto de vento
/// sai do alvo até ele e um cata-vento pequeno com faíscas acende nele. Nada no chão em volta: não sugere área.</item>
/// </list>
/// As peças entre o herói e o alvo vão em duas passadas (como o lote 1); o raio-x começa a 1 m do herói.
/// Peso: 5 peças + clarão + até 10 faíscas, e 2 peças + 5 faíscas por vizinho; luz só no Alto/Ultra; some em 0,5 s.
/// </summary>
public static class DeathStabVfx
{
    /// <summary>Cor de assinatura (violeta: fora do azul da Estocada e do Ciclone e do verde do Empalar). Proposta.</summary>
    public static readonly Color Color = new(0.55f, 0.28f, 1f);

    /// <summary>O eixo da broca, quase branco com a cor por baixo.</summary>
    public static readonly Color Core = new(0.8f, 0.66f, 1f);

    /// <summary>Quanto a espiral corre (s): a ficha pede 0,15 s até o alvo, mas o golpe já bateu (#126); corre rápido e o alvo acende já.</summary>
    public const double Sweep = 0.06;
    public const double Hold = 0.14;
    public const double Out = 0.42;

    /// <summary>Comprimento máximo da broca (m): com o alvo longe ela nasce perto dele, não no herói.</summary>
    public const float MaxLength = 2.6f;

    /// <summary>Quanto a ponta passa do alvo (m): atravessa um pouco, menos que a distância até o vizinho.</summary>
    public const float Overshoot = 0.3f;

    /// <summary>Altura em que a broca nasce (m): a mão do movimento próprio do Mortal (integração 2026-12-08).</summary>
    public const float StartHeight = 1.75f;

    /// <summary>A broca nasce pelo menos a esta distância à frente do herói (m): perto da ponta da arma do movimento próprio.</summary>
    public const float MinFrom = 1.2f;

    /// <summary>Raio da espiral (m): 0,4 m de diâmetro, como a ficha.</summary>
    public const float HelixRadius = 0.2f;

    private const float HitHeight = 1.0f;

    /// <summary>Raio do redemoinho em volta do peito do alvo (m): no próprio alvo, menos da metade da distância ao vizinho.</summary>
    public const float GustRadius = 0.55f;

    /// <param name="parent">quem guarda o efeito (o Game).</param>
    /// <param name="feet">os pés do herói no instante do golpe.</param>
    /// <param name="forward">para onde o herói olha (no chão).</param>
    /// <param name="target">os pés do alvo.</param>
    /// <param name="neighbors">os pés dos vizinhos que o golpe também atingiu (vazio = alvo único).</param>
    /// <param name="view">para onde a câmera olha (o cata-vento fica de frente para ela); nulo = de frente para o herói.</param>
    public static VfxNode Play(Node parent, Vector3 feet, Vector3 forward, Vector3 target, IReadOnlyList<Vector3>? neighbors = null, Vector3? view = null)
    {
        var f = new Vector3(forward.X, 0, forward.Z);
        if (f.LengthSquared() < 1e-4f) f = new Vector3(target.X - feet.X, 0, target.Z - feet.Z);
        if (f.LengthSquared() < 1e-4f) f = Vector3.Forward;
        f = f.Normalized();
        var u = Vector3.Up;
        var r = f.Cross(u);

        var hit = target - feet + u * HitHeight;
        var reach = new Vector2(target.X - feet.X, target.Z - feet.Z).Length();
        var tip = reach + Overshoot;
        var from = Math.Min(Math.Max(MinFrom, tip - MaxLength), Math.Max(0.6f, tip - 0.8f));
        // nasce na altura da mão do movimento próprio (SkillDeathStab: mão a ~1,5 m, ponta a ~1,96 m e 1,46 m à frente) e desce até o peito do alvo
        var start = u * StartHeight + f * from + r * 0.12f;
        var end = hit + f * Overshoot;
        var length = Mathf.Snapped(Math.Max(0.8f, start.DistanceTo(end)), 0.1f);
        var along = (end - start).Normalized();
        var skip = Math.Max(0f, WeaponStrikeVfx.XrayFrom - from);

        var root = Vfx.Spawn(parent, "StrikeDeathStab", feet, 0.55);

        // o eixo: fio fino e claro (a primeira peça: é a que a ferramenta mede)
        var core = Vfx.XrayPiece(root, Vfx.Lance(length, 0.09f), Core, start, 0.5f, 0.9f, 1.0f, WeaponStrikeVfx.XrayStrength, skip: skip);
        var axis = new Basis(along, r.Cross(along), r);
        core.Basis = axis;

        // a espiral dupla, 1 volta a cada ~0,55 m, girando em volta do eixo
        var turns = Mathf.Snapped(length / 0.55f, 0.5f);
        var helix = Vfx.XrayPiece(root, Vfx.Helix(length, HelixRadius, turns, 0.032f), Color, start, 0.6f, 0.7f, 0.8f, WeaponStrikeVfx.XrayStrength,
            ghostMesh: Vfx.Helix(length, HelixRadius, turns, 0.032f, 2, Math.Min(skip, length - 0.3f)));

        // o cata-vento no peito do alvo, de frente para a câmera
        var n = view is { } v && v.LengthSquared() > 1e-4f ? -v.Normalized() : -f;
        var side = n.Cross(u).LengthSquared() > 1e-4f ? n.Cross(u).Normalized() : r;
        var face = new Basis(side, n, side.Cross(n)); // Y da malha (a normal do cata-vento) para a câmera
        var wheel = Vfx.XrayPiece(root, Vfx.Pinwheel(0.42f, 0.13f, 110f), Color.Lerp(Colors.White, 0.25f), hit - f * 0.2f, 0.7f, 0.7f, 0.6f, WeaponStrikeVfx.XrayStrength);

        // redemoinho deitado em volta do peito do alvo (crítica do lote 2): duas faixas curtas que giram em sentidos
        // opostos, raio 0,55 m (dentro do próprio alvo, longe do vizinho a 1,2 m): pesa de frente e de costas, onde a
        // espiral se vê de ponta
        var gusts = new MeshInstance3D[2];
        for (var i = 0; i < gusts.Length; i++)
            gusts[i] = Vfx.XrayPiece(root, Vfx.Band(GustRadius, 0.13f, 290f), Color.Lerp(Colors.White, 0.15f), hit + u * (i == 0 ? -0.22f : 0.08f),
                0f, 0.6f, 0f, WeaponStrikeVfx.XrayStrength);

        var flash = Vfx.Piece(root, Vfx.Sphere(0.16f), Core with { A = 0.85f }, hit, Vfx.Glow(0f, 0.7f));
        var light = Vfx.Flash(root, hit, Color, 3f);

        var sparks = Vfx.Particles(root, 10, 0.32f, Vfx.Streak, Vfx.Glow(0f, 0.8f),
            Vfx.CachedRamp("mortal-faisca", (0f, Color.Lerp(Colors.White, 0.5f)), (0.5f, Color.Lerp(Colors.White, 0.2f)), (1f, Color with { A = 0f })), hit);
        sparks.Direction = (u - f * 0.3f).Normalized(); // leque para cima e um pouco para o herói: nada voa atrás do alvo
        sparks.Spread = 70;
        sparks.InitialVelocityMin = 4f;
        sparks.InitialVelocityMax = 6.5f;
        sparks.DampingMin = 4f;
        sparks.DampingMax = 6f;
        sparks.Gravity = new Vector3(0, -5, 0);
        sparks.ParticleFlagAlignY = true;
        sparks.Emitting = true;

        root.Tick = (_, t) =>
        {
            var sweep = Vfx.Ramp(t, 0, Sweep);
            var gone = 1f - Vfx.Ramp(t, Hold, Out);
            var shown = sweep >= 1f ? 2f : 1.05f * Vfx.EaseOut(sweep);
            Vfx.RevealAll(core, shown);
            Vfx.FadeAll(core, gone);
            Vfx.RevealAll(helix, shown);
            Vfx.FadeAll(helix, gone);
            // a espiral gira (vento) e abre um pouco enquanto apaga
            var open = 1f + 0.25f * Vfx.Ramp(t, 0, Out);
            helix.Basis = (new Basis(along, -(float)t * 14f) * axis).Scaled(new Vector3(1f, open, open));

            var w = Vfx.EaseOut(Vfx.Ramp(t, 0, 0.18));
            wheel.Basis = (face * new Basis(Vector3.Up, -(float)t * 9f)).Scaled(Vector3.One * Mathf.Lerp(0.55f, 1.25f, w));
            Vfx.FadeAll(wheel, 1f - Vfx.Ramp(t, 0.12, 0.36));

            for (var i = 0; i < gusts.Length; i++)
            {
                var g = Vfx.EaseOut(Vfx.Ramp(t, 0.02 * i, 0.2 + 0.02 * i));
                gusts[i].Basis = new Basis(u, (i == 0 ? -1f : 1f) * (float)t * 16f + i * 2f).Scaled(new Vector3(Mathf.Lerp(0.6f, 1.1f, g), 1f, Mathf.Lerp(0.6f, 1.1f, g)));
                Vfx.FadeAll(gusts[i], 1f - Vfx.Ramp(t, 0.14, 0.38));
            }
            flash.Scale = Vector3.One * Mathf.Lerp(0.5f, 1.15f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.12)));
            Vfx.Fade(flash, 1f - Vfx.Ramp(t, 0.02, 0.12));
            if (light is not null) light.LightEnergy = 1.6f * (1f - Vfx.Ramp(t, 0, 0.2));
        };
        root.Tick(root, 0);
        if (neighbors is { Count: > 0 }) AddNeighbors(root, target, neighbors, n);
        return root;
    }

    /// <summary>
    /// Acrescenta ao golpe vivo o vento que passa do alvo para os vizinhos atingidos: um fio curto do peito do alvo ao
    /// peito do vizinho (corre de 0,05 a 0,11 s), um cata-vento pequeno e cinco faíscas nele. <paramref name="delay"/>
    /// desconta o tempo que o golpe já tem (quem acrescenta depois de criado).
    /// </summary>
    public static void AddNeighbors(VfxNode root, Vector3 target, IReadOnlyList<Vector3> neighbors, Vector3? toCamera = null, double delay = 0)
    {
        var u = Vector3.Up;
        var hit = target - root.GlobalPosition + u * HitHeight;
        var parts = new List<(MeshInstance3D Line, MeshInstance3D Wheel, CpuParticles3D Sparks, Basis Face)>();
        foreach (var other in neighbors)
        {
            var to = other - root.GlobalPosition + u * HitHeight;
            var d = to - hit;
            d.Y = 0;
            var len = d.Length();
            if (len < 0.2f) continue;
            d /= len;
            var line = Vfx.XrayPiece(root, Vfx.Lance(Mathf.Snapped(Math.Max(0.4f, len - 0.1f), 0.1f), 0.08f), Color.Lerp(Colors.White, 0.35f),
                hit + d * 0.1f, 0.5f, 0.8f, 1.0f, WeaponStrikeVfx.XrayStrength);
            line.Basis = new Basis(d, u, d.Cross(u));
            Vfx.RevealAll(line, 0);
            var n = toCamera is { } c && c.LengthSquared() > 1e-4f ? c.Normalized() : -d;
            var side = n.Cross(u).LengthSquared() > 1e-4f ? n.Cross(u).Normalized() : d.Cross(u);
            var wheel = Vfx.XrayPiece(root, Vfx.Pinwheel(0.26f, 0.09f, 110f), Color.Lerp(Colors.White, 0.25f), to, 0.7f, 0.7f, 0.6f, WeaponStrikeVfx.XrayStrength);
            wheel.Visible = false;
            var sparks = Vfx.Particles(root, 5, 0.28f, Vfx.Streak, Vfx.Glow(0f, 0.8f),
                Vfx.CachedRamp("mortal-faisca", (0f, Color.Lerp(Colors.White, 0.5f)), (0.5f, Color.Lerp(Colors.White, 0.2f)), (1f, Color with { A = 0f })), to);
            sparks.Direction = (u + d * 0.4f).Normalized();
            sparks.Spread = 50;
            sparks.InitialVelocityMin = 3f;
            sparks.InitialVelocityMax = 5f;
            sparks.DampingMin = 4f;
            sparks.DampingMax = 6f;
            sparks.Gravity = new Vector3(0, -5, 0);
            sparks.ParticleFlagAlignY = true;
            sparks.Emitting = false;
            parts.Add((line, wheel, sparks, new Basis(side, n, side.Cross(n))));
        }
        if (parts.Count == 0) return;
        var before = root.Tick;
        root.Tick = (node, age) =>
        {
            before?.Invoke(node, age);
            var t = age + delay;
            foreach (var (line, wheel, sparks, face) in parts)
            {
                var k = Vfx.Ramp(t, 0.05, 0.11);
                Vfx.RevealAll(line, k >= 1f ? 2f : 1.05f * Vfx.EaseOut(k));
                Vfx.FadeAll(line, 1f - Vfx.Ramp(t, 0.2, 0.4));
                var on = t >= 0.1;
                wheel.Visible = on;
                if (on && !sparks.Emitting && t < 0.2) sparks.Emitting = true;
                var w = Vfx.EaseOut(Vfx.Ramp(t, 0.1, 0.26));
                wheel.Basis = (face * new Basis(Vector3.Up, -(float)t * 9f)).Scaled(Vector3.One * Mathf.Lerp(0.5f, 1.15f, w));
                Vfx.FadeAll(wheel, 1f - Vfx.Ramp(t, 0.2, 0.42));
            }
        };
        root.Life = Math.Max(root.Life, root.Age + 0.5 - delay);
    }
}
