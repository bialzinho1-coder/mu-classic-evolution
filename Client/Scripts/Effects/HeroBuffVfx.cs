using System;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>Os dois buffs do Dark Knight no próprio herói (lote 3).</summary>
public enum HeroBuff
{
    /// <summary>Defesa (911): 50% menos dano por 4 s. Escudo: uma placa curva entre o herói e o inimigo.</summary>
    Defense,
    /// <summary>Fortaleza Maior (909): HP máximo a mais por 60 s ou mais. Vigor: um pulso de coração no chão.</summary>
    Fortitude,
}

/// <summary>
/// Defesa e Fortaleza Maior (lote 3, fichas 1 e 9 de Documentation/Habilidades/FICHAS_HABILIDADES_BK.md). Arte própria,
/// sem textura. Dois momentos cada:
/// <list type="bullet">
/// <item><see cref="Launch"/>: no quadro do gesto (#126, quem chama espera o 32% do clipe), curto e claro;</item>
/// <item><see cref="Hold"/>: o sinal discreto enquanto o buff vale, preso ao herói, que acaba quando o relógio do
/// cliente diz que acabou (ou o herói morreu) e some em 0,2 s, sem sobra.</item>
/// </list>
/// Defesa: prata (aço claro) com a borda em azul frio, placa curva na frente (a forma diz "escudo"). Fortaleza:
/// carmim-rosado, anel fino no chão que bate como coração (a forma diz "vida"). Nenhuma usa o dourado da Aura genérica
/// nem a coluna de luz dela. O azul frio só na borda da placa fica perto do anel azul da Barreira de Alma
/// (0,55; 0,75; 1): o que separa as duas é o corpo prata e a forma (placa em pé contra anel no chão).
/// </summary>
public static class HeroBuffVfx
{
    /// <summary>Corpo da placa: prata (crítica L2 do lote 3: antes era o azul da Barreira de Alma).</summary>
    public static readonly Color Steel = new(0.86f, 0.9f, 0.96f);
    /// <summary>A borda da placa, azul frio (pela cor do vértice; o corpo fica prata).</summary>
    public static readonly Color RimBlue = new(0.5f, 0.68f, 1f);
    public static readonly Color Vigor = new(1f, 0.28f, 0.4f);

    /// <summary>Some em 0,2 s quando o buff acaba (a ficha da Defesa pede 0,2 s).</summary>
    public const double FadeOut = 0.2;

    // placa da Defesa: raio em volta do herói, altura, arco (graus) e a altura do pé da placa
    private const float PlateRadius = 0.78f, PlateHeight = 1.25f, PlateDegrees = 110f, PlateBase = 0.25f;

    // anel da Fortaleza
    private const float VigorRadius = 0.62f;
    /// <summary>Um batimento (lub-dub) a cada tanto (s): devagar, para não cansar em minutos de tela.</summary>
    public const double Beat = 2.4;

