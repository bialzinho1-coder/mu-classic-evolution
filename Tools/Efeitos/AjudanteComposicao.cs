using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using MUClassicEvolution.Client.Effects;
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
/// depois de cada salto) e grava os arquivos. Sem mistura de clipes. A velocidade do golpe é a do pedido
/// (<c>velocidade_do_golpe</c>; sem o campo, 1×): o clipe é sempre levado parado ao instante, e a velocidade só entra
/// nas contas de tempo real (persistência do rastro, vida da rajada, chaves do clarão).
/// O medido.json traz o que foi DESENHADO, não a conta: em <c>fitas</c>, base e ponta são os vértices da malha do rastro
/// (ComposedTrailMesh.Drawn); em <c>rajadas[].particulas</c>, posição e tamanho são lidos de volta de cada instância da
/// MultiMesh (ComposedBurstView.Drawn). Os dois estão em float32, no mundo do Godot, e voltam para os eixos da
/// composição: a diferença esperada contra a bancada é da ordem de 1e-7 m. As âncoras também saem dos nós e ossos do
/// Godot (float32). Vêm da conta em double: <c>s</c>, <c>alfa</c>, <c>disparo_s</c>, <c>p</c> e <c>dir</c>. A conta em
/// double, sem o desenho, é conferida contra a bancada por Tools/Efeitos/TesteComposicao.
/// CLARÕES (F2-E2), em <c>claroes</c> de cada quadro, por id: <c>disparo_s</c>, <c>p</c>, <c>fim_s</c>, <c>idade_s</c>,
/// <c>aceso</c> e <c>energia</c> vêm da conta em double (a energia é a que o ComposedFlashView calculou); <c>luz</c> é o
/// que o OmniLight3D tem de fato (energia, alcance e cor em float32; <c>p</c> lido da luz e trazido aos eixos da
/// composição), ou nulo quando não há luz: antes da vista existir, depois do fim, ou com os gráficos abaixo do Alto
/// (<c>claroes_com_luz</c> na raiz diz qual é o caso).
/// FORMATO 1.2 SEM PEDIDO (<see cref="Format12"/>): confere o WeaponTrail.Vivid do jogo contra o grupo "cor_viva" do
/// esperado.json do teste de conta, lê pela tabela do jogo (AttackTrailTable.Reload) os arquivos exportados e a versão
/// 1.2 de cada um (saturar, miolo, habilidade e um clarão a mais) e exige os mesmos rastros, e acende o clarão com e sem
/// luz. Não monta o herói.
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
    // Do contrato da F2-E1 ("cor_viva": contra o WeaponTrail.Vivid, até 1e-6): o Godot faz a conta HSV em float32 e a
    // bancada em double. É por canal (r, g, b, a de 0 a 1); o medido traz a maior diferença achada, para rever o número.
    private const double VividTolerance = 1e-6;
    private const int TestSkill = 43;          // o número posto em "habilidade" nos arquivos 1.2 de teste (só tem de voltar igual)
    private const double TestCore = 0.05;      // o "miolo" posto nos rastros dos arquivos 1.2 de teste (o do rastro saturado do jogo)
    // Do contrato da F2-E2 (energia do clarão no Godot: até 1e-6): a luz guarda a energia em float32, a conta é em double.
    private const double LightTolerance = 1e-6;
    private const string Format12Report = "godot-formato-1-2";

    // o pedido
    private int[] _frames = [];
    private double _fps, _step;
    private double _speed = CompositionMath.DefaultStrikeSpeed;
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
    private readonly Dictionary<string, FlashShot> _flashShots = new();
    private readonly Dictionary<string, ComposedFlashView> _flashes = new();
    private int _lightsBefore;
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
        // a velocidade do golpe: campo opcional do pedido; sem ele, 1× (os pedidos de antes da F2-E2 não o trazem)
        if (r.TryGetProperty("velocidade_do_golpe", out var speed) && speed.ValueKind != JsonValueKind.Null)
        {
            if (speed.ValueKind != JsonValueKind.Number || !(speed.GetDouble() > 0) || !double.IsFinite(speed.GetDouble()))
                throw new InvalidOperationException("pedido: velocidade_do_golpe tem de ser um número finito maior que zero");
            _speed = speed.GetDouble();
        }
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
                foreach (var s in EffectComposition.TrailInstants(trail, t, _duration, _step, _speed)) Want(s);
        }
        foreach (var burst in _c.Bursts)
            foreach (var s in _c.ShotInstants(burst, _duration, _step)) Want(s);
        foreach (var flash in _c.Flashes)
            foreach (var s in _c.ShotInstants(flash, _duration)) Want(s);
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

    /// <summary>
    /// Com todas as poses amostradas: calcula o disparo de cada rajada e de cada clarão e o instante do clipe em que tudo
    /// já apagou (os fins são os do adaptador, com a velocidade do golpe). Conta as luzes que a cena já tem, antes de
    /// qualquer efeito, para o fim descontar.
    /// </summary>
    public Godot.Collections.Dictionary Assemble() => Guard(() =>
    {
        _end = _duration;
        foreach (var trail in _c.Trails) _end = Math.Max(_end, EffectComposition.TrailEnd(trail, _duration, _speed));
        foreach (var burst in _c.Bursts)
        {
            var shot = _shots[burst.Id] = _c.Shot(burst, _duration, _step, PoseAt);
            if (shot.Error is null) _end = Math.Max(_end, EffectComposition.BurstEnd(burst, shot, _speed));
        }
        foreach (var flash in _c.Flashes)
        {
            var shot = _flashShots[flash.Id] = _c.Flash(flash, _duration, PoseAt);
            if (shot.Error is null) _end = Math.Max(_end, EffectComposition.FlashEnd(flash, shot, _speed));
        }
        _lightsBefore = CountLights();
        if (_c.Flashes.Count > 0 && !Vfx.Lights)
            _warnings.Add("clarões: os gráficos estão abaixo do Alto, o Vfx.Flash não cria luz; \"energia\" é a calculada e \"luz\" vem nula");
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
        Dictionary<string, object?> anchors = new(), screen = new(), ribbons = new(), bursts = new(), flashes = new();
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
            var points = EffectComposition.Ribbon(trail, t, _duration, _step, PoseAt, _speed);
            if (points is null) { ribbons[trail.Id] = new Dictionary<string, object?> { ["erro"] = "âncora que não resolve" }; continue; }
            if (!(_trails.TryGetValue(trail.Id, out var view) && IsInstanceValid(view) && !view.IsQueuedForDeletion()))
            {
                view = null;
                if (t <= EffectComposition.TrailEnd(trail, _duration, _speed)) { _trails[trail.Id] = view = ComposedTrailMesh.Create(_scene, trail, _duration, _speed); _created++; }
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
                if (t <= EffectComposition.BurstEnd(burst, shot, _speed)) { _bursts[burst.Id] = view = ComposedBurstView.Fire(_scene, burst, shot, _space, strikeSpeed: _speed); _created++; }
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

        foreach (var flash in _c.Flashes)
        {
            var shot = _flashShots[flash.Id];
            if (shot.Error is not null) { flashes[flash.Id] = new Dictionary<string, object?> { ["erro"] = shot.Error }; continue; }
            var end = EffectComposition.FlashEnd(flash, shot, _speed);
            if (!(_flashes.TryGetValue(flash.Id, out var view) && IsInstanceValid(view) && !view.IsQueuedForDeletion()))
            {
                view = null;
                if (t <= end) { _flashes[flash.Id] = view = ComposedFlashView.Fire(_scene, flash, shot, _space, _speed); _created++; }
            }
            var shown = view is not null && view.Show(t);
            flashes[flash.Id] = new Dictionary<string, object?>
            {
                ["disparo_s"] = shot.S, ["p"] = shot.P.ToArray(), ["fim_s"] = end, ["idade_s"] = CompositionMath.Age(t, shot.S, _speed),
                ["aceso"] = shown && view!.Lit, ["energia"] = shown ? view!.Energy : 0.0,
                ["luz"] = shown ? LightOf(view!, _space) : null,
            };
        }

        while (_frameReports.Count <= index) _frameReports.Add(new());
        _frameReports[index] = new()
        {
            ["k"] = k, ["s"] = t, ["ancoras"] = anchors, ["tela"] = screen, ["fitas"] = ribbons, ["rajadas"] = bursts, ["claroes"] = flashes, ["imagem"] = null,
        };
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
        foreach (var view in _flashes.Values.Where(v => IsInstanceValid(v))) view.Show(after);
        return after;
    }

    /// <summary>
    /// Quantos nós de efeito de composição ainda existem na árvore inteira (esperado depois do fim: 0): as fitas, as
    /// rajadas e os clarões compostos, mais as luzes pontuais (OmniLight3D) que a cena não tinha antes dos efeitos
    /// (<c>luzes_a_mais_no_fim</c>: uma luz de clarão que ficou para trás aparece aqui mesmo sem o nó do clarão).
    /// </summary>
    public int CountEffectNodes()
    {
        var count = 0;
        void Walk(Node n)
        {
            if (n is ComposedTrailMesh or ComposedBurstView or ComposedFlashView && !n.IsQueuedForDeletion()) count++;
            foreach (var child in n.GetChildren()) Walk(child);
        }
        Walk(GetTree().Root);
        var lights = Math.Max(0, CountLights() - _lightsBefore);
        _report["luzes_a_mais_no_fim"] = lights;
        _report["nos_de_efeito_no_fim"] = count + lights;
        return count + lights;
    }

    /// <summary>As luzes pontuais (OmniLight3D) vivas na árvore inteira; as que já estão na fila para sair não contam.</summary>
    private int CountLights()
    {
        var count = 0;
        void Walk(Node n)
        {
            if (n is OmniLight3D && !n.IsQueuedForDeletion() && !(n.GetParent()?.IsQueuedForDeletion() ?? false)) count++;
            foreach (var child in n.GetChildren()) Walk(child);
        }
        Walk(GetTree().Root);
        return count;
    }

    /// <summary>O que a luz do clarão tem de fato (float32), com o ponto nos eixos da composição; nulo se não há luz.</summary>
    private static Dictionary<string, object?>? LightOf(ComposedFlashView view, CompositionSpace space)
    {
        if (!view.HasLight || view.LightPosition is not { } at || view.LightColor is not { } color) return null;
        return new()
        {
            ["energia"] = (double)view.LightEnergy!.Value, ["p"] = space.FromWorld(at).ToArray(), ["alcance"] = (double)view.LightRange!.Value,
            ["cor"] = new[] { (double)color.R, color.G, color.B },
        };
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
            ["velocidade_do_golpe"] = _speed,
            ["fim_s"] = _end,
            ["quadros"] = _frameReports,
            ["nos_de_efeito_no_fim"] = _report.GetValueOrDefault("nos_de_efeito_no_fim"),
            ["luzes_a_mais_no_fim"] = _report.GetValueOrDefault("luzes_a_mais_no_fim"),
            ["nos_de_efeito_criados"] = _created,
            ["claroes_com_luz"] = Vfx.Lights,
            ["qualidade_dos_graficos"] = GraphicsSettings.Level.Name,
            ["modelo_carregado_por"] = _loadedBy,
            ["armas_carregadas_por"] = new Dictionary<string, object?> { ["direita"] = LoadedBy(_c.RightWeapon), ["esquerda"] = LoadedBy(_c.LeftWeapon) },
            ["prova_seek_repetido"] = _proof,
            ["versao_godot"] = Engine.GetVersionInfo()["string"].AsString(),
            ["tela_px"] = new[] { (int)screen.X, (int)screen.Y },
            ["avisos"] = _warnings.Concat(_c.Warnings).ToList(),
        };
        return JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    // ---- 5. o formato 1.2, sem pedido e sem herói (F2-E1 e F2-E2) -----------------------------------------------------------

    private readonly Dictionary<string, object?> _format12 = new();
    private readonly List<string> _format12Lines = new();
    private bool _format12Ok;
    private Node3D? _holder;

    /// <summary>
    /// Três conferências que não dependem do pedido da bancada. Devolve { ok, erro }; os resultados saem no
    /// <see cref="Format12Close"/>, que o roteiro chama alguns quadros depois (para os nós que saíram da cena sumirem).
    /// (a) COR VIVA: o WeaponTrail.Vivid do jogo contra cada caso do grupo "cor_viva" de <paramref name="expectedPath"/>
    ///     (o esperado.json do teste de conta), canal a canal, até <see cref="VividTolerance"/>.
    /// (b) ARQUIVO 1.2 × 1.1: cada composição exportada do jogo é copiada para <c>composicoes_1_1</c> e regravada em
    ///     <c>composicoes_1_2</c> com versao_menor 2, habilidade, saturar e miolo em cada rastro e um clarão a mais
    ///     (dentro de <paramref name="outDir"/>). As duas pastas são lidas pela tabela do jogo (AttackTrailTable.Reload):
    ///     os rastros têm de sair iguais, com os mesmos avisos e sem "composição inválida". O leitor da composição tem de
    ///     devolver o que foi posto (habilidade, saturar, miolo, um clarão), e as formas reservadas do clarão
    ///     (seguir: true, tempo "fracao_clipe", onde por contato, forma de trecho desconhecida) têm de ser lidas sem erro,
    ///     sem clarão desenhável e com aviso. No fim a tabela volta para a pasta do jogo.
    /// (c) CLARÃO COM E SEM LUZ: o clarão do arquivo 1.2 aceso com os gráficos no Baixo (sem luz: nenhum filho, a
    ///     energia calculada continua lá) e no Alto (a luz com a energia, o alcance, a cor e o ponto), a 1,8×; depois do
    ///     fim o nó sai; e a velocidade que não serve é recusada sem deixar nó. A opção de gráficos volta ao que era.
    /// </summary>
    public Godot.Collections.Dictionary Format12(string expectedPath, string outDir) => Guard(() =>
    {
        _format12Ok = true;
        void Line(string what, bool ok, string detail)
        {
            _format12Ok &= ok;
            _format12Lines.Add($"{what}: {detail}: {(ok ? "ok" : "FALHA")}");
        }
        static string R(double x) => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        // (a) a cor viva
        using var expected = JsonDocument.Parse(ReadText(expectedPath, out _));
        if (!expected.RootElement.TryGetProperty("cor_viva", out var vivid) || vivid.ValueKind != JsonValueKind.Array || vivid.GetArrayLength() == 0)
            throw new InvalidOperationException("o esperado.json não traz a lista \"cor_viva\" (regrave com node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs)");
        var colors = new List<object?>();
        var (largest, bad) = (0.0, 0);
        foreach (var caso in vivid.EnumerateArray())
        {
            var (input, want) = (caso.GetProperty("entrada").GetProperty("rgba"), caso.GetProperty("saida").GetProperty("rgba"));
            var got = WeaponTrail.Vivid(new Color((float)input[0].GetDouble(), (float)input[1].GetDouble(), (float)input[2].GetDouble(), (float)input[3].GetDouble()));
            double[] came = [got.R, got.G, got.B, got.A];
            var diff = Enumerable.Range(0, 4).Max(i => Math.Abs(came[i] - want[i].GetDouble()));
            largest = Math.Max(largest, diff);
            if (!(diff <= VividTolerance)) bad++;
            colors.Add(new Dictionary<string, object?>
            {
                ["nome"] = Str(caso.GetProperty("entrada"), "nome"), ["esperado"] = want.EnumerateArray().Select(x => x.GetDouble()).ToArray(), ["veio"] = came,
                ["maior_diferenca"] = diff, ["ok"] = diff <= VividTolerance,
            });
        }
        _format12["cor_viva"] = new Dictionary<string, object?>
        {
            ["referencia"] = "WeaponTrail.Vivid (float32, dentro do Godot)", ["tolerancia_por_canal"] = VividTolerance, ["maior_diferenca"] = largest,
            ["casos"] = colors.Count, ["falhas"] = bad, ["cores"] = colors,
        };
        Line("cor viva", bad == 0, $"{colors.Count} cores, {bad} fora, maior diferenca {R(largest)} (tolerancia {R(VividTolerance)} por canal)");

        // (b) o arquivo 1.2 contra o 1.1, pela tabela do jogo
        var (dir11, dir12) = (System.IO.Path.Combine(outDir, "composicoes_1_1").Replace('\\', '/'), System.IO.Path.Combine(outDir, "composicoes_1_2").Replace('\\', '/'));
        System.IO.Directory.CreateDirectory(dir11);
        System.IO.Directory.CreateDirectory(dir12);
        var sources = new SortedDictionary<string, string>(StringComparer.Ordinal);
        using (var dir = DirAccess.Open(AttackTrailTable.Folder))
        {
            if (dir is null) throw new InvalidOperationException($"não abri a pasta das composições do jogo ({AttackTrailTable.Folder})");
            foreach (var file in dir.GetFiles().Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
                sources[file] = Godot.FileAccess.GetFileAsString(AttackTrailTable.Folder + "/" + file);
        }
        if (sources.Count == 0) throw new InvalidOperationException($"a pasta das composições do jogo está vazia ({AttackTrailTable.Folder})");
        var utf8 = new UTF8Encoding(false);
        var read = new List<object?>();
        var readOk = true;
        foreach (var (file, text) in sources)
        {
            var text12 = Derive12(text);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir11, file), text, utf8);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir12, file), text12, utf8);
            var (old, now) = (EffectComposition.Parse(text), EffectComposition.Parse(text12));
            var oldOk = old.Skill is null && old.Flashes.Count == 0 && old.Trails.All(t => !t.Saturate && t.Core == TrailDef.DefaultCore);
            var nowOk = now.Skill == TestSkill && now.Flashes.Count == 1 && now.Trails.Count == old.Trails.Count && now.Trails.All(t => t.Saturate && t.Core == TestCore)
                && now.Bursts.Count == old.Bursts.Count;
            readOk &= oldOk && nowOk;
            read.Add(new Dictionary<string, object?>
            {
                ["arquivo"] = file, ["ok"] = oldOk && nowOk,
                ["no_1_1"] = new Dictionary<string, object?> { ["habilidade"] = old.Skill, ["rastros"] = old.Trails.Count, ["saturar"] = old.Trails.Select(t => t.Saturate).ToArray(), ["miolo"] = old.Trails.Select(t => t.Core).ToArray(), ["claroes"] = old.Flashes.Count, ["avisos"] = old.Warnings },
                ["no_1_2"] = new Dictionary<string, object?> { ["habilidade"] = now.Skill, ["rastros"] = now.Trails.Count, ["saturar"] = now.Trails.Select(t => t.Saturate).ToArray(), ["miolo"] = now.Trails.Select(t => t.Core).ToArray(), ["claroes"] = now.Flashes.Count, ["avisos"] = now.Warnings },
            });
        }
        Line("leitor da composicao no 1.2", readOk, $"{sources.Count} arquivos: habilidade {TestSkill}, saturar e miolo {R(TestCore)} em cada rastro e 1 clarao lidos de volta; no 1.1, os padroes (sem habilidade, sem saturar, miolo {R(TrailDef.DefaultCore)}, sem clarao)");

        (Dictionary<string, string[]> Trails, List<string> Notes, List<string> LeftOut) Table(string folder)
        {
            AttackTrailTable.Reload(folder);
            var trails = AttackTrailTable.Clips.Keys.OrderBy(k => k, StringComparer.Ordinal).ToDictionary(k => k, k => (AttackTrailTable.For(k) ?? []).Select(Describe).ToArray());
            return (trails, AttackTrailTable.LastNotes.ToList(), AttackTrailTable.LeftOut.ToList());
        }
        try
        {
            var (t11, t12) = (Table(dir11), Table(dir12));
            var differences = new List<string>();
            foreach (var clip in t11.Trails.Keys.Union(t12.Trails.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                var (a, b) = (t11.Trails.GetValueOrDefault(clip), t12.Trails.GetValueOrDefault(clip));
                if (a is null || b is null) differences.Add($"{clip}: só no {(a is null ? "1.2" : "1.1")}");
                else if (!a.SequenceEqual(b)) differences.Add($"{clip}: 1.1 = [{string.Join(" | ", a)}]; 1.2 = [{string.Join(" | ", b)}]");
            }
            var invalid = t11.Notes.Concat(t12.Notes).Count(n => n.Contains("composição inválida", StringComparison.Ordinal));
            var sameNotes = t11.Notes.SequenceEqual(t12.Notes);
            var count = t12.Trails.Values.Sum(v => v.Length);
            _format12["arquivo_1_2_x_1_1"] = new Dictionary<string, object?>
            {
                ["pasta_do_jogo"] = AttackTrailTable.Folder, ["arquivos"] = sources.Keys.ToArray(), ["clipes"] = t12.Trails.Count, ["rastros"] = count,
                ["rastros_iguais"] = differences.Count == 0, ["diferencas"] = differences, ["composicao_invalida"] = invalid,
                ["avisos_iguais"] = sameNotes, ["avisos_1_1"] = t11.Notes, ["avisos_1_2"] = t12.Notes,
                ["de_fora_1_1"] = t11.LeftOut, ["de_fora_1_2"] = t12.LeftOut, ["rastros_do_1_2"] = t12.Trails, ["leitor"] = read,
            };
            Line("arquivo 1.2 x 1.1 pela tabela do jogo", differences.Count == 0 && invalid == 0 && sameNotes && count > 0 && t11.Trails.Count == sources.Count,
                $"{sources.Count} arquivos, {t12.Trails.Count} clipes, {count} rastros, {differences.Count} diferentes, {invalid} \"composicao invalida\", avisos {(sameNotes ? "iguais" : "DIFERENTES")}");
        }
        finally
        {
            AttackTrailTable.Reload(null); // a tabela volta para a pasta do jogo
        }

        // as formas reservadas do clarão: lidas sem erro, não desenhadas, com aviso
        var first = sources.First();
        var reserved = new List<object?>();
        var reservedOk = true;
        foreach (var variant in new[] { "seguir", "tempo", "contato", "forma" })
        {
            string? error = null;
            EffectComposition? c = null;
            try { c = EffectComposition.Parse(Derive12(first.Value, variant)); }
            catch (CompositionException e) { error = e.Message; }
            var warned = c?.Warnings.Where(w => w.StartsWith("clarão ", StringComparison.Ordinal)).ToList() ?? [];
            var ok = c is not null && c.Flashes.Count == 0 && warned.Count == 1;
            reservedOk &= ok;
            reserved.Add(new Dictionary<string, object?> { ["caso"] = variant, ["ok"] = ok, ["erro"] = error, ["claroes"] = c?.Flashes.Count, ["avisos"] = warned });
        }
        _format12["claroes_reservados"] = reserved;
        Line("clarao de forma reservada (seguir true, tempo fracao_clipe, onde por contato, forma de trecho desconhecida)", reservedOk,
            $"4 casos em {first.Key}: lidos sem erro, 0 claroes desenhaveis, 1 aviso cada");

        // (c) o clarão com e sem luz
        _holder = new Node3D { Name = "Formato12" };
        AddChild(_holder);
        _lightsBefore = CountLights();
        var space = new CompositionSpace(_holder);
        var flash = EffectComposition.Parse(Derive12(first.Value)).Flashes[0];
        var shot = new FlashShot(0.25, new Vec3(0.5, 1.2, 0.3));
        const double speed = 1.8;
        var last = flash.Energy[^1].T;
        var mid = shot.S + CompositionMath.ToClip(0.5 * last, speed);
        var wantEnergy = CompositionMath.FlashEnergy(flash.Energy, shot.S, mid, speed);
        var lit = new List<object?>();
        var quality = GraphicsSettings.Quality;
        try
        {
            foreach (var (level, wantsLight) in new[] { (GraphicsQuality.Low, false), (GraphicsQuality.High, true) })
            {
                GraphicsSettings.Quality = level;
                var lightsBefore = CountLights();
                var view = ComposedFlashView.Fire(_holder, flash, shot, space, speed);
                var alive = view.Show(mid);
                var lights = CountLights() - lightsBefore;
                var energyGap = view.LightEnergy is { } e ? Math.Abs(e - wantEnergy) : double.NaN;
                var pointGap = view.LightPosition is { } at ? (double)at.DistanceTo(space.ToWorld(shot.P)) : double.NaN;
                var ok = alive && view.Lit && view.Energy == wantEnergy && wantEnergy > 0 && view.HasLight == wantsLight && lights == (wantsLight ? 1 : 0)
                    && (wantsLight
                        ? energyGap <= LightTolerance && pointGap <= LightTolerance && view.LightRange == (float)flash.Range
                            && view.LightColor is { } color && color.R == (float)flash.Color.X && color.G == (float)flash.Color.Y && color.B == (float)flash.Color.Z
                        : view.GetChildCount() == 0 && view.LightEnergy is null);
                var gone = !view.Show(view.End + 0.1) && view.IsQueuedForDeletion() && !view.Lit && view.Energy == 0;
                lit.Add(new Dictionary<string, object?>
                {
                    ["qualidade"] = GraphicsSettings.Level.Name, ["esperava_luz"] = wantsLight, ["tem_luz"] = wantsLight ? lights == 1 : lights != 0, ["luzes_criadas"] = lights,
                    ["t"] = mid, ["energia_calculada"] = wantEnergy, ["energia_da_vista"] = alive ? wantEnergy : null, ["energia_da_luz_diferenca"] = Number(energyGap),
                    ["ponto_da_luz_diferenca_m"] = Number(pointGap), ["ok"] = ok, ["saiu_depois_do_fim"] = gone,
                });
                Line($"clarao com os graficos no {GraphicsSettings.Level.Name}", ok && gone,
                    wantsLight
                        ? $"1 luz, energia a {R(energyGap)} da calculada ({R(wantEnergy)}), ponto a {R(pointGap)} m, alcance e cor iguais; depois do fim o no sai"
                        : $"sem luz e sem filho, a energia calculada ({R(wantEnergy)}) continua na vista; depois do fim o no sai");
            }
        }
        finally
        {
            GraphicsSettings.Quality = quality;
        }
        var children = _holder.GetChildCount();
        var refused = 0;
        foreach (var badSpeed in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            try { ComposedFlashView.Fire(_holder, flash, shot, space, badSpeed); }
            catch (ArgumentOutOfRangeException) { refused++; }
        }
        var noOrphan = _holder.GetChildCount() == children;
        _format12["clarao_com_e_sem_luz"] = new Dictionary<string, object?>
        {
            ["velocidade_do_golpe"] = speed, ["casos"] = lit, ["tolerancia_da_energia"] = LightTolerance, ["tolerancia_do_ponto_m"] = LightTolerance,
            ["velocidade_que_nao_serve_recusada"] = refused, ["de"] = 4, ["sem_no_solto"] = noOrphan,
        };
        Line("clarao com a velocidade que nao serve (0, negativa, NaN, infinita)", refused == 4 && noOrphan, $"{refused} de 4 recusadas, {(noOrphan ? "nenhum no criado" : "FICOU NO SOLTO")}");
        return new Godot.Collections.Dictionary { ["ok"] = true };
    });

    /// <summary>
    /// Fecha o <see cref="Format12"/>, alguns quadros depois: conta os nós de clarão e as luzes que sobraram (esperado: 0)
    /// e devolve { ok, tudo_ok, linhas, texto } com o arquivo de resultado (formato "godot-formato-1-2", versão 1).
    /// </summary>
    public Godot.Collections.Dictionary Format12Close() => Guard(() =>
    {
        var left = CountEffectNodes();
        _format12Ok &= left == 0;
        _format12Lines.Add($"nos de efeito no fim: {left}: {(left == 0 ? "ok" : "FALHA")}");
        _holder?.QueueFree();
        var body = new Dictionary<string, object?>
        {
            ["formato"] = Format12Report, ["versao"] = ContractVersion, ["ok"] = _format12Ok,
            ["unidades"] = "cores de 0 a 1 por canal; energia = light_energy do OmniLight3D; m do jogo; t em s do clipe",
        };
        foreach (var (key, value) in _format12) body[key] = value;
        body["nos_de_efeito_no_fim"] = left;
        body["versao_godot"] = Engine.GetVersionInfo()["string"].AsString();
        body["linhas"] = _format12Lines;
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["tudo_ok"] = _format12Ok, ["linhas"] = new Godot.Collections.Array<string>(_format12Lines),
            ["texto"] = JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
        };
    });

    /// <summary>Um rastro da tabela do jogo por extenso, com os números inteiros (para comparar e para o registro).</summary>
    private static string Describe(AttackTrail t)
    {
        static string R(double x) => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        return $"{t.Id} mao={(t.Right ? "direita" : "esquerda")} inicio={R(t.Start)} fim={R(t.End)} persistencia={R(t.Keep)} desde={R(t.From)} "
            + $"cor=({R(t.Color.R)}, {R(t.Color.G)}, {R(t.Color.B)}, {R(t.Color.A)}) forca={R(t.Power)}";
    }

    /// <summary>
    /// A composição regravada como arquivo 1.2 de teste: versao_menor 2, habilidade, saturar e miolo em cada rastro e um
    /// clarão a mais, preso ao acerto (ou a 50% do clipe, se não há acerto) na âncora da ponta do primeiro rastro.
    /// <paramref name="variant"/> troca uma coisa do clarão por uma forma reservada: "seguir" (seguir: true), "tempo"
    /// (curva em "fracao_clipe"), "contato" (onde por contato) ou "forma" (trecho de forma desconhecida).
    /// </summary>
    private static string Derive12(string text, string variant = "")
    {
        static JsonObject Val(JsonNode? v) => new() { ["valor"] = v, ["origem"] = "teste" };
        var c = JsonNode.Parse(text)!.AsObject();
        c["versao_menor"] = 2;
        c["habilidade"] = TestSkill;
        var anchor = "";
        foreach (var t in c["trilhas"]!.AsArray())
        {
            if ((string?)t!["bloco"] != "rastro") continue;
            t["saturar"] = Val(true);
            t["miolo"] = Val(TestCore);
            if (anchor.Length == 0) anchor = (string?)t["ate"] ?? "";
        }
        var hit = c["eventos"]?.AsArray().FirstOrDefault(e => (string?)e!["tipo"] == "acerto");
        var keys = new JsonArray(new JsonArray(0, 1.6, variant == "forma" ? "entra_cubica" : "sai_cubica"), new JsonArray(0.2, 0));
        var curve = new JsonObject { ["tempo"] = variant == "tempo" ? "fracao_clipe" : "real_s", ["chaves"] = keys };
        var place = variant == "contato" ? new JsonObject { ["contato"] = "direita" } : new JsonObject { ["ancora"] = anchor };
        if (variant == "seguir") place["seguir"] = Val(true);
        else if (variant.Length == 0) place["seguir"] = Val(false);
        c["trilhas"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "clarao_teste", ["bloco"] = "clarao", ["ligado"] = true, ["no_jogo_hoje"] = false,
            ["quando"] = hit is null ? new JsonObject { ["em"] = Val(0.5) } : new JsonObject { ["evento"] = (string?)hit["id"], ["atraso_s"] = Val(0) },
            ["onde"] = place, ["cor"] = Val("#ffd9a0"), ["alcance"] = Val(4), ["energia"] = Val(curve),
        });
        return c.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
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
