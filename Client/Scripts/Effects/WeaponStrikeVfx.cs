using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>Forma do golpe de arma no quadro do impacto (lote 1): o que distingue um golpe do outro pela forma e pela direção.</summary>
public enum StrikeForm
{
    /// <summary>meia-lua em pé, de baixo para cima (Golpe Ascendente).</summary>
    Rising,
    /// <summary>meia-lua em pé, de cima para baixo, terminando no chão, com poeira (Golpe Descendente).</summary>
    Falling,
    /// <summary>risco reto para a frente, com pulso(s) de choque (Estocada, Empalar).</summary>
    Thrust,
    /// <summary>meia-lua deitada em volta do herói, na cintura (Ciclone).</summary>
    Spin,
    /// <summary>meia-lua inclinada, do alto à direita para baixo à esquerda, larga e grossa (Corte).</summary>
    Diagonal,
}

/// <summary>
/// Parâmetros de um golpe de arma. <see cref="Radius"/> é o raio da meia-lua (ou o comprimento do risco, na estocada);
/// <see cref="Sweep"/> é quanto a forma leva para correr inteira; <see cref="Hold"/> e <see cref="Out"/> marcam quando
/// ela começa a apagar e quando sumiu (segundos a partir do impacto). <see cref="Pulses"/>: anéis de choque ao longo da estocada.
/// </summary>
/// <see cref="Height"/>: altura da lança (estocadas), na altura da ponta da arma do movimento próprio. <see cref="Mirror"/>:
/// o Corte desce do alto à ESQUERDA para baixo à direita (o movimento próprio de uma mão, integração 2026-12-08).
public sealed record StrikeStyle(string Name, StrikeForm Form, Color Color, float Radius, float Width, float Degrees,
    double Sweep, double Hold, double Out, bool Dust = false, int Sparks = 10, int Pulses = 1, float Height = 1.15f, bool Mirror = false);

/// <summary>
/// Golpes de arma de alvo único do Dark Knight (lote 1, fichas 2 a 7 de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md).
/// Um código só, parametrizado: cada golpe é um <see cref="StrikeStyle"/>. Nasce no quadro em que a arma acerta (#126,
/// quem chama espera o 32% do clipe) e tem três partes:
/// <list type="bullet">
/// <item>o rastro na lâmina, que é o <see cref="WeaponTrail"/> (quem chama liga, na cor do estilo);</item>
/// <item>a forma do golpe na frente do herói, pela direção do herói (não por pose nem por osso: continua certa quando o clipe trocar);</item>
/// <item>o impacto pequeno no alvo: clarão, marca na direção do golpe, faíscas que voam no sentido do golpe (e poeira, no Descendente).</item>
/// </list>
/// Mais leve que o Giratório e o Furioso: 1 a 4 peças, até ~14 partículas, luz só no Alto/Ultra, some em até 0,75 s.
/// As peças que o alvo cobriria (entre o herói e ele) vão em duas passadas: a forte com teste de profundidade e uma fraca
/// (<see cref="XrayStrength"/>) sem teste, como raio-x: o alvo não esconde o golpe e a parede continua parede.
/// Alvo longe: a forma avança na direção do alvo até encostar nele (teto <see cref="MaxAdvance"/>), junto da marca.
/// </summary>
public static class WeaponStrikeVfx
{
    // cores de assinatura saturadas (o aditivo puxa para o branco; o rastro da lâmina sai nesta cor)
    public static readonly StrikeStyle Uppercut = new("Uppercut", StrikeForm.Rising, new Color(1f, 0.72f, 0.2f), 0.8f, 0.3f, 135f, 0.07, 0.10, 0.32);
    public static readonly StrikeStyle Lunge = new("Lunge", StrikeForm.Thrust, new Color(0.45f, 0.75f, 1f), 1.2f, 0.42f, 0f, 0.05, 0.08, 0.28, Sparks: 8);
    public static readonly StrikeStyle Cyclone = new("Cyclone", StrikeForm.Spin, new Color(0.45f, 0.8f, 1f), 1.5f, 0.22f, 300f, 0.10, 0.05, 0.30, Sparks: 12);
    public static readonly StrikeStyle Slash = new("Slash", StrikeForm.Diagonal, new Color(0.9f, 0.92f, 1f), 1.3f, 0.5f, 140f, 0.07, 0.10, 0.35, Sparks: 12, Mirror: true);
    public static readonly StrikeStyle FallingSlash = new("FallingSlash", StrikeForm.Falling, new Color(1f, 0.45f, 0.12f), 0.9f, 0.32f, 160f, 0.07, 0.08, 0.32, Dust: true, Sparks: 8);
    public static readonly StrikeStyle Impale = new("Impale", StrikeForm.Thrust, new Color(0.2f, 1f, 0.55f), 2.65f, 0.2f, 0f, 0.09, 0.10, 0.35, Sparks: 8, Pulses: 2, Height: 0.95f);