    /// <param name="hero">o nó do herói (os pés); o efeito anda com ele.</param>
    /// <param name="forward">para onde o herói olha agora (no chão).</param>
    public static VfxNode Launch(Node parent, Node3D hero, Func<Vector3> forward, HeroBuff buff)
    {
        var root = Vfx.Spawn(parent, buff == HeroBuff.Defense ? "BuffDefenseLaunch" : "BuffFortitudeLaunch", hero.GlobalPosition, 0.75);
        root.Follow = hero;
        root.Claim(hero, root.Name);
        var u = Vector3.Up;
        if (buff == HeroBuff.Defense)
        {
            // a placa sobe do pé até o alto em 0,12 s, forte, com um fio claro na borda de cima que sobe junto
            var plate = Vfx.Piece(root, Plate(), Steel, u * PlateBase, Vfx.Glow(0f, 0.5f, 0.6f));
            var rim = Vfx.Piece(root, Vfx.Band(PlateRadius + 0.01f, 0.06f, PlateDegrees), RimBlue.Lerp(Colors.White, 0.4f), u * PlateBase, Vfx.Glow(0f, 0.9f));
            var flash = Vfx.Piece(root, Vfx.Sphere(0.18f), Steel.Lerp(Colors.White, 0.4f) with { A = 0.7f }, u * 1.05f, Vfx.Glow(0f, 0.6f));
            var sparks = Vfx.Particles(root, 8, 0.35f, Vfx.Streak, Vfx.Glow(0f, 0.8f),
                Vfx.CachedRamp("defesa-faisca", (0f, Steel.Lerp(Colors.White, 0.6f)), (1f, Steel with { A = 0f })), u * 1.0f);
            sparks.Position = new Vector3(0, PlateBase + PlateHeight * 0.5f, -PlateRadius); // na placa, não no peito do herói
            sparks.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
            sparks.EmissionBoxExtents = new Vector3(0.5f, 0.5f, 0.05f);
            sparks.Direction = u;
            sparks.Spread = 25;
            sparks.InitialVelocityMin = 1.5f;
            sparks.InitialVelocityMax = 3f;
            sparks.DampingMin = 3f;
            sparks.DampingMax = 4f;
            sparks.Gravity = Vector3.Zero;
            sparks.ParticleFlagAlignY = true;
            sparks.Emitting = true;
            root.Tick = (node, t) =>
            {
                node.Basis = Facing(forward());
                var up = Vfx.EaseOut(Vfx.Ramp(t, 0, 0.12));
                Vfx.Reveal(plate, up >= 1f ? 2f : 1.05f * up);
                Vfx.Fade(plate, 1f - 0.7f * Vfx.Ramp(t, 0.15, 0.45) - 0.3f * Vfx.Ramp(t, 0.55, 0.75));
                rim.Position = u * (PlateBase + PlateHeight * up - 0.03f);
                rim.Basis = PlateArc();
                Vfx.Fade(rim, 1f - Vfx.Ramp(t, 0.12, 0.35));
                flash.Scale = Vector3.One * Mathf.Lerp(0.5f, 1.3f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.12)));
                Vfx.Fade(flash, 1f - Vfx.Ramp(t, 0.03, 0.15));
            };
        }
        else
        {
            // três anéis sobem do chão ao peito e fecham (um fôlego), com fagulhas subindo devagar
            var rings = new MeshInstance3D[3];
            for (var i = 0; i < rings.Length; i++)
                rings[i] = Vfx.Piece(root, Vfx.Ring(VigorRadius, 0.07f, 48), Vigor.Lerp(Colors.White, 0.08f), Vector3.Zero, Vfx.Glow(0.8f, 0.6f));
            var ground = Vfx.Piece(root, Vfx.Ring(VigorRadius, 0.1f, 48), Vigor, u * 0.04f, Vfx.Glow(0.8f, 0.5f));
            var motes = Vfx.Particles(root, 14, 0.7f, Vfx.Spark, Vfx.Glow(0f, 0.8f),
                Vfx.CachedRamp("fortaleza-faisca", (0f, Vigor.Lerp(Colors.White, 0.5f)), (1f, Vigor with { A = 0f })), u * 0.3f);
            motes.EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring;
            motes.EmissionRingAxis = u;
            motes.EmissionRingRadius = VigorRadius;
            motes.EmissionRingInnerRadius = VigorRadius * 0.8f;
            motes.EmissionRingHeight = 0.1f;
            motes.Direction = u;
            motes.Spread = 10;
            motes.InitialVelocityMin = 1.6f;
            motes.InitialVelocityMax = 2.6f;
            motes.DampingMin = 1.5f;
            motes.DampingMax = 2.5f;
            motes.Gravity = Vector3.Zero;
            motes.ScaleAmountMin = 0.5f;
            motes.ScaleAmountMax = 0.9f;
            motes.Emitting = true;
            root.Tick = (_, t) =>
            {
                for (var i = 0; i < rings.Length; i++)
                {
                    var k = Vfx.Ramp(t, i * 0.06, i * 0.06 + 0.4);
                    rings[i].Position = u * Mathf.Lerp(0.1f, 1.5f, Vfx.EaseOut(k));
                    rings[i].Scale = Vector3.One * Mathf.Lerp(1.15f, 0.55f, k);
                    rings[i].Visible = t >= i * 0.06;
                    Vfx.Fade(rings[i], (1f - k) * (1f - 0.3f * i));
                }
                ground.Scale = Vector3.One * Mathf.Lerp(0.7f, 1.0f, Vfx.EaseOut(Vfx.Ramp(t, 0, 0.15)));
                Vfx.Fade(ground, 1f - 0.6f * Vfx.Ramp(t, 0.2, 0.7));
            };
        }
        root.Tick(root, 0);
        return root;
    }

    /// <summary>
    /// O sinal contínuo. <paramref name="left"/> diz quantos segundos ainda faltam pelo relógio (0 ou menos = acabou:
    /// apaga em <see cref="FadeOut"/> e sai da cena). <paramref name="hidden"/> (o herói morto): apaga em
    /// <see cref="FadeOut"/> mas continua vivo e VOLTA quando deixa de ser verdade, se o relógio ainda corre (o servidor
    /// não derruba o buff na morte: ActiveBuffRegistry só expira pelo relógio; crítica M3 do lote 3).
    /// Um só por herói e por buff (lançar de novo troca o sinal, não empilha).
    /// </summary>
    public static VfxNode Hold(Node parent, Node3D hero, Func<Vector3> forward, HeroBuff buff, Func<double> left, Func<bool>? hidden = null)
    {
        var root = Vfx.Spawn(parent, buff == HeroBuff.Defense ? "BuffDefense" : "BuffFortitude", hero.GlobalPosition, double.MaxValue);
        root.Follow = hero;
        root.Claim(hero, root.Name);
        var u = Vector3.Up;
        var endedAt = -1.0;
        var shown = 1f;
        var last = 0.0;
        float On(double t, VfxNode node)
        {
            // escondido (morto): rampa até 0 em FadeOut; de volta: rampa até 1; o fim pelo relógio fecha de vez
            var step = (float)((t - last) / FadeOut);
            last = t;
            shown = hidden?.Invoke() == true ? Math.Max(0f, shown - step) : Math.Min(1f, shown + step);
            return Gate(t, left(), ref endedAt, node) * shown;
        }
        if (buff == HeroBuff.Defense)
        {
            // a placa fica fraca (o herói aparece através dela) com um brilho que corre de um lado ao outro devagar
            var plate = Vfx.Piece(root, Plate(), Steel, u * PlateBase, Vfx.Glow(0f, 0.5f, 0.6f));
            var sheen = Vfx.Piece(root, Vfx.Band(PlateRadius + 0.01f, PlateHeight * 0.92f, 16f), Steel.Lerp(Colors.White, 0.4f), u * (PlateBase + 0.05f), Vfx.Glow(0f, 0.4f));
            root.Tick = (node, t) =>
            {
                node.Basis = Facing(forward());
                var on = On(t, node);
                Vfx.Fade(plate, 0.2f * on * Vfx.Ramp(t, 0, 0.1));
                // o brilho vai e volta pela placa a cada 1,6 s
                var swing = (float)(0.5 - 0.5 * Math.Cos(t * Math.Tau / 1.6));
                sheen.Basis = Basis.FromEuler(new Vector3(0, Mathf.DegToRad(90f + PlateDegrees / 2 - (PlateDegrees - 16f) * swing), 0));
                Vfx.Fade(sheen, 0.3f * on);
            };
        }
        else
        {
            // anel fino no chão, fraco, que bate como coração (dois toques e uma pausa longa)
            var ring = Vfx.Piece(root, Vfx.Ring(VigorRadius, 0.05f, 48), Vigor, u * 0.04f, Vfx.Glow(0.8f, 0.5f));
            var pulse = Vfx.Piece(root, Vfx.Ring(VigorRadius, 0.08f, 48), Vigor.Lerp(Colors.White, 0.15f), u * 0.05f, Vfx.Glow(0.9f, 0.4f));
            root.Tick = (node, t) =>
            {
                var on = On(t, node);
                var p = t % Beat;
                var beat = Math.Max(Vfx.Envelope(p, 0, 0.06, 0.08, 0.3), 0.7f * Vfx.Envelope(p, 0.28, 0.34, 0.36, 0.6));
                Vfx.Fade(ring, on * (0.35f + 0.35f * beat));
                pulse.Scale = Vector3.One * (1f + 0.35f * Vfx.Ramp(p, 0, 0.6));
                Vfx.Fade(pulse, on * 0.6f * beat);
            };
        }
        root.Tick(root, 0);
        return root;
    }

    /// <summary>1 enquanto o buff vale; depois apaga em <see cref="FadeOut"/> e tira o efeito da cena.</summary>
    private static float Gate(double t, double left, ref double endedAt, VfxNode node)
    {
        if (endedAt < 0 && left <= 0) endedAt = t;
        if (endedAt < 0) return 1f;
        var k = Vfx.Ramp(t, endedAt, endedAt + FadeOut);
        if (k >= 1f) node.Finish();
        return 1f - k;
    }

    /// <summary>A raiz olhando para onde o herói olha (o -Z da raiz vai para a frente dele).</summary>
    private static Basis Facing(Vector3 forward)
    {
        var f = new Vector3(forward.X, 0, forward.Z);
        return f.LengthSquared() < 1e-4f ? Basis.Identity : Basis.LookingAt(f.Normalized(), Vector3.Up);
    }

    /// <summary>A faixa do <see cref="Vfx.Band"/> (que começa em +X) virada para cobrir o arco da placa na frente (-Z).</summary>
    private static Basis PlateArc() => Basis.FromEuler(new Vector3(0, Mathf.DegToRad(90f + PlateDegrees / 2), 0));

    /// <summary>
    /// A placa da Defesa: um pedaço de cilindro na frente do herói (centro em -Z), em pé. A borda brilha em azul frio e o
    /// miolo prata é quase nada (lê como escudo, não como parede); uma grade de losangos bem fraca dá a textura, feita na
    /// própria malha. UV.y sobe de 0 no pé a 1 no alto (para <see cref="Vfx.Reveal"/>).
    /// A grade era forte (0,45) e, de lado na câmera alta, os fios cruzados faziam uma dobra no meio da altura: a placa
    /// parecia duas empilhadas (crítica L1 do lote 3). Agora a grade é fraca e as bordas dos lados são as mais fortes.
    /// </summary>
    private static Mesh Plate() => Vfx.Cached("buff-plate", () =>
    {
        const int cols = 22, rows = 12;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var arc = Mathf.DegToRad(PlateDegrees);
        Vector3 P(int c, int r)
        {
            var a = -Mathf.Pi / 2 - arc / 2 + arc * c / cols; // em volta de -Z
            return new Vector3(Mathf.Cos(a) * PlateRadius, PlateHeight * r / rows, Mathf.Sin(a) * PlateRadius);
        }
        float A(int c, int r)
        {
            float x = (float)c / cols, y = (float)r / rows;
            var rim = Math.Max(Math.Max(1f - x / 0.08f, 1f - (1f - x) / 0.08f), 0.8f * Math.Max(1f - y / 0.1f, 1f - (1f - y) / 0.1f));
            var lattice = ((c + r) % 4 == 0 || ((c - r) % 4 + 4) % 4 == 0) ? 0.16f : 0.07f; // losangos fracos (fios nos vértices)
            return Math.Clamp(Math.Max(rim, lattice), 0f, 1f);
        }
        Color Tone(int c, int r)
        {
            float x = (float)c / cols, y = (float)r / rows;
            var edge = Math.Max(Math.Max(1f - x / 0.1f, 1f - (1f - x) / 0.1f), Math.Max(1f - y / 0.12f, 1f - (1f - y) / 0.12f));
            return Colors.White.Lerp(RimBlue, Math.Clamp(edge, 0f, 1f)); // multiplica o tint prata: borda azul, corpo prata
        }
        void V(int c, int r)
        {
            st.SetColor(Tone(c, r) with { A = A(c, r) });
            st.SetUV(new Vector2(0.5f, (float)r / rows));
            st.AddVertex(P(c, r));
        }
        for (var c = 0; c < cols; c++)
            for (var r = 0; r < rows; r++)
            {
                V(c, r); V(c + 1, r); V(c, r + 1);
                V(c + 1, r); V(c + 1, r + 1); V(c, r + 1);
            }
        return st.Commit();
    });
}
