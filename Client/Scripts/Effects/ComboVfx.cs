using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Combo do Blade Knight (decisão #87; lote 4, "Extra — Combo" de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md):
/// o golpe que fechou o Combo saiu mais forte. Arte própria, sem textura, dourado (a cor de hoje e da ficha).
/// Nasce no MESMO quadro do efeito do golpe que fechou (#126: quem chama espera o impacto pelo ReachImpactAsync), por
/// cima dele, onde o dano a mais cai:
/// <list type="bullet">
/// <item>em cada atingido (o alvo do Golpe Mortal; os monstros do Giratório e do Furioso, até <see cref="MaxStars"/>): uma
/// estrela de raios retos de frente para a câmera, um pouco à frente do peito, que estoura, gira pouco e apaga. Raio reto
/// e pontudo: não é o cata-vento curvo do Mortal, nem as lâminas do Giratório, nem as rachaduras do Furioso;</item>
/// <item>faíscas douradas de um tiro só nos atingidos.</item>
/// </list>
/// "Foi em área" se lê pela quantidade de estrelas (uma por atingido). Sem selo no chão (lote 4b: cruzava os números e
/// se perdia no Furioso) e sem colunas de luz (a ficha marca o F11 como hipótese fraca).
/// Fechando com o Mortal, a estrela espera a broca chegar ao alvo (<see cref="DeathStabVfx.Sweep"/>): o golpe se vê antes do bônus.
/// Estrela atrás do herói em relação à câmera (Combo de costas): sem o avanço para a câmera e com a passada por cima de
/// tudo fraca, para não ser desenhada sobre o herói.
/// Peso: 1 peça por atingido (+ raio-x), até 14 faíscas, luz só no Alto/Ultra; some em até 0,8 s.
/// </summary>
public static class ComboVfx
{
    /// <summary>Dourado de verdade (lote 4b: com o branco misturado a estrela lia branco-creme).</summary>
    public static readonly Color Gold = new(1f, 0.74f, 0.12f);

    /// <summary>Força da passada por cima de tudo quando a estrela fica atrás do herói (Combo de costas).</summary>
    public const float XrayBehindHero = 0.15f;

    /// <summary>Teto de estrelas (os atingidos mais perto do herói); o resto do dano a mais só leva as faíscas.</summary>
    public const int MaxStars = 8;

    /// <summary>Atraso entre uma estrela e a próxima (do mais perto ao mais longe do herói): o estouro corre para fora.</summary>
    public const double Stagger = 0.03;

    /// <summary>Altura da estrela (m): acima do clarão do golpe (1,0 m), abaixo do número de dano.</summary>
    public const float StarHeight = 1.3f;

    /// <summary>Quanto a estrela vem para a frente do alvo, na direção da câmera (m): o corpo do alvo não a cobre.</summary>
    public const float TowardCamera = 0.45f;

    public const double Pop = 0.08;
    public const double FadeFrom = 0.28;
    public const double FadeTo = 0.6;

    /// <summary>Força da passada por cima de tudo (raio-x) da estrela: mais que os golpes (0,25), para ler sobre o efeito do golpe.</summary>
    public const float Xray = 0.5f;

    /// <param name="parent">quem guarda o efeito (o Game).</param>
    /// <param name="feet">os pés do herói no impacto.</param>
    /// <param name="struck">os pés de quem levou o dano a mais (vazio: nada além do texto "Combo!").</param>
    /// <param name="area">fechou com Giratório ou Furioso (estrela menor em cada atingido); falso = o Mortal.</param>
    /// <param name="view">para onde a câmera olha (a estrela fica de frente para ela).</param>
    public static VfxNode Play(Node parent, Vector3 feet, IReadOnlyList<Vector3> struck, bool area, Vector3? view = null)
    {
        var u = Vector3.Up;
        var look = view is { } v && v.LengthSquared() > 1e-4f ? v.Normalized() : new Vector3(0, -0.7f, -0.7f).Normalized();
        var toCamera = -look;
        var side = toCamera.Cross(u).LengthSquared() > 1e-4f ? toCamera.Cross(u).Normalized() : Vector3.Right;
        var face = new Basis(side, toCamera, side.Cross(toCamera)); // Y da malha (a normal da estrela) para a câmera
        var flatToCamera = new Vector3(toCamera.X, 0, toCamera.Z);
        flatToCamera = flatToCamera.LengthSquared() > 1e-4f ? flatToCamera.Normalized() : Vector3.Zero;

        var hits = struck.OrderBy(p => new Vector2(p.X - feet.X, p.Z - feet.Z).LengthSquared()).ToList();
        var shown = hits.Take(MaxStars).ToList();
        var big = !area; // o Mortal fecha num alvo só: a estrela é maior
        var delay = big ? DeathStabVfx.Sweep : 0.0; // o Mortal: depois que a broca chega ao alvo
        var life = delay + FadeTo + Stagger * Math.Max(0, shown.Count - 1) + 0.05;
        var root = Vfx.Spawn(parent, "Combo", feet, Math.Min(0.8, life));

        var stars = new List<(MeshInstance3D Star, double At, float Size)>();
        for (var i = 0; i < shown.Count; i++)
        {
            var flat = shown[i] - feet;
            flat.Y = 0;
            // atrás do herói para a câmera, e perto da linha herói-câmera: a estrela cairia por cima do herói
            var depth = flat.Dot(flatToCamera);
            var behindHero = depth < 0f && (flat - flatToCamera * depth).Length() < 1.0f;
            var at = shown[i] - feet + u * StarHeight + (behindHero ? Vector3.Zero : flatToCamera * TowardCamera);
            var mesh = big ? Vfx.Star(0.85f, 0.5f, 8, 0.2f) : Vfx.Star(0.6f, 0.5f, 8, 0.16f);
            var star = Vfx.XrayPiece(root, mesh, Gold, at, 0.85f, 0.45f, 0f, behindHero ? XrayBehindHero : Xray);
            star.Basis = face.Scaled(Vector3.One * 0.01f);
            stars.Add((star, delay + i * Stagger, 1f));
        }

        CpuParticles3D? sparks = null;
        if (hits.Count > 0)
        {
            var points = hits.Select(p => p - feet + u * StarHeight + flatToCamera * TowardCamera).ToArray();
            sparks = Vfx.Particles(root, big ? 12 : Math.Min(14, 4 + 2 * hits.Count), 0.35f, Vfx.Streak, Vfx.Glow(0f, 0.9f),
                Vfx.CachedRamp("combo-faisca", (0f, Gold.Lerp(Colors.White, 0.5f)), (0.4f, Gold.Lerp(Colors.White, 0.15f)), (1f, Gold with { A = 0f })),
                points: points);
            sparks.Direction = u;
            sparks.Spread = 180;
            sparks.InitialVelocityMin = 3.5f;
            sparks.InitialVelocityMax = 6f;
            sparks.DampingMin = 5f;
            sparks.DampingMax = 7f;
            sparks.Gravity = new Vector3(0, -3, 0);
            sparks.ParticleFlagAlignY = true;
            sparks.Emitting = delay <= 0;
        }

        var light = big && shown.Count > 0 ? Vfx.Flash(root, shown[0] - feet + u * StarHeight, Gold, 3f) : null;

        root.Tick = (_, t) =>
        {
            foreach (var (star, at, size) in stars)
            {
                var k = t - at;
                if (k < 0)
                {
                    star.Visible = false;
                    continue;
                }
                star.Visible = true;
                // estoura (0,35 → 1,15 em 0,08 s), assenta em 1,0, gira 20° e encolhe um pouco enquanto apaga
                var pop = Vfx.EaseOut(Vfx.Ramp(k, 0, Pop));
                var settle = Vfx.Ramp(k, Pop, Pop + 0.08);
                var shrink = Vfx.Ramp(k, FadeFrom, FadeTo);
                var s = Mathf.Lerp(0.35f, 1.15f, pop) - 0.15f * settle - 0.25f * shrink;
                star.Basis = (face * new Basis(Vector3.Up, Mathf.DegToRad(20f) * (float)Math.Min(1.0, k / FadeTo))).Scaled(Vector3.One * s * size);
                Vfx.FadeAll(star, 1f - shrink);
            }
            if (sparks is { Emitting: false } && t >= delay) sparks.Emitting = true;
            if (light is not null) light.LightEnergy = t < delay ? 0f : 1.8f * (1f - Vfx.Ramp(t, delay, delay + 0.22));
        };
        root.Tick(root, 0);
        return root;
    }
}