    public static readonly StrikeStyle[] All = { Uppercut, Lunge, Cyclone, Slash, FallingSlash, Impale };

    /// <summary>Altura do clarão no alvo (o peito do monstro).</summary>
    private const float HitHeight = 1.0f;

    /// <summary>
    /// Ângulo mínimo (graus) entre o plano de uma meia-lua em pé e a linha de visão da câmera. Abaixo disso o plano
    /// gira em volta da direção do golpe até chegar nele (de perfil para a câmera a meia-lua vira uma linha); de lado o giro é zero.
    /// </summary>
    public const float MinViewAngle = 40f;

    /// <summary>
    /// Giro máximo do plano (graus). Limitado para a meia-lua continuar "em pé" (mais que isso ela deita e vira um
    /// risco de lado); o sentido para cima/para baixo de frente vem do traço vertical no alvo e das faíscas.
    /// </summary>
    public const float MaxTilt = 45f;

    /// <summary>Distância do herói em que cada forma encosta no alvo; mais longe, a forma avança até ele (no máximo <see cref="MaxAdvance"/>).</summary>
    private static float Contact(StrikeForm form) => form == StrikeForm.Spin ? 1.6f : 2.0f;

    /// <summary>Teto do avanço da forma na direção do alvo (m), para o alvo longe (o herói golpeia de até 7 m).</summary>
    public const float MaxAdvance = 5f;

    /// <summary>Quanto a ponta passa do alvo: a Estocada quase nada; o Empalar mostra que atravessou (≤ 0,5 m, alvo único).</summary>
    private static float Overshoot(StrikeStyle style) => style.Pulses >= 2 ? 0.45f : 0.15f;

    /// <summary>Força da passada sem teste de profundidade (raio-x) sobre a forte, que tem teste.</summary>
    public const float XrayStrength = 0.25f;

    /// <summary>A passada de raio-x de uma lança só começa a esta distância dos pés do herói (m).</summary>
    public const float XrayFrom = 1.0f;

    /// <summary>Quanto o corte do Descendente leva para correr da lâmina até o alvo longe (s): o mesmo tempo em que ele aparece.</summary>
    public const double Travel = 0.08;

