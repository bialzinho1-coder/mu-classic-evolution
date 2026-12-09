using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Biblioteca dos efeitos das habilidades (VFX, 2026-12-08). Arte 100% própria: malhas simples feitas aqui, os
/// shaders Shaders/vfx_brilho (aditivo) e Shaders/vfx_sombra (escuro), e partículas de CPU. Sem textura.
/// Cada efeito nasce numa <see cref="VfxNode"/> que se apaga sozinha. Materiais e malhas são divididos entre os
/// efeitos (um material para muitos); cor, apagar e crescer vão por instância (<see cref="Tint"/>, <see cref="Fade"/>,
/// <see cref="Reveal"/>). A quantidade de partículas segue as opções de gráficos (<see cref="Amount"/>).
/// </summary>
public static class Vfx
{
    public const string Prefix = "Vfx_";

    /// <summary>Fração das partículas pelo nível de gráficos: Baixo metade, Médio três quartos, Alto e Ultra tudo.</summary>
    public static float Amount => GraphicsSettings.Quality switch
    {
        GraphicsQuality.Low => 0.5f,
        GraphicsQuality.Medium => 0.75f,
        _ => 1f,
    };

    /// <summary>Luz de clarão só no Alto e no Ultra (cada luz pesa no desenho de tudo em volta).</summary>
    public static bool Lights => GraphicsSettings.Quality >= GraphicsQuality.High;

    public static int Count(int full) => Math.Max(1, (int)MathF.Round(full * Amount));

    // --- materiais ---------------------------------------------------------------------------------

    private static Shader? _glowShader, _glowOnTopShader, _darkShader;
    private static readonly Dictionary<(float, float, float, bool), ShaderMaterial> GlowMaterials = new();
    private static readonly Dictionary<(Color, float), ShaderMaterial> DarkMaterials = new();

    /// <summary>
    /// Material aditivo (brilho). <paramref name="edgeSoft"/>: quanto a largura esmaece nas bordas (0 = nada).
    /// <paramref name="tipBoost"/>: quanto a ponta (fim de UV.y) fica mais forte que o corpo.
    /// <paramref name="onTop"/>: desenha por cima de tudo (Shaders/vfx_brilho_frente), para a peça que o alvo cobriria.
    /// </summary>
    public static ShaderMaterial Glow(float edgeSoft = 0.6f, float core = 0.6f, float tipBoost = 0f, bool onTop = false)
    {
        if (GlowMaterials.TryGetValue((edgeSoft, core, tipBoost, onTop), out var m)) return m;
        var shader = onTop
            ? _glowOnTopShader ??= GD.Load<Shader>("res://Shaders/vfx_brilho_frente.gdshader")
            : _glowShader ??= GD.Load<Shader>("res://Shaders/vfx_brilho.gdshader");
        m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("edge_soft", edgeSoft);
        m.SetShaderParameter("core_white", core);
        m.SetShaderParameter("tip_boost", tipBoost);
        return GlowMaterials[(edgeSoft, core, tipBoost, onTop)] = m;
    }

    /// <summary>
    /// Material escuro misturado por cima do chão (fenda, sombra de contraste, poeira). <paramref name="edgeSoft"/> 0 =
    /// sem esmaecer pela largura (as nuvens de poeira, que são esferas).
    /// </summary>
    public static ShaderMaterial Dark(Color color, float edgeSoft = 0.5f)
    {
        if (DarkMaterials.TryGetValue((color, edgeSoft), out var m)) return m;
        _darkShader ??= GD.Load<Shader>("res://Shaders/vfx_sombra.gdshader");
        m = new ShaderMaterial { Shader = _darkShader };
        m.SetShaderParameter("color", color);
        m.SetShaderParameter("edge_soft", edgeSoft);
        return DarkMaterials[(color, edgeSoft)] = m;
    }

    private static ShaderMaterial? _flame, _crack;

    /// <summary>Labareda procedural (Shaders/vfx_chama), para MultiMesh com dados por instância (ver o shader).</summary>
    public static ShaderMaterial Flame => _flame ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/vfx_chama.gdshader") };

    /// <summary>Fenda no chão com brasa no fundo (Shaders/vfx_fenda), sobre fitas de <see cref="Ribbons"/>.</summary>
    public static ShaderMaterial Crack => _crack ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/vfx_fenda.gdshader") };

    /// <summary>Quadrado 1x1 em pé (a base das labaredas).</summary>
    public static QuadMesh FlameQuad => _flameQuad ??= new QuadMesh { Size = Vector2.One };

    private static QuadMesh? _flameQuad;

    private static StandardMaterial3D? _rock;

