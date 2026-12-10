using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Godot;
using MUClassicEvolution.Client.Effects.Composicao;
using MUClassicEvolution.Client.Items;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (VFX, 2026-12-10, Entrega 4 da Bancada de Animação). Não faz parte do jogo: fica em Tools/Efeitos/ e é
/// copiado para Client/Scripts só na cópia de teste, para o roteiro composicao_godot.gd medir no Godot o que a bancada
/// calculou (contrato em Tools/Bancada/LEIA.md, "Contrato bancada × Godot").
/// Monta uma cena só com o herói (o mesmo modelo, giro e escala do jogo), as armas pelo HeroGearView, a câmera do pedido
/// e o alvo de treino; salta para cada instante do clipe parado, mede as âncoras, desenha o rastro e a rajada com as
/// classes de Client/Scripts/Effects/Composicao e devolve os números. O roteiro manda nos quadros (um quadro de espera
/// depois de cada salto) e grava os arquivos. Tudo a 1×, sem mistura de clipes.
/// O medido.json traz o que foi DESENHADO, não a conta: em <c>fitas</c>, base e ponta são os vértices da malha do rastro
/// (ComposedTrailMesh.Drawn); em <c>rajadas[].particulas</c>, posição e tamanho são lidos de volta de cada instância da
/// MultiMesh (ComposedBurstView.Drawn). Os dois estão em float32, no mundo do Godot, e voltam para os eixos da
/// composição: a diferença esperada contra a bancada é da ordem de 1e-7 m. As âncoras também saem dos nós e ossos do
/// Godot (float32). Vêm da conta em double: <c>s</c>, <c>alfa</c>, <c>disparo_s</c>, <c>p</c> e <c>dir</c>. A conta em
/// double, sem o desenho, é conferida contra a bancada por Tools/Efeitos/TesteComposicao.
/// </summary>
public partial class AjudanteComposicao : Node
{
    private const string HeroScene = "res://Assets/Models/hero_knight.glb";
    private const string RequestFormat = "bancada-pedido-godot", ReportFormat = "godot-medido";
    private const int ContractVersion = 1;
    private const int WaitFrames = 1;          // quadros de espera depois de cada salto no clipe
    private const double Identical = 1e-6;     // m: o mesmo instante buscado de novo tem de dar isto ou menos
    private const double NodeBoneGap = 1e-4;   // m: nó da arma × osso da mão · encaixe, depois da espera
    private const double Moved = 0.01;         // m: entre dois instantes diferentes a lâmina tem de andar mais que isto

    // o pedido
    private int[] _frames = [];
    private double _fps, _step;
    private Vec3 _cameraAt, _cameraTarget;
    private double _fov = 45;
    private int _width = 1600, _height = 900;
    private string _sha = "";
    private EffectComposition _c = null!;

    // a cena
    private Node3D _scene = null!, _model = null!;
    private AnimationPlayer _anim = null!;
    private HeroGearView _gear = null!;
    private CompositionRig _rig = null!;
    private CompositionSpace _space;
    private Camera3D _camera = null!;
    private Label _label = null!;
    private double _duration, _end;
    private string _loadedBy = "";

    // as amostras e os efeitos
    private readonly Dictionary<long, PoseSample> _poses = new();
    private readonly Dictionary<string, BurstShot> _shots = new();
    private readonly Dictionary<string, ComposedTrailMesh> _trails = new();
    private readonly Dictionary<string, ComposedBurstView> _bursts = new();
    private readonly List<(List<Vector3> Node, List<Vector3> Bone, List<Vector3> Hands)> _proofSteps = new();
    private double[] _proofInstants = [];
    private double _gapInSamples, _repeatInFrames;
    private int _created;

    // o medido
    private readonly Dictionary<string, object?> _report = new();
    private readonly List<Dictionary<string, object?>> _frameReports = new();
    private readonly List<string> _warnings = new();
    private Dictionary<string, object?> _proof = new();

    private static long Key(double s) => (long)Math.Round(s * 1e6);

    private PoseSample PoseAt(double s) =>
        _poses.TryGetValue(Key(s), out var pose) ? pose : throw new InvalidOperationException($"o instante {s:R} s não foi amostrado");