    /// <param name="parent">quem guarda o efeito (o Game).</param>
    /// <param name="feet">os pés do herói no instante do golpe.</param>
    /// <param name="forward">para onde o herói olha (no chão).</param>
    /// <param name="target">os pés do alvo.</param>
    /// <param name="style">o golpe.</param>
    /// <param name="view">para onde a câmera olha (no mundo); nulo = não gira as meias-luas em pé.</param>
    public static VfxNode Play(Node parent, Vector3 feet, Vector3 forward, Vector3 target, StrikeStyle style, Vector3? view = null)
    {
        var f = new Vector3(forward.X, 0, forward.Z);
        if (f.LengthSquared() < 1e-4f) f = new Vector3(target.X - feet.X, 0, target.Z - feet.Z);
        if (f.LengthSquared() < 1e-4f) f = Vector3.Forward;
        f = f.Normalized();
        var u = Vector3.Up;
        var r = f.Cross(u); // a mão direita do herói
        // de lado para a câmera (a largura do traço vertical no alvo fica de frente para ela)
        var facing = view is { } v0 && new Vector3(v0.X, 0, v0.Z).LengthSquared() > 1e-4f ? v0.Cross(u).Normalized() : r;

        var color = style.Color;
        var life = Math.Max(style.Out, style.Dust ? 0.7 : 0.35) + 0.05;
        var hit = target - feet + u * HitHeight; // local à raiz (a raiz não gira)
        var reach = new Vector2(target.X - feet.X, target.Z - feet.Z).Length();
        var advance = f * Math.Clamp(reach - Contact(style.Form), 0f, MaxAdvance); // alvo longe: a forma vai até ele
        var grooves = new List<MeshInstance3D>();

        MeshInstance3D shape;
        Func<float, Basis>? shapeBasis = null; // crescentes: a base do plano em função do quanto já apagou (o Ciclone continua girando)
        Vector3 swingDir;                      // para onde as faíscas voam
        MeshInstance3D mark;
        Action<double>? markTick = null;
        var pulses = new List<(MeshInstance3D Ring, double At)>();
        Func<float, Vector3>? travel = null; // a forma corre até o alvo (Descendente longe)

        var root = Vfx.Spawn(parent, "Strike" + style.Name, feet, life);

        if (style.Form == StrikeForm.Thrust)
        {
            // a ponta passa um pouco do alvo; a lança cabe no comprimento do estilo (Estocada curta, Empalar longa)
            var tip = reach + Overshoot(style);
            var from = Math.Max(0.35f, tip - style.Radius);
            var length = Mathf.Snapped(Math.Max(0.6f, tip - from), 0.1f);
            var start = u * style.Height + f * from + r * 0.15f;
            // lança de luz com volume (lê de cima, de lado e de frente); forte com profundidade, raio-x fraco por cima,
            // mas o raio-x só a partir de XrayFrom do herói: perto dele ele riscaria as costas do herói visto de costas
            shape = Vfx.XrayPiece(root, Vfx.Lance(length, style.Width), color, start, 0.4f, 0.5f, 0.9f, XrayStrength, skip: Math.Max(0f, XrayFrom - from));
            shape.Basis = new Basis(f, u, r);
            swingDir = (-f + u * 0.5f).Normalized(); // a estocada espirra para trás e para cima: nada voa para trás do alvo (alvo único)
            // anel de choque no alvo (alvo único: nada atrás dele)
            var ring = Vfx.XrayPiece(root, Vfx.Ring(0.26f, 0.09f, 32), color, hit - f * 0.35f, 0.8f, 0.6f, 0f, XrayStrength);
            ring.Basis = new Basis(r, f, u);
            pulses.Add((ring, style.Sweep * Math.Clamp((reach - 0.35f - from) / length, 0f, 1f)));
            // sulco no chão na direção do golpe até a ponta (lê de cima quando o alvo cobre a lança):
            // escuro por baixo (contraste em chão claro) e um fio de luz por cima
            var grooveFrom = Math.Max(0.3f, from - 0.1f);
            var groove = Mathf.Snapped(Math.Max(0.5f, tip - grooveFrom), 0.25f);
            var dark = Shade(root, Vfx.GroundStreak(groove, 0.34f), Vfx.Dark(new Color(0.06f, 0.05f, 0.04f, 0.55f), 0.6f), f * grooveFrom + u * 0.03f);
            // o sulco no chão não tem raio-x: o alvo não o cobre, e o raio-x dele riscava as pernas do herói de costas
            var line = Vfx.Piece(root, Vfx.GroundStreak(groove, 0.12f), color with { A = 0.8f }, f * grooveFrom + u * 0.04f, Vfx.Glow(0.7f, 0.6f));
            foreach (var g in new[] { dark, line })
            {
                g.Basis = new Basis(f, u, r);
                grooves.Add(g);
            }
            mark = Vfx.XrayPiece(root, Vfx.Ring(0.22f, 0.06f, 32), color.Lerp(Colors.White, 0.3f), hit, 0.8f, 0.8f, 0f, XrayStrength);
            mark.Basis = new Basis(r, f, u);
            markTick = t => mark.Scale = Vector3.One * Mathf.Lerp(0.6f, 1.8f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.2)));
        }
        else
        {
            Vector3 center, a, b;
            switch (style.Form)
            {
                case StrikeForm.Rising:
                    center = f * 1.05f + u * 0.85f + r * 0.15f;
                    a = (f * 0.35f - u * 0.94f).Normalized(); // começa embaixo, na frente
                    b = (f * 0.94f + u * 0.35f).Normalized(); // passa pela frente e sobe
                    break;
                case StrikeForm.Falling:
                    center = f * 1.1f + u * 0.85f + r * 0.1f;
                    a = (-f * 0.35f + u * 0.94f).Normalized(); // começa no alto
                    b = (f * 0.94f + u * 0.35f).Normalized();  // passa pela frente e desce até o chão
                    break;
                case StrikeForm.Diagonal:
                    center = u * 1.1f + f * 0.7f;
                    a = (u * 0.77f + r * (style.Mirror ? -0.64f : 0.64f)).Normalized(); // alto, à direita (espelhado: à esquerda)
                    b = f;                                     // passa pela frente e desce à esquerda
                    break;
                default: // Spin: deitada na cintura, a cabeça chega à frente (na direção do alvo) no impacto
                    center = u * 1.0f;
                    a = f.Rotated(u, Mathf.DegToRad(style.Degrees));
                    b = a.Rotated(u, -Mathf.Pi / 2);
                    break;
            }
            center += advance;
            var upright = style.Form is StrikeForm.Rising or StrikeForm.Falling;
            // meia-lua em pé nunca de perfil para a câmera: gira em volta da direção do golpe (eixo na altura do meio)
            if (view is { } look && upright)
            {
                var tilt = TiltToward(f, r, look.Normalized());
                if (tilt != 0f)
                {
                    var turn = new Basis(f, tilt);
                    var pivot = advance + u * center.Y;
                    (a, b, center) = (turn * a, turn * b, pivot + turn * (center - pivot));
                }
            }
            var basis = new Basis(a, b.Cross(a), b);
            var spin = style.Form == StrikeForm.Spin;
            shapeBasis = k => spin ? new Basis(u, -0.6f * k) * basis : basis;
            var deg = Mathf.DegToRad(style.Degrees);
            if (upright)
            {
                // as meias-luas em pé ficam entre o herói e o alvo: forte com profundidade, raio-x fraco por cima
                shape = Vfx.XrayPiece(root, Vfx.Crescent(style.Radius, style.Width, style.Degrees), color, center, 0.25f, 0.3f, 0.9f, XrayStrength);
                // o sentido no eixo do mundo, em qualquer vista: faíscas para cima (Ascendente) ou para baixo (Descendente)
                // e um traço vertical no alvo que corre no mesmo sentido
                var up = style.Form == StrikeForm.Rising;
                swingDir = (up ? u + f * 0.15f : -u + f * 0.3f).Normalized();
                var dir = up ? u : -u;
                var from = hit + (up ? -u * 0.75f : u * 0.85f);
                mark = Vfx.XrayPiece(root, Vfx.GroundStreak(1.6f, 0.2f), color.Lerp(Colors.White, 0.25f), from, 0.7f, 0.8f, 1.2f, XrayStrength);
                mark.Basis = new Basis(dir, facing.Cross(dir), facing);
                markTick = t =>
                {
                    var k = Vfx.Ramp(t, 0, 0.1);
                    Vfx.RevealAll(mark, k >= 1f ? 2f : 1.05f * Vfx.EaseOut(k));
                };
            }
            else
            {
                // Ciclone e Corte: como foram aprovados (sem raio-x)
                shape = Vfx.Piece(root, Vfx.Crescent(style.Radius, style.Width, style.Degrees), color, center, Vfx.Glow(0.25f, 0.3f, 0.9f));
                // as faíscas saem no sentido do golpe onde ele passa pelo alvo: o meio do arco (no Ciclone, a cabeça, que chega ao alvo)
                var at = spin ? deg : deg / 2;
                swingDir = (-Mathf.Sin(at) * a + Mathf.Cos(at) * b).Normalized();
                // a marca no alvo: a mesma meia-lua, pequena, com o meio passando pelo peito do alvo
                const float markRadius = 0.5f;
                var mid = Mathf.Cos(deg / 2) * a + Mathf.Sin(deg / 2) * b;
                mark = Vfx.Piece(root, Vfx.Crescent(markRadius, style.Width * 0.5f, style.Degrees), color.Lerp(Colors.White, 0.35f), hit - mid * markRadius, Vfx.Glow(0.25f, 0.8f));
                mark.Basis = basis;
                markTick = t =>
                {
                    var k = Vfx.Ramp(t, 0, style.Sweep);
                    Vfx.Reveal(mark, k >= 1f ? 2f : 1.05f * Vfx.EaseOut(k));
                };
            }
            shape.Basis = basis;
            // Descendente com o alvo longe (a 3 casas, crítica M1 da prova conjunta): o corte nasce na lâmina e corre
            // até cair em cima do alvo no mesmo tempo em que aparece (Travel), e um sulco no chão liga o pé do herói
            // ao anel do alvo. Perto (≤ Contact) nada muda: a forma já está no alvo e não passa dele.
            if (style.Form == StrikeForm.Falling && advance.Length() > 0.2f)
            {
                var landed = center;
                var startAt = center - advance;
                travel = k => startAt.Lerp(landed, Vfx.EaseOut(k));
                shape.Position = startAt;
                var grooveFrom = 0.8f;
                var groove = Mathf.Snapped(Math.Max(0.5f, reach - 0.45f - grooveFrom), 0.25f);
                var dark = Shade(root, Vfx.GroundStreak(groove, 0.3f), Vfx.Dark(new Color(0.06f, 0.05f, 0.04f, 0.5f), 0.6f), f * grooveFrom + u * 0.03f);
                var line = Vfx.Piece(root, Vfx.GroundStreak(groove, 0.1f), color with { A = 0.8f }, f * grooveFrom + u * 0.04f, Vfx.Glow(0.7f, 0.6f));
                foreach (var g in new[] { dark, line })
                {
                    g.Basis = new Basis(f, u, r);
                    grooves.Add(g);
                }
            }
        }

        var flash = Vfx.Piece(root, Vfx.Sphere(0.15f), color.Lerp(Colors.White, 0.3f) with { A = 0.8f }, hit, Vfx.Glow(0f, 0.6f));
        var light = Vfx.Flash(root, hit, color, 3f);

        var sparks = Vfx.Particles(root, style.Sparks, 0.3f, Vfx.Streak, Vfx.Glow(0f, 0.8f),
            Vfx.CachedRamp($"golpe-faisca{color}", (0f, Colors.White), (0.5f, color.Lerp(Colors.White, 0.4f)), (1f, color with { A = 0f })), hit);
        sparks.Direction = swingDir;
        sparks.Spread = style.Form switch { StrikeForm.Rising or StrikeForm.Falling => 20, StrikeForm.Thrust => 45, _ => 30 };
        sparks.InitialVelocityMin = 4f;
        sparks.InitialVelocityMax = 7f;
        sparks.DampingMin = 4f;
        sparks.DampingMax = 6f;
        sparks.Gravity = new Vector3(0, style.Form == StrikeForm.Rising ? -2 : -5, 0);
        sparks.ParticleFlagAlignY = true;
        sparks.Emitting = true;

        MeshInstance3D? shock = null, shockGlow = null;
        if (style.Dust)
        {
            // poeira no chão na frente do alvo (do lado do herói), mais um anel de choque escuro e um claro
            var ground = target - feet - f * 0.45f + u * 0.05f;
            var dust = Vfx.Particles(root, 14, 0.6f, Vfx.Sphere(0.16f), Vfx.Dark(new Color(0.32f, 0.26f, 0.18f, 0.6f), 0f),
                Vfx.CachedRamp("golpe-poeira", (0f, new Color(1, 1, 1, 0.9f)), (1f, new Color(1, 1, 1, 0f))), ground);
            dust.EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere;
            dust.EmissionSphereRadius = 0.3f;
            dust.Direction = Vector3.Up;
            dust.Spread = 80;
            dust.Flatness = 0.5f;
            dust.InitialVelocityMin = 1.2f;
            dust.InitialVelocityMax = 2.6f;
            dust.DampingMin = 2f;
            dust.DampingMax = 3f;
            dust.Gravity = new Vector3(0, -1.5f, 0);
            dust.ScaleAmountMin = 0.8f;
            dust.ScaleAmountMax = 2.0f;
            dust.Emitting = true;
            shock = Shade(root, Vfx.Ring(0.5f, 0.14f, 48), Vfx.Dark(new Color(0.1f, 0.07f, 0.05f, 0.55f)), ground);
            shockGlow = Vfx.Piece(root, Vfx.Ring(0.5f, 0.14f, 48), color with { A = 0.6f }, ground + u * 0.01f, Vfx.Glow(0.8f, 0.4f));
        }

        root.Tick = (_, t) =>
        {
            var sweep = Vfx.Ramp(t, 0, style.Sweep);
            var gone = Vfx.Ramp(t, style.Hold, style.Out);
            Vfx.RevealAll(shape, sweep >= 1f ? 2f : 1.05f * Vfx.EaseOut(sweep));
            Vfx.FadeAll(shape, 1f - gone);
            var grow = 1f + 0.08f * Vfx.Ramp(t, 0, style.Out);
            shape.Basis = (shapeBasis?.Invoke(Vfx.Ramp(t, 0, style.Out)) ?? new Basis(f, u, r)).Scaled(Vector3.One * grow);
            if (travel is not null) shape.Position = travel(Vfx.Ramp(t, 0, Travel));

            foreach (var (ring, at) in pulses)
            {
                var k = Vfx.Ramp(t, at, at + 0.2);
                ring.Visible = t >= at;
                ring.Scale = Vector3.One * Mathf.Lerp(0.5f, 2.2f, Vfx.EaseOut(k));
                Vfx.FadeAll(ring, 1f - k);
            }

            markTick?.Invoke(t);
            Vfx.FadeAll(mark, 1f - Vfx.Ramp(t, 0.06, 0.24));

            flash.Scale = Vector3.One * Mathf.Lerp(0.5f, 1.1f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.12)));
            Vfx.Fade(flash, 1f - Vfx.Ramp(t, 0.02, 0.12));
            if (light is not null) light.LightEnergy = 1.6f * (1f - Vfx.Ramp(t, 0, 0.2));

            foreach (var g in grooves)
            {
                Vfx.RevealAll(g, sweep >= 1f ? 2f : 1.05f * Vfx.EaseOut(sweep));
                Vfx.FadeAll(g, 1f - Vfx.Ramp(t, style.Hold, style.Out + 0.08));
            }

            if (shock is not null && shockGlow is not null)
            {
                var k = Vfx.EaseOut(Vfx.Ramp(t, 0, 0.35));
                shock.Scale = shockGlow.Scale = Vector3.One * Mathf.Lerp(0.6f, 2.2f, k);
                Vfx.Fade(shock, 1f - Vfx.Ramp(t, 0.1, 0.45));
                Vfx.Fade(shockGlow, 1f - Vfx.Ramp(t, 0.05, 0.3));
            }
        };
        root.Tick(root, 0); // pose do primeiro quadro
        return root;
    }

    /// <summary>
    /// O menor giro (rad) do plano em volta de <paramref name="axis"/> para o plano (normal <paramref name="normal"/>)
    /// fazer pelo menos <see cref="MinViewAngle"/> com a linha de visão (no máximo <see cref="MaxTilt"/>); 0 se já faz.
    /// </summary>
    public static float TiltToward(Vector3 axis, Vector3 normal, Vector3 view)
    {
        var need = Mathf.Sin(Mathf.DegToRad(MinViewAngle));
        var best = (Phi: 0f, Dot: MathF.Abs(normal.Dot(view)));
        for (var deg = 0; deg <= MaxTilt; deg++)
            foreach (var sign in new[] { 1, -1 })
            {
                var phi = Mathf.DegToRad(deg * sign);
                var dot = MathF.Abs(normal.Rotated(axis, phi).Dot(view));
                if (dot >= need) return phi;
                if (dot > best.Dot + 1e-4f) best = (phi, dot);
            }
        return best.Phi; // não chegou ao mínimo (câmera alta, golpe de frente): o giro máximo que mais abre
    }

    /// <summary>Peça escura (sem cor por instância: o vfx_sombra não tem tint).</summary>
    private static MeshInstance3D Shade(Node3D root, Mesh mesh, ShaderMaterial material, Vector3 local)
    {
        var piece = new MeshInstance3D { Mesh = mesh, MaterialOverride = material, Position = local, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, SortingOffset = -1 };
        root.AddChild(piece);
        return piece;
    }
}