    /// <summary>Pedaço de pedra (não brilha): cor do vértice, recebe luz, some pela transparência da partícula.</summary>
    public static StandardMaterial3D Rock => _rock ??= new StandardMaterial3D
    {
        VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.95f,
    };

    private static StandardMaterial3D? _stone;

    /// <summary>Pedra opaca que recebe luz, cor por instância de MultiMesh (lascas que pulam do chão).</summary>
    public static StandardMaterial3D Stone => _stone ??= new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.95f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };

    public static T Tint<T>(T g, Color color) where T : GeometryInstance3D
    {
        g.SetInstanceShaderParameter("tint", color);
        return g;
    }

    public static void Fade(GeometryInstance3D g, float alpha) => g.SetInstanceShaderParameter("fade", alpha);

    public static void Reveal(GeometryInstance3D g, float along) => g.SetInstanceShaderParameter("reveal", along);

    // --- tempo ---------------------------------------------------------------------------------------

    /// <summary>0 antes de <paramref name="a"/>, 1 depois de <paramref name="b"/>, reto no meio.</summary>
    public static float Ramp(double t, double a, double b) => b <= a ? (t >= a ? 1f : 0f) : (float)Math.Clamp((t - a) / (b - a), 0, 1);

    /// <summary>Acende entre <paramref name="inA"/> e <paramref name="inB"/>, apaga entre <paramref name="outA"/> e <paramref name="outB"/>.</summary>
    public static float Envelope(double t, double inA, double inB, double outA, double outB) =>
        Math.Min(Ramp(t, inA, inB), 1f - Ramp(t, outA, outB));

    public static float EaseOut(float x) => 1f - MathF.Pow(1f - Math.Clamp(x, 0f, 1f), 3f);

    // --- nós ---------------------------------------------------------------------------------------

    /// <summary>Cria a raiz do efeito no ponto, com vida em segundos e a função que anima cada quadro.</summary>
    public static VfxNode Spawn(Node parent, string name, Vector3 at, double life, Action<VfxNode, double>? tick = null)
    {
        var root = new VfxNode { Name = Prefix + name, Life = life, Tick = tick };
        parent.AddChild(root);
        root.GlobalPosition = at;
        return root;
    }

    /// <summary>Uma peça que brilha, filha da raiz, na posição local dada.</summary>
    public static MeshInstance3D Piece(Node3D root, Mesh mesh, Color color, Vector3 local, ShaderMaterial? material = null)
    {
        var piece = new MeshInstance3D { Mesh = mesh, MaterialOverride = material ?? Glow(), Position = local, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        root.AddChild(piece);
        return Tint(piece, color);
    }

    /// <summary>
    /// Peça em duas passadas (lote 1): a forte com teste de profundidade (o que fica atrás do alvo ou da parede some) e,
    /// filha dela, a mesma malha fraca (<paramref name="xray"/> da força) sem teste, por cima de tudo, como raio-x. Use
    /// <see cref="FadeAll"/> e <see cref="RevealAll"/> para as duas andarem juntas.
    /// </summary>
    /// <paramref name="skip"/>: o raio-x começa esse tanto (m) depois do começo da peça ao longo do X local (as lanças,
    /// que vão do herói ao alvo: o raio-x não passa por cima do herói). A malha do raio-x é então a mesma lança, mais curta.
    /// <paramref name="ghostMesh"/>: outra malha para o raio-x, no mesmo lugar (a espiral cortada perto do herói).
    public static MeshInstance3D XrayPiece(Node3D root, Mesh mesh, Color color, Vector3 local, float edgeSoft, float core, float tipBoost, float xray, float skip = 0f, Mesh? ghostMesh = null)
    {
        var piece = Piece(root, mesh, color, local, Glow(edgeSoft, core, tipBoost));
        if (ghostMesh is not null) skip = 0f;
        ghostMesh ??= mesh;
        if (skip > 0f && mesh.GetAabb() is var box && box.Size.X - skip > 0.2f)
            ghostMesh = Lance(Mathf.Snapped(box.Size.X - skip, 0.1f), box.Size.Z);
        else if (skip > 0f) return piece; // curta demais para ter raio-x
        var ghost = new MeshInstance3D { Name = "Xray", Mesh = ghostMesh, MaterialOverride = Glow(edgeSoft, core, tipBoost, onTop: true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(Math.Max(0f, skip), 0, 0) };
        piece.AddChild(ghost);
        Tint(ghost, color with { A = color.A * xray });
        return piece;
    }

    /// <summary><see cref="Fade"/> na peça e na passada de raio-x dela (<see cref="XrayPiece"/>), se houver.</summary>
    public static void FadeAll(GeometryInstance3D g, float alpha)
    {
        Fade(g, alpha);
        if (g.GetChildCount() > 0 && g.GetChild(0) is GeometryInstance3D { Name: var n } x && n == "Xray") Fade(x, alpha);
    }

    /// <summary><see cref="Reveal"/> na peça e na passada de raio-x dela, se houver.</summary>
    public static void RevealAll(GeometryInstance3D g, float along)
    {
        Reveal(g, along);
        if (g.GetChildCount() > 0 && g.GetChild(0) is GeometryInstance3D { Name: var n } x && n == "Xray") Reveal(x, along);
    }

    /// <summary>Luz de clarão (só no Alto/Ultra; nulo nos outros níveis).</summary>
    public static OmniLight3D? Flash(Node3D root, Vector3 local, Color color, float range)
    {
        if (!Lights) return null;
        var light = new OmniLight3D { LightColor = color, LightEnergy = 0, OmniRange = range, Position = local, ShadowEnabled = false };
        root.AddChild(light);
        return light;
    }

    /// <summary>
    /// Monta uma vez cada efeito quando o mapa carrega, no ponto dado (os pés do herói, à vista da câmera), apagado
    /// (transparência zero, labaredas de tamanho zero, sem luz) por alguns quadros: o código, as malhas e também o
    /// desenho de cada material novo ficam prontos, e o primeiro golpe de verdade não engasga. Longe da câmera o
    /// Godot não desenha e o primeiro golpe pagava a preparação do desenho. Usa o mesmo raio que o jogo passa aos
    /// efeitos e deixa prontos os desenhos de rachadura das distâncias de golpe mais comuns.
    /// </summary>
    public static void Prewarm(Node parent, Vector3 at, float radius, IEnumerable<float> strikeReaches)
    {
        foreach (var reach in strikeReaches) RagefulBlowVfx.Prepare(radius, reach);
        var hit = new[] { at + new Vector3(2, 0, 0) };
        var roots = new List<VfxNode> { TwistingSlashVfx.Play(parent, at, radius, hit), RagefulBlowVfx.Play(parent, at, at + Vector3.Forward * 1.5f, radius, hit, 1) };
        foreach (var style in WeaponStrikeVfx.All) roots.Add(WeaponStrikeVfx.Play(parent, at, Vector3.Forward, at + Vector3.Forward * 2f, style)); // lote 1
        roots.Add(DeathStabVfx.Play(parent, at, Vector3.Forward, at + Vector3.Forward * 2f, new[] { at + new Vector3(1.2f, 0, -2f) })); // lote 2
        roots.Add(ComboVfx.Play(parent, at, new[] { at + Vector3.Forward * 2f }, area: false)); // lote 4
        roots.Add(ComboVfx.Play(parent, at, new[] { at + Vector3.Forward * 2f }, area: true));
        var anchor = Spawn(parent, "PrewarmAnchor", at, 0.2); // lote 3: os buffs seguem um nó (o herói)
        foreach (var buff in new[] { HeroBuff.Defense, HeroBuff.Fortitude })
        {
            roots.Add(HeroBuffVfx.Launch(parent, anchor, () => Vector3.Forward, buff));
            roots.Add(HeroBuffVfx.Hold(parent, anchor, () => Vector3.Forward, buff, () => 1));
        }
        foreach (var root in roots)
        {
            root.Tick = null; // fica parado e apagado
            root.Life = 0.2;
            Hide(root);
        }
        // o rastro da arma: mesma malha (ImmediateMesh com cor e UV) e mesmo material, sem nada visível
        var trail = new ImmediateMesh();
        trail.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        foreach (var p in new[] { Vector3.Zero, Vector3.Up * 0.01f, Vector3.Right * 0.01f, new Vector3(0.01f, 0.01f, 0) })
        {
            trail.SurfaceSetColor(new Color(1, 1, 1, 0));
            trail.SurfaceSetUV(new Vector2(0.5f, 0.5f));
            trail.SurfaceAddVertex(p);
        }
        trail.SurfaceEnd();
        var holder = Spawn(parent, "Prewarm", at, 0.2);
        Tint(Fade(new MeshInstance3D { Mesh = trail, MaterialOverride = Glow(1f, 0.3f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, 0, holder), Colors.White);
    }

    private static MeshInstance3D Fade(MeshInstance3D mesh, float alpha, Node parent)
    {
        parent.AddChild(mesh);
        Fade(mesh, alpha);
        return mesh;
    }

    private static void Hide(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            switch (child)
            {
                case OmniLight3D light: light.LightEnergy = 0.0001f; break; // a luz existe (o desenho se prepara para ela) mas não ilumina
                // as partículas também desenham uma vez (a malha delas tem outro formato): soltas, mas apagadas
                case CpuParticles3D particles: particles.Emitting = true; Fade(particles, 0); break;
                case MultiMeshInstance3D { Multimesh: { UseCustomData: true } mm }:
                    for (var i = 0; i < mm.InstanceCount; i++) mm.SetInstanceCustomData(i, new Color(-1, 0, 0, 0)); // labareda sem tamanho
                    break;
                case MultiMeshInstance3D { MaterialOverride: StandardMaterial3D } stones:
                    for (var i = 0; i < stones.Multimesh.InstanceCount; i++)
                        stones.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * 1e-4f), Vector3.Zero));
                    break;
                case GeometryInstance3D g: Fade(g, 0); break;
            }
            Hide(child);
        }
    }

    // --- partículas -----------------------------------------------------------------------------------

    private static SphereMesh? _spark;
    private static BoxMesh? _streak, _chip;

    /// <summary>Faísca redonda e pequena.</summary>
    public static SphereMesh Spark => _spark ??= new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 6, Rings = 3 };

    /// <summary>Risco comprido (use com <see cref="CpuParticles3D.ParticleFlags.AlignY"/>).</summary>
    public static BoxMesh Streak => _streak ??= new BoxMesh { Size = new Vector3(0.035f, 0.42f, 0.035f) };

    /// <summary>Lasca de pedra.</summary>
    public static BoxMesh Chip => _chip ??= new BoxMesh { Size = new Vector3(0.13f, 0.09f, 0.11f) };

    /// <summary>Gradiente de cor de uma partícula ao longo da vida (o último ponto deve ter alfa 0 para sumir).</summary>
    public static Gradient ColorRamp(params (float At, Color Color)[] points)
    {
        var offsets = new float[points.Length];
        var colors = new Color[points.Length];
        for (var i = 0; i < points.Length; i++) (offsets[i], colors[i]) = points[i];
        return new Gradient { Offsets = offsets, Colors = colors };
    }

    /// <summary>
    /// Partículas de um tiro só, desligadas até <c>Emitting = true</c>. As que saem de vários pontos usam
    /// <paramref name="points"/> (locais à raiz). A quantidade já vem ajustada às opções de gráficos.
    /// </summary>
    public static CpuParticles3D Particles(Node3D root, int full, float lifetime, Mesh mesh, Material material, Gradient ramp,
        Vector3 local = default, Vector3[]? points = null)
    {
        var p = new CpuParticles3D
        {
            Emitting = false, OneShot = true, Explosiveness = 1f, Amount = Count(full), Lifetime = lifetime,
            Mesh = mesh, MaterialOverride = material, ColorRamp = ramp, Position = local, LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        if (points is { Length: > 0 })
        {
            p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Points;
            p.EmissionPoints = points;
        }
        root.AddChild(p);
        return p;
    }

    // --- malhas (feitas aqui, guardadas para reaproveitar) ---------------------------------------------

    private static readonly Dictionary<string, Mesh> Meshes = new();

    public static Mesh Cached(string key, Func<Mesh> build) => Meshes.TryGetValue(key, out var m) ? m : Meshes[key] = build();

    /// <summary>Esfera de clarão (guardada: não se recria a cada golpe).</summary>
    public static Mesh Sphere(float radius) => Cached($"sphere{radius}", () => new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 12, Rings = 6 });

    private static readonly Dictionary<string, Gradient> Ramps = new();

    /// <summary>O mesmo que <see cref="ColorRamp"/>, guardado pelo nome (os gradientes fixos de cada efeito).</summary>
    public static Gradient CachedRamp(string key, params (float At, Color Color)[] points) =>
        Ramps.TryGetValue(key, out var g) ? g : Ramps[key] = ColorRamp(points);

    /// <summary>Anel deitado no chão (XZ). UV.x atravessa a largura, UV.y dá a volta.</summary>
    public static Mesh Ring(float radius, float width, int segments = 64) => Cached($"ring{radius}:{width}:{segments}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < segments; i++)
        {
            Quad(st, RingPoint(radius - width / 2, i, segments), RingPoint(radius + width / 2, i, segments),
                RingPoint(radius - width / 2, i + 1, segments), RingPoint(radius + width / 2, i + 1, segments),
                i / (float)segments, (i + 1) / (float)segments, Colors.White, Colors.White);
        }
        return st.Commit();
    });

    private static Vector3 RingPoint(float r, int i, int n)
    {
        var a = i / (float)n * Mathf.Tau;
        return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
    }

    /// <summary>
    /// Faixa em pé num arco (o vento girando): raio, altura e quantos graus. A cabeça (ângulo 0) é forte e a cauda some;
    /// girando a peça para ângulo positivo em Y, a cabeça vai na frente.
    /// </summary>
    public static Mesh Band(float radius, float height, float degrees, int segments = 24) => Cached($"band{radius}:{height}:{degrees}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var arc = Mathf.DegToRad(degrees);
        for (var i = 0; i < segments; i++)
        {
            float a0 = i / (float)segments * arc, a1 = (i + 1) / (float)segments * arc;
            var b0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
            var b1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
            var c0 = new Color(1, 1, 1, 1f - i / (float)segments);
            var c1 = new Color(1, 1, 1, 1f - (i + 1) / (float)segments);
            Quad(st, b0, b0 + Vector3.Up * height, b1, b1 + Vector3.Up * height, i / (float)segments, (i + 1) / (float)segments, c0, c1);
        }
        return st.Commit();
    });

    /// <summary>
    /// Arco deitado no chão (XZ): raio, largura e quantos graus. A cabeça (ângulo 0) é forte e a cauda some, como o
    /// <see cref="Band"/>, mas no chão: o risco de vento que corre na borda da área.
    /// </summary>
    public static Mesh Arc(float radius, float width, float degrees, int segments = 24) => Cached($"arc{radius}:{width}:{degrees}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var arc = Mathf.DegToRad(degrees);
        for (var i = 0; i < segments; i++)
        {
            float a0 = i / (float)segments * arc, a1 = (i + 1) / (float)segments * arc;
            Vector3 P(float r, float a) => new(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            var c0 = new Color(1, 1, 1, 1f - i / (float)segments);
            var c1 = new Color(1, 1, 1, 1f - (i + 1) / (float)segments);
            Quad(st, P(radius - width / 2, a0), P(radius + width / 2, a0), P(radius - width / 2, a1), P(radius + width / 2, a1),
                i / (float)segments, (i + 1) / (float)segments, c0, c1);
        }
        return st.Commit();
    });

    /// <summary>
    /// Meia-lua de corte deitada no plano XZ (lote 1): do ângulo 0 (cauda, em +X) até <paramref name="degrees"/> no
    /// sentido de +Z (cabeça). Grossa no meio e fina nas duas pontas, mais forte perto da cabeça; UV.y vai de 0 na cauda
    /// a 1 na cabeça (com <see cref="Reveal"/> ela "corre" no sentido do golpe). O fio (UV.x = 1, no raio) é forte e o
    /// miolo esmaece para dentro (UV.x = 0): lê como corte, não como placa. A instância vira o plano para onde quiser.
    /// </summary>
    public static Mesh Crescent(float radius, float width, float degrees, int segments = 28) => Cached($"crescent{radius}:{width}:{degrees}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var arc = Mathf.DegToRad(degrees);
        Vector3 P(float r, float a) => new(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        float W(float u) => width * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(u * 0.92f + 0.04f, 0f, 1f)), 0.7f) * (0.55f + 0.45f * u);
        for (var i = 0; i < segments; i++)
        {
            float u0 = i / (float)segments, u1 = (i + 1) / (float)segments;
            float a0 = u0 * arc, a1 = u1 * arc;
            float h0 = 0.25f + 0.75f * u0, h1 = 0.25f + 0.75f * u1;
            // a borda de fora fica no raio (o fio do corte, forte); a largura cresce para dentro e esmaece até quase nada
            void V(Vector3 p, float u, float v, float alpha)
            {
                st.SetColor(new Color(1, 1, 1, alpha));
                st.SetUV(new Vector2(u, v));
                st.AddVertex(p);
            }
            V(P(radius - W(u0), a0), 0, u0, h0 * 0.08f); V(P(radius, a0), 1, u0, h0); V(P(radius - W(u1), a1), 0, u1, h1 * 0.08f);
            V(P(radius, a0), 1, u0, h0); V(P(radius, a1), 1, u1, h1); V(P(radius - W(u1), a1), 0, u1, h1 * 0.08f);
        }
        return st.Commit();
    });

    /// <summary>
    /// Lança de luz (lote 1): um volume afilado de x = 0 (cauda) a x = <paramref name="length"/> (ponta), com seção em
    /// losango achatado (largura <paramref name="width"/> de lado, 0,55 disso de altura): tem corpo visto de cima, de lado
    /// e de frente. Fina na cauda, mais larga a 3/4, em ponta no fim. UV.y vai da cauda à ponta (para <see cref="Reveal"/>);
    /// UV.x é 0/1 nas quinas dos lados e 0,5 nas quinas de cima e de baixo (o miolo claro corre pela crista).
    /// </summary>
    public static Mesh Lance(float length, float width) => Cached($"lance{length}:{width}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var along = new[] { 0f, 0.3f, 0.72f, 0.88f, 1f };
        var w = new[] { 0.06f, 0.5f, 1f, 0.62f, 0.02f };
        var alpha = new[] { 0.15f, 0.55f, 1f, 1f, 1f };
        // as quatro quinas do losango (lado direito, cima, lado esquerdo, baixo) e o UV.x de cada uma
        var corner = new[] { new Vector3(0, 0, 0.5f), new Vector3(0, 0.275f, 0), new Vector3(0, 0, -0.5f), new Vector3(0, -0.275f, 0) };
        var u = new[] { 0f, 0.5f, 1f, 0.5f };
        void V(Vector3 p, float uu, float v, float a)
        {
            st.SetColor(new Color(1, 1, 1, a));
            st.SetUV(new Vector2(uu, v));
            st.AddVertex(p);
        }
        for (var i = 0; i + 1 < along.Length; i++)
            for (var k = 0; k < 4; k++)
            {
                var n = (k + 1) % 4;
                Vector3 P(int seg, int c) => new Vector3(along[seg] * length, 0, 0) + corner[c] * (w[seg] * width);
                float uk = u[k], un = u[n]; // a face vai da quina k à quina n
                V(P(i, k), uk, along[i], alpha[i]); V(P(i, n), un, along[i], alpha[i]); V(P(i + 1, k), uk, along[i + 1], alpha[i + 1]);
                V(P(i, n), un, along[i], alpha[i]); V(P(i + 1, n), un, along[i + 1], alpha[i + 1]); V(P(i + 1, k), uk, along[i + 1], alpha[i + 1]);
            }
        return st.Commit();
    });

    /// <summary>
    /// Espiral de vento (lote 2, Golpe Mortal): <paramref name="strands"/> fios em volta do eixo X, de x = 0 (cauda) a
    /// x = <paramref name="length"/> (ponta), dando <paramref name="turns"/> voltas. O raio abre de 35% na cauda até
    /// <paramref name="radius"/> a 70% e fecha um pouco na ponta (uma broca). Cada fio é um tubo de quatro faces, de
    /// espessura <paramref name="thick"/>: tem corpo de cima, de lado e de frente. UV.y corre da cauda à ponta (para
    /// <see cref="Reveal"/>), UV.x é 0/1 nas quinas de fora e 0,5 nas de dentro, como a <see cref="Lance"/>.
    /// </summary>
    /// <paramref name="cut"/>: começa só a esse tanto (m) da cauda, com o mesmo UV e a mesma fase (a passada de raio-x).
    public static Mesh Helix(float length, float radius, float turns, float thick, int strands = 2, float cut = 0f) => Cached($"helix{length}:{radius}:{turns}:{thick}:{strands}:{cut}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var steps = Math.Max(12, (int)MathF.Ceiling(turns * 18));
        float R(float a) => radius * (a < 0.7f ? Mathf.Lerp(0.35f, 1f, a / 0.7f) : Mathf.Lerp(1f, 0.75f, (a - 0.7f) / 0.3f));
        float A(float a) => Math.Clamp(a / 0.25f, 0.15f, 1f);
        var u = new[] { 0f, 0.5f, 1f, 0.5f };
        for (var k = 0; k < strands; k++)
        {
            var phase = Mathf.Tau * k / strands;
            Vector3[] Ring(int i)
            {
                var a = (float)i / steps;
                var ang = phase + Mathf.Tau * turns * a;
                var radial = new Vector3(0, Mathf.Cos(ang), Mathf.Sin(ang));
                var side = new Vector3(0, -Mathf.Sin(ang), Mathf.Cos(ang));
                var c = new Vector3(a * length, 0, 0) + radial * R(a);
                var t = thick * (a > 0.9f ? Mathf.Lerp(1f, 0.3f, (a - 0.9f) / 0.1f) : 1f);
                return new[] { c + radial * t, c + side * t, c - radial * t, c - side * t };
            }
            var first = Math.Clamp((int)MathF.Ceiling(cut / length * steps), 0, steps - 1);
            var prev = Ring(first);
            for (var i = first; i < steps; i++)
            {
                var next = Ring(i + 1);
                float v0 = (float)i / steps, v1 = (float)(i + 1) / steps;
                for (var c = 0; c < 4; c++)
                {
                    var n = (c + 1) % 4;
                    void V(Vector3 p, float uu, float v)
                    {
                        st.SetColor(new Color(1, 1, 1, A(v)));
                        st.SetUV(new Vector2(uu, v));
                        st.AddVertex(p);
                    }
                    V(prev[c], u[c], v0); V(prev[n], u[n], v0); V(next[c], u[c], v1);
                    V(prev[n], u[n], v0); V(next[n], u[n], v1); V(next[c], u[c], v1);
                }
                prev = next;
            }
        }
        return st.Commit();
    });

    /// <summary>
    /// Cata-vento (lote 2, Golpe Mortal): <paramref name="blades"/> meias-luas finas em volta do centro, no plano XZ,
    /// cada uma de <paramref name="degrees"/> graus, todas no mesmo sentido: um redemoinho que gira, não um anel.
    /// </summary>
    public static Mesh Pinwheel(float radius, float width, float degrees, int blades = 3) => Cached($"pinwheel{radius}:{width}:{degrees}:{blades}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const int seg = 10;
        for (var b = 0; b < blades; b++)
        {
            var start = Mathf.Tau * b / blades;
            for (var i = 0; i < seg; i++)
            {
                float a0 = (float)i / seg, a1 = (float)(i + 1) / seg;
                Vector3 P(float a, float side)
                {
                    var ang = start + Mathf.DegToRad(degrees) * a;
                    var w = width * MathF.Sin(MathF.PI * Math.Clamp(a * 0.9f + 0.1f, 0f, 1f)); // fina nas pontas
                    var rr = radius * Mathf.Lerp(0.45f, 1f, a) + side * w / 2;               // abre para fora, como redemoinho
                    return new Vector3(Mathf.Cos(ang) * rr, 0, Mathf.Sin(ang) * rr);
                }
                Quad(st, P(a0, -1), P(a0, 1), P(a1, -1), P(a1, 1), a0, a1, Colors.White, Colors.White);
            }
        }
        return st.Commit();
    });

    /// <summary>
    /// Estrela de raios retos (lote 4, Combo) no plano XZ: <paramref name="rays"/> pontas, as pares com
    /// <paramref name="radius"/> e as ímpares com <paramref name="radius"/> × <paramref name="shortRatio"/>. Cada ponta é
    /// um losango fino do centro até a ponta (base <paramref name="width"/>): o miolo claro corre pela crista (UV.x 0,5) e
    /// as bordas esmaecem; UV.y vai de 0 no centro a 1 na ponta. Lê como "brilho de golpe forte", não como anel nem redemoinho.
    /// </summary>
    public static Mesh Star(float radius, float shortRatio, int rays, float width) => Cached($"star{radius}:{shortRatio}:{rays}:{width}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void V(Vector3 p, float u, float v, float a)
        {
            st.SetColor(new Color(1, 1, 1, a));
            st.SetUV(new Vector2(u, v));
            st.AddVertex(p);
        }
        for (var i = 0; i < rays; i++)
        {
            var ang = Mathf.Tau * i / rays;
            var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            var side = new Vector3(-dir.Z, 0, dir.X);
            var len = radius * (i % 2 == 0 ? 1f : shortRatio);
            var w = width * (i % 2 == 0 ? 1f : 0.75f);
            var mid = dir * (len * 0.18f);
            var tip = dir * len;
            // centro → lados do losango (a 18% do comprimento) → ponta
            V(Vector3.Zero, 0.5f, 0, 1); V(mid + side * w / 2, 0, 0.18f, 0.9f); V(tip, 0.5f, 1, 0.55f);
            V(Vector3.Zero, 0.5f, 0, 1); V(tip, 0.5f, 1, 0.55f); V(mid - side * w / 2, 1, 0.18f, 0.9f);
        }
        return st.Commit();
    });

    /// <summary>
    /// Risco deitado no chão (plano XZ) de x = 0 a x = <paramref name="length"/>, largura <paramref name="width"/> no meio
    /// e afinando nas pontas: o sulco da estocada. UV.y corre ao longo (para <see cref="Reveal"/>), UV.x atravessa.
    /// </summary>
    public static Mesh GroundStreak(float length, float width) => Cached($"groundstreak{length}:{width}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var along = new[] { 0f, 0.15f, 0.6f, 0.9f, 1f };
        var w = new[] { 0.1f, 0.7f, 1f, 0.6f, 0.05f };
        for (var i = 0; i + 1 < along.Length; i++)
        {
            Vector3 S(int k, float side) => new(along[k] * length, 0, side * w[k] * width / 2);
            Quad(st, S(i, -1), S(i, 1), S(i + 1, -1), S(i + 1, 1), along[i], along[i + 1], Colors.White, Colors.White);
        }
        return st.Commit();
    });

    /// <summary>
    /// Lasca de pedra irregular (nossa): um prisma de base triangular com cada canto puxado para um lado e uma ponta
    /// mais fina (lasca, não cubo), faces chapadas. <paramref name="variant"/> muda o formato. Tamanho ~1 m; a instância escala.
    /// </summary>
    public static Mesh StoneMesh(int variant) => Cached($"stone{variant}", () =>
    {
        var rng = new Random(77 + variant * 13);
        float J(float v) => v * (0.6f + 0.8f * (float)rng.NextDouble());
        var c = new Vector3[6];
        for (var i = 0; i < 3; i++)
        {
            var a = i * Mathf.Tau / 3 + (float)(rng.NextDouble() - 0.5) * 0.9f;
            var r = J(0.5f);
            c[i] = new Vector3(Mathf.Cos(a) * r, J(-0.22f), Mathf.Sin(a) * r);                       // base larga
            c[i + 3] = new Vector3(Mathf.Cos(a) * r * 0.45f + J(0.12f), J(0.3f), Mathf.Sin(a) * r * 0.45f); // topo estreito e torto
        }
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue); // faces chapadas: cada face com a sua normal
        void T(int a, int b, int d)
        {
            st.SetColor(new Color(0.07f, 0.05f, 0.035f)); // pedra escura (a instância só varia um pouco)
            st.AddVertex(c[a]); st.AddVertex(c[b]); st.AddVertex(c[d]);
        }
        T(0, 2, 1); T(3, 4, 5);
        for (var i = 0; i < 3; i++)
        {
            var n = (i + 1) % 3;
            T(i, n, n + 3); T(i, n + 3, i + 3);
        }
        st.GenerateNormals();
        return st.Commit();
    });

    /// <summary>
    /// Lâmina deitada (nossa, genérica): do cabo em x = 0 à ponta em x = <paramref name="length"/>, achatada no plano XZ.
    /// Cabo e guarda mais fracos que a lâmina; a ponta é a parte mais clara.
    /// </summary>
    public static Mesh Blade(float length, float width) => Cached($"blade{length}:{width}", () =>
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Part(float x0, float x1, float w0, float w1, float a0, float a1)
        {
            var c0 = new Color(1, 1, 1, a0);
            var c1 = new Color(1, 1, 1, a1);
            Quad(st, new Vector3(x0 * length, 0, -w0 * width / 2), new Vector3(x0 * length, 0, w0 * width / 2),
                new Vector3(x1 * length, 0, -w1 * width / 2), new Vector3(x1 * length, 0, w1 * width / 2), x0, x1, c0, c1);
        }
        Part(0.00f, 0.16f, 0.32f, 0.32f, 0.35f, 0.45f); // cabo
        Part(0.16f, 0.21f, 1.00f, 1.00f, 0.75f, 0.75f); // guarda
        Part(0.21f, 0.84f, 0.50f, 0.42f, 0.85f, 1.00f); // lâmina
        Part(0.84f, 1.00f, 0.42f, 0.02f, 1.00f, 1.00f); // ponta
        return st.Commit();
    });

    /// <summary>
    /// Fitas deitadas no chão a partir de linhas quebradas (rachaduras). Cada linha: pontos, largura em cada ponto e
    /// a distância já percorrida (vira UV.y, para crescer com <see cref="Reveal"/>). Tudo numa malha só.
    /// </summary>
    public static ArrayMesh Ribbons(IEnumerable<(Vector3[] Points, float[] Widths, float[] Along, float Alpha)> lines)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (points, widths, along, alpha) in lines)
        {
            for (var i = 0; i + 1 < points.Length; i++)
            {
                var n0 = Side(points, i);
                var n1 = Side(points, i + 1);
                var c = new Color(1, 1, 1, alpha);
                Quad(st, points[i] + n0 * widths[i] / 2, points[i] - n0 * widths[i] / 2,
                    points[i + 1] + n1 * widths[i + 1] / 2, points[i + 1] - n1 * widths[i + 1] / 2, along[i], along[i + 1], c, c);
            }
        }
        return st.Commit();
    }

    private static Vector3 Side(Vector3[] p, int i)
    {
        var a = p[Math.Max(0, i - 1)];
        var b = p[Math.Min(p.Length - 1, i + 1)];
        var t = b - a;
        t.Y = 0;
        return t.LengthSquared() < 1e-6f ? Vector3.Right : Vector3.Up.Cross(t.Normalized()).Normalized();
    }

    /// <summary>Dois triângulos: (a0, a1) de um lado e (b0, b1) do outro; UV.x 0 em a0/b0 e 1 em a1/b1; UV.y = v0, v1.</summary>
    private static void Quad(SurfaceTool st, Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, float v0, float v1, Color c0, Color c1)
    {
        void V(Vector3 p, float u, float v, Color c)
        {
            st.SetColor(c);
            st.SetUV(new Vector2(u, v));
            st.AddVertex(p);
        }
        V(a0, 0, v0, c0); V(a1, 1, v0, c0); V(b0, 0, v1, c1);
        V(a1, 1, v0, c0); V(b1, 1, v1, c1); V(b0, 0, v1, c1);
    }
}