    private static Godot.Collections.Dictionary Guard(Func<Godot.Collections.Dictionary> work)
    {
        try { return work(); }
        catch (Exception e) { return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = e.Message }; }
    }

    // ---- 1. o pedido e a cena ----------------------------------------------------------------------------------------------

    /// <summary>
    /// Lê o pedido e a composição, monta a cena e deixa o clipe parado no começo. Devolve { ok, erro } e, se deu certo, a
    /// pasta de saída, os quadros, os instantes da prova do salto, os instantes a amostrar e quantos quadros esperar
    /// depois de cada salto.
    /// </summary>
    public Godot.Collections.Dictionary Prepare(string requestPath) => Guard(() =>
    {
        using var request = JsonDocument.Parse(ReadText(requestPath, out _));
        var r = request.RootElement;
        if (Str(r, "formato") != RequestFormat) throw new InvalidOperationException($"pedido: formato tem de ser \"{RequestFormat}\"");
        if (!r.TryGetProperty("versao", out var version) || version.ValueKind != JsonValueKind.Number || version.GetDouble() != ContractVersion)
            throw new InvalidOperationException($"pedido: versão desconhecida (este ajudante lê a versao {ContractVersion})");
        var path = Str(r, "composicao");
        if (path.Length == 0) throw new InvalidOperationException("pedido: falta o caminho da composicao");
        _c = EffectComposition.Parse(ReadText(path, out _sha));
        var wanted = Str(r, "composicao_sha256");
        if (wanted.Length > 0 && !string.Equals(wanted, _sha, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("a composição no disco não é a do pedido (sha256 diferente): gere o pedido de novo");

        var weapons = r.GetProperty("armas");
        if (Str(r, "clipe") != _c.Clip || Str(r, "nome_no_jogo") != _c.GameName || Int(weapons, "direita") != _c.RightWeapon || Int(weapons, "esquerda") != _c.LeftWeapon)
            throw new InvalidOperationException("o pedido e a composição não falam do mesmo clipe e das mesmas armas");
        _frames = r.GetProperty("quadros").EnumerateArray().Select(x => (int)Math.Round(x.GetDouble())).ToArray();
        if (_frames.Length == 0 || _frames.Any(k => k < 0)) throw new InvalidOperationException("pedido: quadros tem de ser uma lista de inteiros de 0 para cima");
        (_fps, _step) = (r.GetProperty("fps").GetDouble(), r.GetProperty("passo").GetDouble());
        if (!(_fps > 0) || !(_step > 0)) throw new InvalidOperationException("pedido: fps e passo têm de ser maiores que zero");
        var camera = r.GetProperty("camera");
        (_cameraAt, _cameraTarget, _fov) = (Triple(camera.GetProperty("posicao")), Triple(camera.GetProperty("alvo")), camera.GetProperty("fov_vertical_graus").GetDouble());
        (_width, _height) = ((int)camera.GetProperty("largura").GetDouble(), (int)camera.GetProperty("altura").GetDouble());
        var output = Str(r, "saida");
        if (output.Length == 0) throw new InvalidOperationException("pedido: falta a pasta de saida");

        BuildScene();

        // tudo que as contas vão pedir da pose: os quadros, as amostras de cada fita e os disparos
        var instants = new SortedDictionary<long, double>();
        void Want(double s) => instants.TryAdd(Key(s), s);
        foreach (var k in _frames)
        {
            var t = CompositionMath.FrameTime(k, _fps, _duration);
            Want(t);
            foreach (var trail in _c.Trails)
                foreach (var s in EffectComposition.TrailInstants(trail, t, _duration, _step)) Want(s);
        }
        foreach (var burst in _c.Bursts)
            foreach (var s in _c.ShotInstants(burst, _duration, _step)) Want(s);
        // a prova do salto: o mesmo instante duas vezes, com outro no meio (o acerto e 60% do clipe: a lâmina anda entre eles)
        var a = (_c.Impact ?? AnimationRules.ImpactFractionOf(_c.GameName)) * _duration;
        _proofInstants = [a, 0.6 * _duration, a];

        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["saida"] = output, ["largura"] = _width, ["altura"] = _height, ["espera"] = WaitFrames,
            ["quadros"] = new Godot.Collections.Array<int>(_frames),
            ["prova"] = new Godot.Collections.Array<double>(_proofInstants),
            ["instantes"] = new Godot.Collections.Array<double>(instants.Values),
        };
    });

    private void BuildScene()
    {
        _scene = new Node3D { Name = "CenaDaComposicao" };
        AddChild(_scene);
        _scene.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.16f, 0.17f, 0.2f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.78f, 0.85f),
                AmbientLightEnergy = 0.7f, TonemapMode = Godot.Environment.ToneMapper.Filmic,
            },
        });
        _scene.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-45, 35, 0), LightEnergy = 1.6f, ShadowEnabled = true });
        _scene.AddChild(new MeshInstance3D
        {
            Name = "Chao", Mesh = new PlaneMesh { Size = new Vector2(30, 30) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.23f, 0.26f), Roughness = 1f },
        });

        // o herói como no jogo (DarkKnightDemo.cs e Game.cs): o modelo vem com 1 m olhando para +X; vira 1,8 m olhando para +Z
        _model = Game.LoadModelScene(HeroScene) ?? throw new InvalidOperationException("não abri o modelo do herói");
        _loadedBy = typeof(Game).GetField("ModelsReadFromFile", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) is Dictionary<string, PackedScene?> read
            && read.TryGetValue(HeroScene, out var fromFile)
            ? fromFile is not null ? ".glb lido direto do arquivo" : "cena importada pelo editor"
            : "não sei (o Game não guardou o caminho)";
        _model.RotationDegrees = new Vector3(0, -90, 0);
        _model.Scale = Vector3.One * 1.8f;
        _scene.AddChild(_model);
        Game.ShowArmorTiers(Game.CollectArmorPieces(_model), _ => ArmorSetRules.NoTier); // corpo sem armadura
        _anim = _model.FindChild("AnimationPlayer", true, false) as AnimationPlayer ?? throw new InvalidOperationException("o modelo do herói não tem AnimationPlayer");

        // armas e postura pelo caminho do jogo (Game.Weapons.cs): a arma do arquivo aparece só com arma equipada
        _gear = new HeroGearView(_model, _anim);
        if (_model.FindChild("Weapon_*", true, false) is Node3D sword) sword.Visible = _c.RightWeapon is not null;
        _gear.Show(_c.RightWeapon, _c.LeftWeapon);
        if (!_anim.HasAnimation(_c.GameName)) throw new InvalidOperationException($"o herói não tem o clipe \"{_c.GameName}\"");
        var clip = _anim.GetAnimation(_c.GameName);
        if (!_anim.HasAnimation(_c.Clip)) throw new InvalidOperationException($"o herói não tem o clipe \"{_c.Clip}\" da composição");
        var source = _anim.GetAnimation(_c.Clip);
        if (clip != source && (clip.Length != source.Length || clip.GetTrackCount() != source.GetTrackCount()))
            throw new InvalidOperationException($"com estas armas o nome \"{_c.GameName}\" não toca o clipe \"{_c.Clip}\" da composição");
        _duration = clip.Length;

        _anim.SpeedScale = 1f;
        _anim.Play(_c.GameName, customBlend: 0);
        _anim.Seek(0, true);
        _anim.Pause();

        _rig = new CompositionRig(_model);
        _space = new CompositionSpace(_model);
        foreach (var right in new[] { true, false })
        {
            var asked = (right ? _c.RightWeapon : _c.LeftWeapon) is not null;
            if (asked != _rig.HasWeapon(right))
                _warnings.Add($"mão {(right ? "direita" : "esquerda")}: a composição {(asked ? "pede arma, mas o herói ficou sem" : "não pede arma, mas o herói ficou com uma")}");
        }

        // a câmera do pedido (eixos da composição → mundo), abertura vertical
        _camera = new Camera3D { Fov = (float)_fov, KeepAspect = Camera3D.KeepAspectEnum.Height };
        _scene.AddChild(_camera);
        _camera.LookAtFromPosition(_space.ToWorld(_cameraAt), _space.ToWorld(_cameraTarget), _space.DirectionToWorld(Vec3.Up));
        _camera.Current = true;
        var window = GetWindow();
        if (window.Size != new Vector2I(_width, _height)) window.Size = new Vector2I(_width, _height);

        // o alvo de treino: um cilindro com o raio, a altura e a distância da composição
        if (_c.Target is { On: true } target)
        {
            _scene.AddChild(new MeshInstance3D
            {
                Name = "AlvoDeTreino",
                Mesh = new CylinderMesh { TopRadius = (float)target.Radius, BottomRadius = (float)target.Radius, Height = (float)target.Height, RadialSegments = 32 },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.38f, 0.3f), Roughness = 1f },
                Position = _space.ToWorld(new Vec3(target.Distance, target.Height / 2, target.Lateral)),
            });
        }

        var layer = new CanvasLayer();
        AddChild(layer);
        _label = new Label { Position = new Vector2(24, 16), Visible = false };
        _label.AddThemeFontSizeOverride("font_size", 40);
        _label.AddThemeColorOverride("font_color", new Color(1f, 0.92f, 0.6f));
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 8);
        layer.AddChild(_label);
    }

    // ---- 2. saltar no clipe, provar o salto, amostrar -------------------------------------------------------------------------

    /// <summary>Salta o clipe (parado) para o instante s e atualiza a pose. O roteiro espera um quadro antes de medir.</summary>
    public void Seek(double s) => _anim.Seek(Math.Clamp(s, 0, _duration), true);

    /// <summary>Um passo da prova do salto: guarda onde estão as lâminas (pelo nó e pelo osso) e as mãos agora.</summary>
    public void ProofStep()
    {
        var (node, bone, hands) = (new List<Vector3>(), new List<Vector3>(), new List<Vector3>());
        foreach (var right in new[] { true, false })
        {
            if (_rig.BladeWorld(right, false) is { } n) node.AddRange([n.Grip, n.Tip]);
            if (_rig.CanUseBones(right) && _rig.BladeWorld(right, true) is { } b) bone.AddRange([b.Grip, b.Tip]);
            if (_rig.Skeleton is { } skeleton && _rig.BoneIndex(right ? "RightHand" : "LeftHand") is >= 0 and var hand)
                hands.Add(skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(hand).Origin);
        }
        _proofSteps.Add((node, bone, hands));
    }

    /// <summary>
    /// Fecha a prova: o mesmo instante buscado duas vezes (com outro no meio) tem de dar as mesmas lâminas. Se pelo nó da
    /// arma não der (o nó preso ao osso não acompanhou o salto), as contas passam a usar a pose do osso × o encaixe.
    /// </summary>
    public Godot.Collections.Dictionary ProofClose() => Guard(() =>
    {
        if (_proofSteps.Count != 3) throw new InvalidOperationException("a prova do salto pede três passos");
        static double Far(List<Vector3> a, List<Vector3> b) => a.Count == b.Count && a.Count > 0 ? a.Zip(b, (p, q) => (double)p.DistanceTo(q)).Max() : double.NaN;
        var (s0, s1, s2) = (_proofSteps[0], _proofSteps[1], _proofSteps[2]);
        Dictionary<string, object?> Path(Func<(List<Vector3> Node, List<Vector3> Bone, List<Vector3> Hands), List<Vector3>> of)
        {
            double repeat = Far(of(s0), of(s2)), moved = Far(of(s0), of(s1));
            return new() { ["ok"] = repeat <= Identical && moved > Moved, ["maior_diferenca_m"] = Number(repeat), ["mexeu_m"] = Number(moved), ["pontos"] = of(s0).Count };
        }
        var node = Path(x => x.Node);
        var bone = Path(x => x.Bone);
        var skeleton = Path(x => x.Hands);
        var gap = _proofSteps.Select(x => Far(x.Node, x.Bone)).Where(d => !double.IsNaN(d)).DefaultIfEmpty(double.NaN).Max();
        var nodeOk = s0.Node.Count > 0 ? (bool)node["ok"]! && !(gap > NodeBoneGap) : (bool)skeleton["ok"]!;
        var boneOk = (bool)bone["ok"]!;
        _rig.FromBones = !nodeOk && boneOk;
        var used = _rig.FromBones ? bone : s0.Node.Count > 0 ? node : skeleton;
        _proof = new()
        {
            ["ok"] = nodeOk || boneOk,
            ["maior_diferenca_m"] = used["maior_diferenca_m"],
            ["caminho"] = _rig.FromBones ? "osso: pose do osso da mão × encaixe medido uma vez" : "nó: GlobalTransform do nó da arma",
            ["instantes_s"] = _proofInstants, ["espera_quadros"] = WaitFrames,
            ["pelo_no"] = node, ["pelo_osso"] = bone, ["esqueleto"] = skeleton,
            ["no_x_osso_maior_diferenca_m"] = Number(gap),
        };
        if (!nodeOk) _warnings.Add(boneOk
            ? "prova do salto: o nó da arma não repetiu o instante; as contas usaram a pose do osso × o encaixe"
            : "prova do salto: nem o nó da arma nem o osso repetiram o instante; os números de pose deste medido não valem");
        return new Godot.Collections.Dictionary { ["ok"] = nodeOk || boneOk, ["pelo_osso"] = _rig.FromBones };
    });

    /// <summary>Guarda a pose de agora como a do instante s (chamado um quadro depois do <see cref="Seek"/>).</summary>
    public void Sample(double s)
    {
        _poses[Key(s)] = _rig.Snapshot(_c, s);
        foreach (var right in new[] { true, false })
            if (_rig.CanUseBones(right) && _rig.BladeWorld(right, false) is { } n && _rig.BladeWorld(right, true) is { } b)
                _gapInSamples = Math.Max(_gapInSamples, Math.Max(n.Grip.DistanceTo(b.Grip), n.Tip.DistanceTo(b.Tip)));
    }

    // ---- 3. os efeitos e cada quadro -----------------------------------------------------------------------------------------

    /// <summary>Com todas as poses amostradas: calcula o disparo de cada rajada e o instante em que tudo já apagou.</summary>
    public Godot.Collections.Dictionary Assemble() => Guard(() =>
    {
        _end = _duration;
        foreach (var trail in _c.Trails) _end = Math.Max(_end, trail.End * _duration + trail.Keep);
        foreach (var burst in _c.Bursts)
        {
            var shot = _shots[burst.Id] = _c.Shot(burst, _duration, _step, PoseAt);
            if (shot.Error is null) _end = Math.Max(_end, shot.S + burst.Life);
        }
        return new Godot.Collections.Dictionary { ["ok"] = true, ["fim_s"] = _end };
    });

    /// <summary>
    /// O quadro i do pedido, com o clipe já parado no instante dele (Seek + espera): mede as âncoras e a projeção na
    /// tela, desenha a fita e as rajadas desse instante e guarda o que ficou desenhado. Devolve { ok, k, s, rotulo }.
    /// </summary>
    public Godot.Collections.Dictionary Frame(int index) => Guard(() =>
    {
        var k = _frames[index];
        var t = CompositionMath.FrameTime(k, _fps, _duration);
        var now = _rig.Snapshot(_c, t);
        var before = PoseAt(t);
        Dictionary<string, object?> anchors = new(), screen = new(), ribbons = new(), bursts = new();
        foreach (var a in _c.Anchors)
        {
            var p = now.Anchors[a.Id];
            anchors[a.Id] = p?.ToArray();
            if (p is { } at && before.Anchors[a.Id] is { } was) _repeatInFrames = Math.Max(_repeatInFrames, at.DistanceTo(was));
            var world = p is { } q ? _space.ToWorld(q) : Vector3.Zero;
            screen[a.Id] = p is null || _camera.IsPositionBehind(world) ? null : Pixel(_camera.UnprojectPosition(world));
        }

        foreach (var trail in _c.Trails)
        {
            var points = EffectComposition.Ribbon(trail, t, _duration, _step, PoseAt);
            if (points is null) { ribbons[trail.Id] = new Dictionary<string, object?> { ["erro"] = "âncora que não resolve" }; continue; }
            if (!(_trails.TryGetValue(trail.Id, out var view) && IsInstanceValid(view) && !view.IsQueuedForDeletion()))
            {
                view = null;
                if (t <= EffectComposition.TrailEnd(trail, _duration)) { _trails[trail.Id] = view = ComposedTrailMesh.Create(_scene, trail, _duration); _created++; }
            }
            var drawn = new List<object?>();
            if (view is not null && view.Show(t, points, _space))
                foreach (var d in view.Drawn)
                    drawn.Add(new Dictionary<string, object?> { ["s"] = d.S, ["base"] = _space.FromWorld(d.Base).ToArray(), ["ponta"] = _space.FromWorld(d.Tip).ToArray(), ["alfa"] = d.Alpha });
            ribbons[trail.Id] = drawn;
        }

        foreach (var burst in _c.Bursts)
        {
            var shot = _shots[burst.Id];
            if (shot.Error is not null) { bursts[burst.Id] = new Dictionary<string, object?> { ["erro"] = shot.Error }; continue; }
            if (!(_bursts.TryGetValue(burst.Id, out var view) && IsInstanceValid(view) && !view.IsQueuedForDeletion()))
            {
                view = null;
                if (t <= shot.S + burst.Life) { _bursts[burst.Id] = view = ComposedBurstView.Fire(_scene, burst, shot, _space); _created++; }
            }
            var particles = new List<object?>();
            if (view is not null && view.Show(t))
                for (var i = 0; i < view.Alive; i++)
                {
                    var (at, size) = view.Drawn(i);
                    var p = _space.FromWorld(at);
                    particles.Add(new[] { p.X, p.Y, p.Z, size });
                }
            bursts[burst.Id] = new Dictionary<string, object?>
            {
                ["disparo_s"] = shot.S, ["p"] = shot.P.ToArray(), ["dir"] = shot.Dir.ToArray(), ["vivas"] = particles.Count, ["particulas"] = particles,
            };
        }

        while (_frameReports.Count <= index) _frameReports.Add(new());
        _frameReports[index] = new() { ["k"] = k, ["s"] = t, ["ancoras"] = anchors, ["tela"] = screen, ["fitas"] = ribbons, ["rajadas"] = bursts, ["imagem"] = null };
        var size2 = GetViewport().GetVisibleRect().Size;
        if (((int)size2.X != _width || (int)size2.Y != _height) && !_warnings.Any(w => w.StartsWith("imagem", StringComparison.Ordinal)))
            _warnings.Add($"imagem: a tela do Godot ficou com {(int)size2.X} × {(int)size2.Y} px e o pedido é {_width} × {_height}; a projeção na tela (tela) está nos px da tela do Godot");
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["k"] = k, ["s"] = t,
            ["rotulo"] = $"Godot · {_c.Clip} · quadro {k} · {t.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)} s",
        };
    });

    /// <summary>s do quadro i do pedido: k/fps, preso à duração do clipe.</summary>
    public double FrameTime(int index) => CompositionMath.FrameTime(_frames[index], _fps, _duration);

    /// <summary>O nome do arquivo da imagem do quadro i (dentro da pasta de saída).</summary>
    public void SetImage(int index, string name)
    {
        if (index >= 0 && index < _frameReports.Count) _frameReports[index]["imagem"] = name;
    }

    /// <summary>Rótulo por cima da tela (só para a folha de quadros); vazio esconde.</summary>
    public void ShowLabel(string text)
    {
        _label.Text = text;
        _label.Visible = text.Length > 0;
    }

    // ---- 4. o fim e o medido -------------------------------------------------------------------------------------------------

    /// <summary>
    /// Leva os efeitos para depois do fim (fim_s + 0,1 s): cada um tem de sair da cena sozinho. O roteiro espera dois
    /// quadros e chama <see cref="CountEffectNodes"/>.
    /// </summary>
    public double Finish()
    {
        var after = _end + 0.1;
        foreach (var view in _trails.Values.Where(v => IsInstanceValid(v))) view.Show(after, null, _space);
        foreach (var view in _bursts.Values.Where(v => IsInstanceValid(v))) view.Show(after);
        return after;
    }

    /// <summary>Quantos nós de efeito de composição ainda existem na árvore inteira (esperado depois do fim: 0).</summary>
    public int CountEffectNodes()
    {
        var count = 0;
        void Walk(Node n)
        {
            if (n is ComposedTrailMesh or ComposedBurstView && !n.IsQueuedForDeletion()) count++;
            foreach (var child in n.GetChildren()) Walk(child);
        }
        Walk(GetTree().Root);
        _report["nos_de_efeito_no_fim"] = count;
        return count;
    }

    /// <summary>O medido.json (formato "godot-medido", versão 1), com os números em precisão completa.</summary>
    public string Report()
    {
        Dictionary<string, object?>? Axis(bool right) => _rig.BladeAxis(right) is { } b
            ? new() { ["base"] = CompositionSpace.Wide(b.Grip).ToArray(), ["ponta"] = CompositionSpace.Wide(b.Tip).ToArray() }
            : null;
        string LoadedBy(int? item) => item is { } id && WeaponLooks.For(id) is { } look
            ? Game.ImportedSceneIsStale(look.Model) ? ".glb lido direto do arquivo" : "cena importada pelo editor"
            : "a espada do arquivo do herói (ou nenhuma)";
        _proof["no_x_osso_nas_amostras_maior_diferenca_m"] = _gapInSamples;
        _proof["quadro_x_amostra_maior_diferenca_m"] = _repeatInFrames;
        var screen = GetViewport().GetVisibleRect().Size;
        var body = new Dictionary<string, object?>
        {
            ["formato"] = ReportFormat, ["versao"] = ContractVersion, ["ok"] = true,
            ["composicao"] = _c.Name, ["composicao_revisao"] = _c.Revision, ["composicao_sha256"] = _sha,
            ["unidades"] = "m do jogo nos eixos da composição (+X frente do herói, +Y cima, +Z direita; origem no pé); tempo em s do clipe a 1×; eixos = espaço da arma; tela em px (esquerda, cima)",
            ["clipe"] = new Dictionary<string, object?>
            {
                ["nome"] = _c.Clip, ["nome_no_jogo"] = _c.GameName, ["duracao_s"] = _duration, ["acerto_fracao"] = _c.Impact,
                ["acerto_regra"] = AnimationRules.ImpactFractionOf(_c.GameName),
                // o que o Game usa de fato com esta postura (Game.Weapons.cs ImpactFraction): "tempos" da tabela, senão a regra do nome de base
                ["acerto_no_jogo_com_a_postura"] = _gear.TimingOf(_c.GameName)?.Impact ?? AnimationRules.ImpactFractionOf(_gear.TimingClip(_c.GameName)),
            },
            ["eixos"] = new Dictionary<string, object?> { ["direita"] = Axis(true), ["esquerda"] = Axis(false) },
            ["sorteio_semente_1"] = Mulberry32.First(1, 8),
            ["fim_s"] = _end,
            ["quadros"] = _frameReports,
            ["nos_de_efeito_no_fim"] = _report.GetValueOrDefault("nos_de_efeito_no_fim"),
            ["nos_de_efeito_criados"] = _created,
            ["modelo_carregado_por"] = _loadedBy,
            ["armas_carregadas_por"] = new Dictionary<string, object?> { ["direita"] = LoadedBy(_c.RightWeapon), ["esquerda"] = LoadedBy(_c.LeftWeapon) },
            ["prova_seek_repetido"] = _proof,
            ["versao_godot"] = Engine.GetVersionInfo()["string"].AsString(),
            ["tela_px"] = new[] { (int)screen.X, (int)screen.Y },
            ["avisos"] = _warnings.Concat(_c.Warnings).ToList(),
        };
        return JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    // ---- miudezas ------------------------------------------------------------------------------------------------------------

    private static string ReadText(string path, out string sha256)
    {
        var bytes = System.IO.File.ReadAllBytes(path);
        sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        return new UTF8Encoding(false).GetString(bytes).TrimStart('﻿');
    }

    private static string Str(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int? Int(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? (int)Math.Round(v.GetDouble()) : null;

    private static Vec3 Triple(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble());

    private static double[] Pixel(Vector2 p) => [p.X, p.Y];

    /// <summary>Número para o JSON: o que não é número (não deu para medir) vira nulo.</summary>
    private static object? Number(double x) => double.IsFinite(x) ? x : null;
}
