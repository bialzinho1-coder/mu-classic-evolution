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
/// PEÇAS (F2-E3), em <c>pecas</c> de cada quadro, por id: o que o NÓ da peça tem de fato. <c>visivel</c> é a
/// propriedade Visible; <c>origem</c> e <c>colunas</c> são o GlobalTransform do nó (float32) trazido aos eixos da
/// composição; <c>opacidade</c>, <c>revelar</c> e <c>tint</c> são os parâmetros por instância "fade", "reveal" e "tint"
/// lidos de volta (GetInstanceShaderParameter); na peça de sombra o <c>tint</c> é a cor do material dela (o shader da
/// sombra não tem tint por instância); na cópia da arma com o material "proprio", <c>opacidade</c> é 1 − Transparency
/// do nó (e <c>transparencia_do_no</c> é a propriedade crua), sem <c>revelar</c> nem <c>tint</c>; <c>ponta</c> é o
/// GlobalTransform × a ponta da lâmina no espaço da malha; <c>malha_da_arma</c> diz se a Mesh do nó é o mesmo recurso
/// da arma da mão. Vêm da conta em double: <c>disparo_s</c>, <c>fim_s</c> e <c>u</c>. Sem nó (depois do fim) o quadro
/// traz só <c>visivel: false</c> e esses três. A peça que não pode aparecer traz só <c>erro</c>. Em <c>pecas</c> só
/// entram as peças LIGADAS que o leitor leu; as ligadas que ele deixou de fora (mal escritas ou de forma reservada)
/// vão na raiz, em <c>pecas_recusadas_pelo_leitor</c> (id e motivo); peça desligada não aparece. Os padrões do catálogo
/// (parâmetro ou material que a composição não escreve) só existem se o roteiro receber o catalogo_pecas.json
/// (<see cref="UseCatalog"/>): o jogo não lê esse arquivo.
/// FORMATO 1.3 SEM PEDIDO (<see cref="Format13"/>): o catálogo de peças contra as fábricas do Vfx, o arquivo 1.3 e a
/// peça mal escrita pela tabela do jogo, a peça no nó (os três materiais), a cópia da arma e a foto da Transparency.
/// Desde a F2-E5 confere também o <c>material_parametros</c> do formato 1.4: lido de volta, o que não vale para o
/// material, e os três parâmetros no material do nó.
/// MATERIAL NO MEDIDO (F2-E5): em cada peça composta visível, <c>material</c> é o que o NÓ tem ({ shader, nome,
/// edge_soft, core_white, tip_boost, cor? } lidos do MaterialOverride), na forma do medido do efeito feito à mão; até a
/// F2-E4 era só o nome.
/// FEITO À MÃO (F2-E4, <see cref="AMao"/>): com o herói do pedido montado, chama o efeito REAL do jogo
/// (WeaponStrikeVfx.Play com o estilo Lunge, a Estocada), tira o relógio do nó, mapeia os filhos da raiz para os ids da
/// composição de prova (conferindo tipo, malha e material de cada posição) e, em cada quadro do pedido, chama o Tick da
/// raiz e lê o que cada nó tem: transformação, visível, tint, fade e reveal por instância, os parâmetros do material, a
/// caixa e os vértices da malha, a luz e a configuração das partículas. Sai em medido_a_mao.json (formato
/// "godot-medido-a-mao"), para a bancada comparar o composto com o feito à mão. Não cria nem muda efeito nenhum, e não
/// lê a posição das partículas em voo nem o rastro (<c>nao_lido</c>).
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
    // ---- a peça (F2-E3). Todas as tolerâncias daqui são DESTE TESTE (não são regra do jogo nem limite de qualidade); o
    // arquivo de resultado traz o número medido de cada uma, para quem quiser julgar com outra régua.
    private const string Format13Report = "godot-formato-1-3", CatalogFormat = "bancada-catalogo-pecas";
    // m: a origem, a ponta e o cabo que o NÓ tem contra a conta em double (a tolerância de godot.peca_origem do contrato)
    private const double PlaceTolerance = 0.005;
    // relativo ao tamanho da peça: cada coluna do GlobalTransform do nó contra a conta (a de godot.peca_escala do contrato)
    private const double ColumnTolerance = 1e-4;
    // fade, reveal, tint e Transparency lidos de volta do nó contra a conta (a de godot.peca_opacidade do contrato; float32)
    private const double NodeTolerance = 1e-5;
    // A foto da Transparency. Cada pixel: d = |ΔR| + |ΔG| + |ΔB| (bytes, 0 a 765) contra a foto sem a cópia.
    private const int PixelChange = 12;        // d acima disto na foto com opacidade 1 = "a cópia cobre este pixel"
    private const int MinFootprint = 150;      // pixels cobertos abaixo disto = a cópia não apareceu (ou ficou de quina)
    // Nos pixels cobertos: soma de d na foto de opacidade x ÷ soma de d na foto de opacidade 1 (1 = igual à cópia
    // inteira, 0 = igual à cena sem ela). "Funciona" = com opacidade 0 sobra até GoneAtMost, e com 0,5 fica entre
    // HalfFrom e HalfTo (o tom da tela não é linear, por isso uma faixa larga em volta de 0,5).
    private const double GoneAtMost = 0.05, HalfFrom = 0.2, HalfTo = 0.8;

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
    private readonly Dictionary<string, PieceShot> _pieceShots = new();
    private readonly Dictionary<string, ComposedPieceView> _pieces = new();
    private readonly Dictionary<string, string> _pieceErrors = new();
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
        foreach (var piece in _c.Pieces)
            foreach (var s in _c.ShotInstants(piece, _duration)) Want(s);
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
        foreach (var piece in _c.Pieces)
        {
            var shot = _pieceShots[piece.Id] = _c.Piece(piece, _duration, PoseAt);
            if (shot.Error is null) _end = Math.Max(_end, EffectComposition.PieceEnd(piece, shot.S, _duration, _speed));
        }
        if (_catalog is null && _c.Pieces.Any(p => p.Catalog is { } name && (p.Material is null || EffectComposition.PieceCatalog[name].Any(n => !p.Parameters.ContainsKey(n)))))
            _warnings.Add("peças: a composição deixa parâmetro ou material para o padrão do catálogo e o roteiro não recebeu o catalogo_pecas.json (segundo argumento): essas peças saem com erro");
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
        Dictionary<string, object?> anchors = new(), screen = new(), ribbons = new(), bursts = new(), flashes = new(), pieces = new();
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

        foreach (var piece in _c.Pieces)
        {
            var shot = _pieceShots[piece.Id];
            var end = shot.Error is null ? EffectComposition.PieceEnd(piece, shot.S, _duration, _speed) : double.NaN;
            var view = _pieces.TryGetValue(piece.Id, out var live) && IsInstanceValid(live) && !live.IsQueuedForDeletion() ? live : null;
            if (view is null && shot.Error is null && !_pieceErrors.ContainsKey(piece.Id) && t <= end)
            {
                var (parameters, material) = CatalogDefaults(piece);
                view = ComposedPieceView.Fire(_scene, piece, shot, _duration, _space, _rig, out var why, _speed, parameters, material);
                if (view is null) _pieceErrors[piece.Id] = why ?? "a peça não pôde ser criada";
                else { _pieces[piece.Id] = view; _created++; }
            }
            if ((shot.Error ?? _pieceErrors.GetValueOrDefault(piece.Id)) is { } error) { pieces[piece.Id] = new Dictionary<string, object?> { ["erro"] = error }; continue; }
            // com "seguir", a âncora deste instante (se não resolve agora, vale a do disparo, como na bancada)
            var shown = view is not null && view.Show(t, piece.Follow ? _c.PieceAnchor(piece, now).P : null, _space);
            var entry = shown ? MeasurePiece(view!, piece, _space).ToJson() : new Dictionary<string, object?> { ["visivel"] = false };
            entry["disparo_s"] = shot.S;
            entry["fim_s"] = end;
            entry["u"] = CompositionMath.PieceTime(t, shot.S, piece.Clock, _duration, _speed);
            // F2-E5: o material como o NÓ o tem (o shader e os parâmetros lidos do MaterialOverride), na forma do medido_a_mao.json
            if (shown) entry["material"] = PieceMaterialJson(view!);
            pieces[piece.Id] = entry;
        }

        while (_frameReports.Count <= index) _frameReports.Add(new());
        _frameReports[index] = new()
        {
            ["k"] = k, ["s"] = t, ["ancoras"] = anchors, ["tela"] = screen, ["fitas"] = ribbons, ["rajadas"] = bursts, ["claroes"] = flashes, ["imagem"] = null,
        };
        // só as peças LIGADAS que o leitor leu (as desligadas nem chegam aqui: o Parse as pula; as ligadas que ele deixou
        // de fora, mal escritas ou de forma reservada, vão em "pecas_recusadas_pelo_leitor" na raiz, não em "pecas")
        if (_c.Pieces.Count > 0) _frameReports[index]["pecas"] = pieces;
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
        foreach (var view in _pieces.Values.Where(v => IsInstanceValid(v))) view.Show(after);
        return after;
    }

    /// <summary>
    /// Quantos nós de efeito de composição ainda existem na árvore inteira (esperado depois do fim: 0): as fitas, as
    /// rajadas, os clarões e as peças compostas (inclusive as cópias da arma), mais as luzes pontuais (OmniLight3D) que a cena não tinha antes dos efeitos
    /// (<c>luzes_a_mais_no_fim</c>: uma luz de clarão que ficou para trás aparece aqui mesmo sem o nó do clarão).
    /// </summary>
    public int CountEffectNodes()
    {
        var count = 0;
        void Walk(Node n)
        {
            if (n is ComposedTrailMesh or ComposedBurstView or ComposedFlashView or ComposedPieceView && !n.IsQueuedForDeletion()) count++;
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
            ["catalogo_pecas"] = _catalog is null ? null : new Dictionary<string, object?> { ["sha256"] = _catalogSha, ["pecas"] = _catalog.Count },
            ["pecas_com_erro"] = _pieceErrors.Count == 0 ? null : _pieceErrors,
            ["pecas_recusadas_pelo_leitor"] = _c.RefusedPieces.Count == 0 ? null : _c.RefusedPieces.ToDictionary(p => p.Id, p => p.Reason),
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
            // desde a F2-E3 o leitor conhece até a versão menor 3: o arquivo 1.2 não leva mais o aviso de versão mais nova
            var nowOk = now.Skill == TestSkill && now.Flashes.Count == 1 && now.Trails.Count == old.Trails.Count && now.Trails.All(t => t.Saturate && t.Core == TestCore)
                && now.Bursts.Count == old.Bursts.Count && !now.Warnings.Any(IsVersionWarning) && !old.Warnings.Any(IsVersionWarning);
            readOk &= oldOk && nowOk;
            read.Add(new Dictionary<string, object?>
            {
                ["arquivo"] = file, ["ok"] = oldOk && nowOk,
                ["no_1_1"] = new Dictionary<string, object?> { ["habilidade"] = old.Skill, ["rastros"] = old.Trails.Count, ["saturar"] = old.Trails.Select(t => t.Saturate).ToArray(), ["miolo"] = old.Trails.Select(t => t.Core).ToArray(), ["claroes"] = old.Flashes.Count, ["avisos"] = old.Warnings },
                ["no_1_2"] = new Dictionary<string, object?> { ["habilidade"] = now.Skill, ["rastros"] = now.Trails.Count, ["saturar"] = now.Trails.Select(t => t.Saturate).ToArray(), ["miolo"] = now.Trails.Select(t => t.Core).ToArray(), ["claroes"] = now.Flashes.Count, ["avisos"] = now.Warnings },
            });
        }
        Line("leitor da composicao no 1.2", readOk, $"{sources.Count} arquivos: habilidade {TestSkill}, saturar e miolo {R(TestCore)} em cada rastro e 1 clarao lidos de volta, sem aviso de versao mais nova; no 1.1, os padroes (sem habilidade, sem saturar, miolo {R(TrailDef.DefaultCore)}, sem clarao)");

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
        foreach (var variant in new[] { "seguir", "tempo", "contato", "forma", "alcance_infinito" })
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
        Line("clarao de forma reservada (seguir true, tempo fracao_clipe, onde por contato, forma de trecho desconhecida) ou com numero nao finito", reservedOk,
            $"{reserved.Count} casos em {first.Key}: lidos sem erro, 0 claroes desenhaveis, 1 aviso cada");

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
    /// (curva em "fracao_clipe"), "contato" (onde por contato) ou "forma" (trecho de forma desconhecida); e
    /// "alcance_infinito" escreve o alcance como 1e400, que o leitor lê como infinito.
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
            ["onde"] = place, ["cor"] = Val("#ffd9a0"), ["alcance"] = variant == "alcance_infinito" ? Val(Huge) : Val(4), ["energia"] = Val(curve),
        });
        return c.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).Replace('"' + Huge + '"', "1e400");
    }

    // ---- 6. a peça (F2-E3): o catálogo, a medida no nó e o formato 1.3 sem pedido ----------------------------------------------

    /// <summary>Uma entrada do catálogo de peças da bancada (perfis/catalogo_pecas.json): só o que o desenho precisa.</summary>
    private sealed record CatalogEntry(string Name, string Factory, string[] Parameters, Dictionary<string, double> Defaults, string DefaultMaterial, string[] Materials);

    private List<CatalogEntry>? _catalog;
    private string _catalogSha = "";

    /// <summary>
    /// Lê o catálogo de peças da bancada, para os padrões que a composição não escreve (parâmetro da malha e material).
    /// O jogo não lê esse arquivo: sem esta chamada, a peça que depende de um padrão sai com <c>erro</c> no medido.
    /// Devolve { ok, erro, pecas }.
    /// </summary>
    public Godot.Collections.Dictionary UseCatalog(string path) => Guard(() =>
    {
        _catalog = ReadCatalog(path, out _catalogSha);
        return new Godot.Collections.Dictionary { ["ok"] = true, ["pecas"] = _catalog.Count };
    });

    private static List<CatalogEntry> ReadCatalog(string path, out string sha)
    {
        using var doc = JsonDocument.Parse(ReadText(path, out sha));
        var r = doc.RootElement;
        if (Str(r, "formato") != CatalogFormat || Int(r, "versao") != ContractVersion)
            throw new InvalidOperationException($"catálogo de peças: esperava o formato \"{CatalogFormat}\", versao {ContractVersion}");
        if (!r.TryGetProperty("pecas", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
            throw new InvalidOperationException("catálogo de peças: falta a lista \"pecas\"");
        var entries = new List<CatalogEntry>();
        foreach (var e in list.EnumerateArray())
        {
            var names = new List<string>();
            var defaults = new Dictionary<string, double>();
            if (e.TryGetProperty("parametros", out var parameters) && parameters.ValueKind == JsonValueKind.Array)
                foreach (var p in parameters.EnumerateArray())
                {
                    names.Add(Str(p, "nome"));
                    if (p.TryGetProperty("padrao", out var d) && d.ValueKind == JsonValueKind.Number) defaults[Str(p, "nome")] = d.GetDouble();
                }
            var materials = e.TryGetProperty("materiais", out var ms) && ms.ValueKind == JsonValueKind.Array
                ? ms.EnumerateArray().Select(m => m.ValueKind == JsonValueKind.String ? m.GetString() ?? "" : "").ToArray() : [];
            entries.Add(new CatalogEntry(Str(e, "nome"), Str(e, "vfx"), names.ToArray(), defaults, Str(e, "material_padrao"), materials));
        }
        return entries;
    }

    /// <summary>Os padrões da entrada do catálogo desta peça (nulos sem catálogo lido, ou na cópia da arma).</summary>
    private (IReadOnlyDictionary<string, double>? Parameters, PieceMaterial? Material) CatalogDefaults(PieceDef piece) =>
        piece.Catalog is { } name && _catalog?.FirstOrDefault(e => e.Name == name) is { } entry
            ? (entry.Defaults, EffectComposition.MaterialOf(entry.DefaultMaterial)) : (null, null);

    private static string MaterialName(PieceMaterial material) => material switch
    {
        PieceMaterial.Glow => "brilho", PieceMaterial.GlowOnTop => "brilho_frente", PieceMaterial.Dark => "sombra", _ => "proprio",
    };

    /// <summary>A fábrica de malha do Vfx pelo nome que o catálogo dá em "vfx", com os argumentos na ordem do catálogo; nulo = não conheço.</summary>
    private static Mesh? Factory(string vfx, float[] p) => (vfx, p.Length) switch
    {
        ("Sphere", 1) => Vfx.Sphere(p[0]),
        ("Ring", 2) => Vfx.Ring(p[0], p[1]),
        ("Band", 3) => Vfx.Band(p[0], p[1], p[2]),
        ("Arc", 3) => Vfx.Arc(p[0], p[1], p[2]),
        ("Crescent", 3) => Vfx.Crescent(p[0], p[1], p[2]),
        ("Lance", 2) => Vfx.Lance(p[0], p[1]),
        ("Blade", 2) => Vfx.Blade(p[0], p[1]),
        ("GroundStreak", 2) => Vfx.GroundStreak(p[0], p[1]),
        _ => null,
    };

    /// <summary>
    /// O que o NÓ de uma peça tem de fato, nos eixos da composição: Visible, o GlobalTransform (origem e as três
    /// colunas), a opacidade (o "fade" da instância, ou 1 − Transparency com o material próprio), o "reveal" e o "tint"
    /// da instância (na sombra, a cor do material da peça), a ponta da lâmina levada pelo GlobalTransform e se a Mesh é o
    /// mesmo recurso da arma da mão. Tudo float32 lido do nó, nada da conta.
    /// </summary>
    private sealed record PieceNode(bool Visible, Vec3 Origin, Vec3[] Columns, double Opacity, double? Reveal, double[]? Tint, Vec3? Tip, bool? WeaponMesh, double? Transparency)
    {
        public Dictionary<string, object?> ToJson()
        {
            var d = new Dictionary<string, object?>
            {
                ["visivel"] = Visible, ["origem"] = Origin.ToArray(), ["colunas"] = Columns.Select(c => c.ToArray()).ToArray(), ["opacidade"] = Opacity,
            };
            if (Reveal is { } reveal) d["revelar"] = reveal;
            if (Tint is not null) d["tint"] = Tint;
            if (Tip is { } tip) d["ponta"] = tip.ToArray();
            if (WeaponMesh is { } same) d["malha_da_arma"] = same;
            if (Transparency is { } transparency) d["transparencia_do_no"] = transparency;
            return d;
        }
    }

    private PieceNode MeasurePiece(ComposedPieceView view, PieceDef piece, CompositionSpace space)
    {
        var g = view.GlobalTransform;
        Vec3[] columns = [space.DirectionFromWorld(g.Basis.X), space.DirectionFromWorld(g.Basis.Y), space.DirectionFromWorld(g.Basis.Z)];
        var own = view.Material == PieceMaterial.Own;
        double opacity;
        double? reveal = null;
        double[]? tint = null;
        if (own) opacity = 1 - (double)view.Transparency;
        else
        {
            opacity = view.GetInstanceShaderParameter("fade").AsSingle();
            reveal = view.GetInstanceShaderParameter("reveal").AsSingle();
            var color = view.MaterialColor ?? view.GetInstanceShaderParameter("tint").AsColor();
            tint = [color.R, color.G, color.B, color.A];
        }
        bool? sameMesh = view.IsWeaponCopy
            ? view.Mesh is { } mesh && _rig.WeaponMesh(piece.WeaponRight) is { } weapon && mesh.GetInstanceId() == weapon.GetInstanceId()
            : null;
        return new PieceNode(view.Visible, space.FromWorld(g.Origin), columns, opacity, reveal, tint,
            view.TipLocal is { } tip ? space.FromWorld(g * tip) : null, sameMesh, own ? view.Transparency : null);
    }

    /// <summary>
    /// O nó contra a conta do último Show (<see cref="ComposedPieceView.State"/>): as maiores diferenças de lugar (m),
    /// de coluna (relativa ao tamanho da peça) e de opacidade, revelar e tint; e se tudo cabe nas tolerâncias deste teste.
    /// </summary>
    private (bool Ok, Dictionary<string, object?> Json) NodeAgainstState(ComposedPieceView view, PieceDef piece, CompositionSpace space)
    {
        var (s, n) = (view.State, MeasurePiece(view, piece, space));
        Vec3[] want = [s.Basis.X, s.Basis.Y, s.Basis.Z];
        var size = Math.Max((want[0].Length + want[1].Length + want[2].Length) / 3, 1e-9);
        var place = n.Origin.DistanceTo(s.Origin);
        var column = Enumerable.Range(0, 3).Max(i => n.Columns[i].DistanceTo(want[i])) / size;
        var opacity = Math.Abs(n.Opacity - s.Opacity);
        var reveal = n.Reveal is { } r ? Math.Abs(r - s.Reveal) : 0;
        var tint = n.Tint is { } c ? new[] { Math.Abs(c[0] - s.Tint.X), Math.Abs(c[1] - s.Tint.Y), Math.Abs(c[2] - s.Tint.Z), Math.Abs(c[3] - 1) }.Max() : 0;
        var ok = n.Visible == s.Alive && place <= PlaceTolerance && column <= ColumnTolerance && opacity <= NodeTolerance && reveal <= NodeTolerance && tint <= NodeTolerance;
        var json = n.ToJson();
        json["material"] = MaterialName(view.Material);
        json["material_do_no"] = PieceMaterialJson(view);
        json["u"] = s.U;
        json["conta"] = new Dictionary<string, object?>
        {
            ["viva"] = s.Alive, ["origem"] = s.Origin.ToArray(), ["colunas"] = want.Select(w => w.ToArray()).ToArray(), ["opacidade"] = s.Opacity, ["revelar"] = s.Reveal,
            ["tint"] = new[] { s.Tint.X, s.Tint.Y, s.Tint.Z, 1 },
        };
        json["diferencas"] = new Dictionary<string, object?>
        {
            ["origem_m"] = place, ["coluna_relativa"] = column, ["opacidade"] = opacity, ["revelar"] = reveal, ["tint"] = tint,
        };
        json["ok"] = ok;
        return (ok, json);
    }

    private readonly Dictionary<string, object?> _format13 = new();
    private readonly List<string> _format13Lines = new();
    private bool _format13Ok = true;
    private bool _sceneReady;
    private ComposedPieceView? _copy;
    private PieceDef? _copyPiece;
    private readonly Dictionary<string, (int Width, int Height, byte[] Rgb)> _photos = new();
    private readonly List<object?> _photoNodes = new();

    /// <summary>As fotos da Transparency: o nome, o instante (s do clipe; a cópia nasce em 0 e dura 1 s de tempo real) e a opacidade que a curva dá aí.</summary>
    private static readonly (string Name, double T, double Opacity)[] PhotoPlan =
        [("sem_a_copia", -0.1, double.NaN), ("opacidade_1", 0, 1), ("opacidade_0_5", 0.5, 0.5), ("opacidade_0", 1, 0)];

    /// <summary>As formas de escrever mal a peça do catálogo dos arquivos 1.3 de teste (<see cref="Derive13"/>): nenhuma pode ser erro de leitura.</summary>
    private static readonly string[] BadPieces =
    [
        "sem_duracao", "duracao_texto", "duracao_zero", "fonte_texto", "fonte_dupla", "catalogo_desconhecido", "parametro_desconhecido", "parametro_texto",
        "proprio_no_catalogo", "material_desconhecido", "relogio_desconhecido", "relogio_da_curva", "laco_sem_periodo", "repetir_texto", "forma_desconhecida",
        "chaves_texto", "chaves_fora_de_ordem", "cor_errada", "eixo_desconhecido", "base_curta", "sem_quando", "onde_sem_ancora", "esconder_original",
        // número que não é finito (1e400, que o leitor lê como infinito), em cada lugar onde a peça lê número
        "em_infinito", "atraso_infinito", "duracao_infinita", "pivo_infinito", "base_infinita", "parametro_infinito", "chave_tempo_infinito", "chave_valor_infinito",
        "cor_tempo_infinito",
        // F2-E5, material_parametros (formato 1.4): o que não é objeto, chave que não existe e valor fora de 0 a 1, texto ou 1e400
        "mp_nao_objeto", "mp_chave_desconhecida", "mp_borda_negativa", "mp_miolo_acima_de_1", "mp_ponta_texto", "mp_borda_infinita",
    ];

    /// <summary>Marca que o <see cref="Derive12"/> e o <see cref="Derive13"/> trocam por 1e400 no texto do arquivo (número que o JSON aceita e o leitor lê como infinito).</summary>
    private const string Huge = "__1e400__";

    /// <summary>A primeira versão menor que o leitor NÃO conhece (o arquivo de teste que tem de levar o aviso de versão mais nova).</summary>
    private const int NewerMinor = EffectComposition.MinorVersion + 1;

    /// <summary>Os valores de teste do <c>material_parametros</c> (formato 1.4): borda, miolo e ponta. Não são de efeito nenhum.</summary>
    private const double MpEdge = 0.4, MpCore = 0.5, MpTip = 0.9;

    /// <summary>É o aviso do leitor de que o arquivo tem versão menor acima da que ele conhece?</summary>
    private static bool IsVersionWarning(string text) => text.Contains("é mais nova que a deste leitor", StringComparison.Ordinal);

    private void Line13(string what, bool ok, string detail)
    {
        _format13Ok &= ok;
        _format13Lines.Add($"{what}: {detail}: {(ok ? "ok" : "FALHA")}");
    }

    private static string R13(double x) => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// O formato 1.3 dentro do Godot, sem pedido da bancada. Primeira parte (sem quadro de espera): o catálogo, o leitor
    /// e a tabela do jogo; no fim monta a cena com o herói e a arma do primeiro arquivo do jogo, para a segunda parte.
    /// (a) CATÁLOGO: os nomes de <paramref name="catalogPath"/> são os do adaptador (EffectComposition.PieceCatalog),
    ///     com os mesmos parâmetros na mesma ordem; cada nome, com os padrões do catálogo, dá a MESMA malha guardada que a
    ///     fábrica do Vfx que o catálogo aponta (com os argumentos nessa ordem), com caixa e triângulos (anotados); sem
    ///     os padrões, é recusada com motivo; e os materiais da entrada são nomes que o adaptador conhece.
    /// (b) ARQUIVO 1.3 × O DO JOGO: cada composição exportada do jogo é copiada para <c>composicoes_do_jogo</c> e
    ///     regravada em <c>composicoes_1_3</c> com versao_menor 3, uma âncora "heroi" e duas peças (um anel do catálogo e
    ///     a cópia da arma direita), dentro de <paramref name="outDir"/>. Pela tabela do jogo (AttackTrailTable.Reload) os
    ///     rastros têm de sair iguais, sem "composição inválida", com as duas peças anotadas em LeftOut.
    ///     Nenhum arquivo do jogo nem o 1.3 leva o aviso de versão menor mais nova; os mesmos arquivos com a versao_menor
    ///     seguinte à que o leitor conhece (<c>composicoes_versao_menor_mais_nova</c>) levam, com os rastros iguais.
    ///     MATERIAL_PARAMETROS (formato 1.4, F2-E5): o anel com <c>material_parametros</c> (número direto e { valor })
    ///     é lido de volta sem aviso; com o material "proprio" e na sombra, o que não vale sai com aviso e a peça fica.
    /// (c) PEÇA MAL ESCRITA: em <c>composicoes_1_3_peca_mal_escrita</c> cada arquivo leva a peça do catálogo escrita de
    ///     um jeito errado (<see cref="BadPieces"/>): os rastros têm de sair iguais, sem "composição inválida", com a peça
    ///     nos avisos; e todas as formas, uma a uma no primeiro arquivo, são lidas sem erro. No fim a tabela volta para a
    ///     pasta do jogo.
    /// Devolve { ok, erro }. O roteiro espera alguns quadros e chama <see cref="Format13Fire"/>.
    /// </summary>
    public Godot.Collections.Dictionary Format13(string catalogPath, string outDir) => Guard(() =>
    {
        // (a) o catálogo
        _catalog = ReadCatalog(catalogPath, out _catalogSha);
        var known = EffectComposition.PieceCatalog;
        var (onlyCatalog, onlyAdapter) = (_catalog.Select(e => e.Name).Except(known.Keys).ToList(), known.Keys.Except(_catalog.Select(e => e.Name)).ToList());
        Line13("catalogo de pecas x adaptador", onlyCatalog.Count == 0 && onlyAdapter.Count == 0 && _catalog.Select(e => e.Name).Distinct().Count() == _catalog.Count,
            $"{_catalog.Count} nomes no catalogo, {known.Count} no adaptador, so no catalogo [{string.Join(", ", onlyCatalog)}], so no adaptador [{string.Join(", ", onlyAdapter)}]");
        var meshes = new List<object?>();
        var none = new Dictionary<string, double>();
        foreach (var entry in _catalog)
        {
            var sameParameters = known.TryGetValue(entry.Name, out var wanted) && wanted.SequenceEqual(entry.Parameters) && entry.Parameters.All(entry.Defaults.ContainsKey);
            string? error = null;
            var mesh = sameParameters ? ComposedPieceView.CatalogMesh(entry.Name, none, entry.Defaults, out error) : null;
            var direct = sameParameters ? Factory(entry.Factory, entry.Parameters.Select(p => (float)entry.Defaults[p]).ToArray()) : null;
            var sameMesh = mesh is not null && direct is not null && mesh.GetInstanceId() == direct.GetInstanceId();
            var box = mesh?.GetAabb();
            var triangles = mesh is null ? 0 : mesh.GetFaces().Length / 3;
            var solid = box is { } b && b.Size.Length() > 0 && float.IsFinite(b.Size.Length()) && triangles > 0;
            string? refusal = null;
            var refused = !sameParameters || (ComposedPieceView.CatalogMesh(entry.Name, none, null, out refusal) is null && refusal is not null);
            var materials = EffectComposition.MaterialOf(entry.DefaultMaterial) is { } standard && standard != PieceMaterial.Own && entry.Materials.Contains(entry.DefaultMaterial)
                && entry.Materials.All(m => EffectComposition.MaterialOf(m) is { } named && named != PieceMaterial.Own);
            var ok = sameParameters && sameMesh && solid && refused && materials;
            var arguments = string.Join(", ", entry.Parameters.Select(p => entry.Defaults.TryGetValue(p, out var v) ? $"{p} {R13(v)}" : $"{p} SEM PADRAO"));
            meshes.Add(new Dictionary<string, object?>
            {
                ["nome"] = entry.Name, ["vfx"] = entry.Factory, ["parametros"] = entry.Parameters, ["padroes"] = entry.Defaults, ["ok"] = ok,
                ["parametros_iguais_aos_do_adaptador"] = sameParameters, ["parametros_do_adaptador"] = wanted, ["erro"] = error,
                ["mesma_malha_da_fabrica_do_vfx"] = sameMesh, ["triangulos"] = triangles,
                ["caixa"] = box is { } a ? new Dictionary<string, object?>
                {
                    ["de"] = new[] { (double)a.Position.X, a.Position.Y, a.Position.Z }, ["ate"] = new[] { (double)a.End.X, a.End.Y, a.End.Z },
                    ["tamanho"] = new[] { (double)a.Size.X, a.Size.Y, a.Size.Z },
                } : null,
                ["sem_os_padroes"] = refusal, ["material_padrao"] = entry.DefaultMaterial, ["materiais"] = entry.Materials, ["materiais_conhecidos"] = materials,
            });
            Line13($"peca do catalogo \"{entry.Name}\"", ok,
                $"Vfx.{entry.Factory}({arguments}): {(sameParameters ? "parametros na ordem do adaptador" : "PARAMETROS DIFERENTES DOS DO ADAPTADOR")}, "
                + $"{(sameMesh ? "a mesma malha da fabrica" : "NAO E A MALHA DA FABRICA")}, "
                + (box is { } x ? $"caixa de ({R13(x.Position.X)}, {R13(x.Position.Y)}, {R13(x.Position.Z)}) a ({R13(x.End.X)}, {R13(x.End.Y)}, {R13(x.End.Z)}) m, {triangles} triangulos" : $"SEM MALHA ({error})")
                + $", material padrao {entry.DefaultMaterial}{(materials ? "" : " (MATERIAL QUE O ADAPTADOR NAO CONHECE)")}, sem os padroes {(refused ? "e recusada com motivo" : "NAO E RECUSADA")}");
        }
        _format13["catalogo"] = new Dictionary<string, object?> { ["sha256"] = _catalogSha, ["so_no_catalogo"] = onlyCatalog, ["so_no_adaptador"] = onlyAdapter, ["pecas"] = meshes };

        // (b) o arquivo 1.3 contra o do jogo, e (c) a peça mal escrita, pela tabela do jogo
        string Sub(string name)
        {
            var dir = System.IO.Path.Combine(outDir, name).Replace('\\', '/');
            System.IO.Directory.CreateDirectory(dir);
            return dir;
        }
        var (dirGame, dir13, dirBad) = (Sub("composicoes_do_jogo"), Sub("composicoes_1_3"), Sub("composicoes_1_3_peca_mal_escrita"));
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
        var badOf = new Dictionary<string, string>();
        foreach (var (file, text) in sources)
        {
            var (text13, bad) = (Derive13(text), BadPieces[badOf.Count % BadPieces.Length]);
            badOf[file] = bad;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dirGame, file), text, utf8);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir13, file), text13, utf8);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dirBad, file), Derive13(text, bad), utf8);
            var (old, now) = (EffectComposition.Parse(text), EffectComposition.Parse(text13));
            var ring = now.Pieces.FirstOrDefault(p => p.Id == "peca_teste");
            var sword = now.Pieces.FirstOrDefault(p => p.Id == "peca_arma_teste");
            var hero = now.Anchor("heroi_teste");
            var ringOk = ring is { Catalog: "anel", Clock: PieceClock.ClipFraction, Follow: true, Duration: 0.6, Material: PieceMaterial.Glow, SpinAxis: 1, IsWeapon: false }
                && ring.Parameters.Count == 2 && ring.Parameters["raio"] == 0.6 && ring.Parameters["largura"] == 0.12 && ring.BaseDegrees == new Vec3(90, 0, 0)
                && ring.Angle.Repeat && ring.Spin.Repeat && !ring.Radius.Repeat && ring.Spin.Keys.Count == 2 && ring.Color.Red.Count == 3 && !ring.Color.Repeat;
            var swordOk = sword is { IsWeapon: true, WeaponRight: true, Clock: PieceClock.RealSeconds, Follow: false, Duration: 1, Material: PieceMaterial.Own, Pivot: 0 }
                && sword.Opacity.Keys.Count == 2;
            var heroOk = hero is { Kind: AnchorKind.Hero, Problem: null } && hero.Offset == new Vec3(0, 0.2, 0);
            var restOk = old.Pieces.Count == 0 && now.Pieces.Count == 2 && now.Trails.Count == old.Trails.Count && now.Bursts.Count == old.Bursts.Count && now.Flashes.Count == old.Flashes.Count
                && !now.Warnings.Any(IsVersionWarning) && !old.Warnings.Any(IsVersionWarning);
            readOk &= ringOk && swordOk && heroOk && restOk;
            read.Add(new Dictionary<string, object?>
            {
                ["arquivo"] = file, ["ok"] = ringOk && swordOk && heroOk && restOk, ["peca_do_catalogo_lida"] = ringOk, ["copia_da_arma_lida"] = swordOk, ["ancora_heroi_lida"] = heroOk,
                ["pecas_no_do_jogo"] = old.Pieces.Count, ["pecas_no_1_3"] = now.Pieces.Select(p => p.Id).ToArray(), ["rastros"] = now.Trails.Count, ["avisos_no_1_3"] = now.Warnings,
            });
        }
        Line13("leitor da composicao no 1.3", readOk,
            $"{sources.Count} arquivos: a ancora heroi, o anel do catalogo (relogio fracao_clipe, seguir, laco, gradiente) e a copia da arma direita (material proprio) lidos de volta, sem aviso de versao mais nova; no do jogo, nenhuma peca");

        (Dictionary<string, string[]> Trails, List<string> Notes, List<string> LeftOut) Table(string folder)
        {
            AttackTrailTable.Reload(folder);
            var trails = AttackTrailTable.Clips.Keys.OrderBy(k => k, StringComparer.Ordinal).ToDictionary(k => k, k => (AttackTrailTable.For(k) ?? []).Select(Describe).ToArray());
            return (trails, AttackTrailTable.LastNotes.ToList(), AttackTrailTable.LeftOut.ToList());
        }
        List<string> Differences(Dictionary<string, string[]> a, Dictionary<string, string[]> b, string nameB)
        {
            var differences = new List<string>();
            foreach (var clip in a.Keys.Union(b.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                var (x, y) = (a.GetValueOrDefault(clip), b.GetValueOrDefault(clip));
                if (x is null || y is null) differences.Add($"{clip}: só {(x is null ? "no " + nameB : "no do jogo")}");
                else if (!x.SequenceEqual(y)) differences.Add($"{clip}: do jogo = [{string.Join(" | ", x)}]; {nameB} = [{string.Join(" | ", y)}]");
            }
            return differences;
        }
        try
        {
            var (game, t13, bad) = (Table(dirGame), Table(dir13), Table(dirBad));
            var count = game.Trails.Values.Sum(v => v.Length);
            int Invalid(List<string> notes) => notes.Count(n => n.Contains("composição inválida", StringComparison.Ordinal));

            // o aviso de versão mais nova: nenhum arquivo do jogo nem o 1.3 o leva em LeftOut; a mesma pasta com a versao_menor
            // seguinte à do leitor (F2-E5: o leitor passou a conhecer a 4, então a 5) leva em todos, com os rastros iguais
            var dirNewer = Sub("composicoes_versao_menor_mais_nova");
            foreach (var (file, text) in sources) System.IO.File.WriteAllText(System.IO.Path.Combine(dirNewer, file), Derive13(text, "versao_mais_nova"), utf8);
            var newer = Table(dirNewer);
            var diffNewer = Differences(game.Trails, newer.Trails, $"versao_menor {NewerMinor}");
            var (quiet, loud) = (game.LeftOut.Concat(t13.LeftOut).Count(IsVersionWarning), newer.LeftOut.Count(l => l.Contains($"versao_menor {NewerMinor} é mais nova que a deste leitor ({EffectComposition.MinorVersion})", StringComparison.Ordinal)));
            _format13["aviso_de_versao_menor"] = new Dictionary<string, object?>
            {
                ["versao_menor_do_leitor"] = EffectComposition.MinorVersion, ["versao_menor_mais_nova"] = NewerMinor, ["avisos_no_jogo_e_no_1_3"] = quiet,
                ["arquivos_com_aviso_na_versao_mais_nova"] = loud, ["de"] = sources.Count,
                ["diferencas_na_versao_mais_nova"] = diffNewer, ["de_fora_na_versao_mais_nova"] = newer.LeftOut,
            };
            Line13("aviso de versao menor mais nova", quiet == 0 && loud == sources.Count && diffNewer.Count == 0 && Invalid(newer.Notes) == 0,
                $"o leitor conhece ate a {EffectComposition.MinorVersion}: {quiet} aviso(s) nos arquivos do jogo e nos 1.3; com versao_menor {NewerMinor}, aviso em {loud} de {sources.Count} arquivos, "
                + $"{diffNewer.Count} rastros diferentes, {Invalid(newer.Notes)} \"composicao invalida\"");

            var diff13 = Differences(game.Trails, t13.Trails, "1.3");
            var noted = t13.LeftOut.Count(l => l.Contains("2 peça(s) ligada(s) (peca_teste, peca_arma_teste)", StringComparison.Ordinal));
            var sameNotes13 = game.Notes.SequenceEqual(t13.Notes);
            Line13("arquivo 1.3 x o do jogo pela tabela do jogo", diff13.Count == 0 && Invalid(t13.Notes) == 0 && sameNotes13 && noted == sources.Count && count > 0 && game.Trails.Count == sources.Count,
                $"{sources.Count} arquivos, {t13.Trails.Count} clipes, {t13.Trails.Values.Sum(v => v.Length)} rastros, {diff13.Count} diferentes, {Invalid(t13.Notes)} \"composicao invalida\", "
                + $"avisos {(sameNotes13 ? "iguais" : "DIFERENTES")}, as 2 pecas anotadas em LeftOut em {noted} de {sources.Count} arquivos");

            var diffBad = Differences(game.Trails, bad.Trails, "1.3 com a peça mal escrita");
            var warned = bad.LeftOut.Count(l => l.Contains("peça peca_teste: ", StringComparison.Ordinal) && l.Contains("1 peça(s) ligada(s) (peca_arma_teste)", StringComparison.Ordinal));
            var sameNotesBad = game.Notes.SequenceEqual(bad.Notes);
            Line13("peca mal escrita nao tira o rastro do clipe (pela tabela do jogo)", diffBad.Count == 0 && Invalid(bad.Notes) == 0 && sameNotesBad && warned == sources.Count && count > 0,
                $"{sources.Count} arquivos ({string.Join(", ", badOf.Values)}), {bad.Trails.Values.Sum(v => v.Length)} rastros, {diffBad.Count} diferentes, {Invalid(bad.Notes)} \"composicao invalida\", "
                + $"avisos {(sameNotesBad ? "iguais" : "DIFERENTES")}, a peca ruim nos avisos e a boa anotada em {warned} de {sources.Count} arquivos");
            _format13["arquivo_1_3_x_o_do_jogo"] = new Dictionary<string, object?>
            {
                ["pasta_do_jogo"] = AttackTrailTable.Folder, ["arquivos"] = sources.Keys.ToArray(), ["clipes"] = game.Trails.Count, ["rastros"] = count,
                ["diferencas_no_1_3"] = diff13, ["diferencas_com_a_peca_mal_escrita"] = diffBad, ["forma_errada_de_cada_arquivo"] = badOf,
                ["avisos_do_jogo"] = game.Notes, ["avisos_1_3"] = t13.Notes, ["avisos_com_a_peca_mal_escrita"] = bad.Notes,
                ["de_fora_do_jogo"] = game.LeftOut, ["de_fora_1_3"] = t13.LeftOut, ["de_fora_com_a_peca_mal_escrita"] = bad.LeftOut,
                ["rastros_do_jogo"] = game.Trails, ["leitor"] = read,
            };
        }
        finally
        {
            AttackTrailTable.Reload(null); // a tabela volta para a pasta do jogo
        }

        // todas as formas de escrever mal, uma a uma, no primeiro arquivo: lidas sem erro, a peça fora, um aviso, os rastros lá
        var first = sources.First();
        var firstTrails = EffectComposition.Parse(first.Value).Trails.Count;
        var cases = new List<object?>();
        var casesOk = 0;
        foreach (var variant in BadPieces)
        {
            string? error = null;
            EffectComposition? c = null;
            try { c = EffectComposition.Parse(Derive13(first.Value, variant)); }
            catch (Exception e) { error = $"{e.GetType().Name}: {e.Message}"; }
            var warned = c?.Warnings.Where(w => w.StartsWith("peça peca_teste: ", StringComparison.Ordinal)).ToList() ?? [];
            var ok = c is not null && c.Pieces.Count == 1 && c.Pieces[0].Id == "peca_arma_teste" && warned.Count == 1 && c.Trails.Count == firstTrails;
            if (ok) casesOk++;
            cases.Add(new Dictionary<string, object?> { ["caso"] = variant, ["ok"] = ok, ["erro"] = error, ["pecas"] = c?.Pieces.Select(p => p.Id).ToArray(), ["rastros"] = c?.Trails.Count, ["avisos"] = warned });
        }
        _format13["pecas_mal_escritas"] = cases;
        Line13($"peca mal escrita, {BadPieces.Length} formas", casesOk == BadPieces.Length,
            $"{casesOk} de {BadPieces.Length} em {first.Key} lidas sem erro, com a peca de fora, 1 aviso e os {firstTrails} rastro(s) do arquivo");

        // a âncora "heroi" mal escrita e o esconder_original: false também não são erro
        string? anchorError = null;
        EffectComposition? crooked = null, kept = null, endless = null;
        try
        {
            crooked = EffectComposition.Parse(Derive13(first.Value, "ancora_torta"));
            endless = EffectComposition.Parse(Derive13(first.Value, "ancora_infinita"));
            kept = EffectComposition.Parse(Derive13(first.Value, "esconder_original_falso"));
        }
        catch (Exception e) { anchorError = $"{e.GetType().Name}: {e.Message}"; }
        var crookedOk = crooked is not null && crooked.Trails.Count == firstTrails && crooked.Anchor("heroi_teste") is { Kind: AnchorKind.Hero, Problem: not null, Offset: null }
            && endless is not null && endless.Trails.Count == firstTrails && endless.Anchor("heroi_teste") is { Kind: AnchorKind.Hero, Problem: not null, Offset: null };
        var keptOk = kept is not null && kept.Pieces.Count == 2 && !kept.Warnings.Any(w => w.StartsWith("peça ", StringComparison.Ordinal));
        _format13["ancora_heroi_mal_escrita"] = new Dictionary<string, object?> { ["ok"] = crookedOk, ["erro"] = anchorError, ["problema"] = crooked?.Anchor("heroi_teste")?.Problem };
        Line13("ancora heroi com o deslocamento mal escrito ou nao finito e esconder_original false", crookedOk && keptOk,
            $"{(crookedOk ? "a ancora (texto no lugar dos numeros, e 1e400) e lida com o problema anotado, sem erro de leitura" : "A ANCORA DERRUBOU A LEITURA OU FICOU SEM O PROBLEMA")}; "
            + $"{(keptOk ? "esconder_original false e lido como peca normal" : "ESCONDER_ORIGINAL FALSE NAO FOI LIDO COMO PECA NORMAL")}{(anchorError is null ? "" : " (" + anchorError + ")")}");

        // F2-E5, formato 1.4: material_parametros lido de volta (número direto e { valor }), sem aviso; sem o campo, nulos
        string? tunedError = null;
        EffectComposition? tuned = null, plain = null, onSword = null, onDark = null;
        try
        {
            tuned = EffectComposition.Parse(Derive13(first.Value, "material_parametros"));
            plain = EffectComposition.Parse(Derive13(first.Value));
            onSword = EffectComposition.Parse(Derive13(first.Value, "mp_proprio"));
            onDark = EffectComposition.Parse(Derive13(first.Value, "mp_sombra"));
        }
        catch (Exception e) { tunedError = $"{e.GetType().Name}: {e.Message}"; }
        var tunedRing = tuned?.Pieces.FirstOrDefault(p => p.Id == "peca_teste");
        var plainRing = plain?.Pieces.FirstOrDefault(p => p.Id == "peca_teste");
        var tunedOk = tuned is not null && tuned.Pieces.Count == 2 && tuned.Trails.Count == firstTrails && tuned.Warnings.Count == (plain?.Warnings.Count ?? -1) && !tuned.Warnings.Any(IsVersionWarning)
            && tunedRing is { MaterialEdge: MpEdge, MaterialCore: MpCore, MaterialTip: MpTip, Material: PieceMaterial.Glow }
            && plainRing is { MaterialEdge: null, MaterialCore: null, MaterialTip: null };
        _format13["material_parametros_lido"] = new Dictionary<string, object?>
        {
            ["ok"] = tunedOk, ["erro"] = tunedError, ["versao_menor_do_arquivo"] = 4, ["borda"] = tunedRing?.MaterialEdge, ["miolo"] = tunedRing?.MaterialCore, ["ponta"] = tunedRing?.MaterialTip,
            ["avisos"] = tuned?.Warnings, ["sem_o_campo"] = new[] { plainRing?.MaterialEdge, plainRing?.MaterialCore, plainRing?.MaterialTip },
        };
        Line13("leitor: material_parametros (formato 1.4)", tunedOk,
            tunedError is not null ? $"A LEITURA FALHOU ({tunedError})"
            : $"arquivo com versao_menor 4, sem aviso de versao mais nova: borda {R13(tunedRing?.MaterialEdge ?? double.NaN)} ({{ valor }}), miolo {R13(tunedRing?.MaterialCore ?? double.NaN)} (numero direto), "
                + $"ponta {R13(tunedRing?.MaterialTip ?? double.NaN)} ({{ valor }}) lidos de volta (esperado {R13(MpEdge)}, {R13(MpCore)}, {R13(MpTip)}); sem o campo, os tres ficam nulos (o padrao de sempre)");

        // com o material "proprio" e na sombra: o que não vale sai com aviso e a peça fica
        var swordNote = onSword?.Warnings.Where(w => w.StartsWith("peça peca_arma_teste: ", StringComparison.Ordinal)).ToList() ?? [];
        var darkNote = onDark?.Warnings.Where(w => w.StartsWith("peça peca_teste: ", StringComparison.Ordinal)).ToList() ?? [];
        var swordPiece = onSword?.Pieces.FirstOrDefault(p => p.Id == "peca_arma_teste");
        var darkPiece = onDark?.Pieces.FirstOrDefault(p => p.Id == "peca_teste");
        var ownOk = onSword is not null && onSword.Pieces.Count == 2 && onSword.RefusedPieces.Count == 0 && swordNote.Count == 1
            && swordPiece is { Material: PieceMaterial.Own, MaterialEdge: null, MaterialCore: null, MaterialTip: null };
        var shadeOk = onDark is not null && onDark.Pieces.Count == 2 && onDark.RefusedPieces.Count == 0 && darkNote.Count == 1
            && darkPiece is { Material: PieceMaterial.Dark, MaterialEdge: MpEdge, MaterialCore: null, MaterialTip: null };
        _format13["material_parametros_que_nao_vale"] = new Dictionary<string, object?>
        {
            ["ok"] = ownOk && shadeOk, ["erro"] = tunedError, ["com_proprio"] = new Dictionary<string, object?> { ["ok"] = ownOk, ["avisos"] = swordNote, ["pecas"] = onSword?.Pieces.Select(p => p.Id).ToArray() },
            ["na_sombra"] = new Dictionary<string, object?> { ["ok"] = shadeOk, ["avisos"] = darkNote, ["borda"] = darkPiece?.MaterialEdge, ["miolo"] = darkPiece?.MaterialCore, ["pecas"] = onDark?.Pieces.Select(p => p.Id).ToArray() },
        };
        Line13("material_parametros que nao vale para o material (proprio; miolo na sombra)", ownOk && shadeOk,
            $"{(ownOk ? "com \"proprio\": 1 aviso, a copia da arma fica e os tres parametros ficam nulos" : "COM \"PROPRIO\" A PECA SAIU, OU NAO HOUVE 1 AVISO, OU O PARAMETRO FICOU")}; "
            + $"{(shadeOk ? $"na sombra: 1 aviso, a peca fica com a borda {R13(MpEdge)} e sem miolo" : "NA SOMBRA A PECA SAIU, OU NAO HOUVE 1 AVISO, OU A BORDA NAO FICOU")}");

        // a cena para a segunda parte: o herói com a arma do primeiro arquivo; a câmera olha a cópia de lado e de cima
        try
        {
            _c = EffectComposition.Parse(Derive13(first.Value));
            (_cameraAt, _cameraTarget, _fov) = (new Vec3(3.3, 1.5, -1.8), new Vec3(1.5, 0.8, 0), 45);
            BuildScene();
            // sem sombra projetada: a foto compara só a cópia, não a sombra dela no chão
            foreach (var light in _scene.GetChildren().OfType<DirectionalLight3D>()) light.ShadowEnabled = false;
            _sceneReady = true;
        }
        catch (Exception e)
        {
            Line13("cena com o heroi e a arma", false, $"nao montei a cena ({e.Message}): a peca no no, a copia da arma e a Transparency NAO foram conferidas");
        }
        return new Godot.Collections.Dictionary { ["ok"] = true };
    });

    /// <summary>
    /// Segunda parte do formato 1.3, com a cena já montada e alguns quadros passados (a pose do herói assentou):
    /// (d) A PEÇA NO NÓ: o anel do arquivo 1.3 armado com cada material (brilho, brilho_frente, sombra), a 1,8×, com a
    ///     âncora do herói: o GlobalTransform, o fade, o reveal e o tint (na sombra, a cor do material) lidos de volta
    ///     batem com a conta; depois do fim o nó sai.
    /// (e) O QUE NÃO PODE APARECER: velocidade que não serve é recusada; parâmetro ou material que faltam sem os padrões
    ///     do catálogo, mão sem arma e disparo com erro devolvem nulo com motivo; nenhum deixa nó.
    /// (f) A CÓPIA DA ARMA: a Mesh do nó é o mesmo recurso da arma da mão, sem material por cima; o cabo fica no ponto da
    ///     órbita, a lâmina no +Y da peça e o comprimento é k × o da malha. Fica na cena para as fotos.
    /// Devolve { ok, erro, fotos } (quantas fotos o roteiro tira: <see cref="Format13Pose"/> e <see cref="Format13Photo"/>).
    /// </summary>
    public Godot.Collections.Dictionary Format13Fire() => Guard(() =>
    {
        if (!_sceneReady) return new Godot.Collections.Dictionary { ["ok"] = true, ["fotos"] = 0 };
        var pose = _rig.Snapshot(_c, 0);
        var ring = _c.Pieces.First(p => p.Id == "peca_teste");
        var sword = _c.Pieces.First(p => p.Id == "peca_arma_teste");
        if (_c.PieceAnchor(ring, pose).P is not { } anchor)
        {
            Line13("peca no no", false, "a ancora heroi nao resolveu na cena: a peca no no, a copia da arma e a Transparency NAO foram conferidas");
            return new Godot.Collections.Dictionary { ["ok"] = true, ["fotos"] = 0 };
        }

        // (d) a peça do catálogo no nó, com cada material
        const double speed = 1.8;
        var shot = new PieceShot(0.1 * _duration, anchor);
        var onNode = new List<object?>();
        foreach (var material in new[] { PieceMaterial.Glow, PieceMaterial.GlowOnTop, PieceMaterial.Dark })
        {
            var piece = ring with { Material = material };
            var view = ComposedPieceView.Fire(_scene, piece, shot, _duration, _space, _rig, out var error, speed);
            if (view is null) { Line13($"peca do catalogo no no, material {MaterialName(material)}", false, $"nao foi criada ({error})"); continue; }
            var t = shot.S + 0.31 * _duration; // relógio fracao_clipe: u = 0,31, depois de uma volta do ângulo e três do giro
            var alive = view.Show(t, anchor, _space);
            var (ok, json) = NodeAgainstState(view, piece, _space);
            var named = view.Material == material && (material == PieceMaterial.Dark
                ? view.MaterialOverride is ShaderMaterial dark && dark != Vfx.Dark(Colors.Black) && dark.Shader == Vfx.Dark(Colors.Black).Shader
                : view.MaterialOverride == Vfx.Glow(onTop: material == PieceMaterial.GlowOnTop));
            var end = view.End;
            var gone = !view.Show(end + 0.1) && view.IsQueuedForDeletion();
            var d = (Dictionary<string, object?>)json["diferencas"]!;
            json["t"] = t;
            json["fim_s"] = end;
            json["material_do_vfx"] = named;
            json["saiu_depois_do_fim"] = gone;
            onNode.Add(json);
            Line13($"peca do catalogo no no, material {MaterialName(material)}", alive && ok && named && gone,
                $"origem a {R13((double)d["origem_m"]!)} m da conta, colunas a {R13((double)d["coluna_relativa"]!)} (relativo), opacidade a {R13((double)d["opacidade"]!)}, "
                + $"revelar a {R13((double)d["revelar"]!)}, tint a {R13((double)d["tint"]!)} ({(material == PieceMaterial.Dark ? "a cor do material da peca: a sombra nao tem tint por instancia" : "por instancia")}), "
                + $"{(named ? "material do Vfx" : "MATERIAL QUE NAO E O DO VFX")}; depois do fim {(gone ? "o no sai" : "O NO FICA")}");
        }
        _format13["peca_no_no"] = new Dictionary<string, object?>
        {
            ["velocidade_do_golpe"] = speed, ["tolerancia_do_lugar_m"] = PlaceTolerance, ["tolerancia_da_coluna_relativa"] = ColumnTolerance, ["tolerancia_dos_parametros"] = NodeTolerance, ["casos"] = onNode,
        };

        // (d2) F2-E5, formato 1.4: material_parametros chega ao material do NÓ (lido de volta do MaterialOverride)
        var tunedNodes = new List<object?>();
        foreach (var material in new[] { PieceMaterial.Glow, PieceMaterial.GlowOnTop, PieceMaterial.Dark })
        {
            var dark = material == PieceMaterial.Dark;
            var piece = ring with { Material = material, MaterialEdge = MpEdge, MaterialCore = dark ? null : MpCore, MaterialTip = dark ? null : MpTip };
            var what = $"material_parametros no no, material {MaterialName(material)}";
            var view = ComposedPieceView.Fire(_scene, piece, shot, _duration, _space, _rig, out var error, speed);
            if (view is null) { Line13(what, false, $"nao foi criada ({error})"); continue; }
            view.Show(shot.S + 0.31 * _duration, anchor, _space);
            var read = PieceMaterialJson(view);
            double Read(string key) => read.GetValueOrDefault(key) is double x ? x : double.NaN;
            var (gotEdge, gotCore, gotTip) = (Read("edge_soft"), Read("core_white"), Read("tip_boost"));
            // float32 de volta: o material guarda (float)valor; a comparação é com esse mesmo float
            var edgeOk = gotEdge == (float)MpEdge;
            bool resource, values, untouched;
            string detail;
            if (dark)
            {
                var standard = Vfx.Dark(Colors.Black);
                resource = view.MaterialOverride is ShaderMaterial own && own != standard && own.Shader == standard.Shader;
                values = edgeOk && double.IsNaN(gotCore) && double.IsNaN(gotTip);
                // o material guardado do Vfx.Dark não pode ter sido mexido pela peça
                untouched = standard.GetShaderParameter("edge_soft").AsDouble() != (float)MpEdge;
                detail = $"edge_soft {R13(gotEdge)} lido do material proprio da peca (esperado {R13((float)MpEdge)}); o shader da sombra nao tem miolo nem ponta; "
                    + $"{(resource ? "material so da peca, com o shader do Vfx.Dark" : "NAO E UM MATERIAL SO DA PECA COM O SHADER DO VFX.DARK")}; "
                    + $"{(untouched ? "o Vfx.Dark guardado continua com a borda dele" : "O VFX.DARK GUARDADO FOI MEXIDO")}";
            }
            else
            {
                var onTop = material == PieceMaterial.GlowOnTop;
                resource = view.MaterialOverride == Vfx.Glow((float)MpEdge, (float)MpCore, (float)MpTip, onTop);
                values = edgeOk && gotCore == (float)MpCore && gotTip == (float)MpTip;
                untouched = view.MaterialOverride != Vfx.Glow(onTop: onTop);
                detail = $"edge_soft {R13(gotEdge)}, core_white {R13(gotCore)}, tip_boost {R13(gotTip)} lidos do material do no (esperado {R13((float)MpEdge)}, {R13((float)MpCore)}, {R13((float)MpTip)}); "
                    + $"{(resource ? "e o material guardado do Vfx.Glow com esses parametros" : "NAO E O MATERIAL GUARDADO DO VFX.GLOW COM ESSES PARAMETROS")}; "
                    + $"{(untouched ? "nao e o Vfx.Glow padrao" : "E O VFX.GLOW PADRAO")}";
            }
            var gone = !view.Show(view.End + 0.1) && view.IsQueuedForDeletion();
            read["esperado"] = dark ? new[] { (double)(float)MpEdge } : new[] { (double)(float)MpEdge, (float)MpCore, (float)MpTip };
            read["pedido"] = MaterialName(material);
            read["ok"] = resource && values && untouched && gone;
            tunedNodes.Add(read);
            Line13(what, resource && values && untouched && gone, detail + $"; depois do fim {(gone ? "o no sai" : "O NO FICA")}");
        }
        _format13["material_parametros_no_no"] = tunedNodes;

        // (e) o que não pode aparecer não deixa nó
        var children = _scene.GetChildCount();
        var refusedSpeeds = 0;
        foreach (var bad in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            try { ComposedPieceView.Fire(_scene, ring, shot, _duration, _space, _rig, out _, bad); }
            catch (ArgumentOutOfRangeException) { refusedSpeeds++; }
        }
        var cannot = new List<(string What, PieceDef Piece, PieceShot Shot)>
        {
            ("parametro que falta, sem os padroes do catalogo", ring with { Parameters = new Dictionary<string, double> { ["raio"] = 0.6 } }, shot),
            ("material que falta, sem o padrao do catalogo", ring with { Material = null }, shot),
            ("disparo com erro", ring, new PieceShot(double.NaN, Vec3.Zero, "o evento de teste não existe")),
        };
        if (!_rig.HasWeapon(false)) cannot.Add(("copia da arma da mao esquerda, que esta vazia", sword with { WeaponRight = false }, shot));
        var reasons = new List<object?>();
        var refusedPieces = 0;
        foreach (var (what, piece, at) in cannot)
        {
            var view = ComposedPieceView.Fire(_scene, piece, at, _duration, _space, _rig, out var error);
            if (view is null && error is not null) refusedPieces++;
            reasons.Add(new Dictionary<string, object?> { ["caso"] = what, ["recusada"] = view is null, ["motivo"] = error });
        }
        var noOrphan = _scene.GetChildCount() == children;
        _format13["peca_que_nao_pode_aparecer"] = new Dictionary<string, object?> { ["velocidades_recusadas"] = refusedSpeeds, ["de"] = 4, ["casos"] = reasons, ["sem_no_solto"] = noOrphan };
        Line13("peca que nao pode aparecer", refusedSpeeds == 4 && refusedPieces == cannot.Count && noOrphan,
            $"{refusedSpeeds} de 4 velocidades que nao servem recusadas; {refusedPieces} de {cannot.Count} pecas devolvidas nulas com motivo ({string.Join("; ", cannot.Select(c => c.What))}); "
            + (noOrphan ? "nenhum no criado" : "FICOU NO SOLTO"));

        // (f) a cópia da arma
        _copyPiece = sword;
        var swordShot = new PieceShot(0, anchor);
        _copy = ComposedPieceView.Fire(_scene, sword, swordShot, _duration, _space, _rig, out var why);
        if (_copy is null)
        {
            Line13("copia da arma", false, $"nao foi criada ({why}): a Transparency NAO foi conferida");
            return new Godot.Collections.Dictionary { ["ok"] = true, ["fotos"] = 0 };
        }
        _copy.Show(0);
        var (nodeOk, copyJson) = NodeAgainstState(_copy, sword, _space);
        var node = MeasurePiece(_copy, sword, _space);
        var (grip, tip) = _rig.BladeAxis(true)!.Value;
        var g = _copy.GlobalTransform;
        var (gripAt, tipAt) = (_space.FromWorld(g * grip), _space.FromWorld(g * tip));
        var wantGrip = anchor + new Vec3(1.5, 0, 0); // raio 1,5, altura 0, ângulo 0, pivô 0: o cabo fica no ponto da órbita
        var k = _rig.WeaponScale(true) ?? double.NaN;
        var meshLength = CompositionSpace.Wide(tip).DistanceTo(CompositionSpace.Wide(grip));
        var copyLength = tipAt.DistanceTo(gripAt);
        var lengthGap = Math.Abs(copyLength - k * meshLength) / Math.Max(k * meshLength, 1e-9);
        var up = copyLength > 0 ? (tipAt.Y - gripAt.Y) / copyLength : double.NaN;
        var hand = _rig.BladeWorld(true, false) is { } inHand ? (double)inHand.Grip.DistanceTo(inHand.Tip) : double.NaN;
        var columns = _rig.WeaponColumns(true);
        var plain = _copy.MaterialOverride is null && _copy.MaterialOverlay is null
            && Enumerable.Range(0, _copy.GetSurfaceOverrideMaterialCount()).All(i => _copy.GetSurfaceOverrideMaterial(i) is null);
        var copyOk = nodeOk && node.WeaponMesh == true && plain && gripAt.DistanceTo(wantGrip) <= PlaceTolerance && lengthGap <= ColumnTolerance && up >= 1 - ColumnTolerance
            && node.Transparency == 0 && _copy.Material == PieceMaterial.Own;
        copyJson["cabo"] = gripAt.ToArray();
        copyJson["cabo_esperado"] = wantGrip.ToArray();
        copyJson["k"] = Number(k);
        copyJson["colunas_do_no_da_arma"] = columns is { } c3 ? new[] { c3.X, c3.Y, c3.Z } : null;
        copyJson["comprimento_da_lamina_na_malha"] = meshLength;
        copyJson["comprimento_da_lamina_da_copia_m"] = copyLength;
        copyJson["comprimento_contra_k_vezes_a_malha_relativo"] = Number(lengthGap);
        copyJson["comprimento_da_lamina_da_arma_da_mao_m"] = Number(hand);
        copyJson["copia_sobre_a_arma_da_mao"] = Number(copyLength / hand);
        copyJson["lamina_no_mais_y_da_peca"] = Number(up);
        copyJson["sem_material_por_cima"] = plain;
        copyJson["ok"] = copyOk;
        _format13["copia_da_arma"] = copyJson;
        Line13("copia da arma: malha, lugar, quadro e tamanho", copyOk,
            $"{(node.WeaponMesh == true ? "a Mesh do no e o mesmo recurso da arma da mao" : "A MESH NAO E A DA ARMA DA MAO")}, {(plain ? "sem material por cima" : "COM MATERIAL POR CIMA")}, "
            + $"cabo a {R13(gripAt.DistanceTo(wantGrip))} m do ponto da orbita, lamina no +Y da peca (cosseno {R13(up)}), comprimento {R13(copyLength)} m = k {R13(k)} x a malha "
            + $"(diferenca relativa {R13(lengthGap)}); a arma da mao mede {R13(hand)} m (a copia e {R13(copyLength / hand)} x ela; medida, nao entra no veredito)");
        return new Godot.Collections.Dictionary { ["ok"] = true, ["fotos"] = PhotoPlan.Length };
    });

    /// <summary>Leva a cópia da arma ao instante da foto i e devolve o nome da foto (o roteiro espera e fotografa).</summary>
    public string Format13Pose(int index)
    {
        var (name, t, opacity) = PhotoPlan[index];
        if (_copy is null || !IsInstanceValid(_copy)) return name;
        _copy.Show(t);
        _photoNodes.Add(new Dictionary<string, object?>
        {
            ["foto"] = name, ["t"] = t, ["opacidade_da_curva"] = Number(opacity), ["visivel"] = _copy.Visible, ["transparencia_do_no"] = (double)_copy.Transparency,
            ["ok"] = double.IsNaN(opacity) ? !_copy.Visible : _copy.Visible && Math.Abs(1 - _copy.Transparency - opacity) <= NodeTolerance,
        });
        return name;
    }

    /// <summary>Guarda a foto i (nulo = o Godot não deu imagem: sem tela).</summary>
    public void Format13Photo(int index, Image? image)
    {
        if (image is null || image.IsEmpty()) return;
        image.Convert(Image.Format.Rgb8);
        _photos[PhotoPlan[index].Name] = (image.GetWidth(), image.GetHeight(), image.GetData());
    }

    /// <summary>Leva a cópia da arma para depois do fim: ela tem de sair da cena sozinha. O roteiro espera e chama <see cref="Format13Close"/>.</summary>
    public void Format13Finish()
    {
        if (_copy is not null && IsInstanceValid(_copy)) _copy.Show(_copy.End + 0.1);
    }

    /// <summary>
    /// Fecha o formato 1.3: (g) A TRANSPARENCY, pelas fotos: nos pixels que a cópia cobre com opacidade 1, quanto da
    /// diferença contra a cena sem a cópia sobra com opacidade 0,5 e com 0 (ver <see cref="PixelChange"/>,
    /// <see cref="MinFootprint"/>, <see cref="GoneAtMost"/>, <see cref="HalfFrom"/>); e o que a propriedade Transparency do
    /// nó tinha em cada foto. (h) NENHUM NÓ NO FIM. Devolve { ok, tudo_ok, linhas, texto } com o arquivo de resultado
    /// (formato "godot-formato-1-3", versão 1).
    /// </summary>
    public Godot.Collections.Dictionary Format13Close() => Guard(() =>
    {
        if (_copy is not null)
        {
            var nodesOk = _photoNodes.Count == PhotoPlan.Length && _photoNodes.All(n => n is Dictionary<string, object?> d && d["ok"] is true);
            var transparency = new Dictionary<string, object?>
            {
                ["no"] = _photoNodes, ["fotos"] = PhotoPlan.Where(p => _photos.ContainsKey(p.Name)).Select(p => $"formato_1_3_{p.Name}.png").ToArray(),
                ["pixel_muda_acima_de"] = PixelChange, ["minimo_de_pixels_cobertos"] = MinFootprint, ["some_ate"] = GoneAtMost, ["meio_de"] = HalfFrom, ["meio_ate"] = HalfTo,
            };
            _format13["transparency"] = transparency;
            var missing = PhotoPlan.Where(p => !_photos.ContainsKey(p.Name)).Select(p => p.Name).ToList();
            if (missing.Count > 0)
                Line13("Transparency na copia da arma", false, $"sem imagem de {string.Join(", ", missing)} (o Godot nao deu a tela: rode com janela, sem --headless); no no, a propriedade {(nodesOk ? "acompanha" : "NAO acompanha")} 1 - opacidade");
            else
            {
                var (none, full, half, zero) = (_photos["sem_a_copia"], _photos["opacidade_1"], _photos["opacidade_0_5"], _photos["opacidade_0"]);
                var sameSize = new[] { full, half, zero }.All(p => p.Width == none.Width && p.Height == none.Height && p.Rgb.Length == none.Rgb.Length);
                long covered = 0, sumFull = 0, sumHalf = 0, sumZero = 0, leftover = 0;
                if (sameSize)
                    for (var i = 0; i + 2 < none.Rgb.Length; i += 3)
                    {
                        int Gap(byte[] photo) => Math.Abs(photo[i] - none.Rgb[i]) + Math.Abs(photo[i + 1] - none.Rgb[i + 1]) + Math.Abs(photo[i + 2] - none.Rgb[i + 2]);
                        var (dFull, dZero) = (Gap(full.Rgb), Gap(zero.Rgb));
                        if (dZero > PixelChange) leftover++;
                        if (dFull <= PixelChange) continue;
                        covered++;
                        sumFull += dFull;
                        sumHalf += Gap(half.Rgb);
                        sumZero += dZero;
                    }
                var (leftHalf, leftZero) = (sumFull > 0 ? (double)sumHalf / sumFull : double.NaN, sumFull > 0 ? (double)sumZero / sumFull : double.NaN);
                var seen = sameSize && covered >= MinFootprint;
                var works = seen && leftZero <= GoneAtMost && leftHalf >= HalfFrom && leftHalf <= HalfTo;
                transparency["tela_px"] = new[] { none.Width, none.Height };
                transparency["pixels_cobertos_pela_copia"] = covered;
                transparency["sobra_com_opacidade_0_5"] = Number(leftHalf);
                transparency["sobra_com_opacidade_0"] = Number(leftZero);
                transparency["pixels_que_ainda_mudam_com_opacidade_0"] = leftover;
                transparency["funciona"] = works;
                Line13("Transparency na copia da arma", works && nodesOk,
                    !sameSize ? "as fotos sairam com tamanhos diferentes"
                    : !seen ? $"a copia cobre so {covered} pixels com opacidade 1 (minimo {MinFootprint}): nao apareceu na foto, nada a concluir"
                    : $"a copia cobre {covered} pixels; da diferenca contra a cena sem ela sobra {R13(leftHalf)} com opacidade 0,5 (esperado de {R13(HalfFrom)} a {R13(HalfTo)}) e {R13(leftZero)} com opacidade 0 "
                        + $"(esperado ate {R13(GoneAtMost)}); {leftover} pixels ainda mudam com opacidade 0; no no, a propriedade {(nodesOk ? "acompanha" : "NAO acompanha")} 1 - opacidade: "
                        + (works ? "a Transparency apaga a copia com o material proprio" : "A TRANSPARENCY NAO APAGA A COPIA COMO O CONTRATO SUPOE"));
            }
        }
        var left = CountEffectNodes();
        Line13("nos de efeito no fim", left == 0, $"{left}");
        var body = new Dictionary<string, object?>
        {
            ["formato"] = Format13Report, ["versao"] = ContractVersion, ["ok"] = _format13Ok,
            ["unidades"] = "m do jogo nos eixos da composição (+X frente do herói, +Y cima, +Z direita); caixa da malha no espaço da malha; cores de 0 a 1; t em s do clipe",
        };
        foreach (var (key, value) in _format13) body[key] = value;
        body["nos_de_efeito_no_fim"] = left;
        body["qualidade_dos_graficos"] = GraphicsSettings.Level.Name;
        body["versao_godot"] = Engine.GetVersionInfo()["string"].AsString();
        body["linhas"] = _format13Lines;
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["tudo_ok"] = _format13Ok, ["linhas"] = new Godot.Collections.Array<string>(_format13Lines),
            ["texto"] = JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }),
        };
    });

    /// <summary>
    /// A composição regravada como arquivo 1.3 de teste: versao_menor 3, a âncora "heroi_teste" (0,2 m acima do chão) e
    /// duas peças presas ao acerto (ou a 50% do clipe): "peca_teste", um anel do catálogo com o relógio "fracao_clipe",
    /// seguir, laço no ângulo e no giro, gradiente e todos os campos escritos; e "peca_arma_teste", a cópia da arma
    /// direita em "real_s", parada a 1,5 m na frente do herói, que apaga em 1 s (material omitido = "proprio").
    /// NÃO É EFEITO DE HABILIDADE NENHUMA: são valores de teste, nunca gravados no jogo nem na bancada.
    /// <paramref name="variant"/> escreve mal a peça do catálogo (um nome de <see cref="BadPieces"/>), ou "ancora_torta"
    /// (o deslocamento da âncora vira texto), "ancora_infinita" (o deslocamento com 1e400), "esconder_original_falso",
    /// "versao_mais_nova" (o mesmo arquivo com a versao_menor seguinte à que o leitor conhece), ou, do formato 1.4
    /// (versao_menor 4): "material_parametros" (o anel com borda { valor }, miolo número direto e ponta { valor }),
    /// "mp_proprio" (a cópia da arma com material_parametros: não vale, sai com aviso e a peça fica), "mp_sombra" (o anel
    /// de sombra com borda e miolo: o miolo não vale, sai com aviso e a peça fica com a borda) e as formas mal escritas
    /// "mp_..." de <see cref="BadPieces"/>.
    /// </summary>
    private static string Derive13(string text, string variant = "")
    {
        static JsonObject Val(JsonNode? v) => new() { ["valor"] = v, ["origem"] = "teste" };
        static JsonObject Curve(bool repeat, params JsonArray[] keys)
        {
            var curve = new JsonObject { ["chaves"] = new JsonArray(keys) };
            if (repeat) curve["repetir"] = true;
            return Val(curve);
        }
        var c = JsonNode.Parse(text)!.AsObject();
        c["versao_menor"] = variant == "versao_mais_nova" ? NewerMinor : variant == "material_parametros" || variant.StartsWith("mp_", StringComparison.Ordinal) ? 4 : 3;
        c["ancoras"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "heroi_teste", ["tipo"] = "heroi",
            ["deslocamento"] = variant == "ancora_torta" ? "no peito" : variant == "ancora_infinita" ? new JsonArray(0, Huge, 0) : new JsonArray(0, 0.2, 0),
        });
        var hit = c["eventos"]?.AsArray().FirstOrDefault(e => (string?)e!["tipo"] == "acerto");
        JsonObject When() => hit is null ? new JsonObject { ["em"] = Val(0.5) } : new JsonObject { ["evento"] = (string?)hit["id"], ["atraso_s"] = Val(0) };
        var ring = new JsonObject
        {
            ["id"] = "peca_teste", ["bloco"] = "peca", ["ligado"] = true, ["no_jogo_hoje"] = false,
            ["fonte"] = new JsonObject { ["catalogo"] = "anel", ["parametros"] = new JsonObject { ["raio"] = Val(0.6), ["largura"] = Val(0.12) } },
            ["quando"] = When(), ["duracao"] = Val(0.6), ["tempo"] = "fracao_clipe",
            ["onde"] = new JsonObject { ["ancora"] = "heroi_teste", ["seguir"] = Val(true) },
            ["raio"] = Curve(false, new JsonArray(0, 0.2), new JsonArray(0.6, 0.9)),
            ["altura"] = Curve(false, new JsonArray(0, 0.7)),
            ["angulo"] = Curve(true, new JsonArray(0, 0), new JsonArray(0.2, 360)),
            ["base"] = Val(new JsonArray(90, 0, 0)), ["eixo_do_giro"] = Val("y"),
            ["giro"] = Curve(true, new JsonArray(0, 0), new JsonArray(0.1, 360)),
            ["escala"] = Curve(false, new JsonArray(0, 0.5, "sai_cubica"), new JsonArray(0.6, 1.5)),
            ["opacidade"] = Curve(false, new JsonArray(0, 1), new JsonArray(0.6, 0)),
            ["material"] = Val("brilho"),
            ["cor"] = Curve(false, new JsonArray(0, "#ffffff"), new JsonArray(0.3, "#ffb040", "sai_cubica"), new JsonArray(0.6, "#ff4010")),
            ["forca"] = Curve(false, new JsonArray(0, 2)),
            ["revelar"] = Curve(false, new JsonArray(0, 2)),
        };
        JsonObject Inner(string key) => ring[key]!["valor"]!.AsObject();
        switch (variant)
        {
            case "sem_duracao": ring.Remove("duracao"); break;
            case "duracao_texto": ring["duracao"] = Val("meio segundo"); break;
            case "duracao_zero": ring["duracao"] = Val(0); break;
            case "fonte_texto": ring["fonte"] = "anel"; break;
            case "fonte_dupla": ring["fonte"]!["arma"] = "direita"; break;
            case "catalogo_desconhecido": ring["fonte"]!["catalogo"] = "estrela"; break;
            case "parametro_desconhecido": ring["fonte"]!["parametros"]!["graus"] = Val(90); break;
            case "parametro_texto": ring["fonte"]!["parametros"]!["raio"] = Val("largo"); break;
            case "proprio_no_catalogo": ring["material"] = Val("proprio"); break;
            case "material_desconhecido": ring["material"] = Val("vidro"); break;
            case "relogio_desconhecido": ring["tempo"] = "quadros"; break;
            case "relogio_da_curva": Inner("giro")["tempo"] = "real_s"; break;
            case "laco_sem_periodo": ring["giro"] = Curve(true, new JsonArray(0, 90)); break;
            case "repetir_texto": Inner("giro")["repetir"] = "sim"; break;
            case "forma_desconhecida": ring["escala"] = Curve(false, new JsonArray(0, 0.5, "entra_cubica"), new JsonArray(0.6, 1.5)); break;
            case "chaves_texto": Inner("raio")["chaves"] = "0"; break;
            case "chaves_fora_de_ordem": ring["raio"] = Curve(false, new JsonArray(0.6, 0.9), new JsonArray(0, 0.2)); break;
            case "cor_errada": ring["cor"] = Curve(false, new JsonArray(0, "#12")); break;
            case "eixo_desconhecido": ring["eixo_do_giro"] = Val("w"); break;
            case "base_curta": ring["base"] = Val(new JsonArray(90, 0)); break;
            case "sem_quando": ring.Remove("quando"); break;
            case "onde_sem_ancora": ring["onde"] = new JsonObject { ["contato"] = "direita" }; break;
            case "esconder_original": ring["esconder_original"] = Val(true); break;
            case "em_infinito": ring["quando"] = new JsonObject { ["em"] = Val(Huge) }; break;
            case "atraso_infinito": ring["quando"] = new JsonObject { ["evento"] = (string?)hit?["id"] ?? "acerto", ["atraso_s"] = Val(Huge) }; break;
            case "duracao_infinita": ring["duracao"] = Val(Huge); break;
            case "pivo_infinito": ring["fonte"] = new JsonObject { ["arma"] = "direita", ["pivo"] = Val(Huge) }; break;
            case "base_infinita": ring["base"] = Val(new JsonArray(90, Huge, 0)); break;
            case "parametro_infinito": ring["fonte"]!["parametros"]!["raio"] = Val(Huge); break;
            case "chave_tempo_infinito": ring["raio"] = Curve(false, new JsonArray(0, 0.2), new JsonArray(Huge, 0.9)); break;
            case "chave_valor_infinito": ring["raio"] = Curve(false, new JsonArray(0, Huge)); break;
            case "cor_tempo_infinito": ring["cor"] = Curve(false, new JsonArray(0, "#ffffff"), new JsonArray(Huge, "#ff4010")); break;
            case "esconder_original_falso": ring["esconder_original"] = Val(false); break;
            case "material_parametros": ring["material_parametros"] = new JsonObject { ["borda"] = Val(MpEdge), ["miolo"] = MpCore, ["ponta"] = Val(MpTip) }; break;
            case "mp_sombra":
                ring["material"] = Val("sombra");
                ring["material_parametros"] = new JsonObject { ["borda"] = Val(MpEdge), ["miolo"] = Val(MpCore) };
                break;
            case "mp_nao_objeto": ring["material_parametros"] = "macio"; break;
            case "mp_chave_desconhecida": ring["material_parametros"] = new JsonObject { ["borda"] = Val(MpEdge), ["brilho"] = Val(0.5) }; break;
            case "mp_borda_negativa": ring["material_parametros"] = new JsonObject { ["borda"] = Val(-0.1) }; break;
            case "mp_miolo_acima_de_1": ring["material_parametros"] = new JsonObject { ["miolo"] = 1.5 }; break;
            case "mp_ponta_texto": ring["material_parametros"] = new JsonObject { ["ponta"] = Val("acesa") }; break;
            case "mp_borda_infinita": ring["material_parametros"] = new JsonObject { ["borda"] = Val(Huge) }; break;
        }
        var trilhas = c["trilhas"]!.AsArray();
        trilhas.Add(ring);
        trilhas.Add(new JsonObject
        {
            ["id"] = "peca_arma_teste", ["bloco"] = "peca", ["ligado"] = true, ["no_jogo_hoje"] = false,
            ["fonte"] = new JsonObject { ["arma"] = "direita", ["pivo"] = Val(0) },
            ["quando"] = new JsonObject { ["em"] = Val(0) }, ["duracao"] = Val(1), ["tempo"] = "real_s",
            ["onde"] = new JsonObject { ["ancora"] = "heroi_teste" },
            ["raio"] = Curve(false, new JsonArray(0, 1.5)),
            ["opacidade"] = Curve(false, new JsonArray(0, 1), new JsonArray(1, 0)),
        });
        if (variant == "mp_proprio") trilhas[^1]!["material_parametros"] = new JsonObject { ["borda"] = Val(MpEdge) };
        return c.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }).Replace('"' + Huge + '"', "1e400");
    }

    // ---- 7. o efeito FEITO À MÃO medido no nó (F2-E4): a Estocada do WeaponStrikeVfx como prova de ferramenta ------------------

    private const string ByHandReport = "godot-medido-a-mao";
    private const double ByHandReach = 2.0;   // m: o contrato da F2-E4 vale para o alvo a 2,0 m, 1× e gráficos no Alto
    private const int ByHandSkill = 902;      // a habilidade da composição de prova (só para avisar se o pedido for de outra)

    private enum HandKind { Piece, Light, Sparks }

    /// <summary>
    /// Uma posição do ramo Thrust do WeaponStrikeVfx.Play, pela ordem de AddChild, com o id da composição de prova e o
    /// que o inventário do contrato diz que está lá (malha e material pelas fábricas guardadas do Vfx: o mesmo recurso).
    /// </summary>
    private sealed record HandSlot(string Id, string? XrayId, HandKind Kind, string MeshName, Func<Mesh>? Mesh, string MaterialName, Func<Material>? Material, Func<Material>? XrayMaterial);

    private static readonly HandSlot[] HandSlots =
    [
        new("lanca", "lanca_xray", HandKind.Piece, "Lance(1,2; 0,42)", () => Vfx.Lance(1.2f, 0.42f), "Glow(0,4; 0,5; 0,9)", () => Vfx.Glow(0.4f, 0.5f, 0.9f), () => Vfx.Glow(0.4f, 0.5f, 0.9f, onTop: true)),
        new("pulso", "pulso_xray", HandKind.Piece, "Ring(0,26; 0,09; 32)", () => Vfx.Ring(0.26f, 0.09f, 32), "Glow(0,8; 0,6; 0)", () => Vfx.Glow(0.8f, 0.6f, 0f), () => Vfx.Glow(0.8f, 0.6f, 0f, onTop: true)),
        new("sulco_escuro", null, HandKind.Piece, "GroundStreak(1,25; 0,34)", () => Vfx.GroundStreak(1.25f, 0.34f), "Dark((0,06; 0,05; 0,04; 0,55); 0,6)", () => Vfx.Dark(new Color(0.06f, 0.05f, 0.04f, 0.55f), 0.6f), null),
        new("sulco_luz", null, HandKind.Piece, "GroundStreak(1,25; 0,12)", () => Vfx.GroundStreak(1.25f, 0.12f), "Glow(0,7; 0,6; 0)", () => Vfx.Glow(0.7f, 0.6f), null),
        new("marca", "marca_xray", HandKind.Piece, "Ring(0,22; 0,06; 32)", () => Vfx.Ring(0.22f, 0.06f, 32), "Glow(0,8; 0,8; 0)", () => Vfx.Glow(0.8f, 0.8f, 0f), () => Vfx.Glow(0.8f, 0.8f, 0f, onTop: true)),
        new("halo", null, HandKind.Piece, "Sphere(0,15)", () => Vfx.Sphere(0.15f), "Glow(0; 0,6; 0)", () => Vfx.Glow(0f, 0.6f), null),
        new("clarao", null, HandKind.Light, "", null, "", null, null),
        new("faiscas", null, HandKind.Sparks, "Streak", () => Vfx.Streak, "Glow(0; 0,8; 0)", () => Vfx.Glow(0f, 0.8f), null),
    ];

    /// <summary>O que o modo "a mão" NÃO lê (vai na raiz do medido, em <c>nao_lido</c>).</summary>
    private static readonly string[] ByHandNotRead =
    [
        "faiscas: a posição, a cor e o tamanho de cada partícula em voo (o CpuParticles3D sorteia por conta própria e o relógio do nó fica parado durante a medida); só a configuração, uma vez, em \"faiscas\"; nas fotos as faíscas não aparecem",
        "rastro_dir: o rastro da lâmina nasce no Game (Game.Skills.cs), não no WeaponStrikeVfx; a prova dele é a da #219; nas fotos não há rastro",
        "o desenho na tela: o que o shader faz com edge_soft, core_white, tip_boost e front_soft (só os parâmetros do material são lidos)",
        "a ordem de desenho entre as peças, fora o SortingOffset de cada nó (ordem_de_desenho)",
        "antes do acerto e depois da vida do efeito o nó não existe no jogo: aqui a raiz fica escondida e as peças saem só com visivel: false",
    ];

    private VfxNode? _hand;
    private Node.ProcessModeEnum _handMode;
    private GraphicsQuality _handQualityBefore;
    private bool _handQualitySet;
    private readonly List<(string Id, MeshInstance3D Node)> _handPieces = new();
    private OmniLight3D? _handLight;
    private double _handLife, _handHit, _handAgeBeforeClock = double.NaN;
    private string _handHitFrom = "";
    private bool _handOk = true;
    private readonly List<string> _handLines = new();
    private readonly List<object?> _handMap = new();
    private readonly List<Dictionary<string, object?>> _handFrames = new();
    private readonly Dictionary<string, object?> _handEffect = new();
    private Dictionary<string, object?> _handSparks = new();
    private Dictionary<string, object?> _handComposed = new();
    private readonly Dictionary<ulong, Dictionary<string, object?>> _meshJson = new();
    private readonly Dictionary<(ulong Shader, string Name), double?> _shaderDefaults = new();

    private void HandLine(string what, bool ok, string detail)
    {
        _handOk &= ok;
        _handLines.Add($"{what}: {detail}: {(ok ? "ok" : "FALHA")}");
    }

    private static double[] Xyz(Vector3 v) => [v.X, v.Y, v.Z];

    private static double[] Rgba(Color c) => [c.R, c.G, c.B, c.A];

    private double[][] Columns(Basis b) => [_space.DirectionFromWorld(b.X).ToArray(), _space.DirectionFromWorld(b.Y).ToArray(), _space.DirectionFromWorld(b.Z).ToArray()];

    /// <summary>A malha como ela é: a classe, a caixa (posição e tamanho, nos eixos da própria malha, sem a escala do nó) e quantos vértices tem.</summary>
    private Dictionary<string, object?> MeshJson(Mesh? mesh)
    {
        if (mesh is null) return new() { ["classe"] = null };
        if (_meshJson.TryGetValue(mesh.GetInstanceId(), out var known)) return known;
        var box = mesh.GetAabb();
        var vertices = 0;
        for (var s = 0; s < mesh.GetSurfaceCount(); s++)
            vertices += mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
        return _meshJson[mesh.GetInstanceId()] = new() { ["classe"] = mesh.GetClass(), ["aabb"] = new[] { Xyz(box.Position), Xyz(box.Size) }, ["vertices"] = vertices };
    }

    /// <summary>O material como ele é: o shader (o nome do arquivo) e os parâmetros que ele guarda (float32); "cor" só no vfx_sombra.</summary>
    private static Dictionary<string, object?> MaterialJson(Material? material)
    {
        if (material is not ShaderMaterial { Shader: { } shader } m) return new() { ["shader"] = null, ["classe"] = material?.GetClass() };
        var name = System.IO.Path.GetFileNameWithoutExtension(shader.ResourcePath);
        double? F(string p) => m.GetShaderParameter(p) is { VariantType: Variant.Type.Float } v ? v.AsDouble() : null;
        var d = new Dictionary<string, object?>
        {
            ["shader"] = name,
            ["nome"] = name switch { "vfx_brilho" => "brilho", "vfx_brilho_frente" => "brilho_frente", "vfx_sombra" => "sombra", _ => null },
            ["edge_soft"] = F("edge_soft"), ["core_white"] = F("core_white"), ["tip_boost"] = F("tip_boost"),
        };
        if (m.GetShaderParameter("color") is { VariantType: Variant.Type.Color } color) d["cor"] = Rgba(color.AsColor());
        return d;
    }

    /// <summary>
    /// O material de uma peça COMPOSTA como o nó o tem (F2-E5): o <see cref="MaterialJson"/> do MaterialOverride que o
    /// adaptador pôs, na mesma forma do medido do efeito feito à mão ({ shader, nome, edge_soft, core_white, tip_boost,
    /// cor? }). Com o material "proprio" não há material por cima: shader nulo e nome "proprio".
    /// </summary>
    private static Dictionary<string, object?> PieceMaterialJson(ComposedPieceView view)
    {
        var d = MaterialJson(view.MaterialOverride);
        if (view.Material == PieceMaterial.Own && view.MaterialOverride is null) d["nome"] = "proprio";
        return d;
    }

    /// <summary>
    /// O valor que o shader declara para um parâmetro por instância que o nó não definiu (lido do texto do shader:
    /// <c>instance uniform float nome = valor;</c>); nulo se o shader não o declara assim.
    /// </summary>
    private double? ShaderDefault(ShaderMaterial? material, string name)
    {
        if (material?.Shader is not { } shader) return null;
        var key = (shader.GetInstanceId(), name);
        if (_shaderDefaults.TryGetValue(key, out var known)) return known;
        var found = System.Text.RegularExpressions.Regex.Match(shader.Code, @"instance\s+uniform\s+float\s+" + name + @"\s*=\s*([-+0-9.eE]+)\s*;");
        return _shaderDefaults[key] = found.Success && double.TryParse(found.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) ? x : null;
    }

    /// <summary>
    /// O que o NÓ de uma peça do efeito feito à mão tem agora, nos eixos da composição. <c>visivel</c> é
    /// IsVisibleInTree (o filho "Xray" some com o pai); <c>origem</c> e <c>colunas</c> são o GlobalTransform (o filho
    /// "Xray" já vem com a escala do pai); <c>tint</c>, <c>fade</c> e <c>revelar</c> são os parâmetros por instância
    /// lidos de volta (GetInstanceShaderParameter). Onde o efeito não define o parâmetro (o "reveal" do pulso, da marca
    /// e do halo) vale o padrão que o shader declara: o motor devolve esse padrão depois de ligar a peça ao material e,
    /// enquanto não devolve nada, o ajudante o lê do texto do shader e põe o nome em <c>lido_do_texto_do_shader</c>.
    /// No vfx_sombra (sem tint por instância) o <c>tint</c> é a cor do material, e <c>tint_vem_de</c> diz isso.
    /// <c>alfa_efetivo</c> = tint.a × fade (o que o shader multiplica).
    /// </summary>
    private Dictionary<string, object?> HandPiece(MeshInstance3D node)
    {
        var g = node.GlobalTransform;
        var material = node.MaterialOverride as ShaderMaterial;
        var fromShader = new List<string>();
        double? Instance(string name)
        {
            if (node.GetInstanceShaderParameter(name) is { VariantType: Variant.Type.Float } v) return v.AsSingle();
            if (ShaderDefault(material, name) is not { } standard) return null;
            fromShader.Add(name == "reveal" ? "revelar" : name);
            return standard;
        }
        double[]? tint = null;
        var tintFrom = "nenhum";
        if (node.GetInstanceShaderParameter("tint") is { VariantType: Variant.Type.Color } own) (tint, tintFrom) = (Rgba(own.AsColor()), "instancia");
        else if (material?.GetShaderParameter("color") is { VariantType: Variant.Type.Color } shared) (tint, tintFrom) = (Rgba(shared.AsColor()), "material (o vfx_sombra nao tem tint por instancia)");
        var (fade, reveal) = (Instance("fade"), Instance("reveal"));
        var entry = new Dictionary<string, object?>
        {
            ["visivel"] = node.IsVisibleInTree(),
            ["origem"] = _space.FromWorld(g.Origin).ToArray(),
            ["colunas"] = Columns(g.Basis),
            ["tint"] = tint, ["fade"] = fade,
            ["alfa_efetivo"] = tint is not null && fade is { } f ? tint[3] * f : null,
            ["revelar"] = reveal,
            ["material"] = MaterialJson(node.MaterialOverride),
            ["malha"] = MeshJson(node.Mesh),
            ["tint_vem_de"] = tintFrom,
            ["ordem_de_desenho"] = (double)node.SortingOffset,
        };
        if (fromShader.Count > 0) entry["lido_do_texto_do_shader"] = fromShader;
        return entry;
    }

    /// <summary>
    /// Confere uma posição da raiz contra o inventário: o tipo do nó, a malha e o material (o mesmo recurso das fábricas
    /// guardadas do Vfx) e o filho "Xray". Devolve o que ACHOU, com os problemas escritos; não adivinha nada.
    /// O raio-x da lança é a exceção prevista no contrato: a malha dele pode ser a da lança ou outra lança mais curta
    /// (o arredondamento de Vfx.XrayPiece); aí vale a forma (mesmos vértices, mesma seção), e o comprimento fica anotado.
    /// </summary>
    private (bool Ok, Dictionary<string, object?> Found) CheckSlot(int index, HandSlot slot, Node? child)
    {
        var problems = new List<string>();
        var expected = slot.Kind switch
        {
            HandKind.Light => "OmniLight3D",
            HandKind.Sparks => $"CpuParticles3D com a malha {slot.MeshName} e o material {slot.MaterialName}",
            _ => $"MeshInstance3D com a malha {slot.MeshName} e o material {slot.MaterialName}" + (slot.XrayId is null ? ", sem filho" : ", com um filho \"Xray\" de brilho_frente"),
        };
        var found = new Dictionary<string, object?> { ["posicao"] = index, ["id"] = slot.Id, ["esperado"] = expected };
        if (child is null)
        {
            found["tipo"] = null;
            problems.Add("não há nó nesta posição");
        }
        else
        {
            found["tipo"] = child.GetClass();
            found["nome"] = child.Name.ToString();
            found["filhos"] = child.GetChildren().Select(c => $"{c.Name} ({c.GetClass()})").ToArray();
        }
        static bool Same(GodotObject? a, GodotObject? b) => a is not null && b is not null && a.GetInstanceId() == b.GetInstanceId();
        switch (slot.Kind)
        {
            case HandKind.Light when child is OmniLight3D light:
                found["alcance"] = (double)light.OmniRange;
                found["cor"] = new[] { (double)light.LightColor.R, light.LightColor.G, light.LightColor.B };
                break;
            case HandKind.Sparks when child is CpuParticles3D sparks:
                found["malha"] = MeshJson(sparks.Mesh);
                found["material"] = MaterialJson(sparks.MaterialOverride);
                if (!Same(sparks.Mesh, slot.Mesh!())) problems.Add($"a malha das partículas não é o recurso {slot.MeshName} do Vfx");
                if (!Same(sparks.MaterialOverride, slot.Material!())) problems.Add($"o material das partículas não é o recurso {slot.MaterialName} do Vfx");
                break;
            case HandKind.Piece when child is MeshInstance3D piece:
                found["malha"] = MeshJson(piece.Mesh);
                found["material"] = MaterialJson(piece.MaterialOverride);
                found["ordem_de_desenho"] = (double)piece.SortingOffset;
                if (!Same(piece.Mesh, slot.Mesh!())) problems.Add($"a malha não é o recurso {slot.MeshName} do Vfx");
                if (!Same(piece.MaterialOverride, slot.Material!())) problems.Add($"o material não é o recurso {slot.MaterialName} do Vfx");
                if (slot.XrayId is null)
                {
                    if (piece.GetChildCount() != 0) problems.Add("não esperava filho nesta peça");
                    break;
                }
                if (piece.GetChildCount() != 1 || piece.GetChild(0) is not MeshInstance3D xray || xray.Name != "Xray")
                {
                    problems.Add("esperava um único filho MeshInstance3D chamado \"Xray\"");
                    break;
                }
                var sameMesh = Same(xray.Mesh, piece.Mesh);
                found["xray"] = new Dictionary<string, object?>
                {
                    ["id"] = slot.XrayId, ["tipo"] = xray.GetClass(), ["malha"] = MeshJson(xray.Mesh), ["material"] = MaterialJson(xray.MaterialOverride),
                    ["posicao_no_pai"] = Xyz(xray.Position), ["mesma_malha_do_pai"] = sameMesh,
                };
                if (!Same(xray.MaterialOverride, slot.XrayMaterial!())) problems.Add($"o material do \"Xray\" não é o {slot.MaterialName} de brilho_frente do Vfx");
                if (sameMesh) break;
                if (slot.Id != "lanca")
                {
                    problems.Add("a malha do \"Xray\" não é a mesma do pai");
                    break;
                }
                // a lança: outra lança, mais curta, com a mesma seção (mesmos vértices, mesma altura e largura da caixa)
                var (a, b) = (piece.Mesh, xray.Mesh);
                var alike = a is not null && b is not null && Equals(MeshJson(a)["vertices"], MeshJson(b)["vertices"])
                    && Math.Abs(a.GetAabb().Size.Y - b.GetAabb().Size.Y) <= 1e-6 && Math.Abs(a.GetAabb().Size.Z - b.GetAabb().Size.Z) <= 1e-6;
                if (!alike) problems.Add("a malha do \"Xray\" da lança não é uma lança com a mesma seção da lança");
                break;
            default:
                if (child is not null) problems.Add($"o tipo do nó não é o esperado ({expected})");
                break;
        }
        found["ok"] = problems.Count == 0;
        if (problems.Count > 0) found["problemas"] = problems;
        return (problems.Count == 0, found);
    }

    /// <summary>As raízes de efeito do jogo (VfxNode) vivas na árvore inteira; as que já estão na fila para sair não contam.</summary>
    private int CountVfxRoots()
    {
        var count = 0;
        void Walk(Node n)
        {
            if (n is VfxNode && !n.IsQueuedForDeletion()) count++;
            foreach (var child in n.GetChildren()) Walk(child);
        }
        Walk(GetTree().Root);
        return count;
    }

    private Dictionary<string, object?> HandHeader(bool ok) => new()
    {
        ["formato"] = ByHandReport, ["versao"] = ContractVersion, ["ok"] = ok,
        ["estilo"] = WeaponStrikeVfx.Lunge.Name, ["alcance_m"] = ByHandReach, ["qualidade"] = GraphicsSettings.Level.Name,
        ["velocidade_do_golpe"] = _speed, ["composicao"] = _c.Name, ["composicao_sha256"] = _sha,
    };

    private static string HandText(Dictionary<string, object?> body) =>
        JsonSerializer.Serialize(body, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    private void RestoreQuality()
    {
        if (_handQualitySet) GraphicsSettings.Quality = _handQualityBefore;
        _handQualitySet = false;
    }

    /// <summary>
    /// O MODO "A MÃO" (F2-E4), depois do <see cref="Prepare"/> (o herói, as armas, a câmera e o alvo do pedido): põe os
    /// gráficos no Alto (a opção é só da memória deste processo: nada é gravado, e ela volta no <see cref="AMaoClose"/>),
    /// chama o efeito REAL do jogo, <c>WeaponStrikeVfx.Play(pai, pés, frente, alvo, WeaponStrikeVfx.Lunge, view: null)</c>,
    /// com os pés na origem dos eixos da composição, a frente em +X e o alvo a 2,0 m, e tira o relógio do nó
    /// (ProcessMode = Disabled): daí em diante só o <see cref="AMaoFrame"/> anda o tempo, chamando o Tick da raiz.
    /// Mapeia os filhos da raiz pela ordem de AddChild (0 lança, 1 pulso, 2 sulco escuro, 3 sulco de luz, 4 marca,
    /// 5 halo, 6 luz, 7 faíscas) e CONFERE o tipo, a malha e o material de cada posição. Se não bater, devolve
    /// { ok: false, erro: "mapeamento", texto, linhas } com o que achou em cada posição, e não mede nada.
    /// Não cria efeito, não muda o WeaponStrikeVfx e não faz conta: lê o que os nós têm.
    /// </summary>
    public Godot.Collections.Dictionary AMao() => Guard(() =>
    {
        try { return StartByHand(); }
        catch
        {
            RestoreQuality();
            throw;
        }
    });

    private Godot.Collections.Dictionary StartByHand()
    {
        if (_scene is null) throw new InvalidOperationException("a mão: o pedido não foi preparado (Prepare vem antes)");
        if (_hand is not null) throw new InvalidOperationException("a mão: o efeito já foi chamado");
        (_handQualityBefore, _handQualitySet) = (GraphicsSettings.Quality, true);
        GraphicsSettings.Quality = GraphicsQuality.High;
        HandLine("a mao, graficos", GraphicsSettings.Quality == GraphicsQuality.High && Vfx.Lights,
            $"{GraphicsSettings.Level.Name} (antes: {GraphicsSettings.Levels[(int)_handQualityBefore].Name}), luz de clarao {(Vfx.Lights ? "ligada" : "desligada")}");
        _lightsBefore = CountLights();
        var rootsBefore = CountVfxRoots();

        // o efeito real, como o Game o chama no acerto (Game.Skills.cs): pés, frente e alvo no mundo, em float32
        var feet = _space.ToWorld(Vec3.Zero);
        var forward = _space.DirectionToWorld(new Vec3(1, 0, 0));
        var target = feet + forward * (float)ByHandReach;
        var style = WeaponStrikeVfx.Lunge;
        var root = _hand = WeaponStrikeVfx.Play(_scene, feet, forward, target, style, view: null);
        _handMode = root.ProcessMode;
        root.ProcessMode = ProcessModeEnum.Disabled; // sem relógio: nem a raiz conta a idade, nem as partículas andam
        _handLife = root.Life;
        _handAgeBeforeClock = root.Age;
        var impact = _c.Impact;
        _handHit = (impact ?? AnimationRules.ImpactFractionOf(_c.GameName)) * _duration;
        _handHitFrom = impact is null ? "a regra do nome do clipe (AnimationRules.ImpactFractionOf): a composicao nao tem o evento de acerto" : "o evento de acerto da composicao";

        // o mapa nó → id, conferido
        var children = root.GetChildren();
        var mapped = root.Tick is not null;
        for (var i = 0; i < Math.Max(HandSlots.Length, children.Count); i++)
        {
            if (i >= HandSlots.Length)
            {
                mapped = false;
                _handMap.Add(new Dictionary<string, object?>
                {
                    ["posicao"] = i, ["id"] = null, ["esperado"] = "nada: o inventário tem 8 posições", ["tipo"] = children[i].GetClass(), ["nome"] = children[i].Name.ToString(), ["ok"] = false,
                });
                continue;
            }
            var (ok, found) = CheckSlot(i, HandSlots[i], i < children.Count ? children[i] : null);
            mapped &= ok;
            _handMap.Add(found);
        }
        var reach = new Vector2(target.X - feet.X, target.Z - feet.Z).Length(); // a mesma expressão do Play, só para o registro
        _handEffect["raiz"] = root.Name.ToString();
        _handEffect["vida_s"] = _handLife;
        _handEffect["tem_tick"] = root.Tick is not null;
        _handEffect["filhos_da_raiz"] = children.Count;
        _handEffect["origem"] = _space.FromWorld(root.GlobalTransform.Origin).ToArray();
        _handEffect["colunas"] = Columns(root.GlobalTransform.Basis);
        _handEffect["pes_no_mundo"] = Xyz(feet);
        _handEffect["frente_no_mundo"] = Xyz(forward);
        _handEffect["alvo_no_mundo"] = Xyz(target);
        _handEffect["alcance_float32"] = (double)reach;
        _handEffect["idade_com_o_relogio_parado_s"] = Number(_handAgeBeforeClock);
        _handEffect["estilo"] = new Dictionary<string, object?>
        {
            ["nome"] = style.Name, ["forma"] = style.Form.ToString(), ["cor"] = Rgba(style.Color), ["raio"] = (double)style.Radius, ["largura"] = (double)style.Width,
            ["correr_s"] = style.Sweep, ["segurar_s"] = style.Hold, ["sumir_s"] = style.Out, ["faiscas"] = style.Sparks, ["pulsos"] = style.Pulses, ["altura"] = (double)style.Height,
        };
        _handEffect["raizes_de_efeito_antes"] = rootsBefore;
        var good = _handMap.Count(m => m is Dictionary<string, object?> d && d["ok"] is true);
        if (!mapped)
        {
            HandLine("a mao, mapeamento", false, $"{children.Count} filhos na raiz, {good} de {HandSlots.Length} posicoes como no inventario, Tick {(root.Tick is null ? "AUSENTE" : "presente")}");
            var body = HandHeader(false);
            body["erro"] = "mapeamento";
            body["efeito"] = _handEffect;
            body["posicoes"] = _handMap;
            body["linhas"] = _handLines;
            RestoreQuality();
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "mapeamento", ["texto"] = HandText(body), ["linhas"] = new Godot.Collections.Array<string>(_handLines) };
        }

        for (var i = 0; i < HandSlots.Length; i++)
        {
            var slot = HandSlots[i];
            switch (children[i])
            {
                case MeshInstance3D piece when slot.Kind == HandKind.Piece:
                    _handPieces.Add((slot.Id, piece));
                    if (slot.XrayId is not null) _handPieces.Add((slot.XrayId, (MeshInstance3D)piece.GetChild(0)));
                    break;
                case OmniLight3D light:
                    _handLight = light;
                    break;
                case CpuParticles3D sparks:
                    _handSparks = SparksJson(sparks);
                    break;
            }
        }
        var lanceLength = (double)(_handPieces.First(p => p.Id == "lanca_xray").Node.Mesh?.GetAabb().Size.X ?? float.NaN);
        _handEffect["raio_x_da_lanca_comprimento_m"] = Number(lanceLength);
        HandLine("a mao, mapeamento", true,
            $"{children.Count} filhos na raiz, as {HandSlots.Length} posicoes como no inventario, {_handPieces.Count} pecas com id; raio-x da lanca com {R13(lanceLength)} m (alcance em float32: {R13(reach)} m)");

        // quando o pulso aparece: o Visible do nó muda de falso para verdadeiro num instante do Tick; acha-se por bisseção
        // (é medida do nó, não conta: aqui ninguém sabe a fórmula). No fim o nó volta ao primeiro quadro.
        var tick = root.Tick!;
        var ring = _handPieces.First(p => p.Id == "pulso").Node;
        double? pulse = null;
        tick(root, 0);
        if (ring.Visible) pulse = 0;
        else
        {
            var (lo, hi) = (0.0, Math.BitDecrement(_handLife));
            tick(root, hi);
            if (ring.Visible)
            {
                for (var i = 0; i < 60; i++)
                {
                    var mid = (lo + hi) / 2;
                    tick(root, mid);
                    if (ring.Visible) hi = mid;
                    else lo = mid;
                }
                pulse = hi;
            }
        }
        tick(root, 0);
        _handEffect["pulso_visivel_a_partir_de_s"] = pulse;

        // o que a composição do pedido tem a ver com isto (só avisos: o medido usa os 12 ids do contrato)
        if (_c.Skill != ByHandSkill) _warnings.Add($"a mão: a composição do pedido é da habilidade {_c.Skill?.ToString() ?? "nenhuma"}, e este modo mede a Estocada ({ByHandSkill})");
        if (_speed != 1) _warnings.Add($"a mão: o pedido pede o golpe a {R13(_speed)}×; o contrato da F2-E4 vale para 1× (aqui t_real = (s − acerto) ÷ velocidade)");
        if (_c.Target is not { On: true } aim || aim.Distance != ByHandReach || aim.Lateral != 0)
            _warnings.Add($"a mão: o alvo da composição não está ligado a {R13(ByHandReach)} m com lateral 0; o efeito feito à mão foi chamado com o alvo a {R13(ByHandReach)} m à frente");
        var ids = _c.Pieces.Select(p => p.Id).Concat(_c.Flashes.Select(f => f.Id)).Concat(_c.Bursts.Select(b => b.Id)).Concat(_c.Trails.Select(t => t.Id)).ToHashSet();
        var missing = HandSlots.SelectMany(s => s.XrayId is null ? new[] { s.Id } : new[] { s.Id, s.XrayId }).Append("rastro_dir").Where(id => !ids.Contains(id)).ToList();
        if (missing.Count > 0) _warnings.Add($"a mão: a composição do pedido não tem (ligado e lido) o id {string.Join(", ", missing)}");

        // a malha que o lado composto usa em cada peça do catálogo (a mesma função do adaptador), para a caixa ter par
        foreach (var piece in _c.Pieces)
        {
            if (piece.Catalog is not { } name)
            {
                _handComposed[piece.Id] = new Dictionary<string, object?> { ["peca"] = null, ["nota"] = "cópia da arma" };
                continue;
            }
            var mesh = ComposedPieceView.CatalogMesh(name, piece.Parameters, CatalogDefaults(piece).Parameters, out var why);
            var entry = mesh is null ? new Dictionary<string, object?> { ["erro"] = why } : new Dictionary<string, object?>(MeshJson(mesh));
            entry["peca"] = name;
            entry["parametros"] = piece.Parameters;
            _handComposed[piece.Id] = entry;
        }

        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["quadros"] = _frames.Length, ["vida_s"] = _handLife, ["acerto_s"] = _handHit, ["espera"] = WaitFrames,
        };
    }

    /// <summary>A configuração das faíscas, uma vez (o que o CpuParticles3D tem; direção e gravidade nos eixos da composição).</summary>
    private Dictionary<string, object?> SparksJson(CpuParticles3D p)
    {
        var gravity = _space.DirectionFromWorld(p.Gravity);
        var ramp = p.ColorRamp is { } r
            ? Enumerable.Range(0, r.GetPointCount()).Select(i => (object?)new Dictionary<string, object?> { ["em"] = (double)r.GetOffset(i), ["cor"] = Rgba(r.GetColor(i)) }).ToList()
            : null;
        var mesh = new Dictionary<string, object?>(MeshJson(p.Mesh)) { ["nome"] = p.Mesh is { } m && m.GetInstanceId() == Vfx.Streak.GetInstanceId() ? "Streak" : null };
        if (p.Mesh is BoxMesh box) mesh["tamanho"] = Xyz(box.Size);
        return new()
        {
            ["quantidade"] = p.Amount, ["vida"] = p.Lifetime,
            ["direcao"] = _space.DirectionFromWorld(p.GlobalTransform.Basis * p.Direction).ToArray(), ["abertura"] = (double)p.Spread,
            ["vel_min"] = (double)p.InitialVelocityMin, ["vel_max"] = (double)p.InitialVelocityMax,
            ["gravidade"] = -gravity.Y, ["gravidade_vetor"] = gravity.ToArray(),
            ["amortecimento"] = new[] { (double)p.DampingMin, p.DampingMax },
            ["malha"] = mesh,
            ["material"] = MaterialJson(p.MaterialOverride),
            ["ponto"] = _space.FromWorld(p.GlobalTransform.Origin).ToArray(),
            ["um_tiro"] = p.OneShot, ["explosividade"] = (double)p.Explosiveness, ["alinhar_y"] = p.ParticleFlagAlignY, ["coordenadas_locais"] = p.LocalCoords,
            ["rampa_de_cor"] = ramp,
        };
    }

    /// <summary>
    /// O quadro i do pedido, com o clipe já parado no instante dele: t_real = (s − acerto) ÷ velocidade do golpe (a 1×,
    /// s − acerto·T). Com 0 ≤ t_real &lt; vida, a raiz aparece e o Tick dela é chamado com t_real; fora disso o efeito não
    /// existe no jogo (não nasceu, ou já se apagou): a raiz fica escondida, o Tick não é chamado e cada peça sai só com
    /// <c>visivel: false</c>. Devolve { ok, k, s, t_real, rotulo }.
    /// </summary>
    public Godot.Collections.Dictionary AMaoFrame(int index) => Guard(() =>
    {
        if (_hand is not { } root || !IsInstanceValid(root)) throw new InvalidOperationException("a mão: o efeito não está na cena");
        var k = _frames[index];
        var s = CompositionMath.FrameTime(k, _fps, _duration);
        var t = CompositionMath.Age(s, _handHit, _speed);
        var alive = t >= 0 && t < _handLife;
        root.Visible = alive;
        if (alive) root.Tick!(root, t);
        var pieces = new Dictionary<string, object?>();
        foreach (var (id, node) in _handPieces)
            pieces[id] = alive ? HandPiece(node) : new Dictionary<string, object?> { ["visivel"] = false };
        var flash = new Dictionary<string, object?> { ["aceso"] = false, ["energia"] = 0.0 };
        if (alive && _handLight is { } light)
        {
            flash = new()
            {
                ["aceso"] = light.IsVisibleInTree() && light.LightEnergy > 0, ["energia"] = (double)light.LightEnergy, ["alcance"] = (double)light.OmniRange,
                ["cor"] = new[] { (double)light.LightColor.R, light.LightColor.G, light.LightColor.B },
                ["ponto"] = _space.FromWorld(light.GlobalTransform.Origin).ToArray(),
            };
        }
        while (_handFrames.Count <= index) _handFrames.Add(new());
        _handFrames[index] = new()
        {
            ["k"] = k, ["s"] = s, ["t_real"] = t, ["efeito_vivo"] = alive, ["pecas"] = pieces,
            ["claroes"] = new Dictionary<string, object?> { ["clarao"] = flash }, ["imagem"] = null,
        };
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["k"] = k, ["s"] = s, ["t_real"] = t,
            ["rotulo"] = $"Godot · feito à mão · {_c.Clip} · quadro {k} · {s.ToString("0.000", inv)} s · t {t.ToString("+0.000;-0.000", inv)} s",
        };
    });

    /// <summary>O nome do arquivo da imagem do quadro i do modo "a mão" (dentro da pasta de saída).</summary>
    public void AMaoImage(int index, string name)
    {
        if (index >= 0 && index < _handFrames.Count) _handFrames[index]["imagem"] = name;
    }

    /// <summary>
    /// Religa o relógio do nó como estava e mostra a raiz: daqui em diante o efeito toca sozinho, em tempo real, da
    /// idade em que ficou (0), e se apaga na vida dele. Devolve quantos segundos o roteiro tem de esperar (a vida).
    /// </summary>
    public double AMaoFinish()
    {
        if (_hand is not { } root || !IsInstanceValid(root)) return 0;
        _handAgeBeforeClock = root.Age;
        root.Visible = true;
        root.ProcessMode = _handMode;
        return _handLife;
    }

    /// <summary>
    /// Fecha o modo "a mão", depois da espera: conta o que sobrou na árvore inteira (as raízes de efeito VfxNode, os nós
    /// de efeito composto e as luzes pontuais que a cena não tinha), devolve a opção de gráficos ao que era e monta o
    /// medido_a_mao.json. <paramref name="missingPhotos"/>: quantos quadros ficaram sem foto (sem tela não há imagem).
    /// Devolve { ok, texto, linhas, tudo_ok, nos }.
    /// </summary>
    public Godot.Collections.Dictionary AMaoClose(int missingPhotos) => Guard(() =>
    {
        var gone = _hand is null || !IsInstanceValid(_hand) || _hand.IsQueuedForDeletion();
        var roots = CountVfxRoots();
        var composed = CountEffectNodes(); // os nós de efeito composto (aqui, nenhum) mais as luzes a mais
        var left = roots + composed;
        var body = HandHeader(true); // com a opção de gráficos ainda como a medida foi feita

        var alive = _handFrames.Where(f => f.GetValueOrDefault("efeito_vivo") is true).Select(f => (double)f["t_real"]!).ToList();
        HandLine("a mao, relogio do no", _handAgeBeforeClock == 0 && _handLife > 0,
            $"idade {R13(_handAgeBeforeClock)} s com o relogio parado, vida {R13(_handLife)} s, acerto em {R13(_handHit)} s do clipe ({_handHitFrom})");
        HandLine("a mao, quadros", _handFrames.Count == _frames.Length && _handFrames.All(f => f.ContainsKey("k")) && alive.Count > 0,
            $"{_handFrames.Count(f => f.ContainsKey("k"))} de {_frames.Length} medidos, {alive.Count} com o efeito vivo" + (alive.Count > 0 ? $" (t de {R13(alive.Min())} a {R13(alive.Max())} s)" : ""));
        HandLine("a mao, nos de efeito no fim", left == 0 && gone,
            $"{left} ({roots} raizes de efeito, {composed} nos compostos e luzes a mais); a raiz {(gone ? "saiu sozinha" : "AINDA esta na cena")}");
        if (missingPhotos > 0) _warnings.Add($"a mão: {missingPhotos} quadro(s) sem foto (sem tela o Godot não dá imagem); os números não dependem da foto");

        body["nos_de_efeito_no_fim"] = left;
        body["luzes_a_mais_no_fim"] = _report.GetValueOrDefault("luzes_a_mais_no_fim");
        body["raizes_de_efeito_no_fim"] = roots;
        body["luz_de_clarao"] = Vfx.Lights;
        body["unidades"] = "m do jogo nos eixos da composição (+X frente do herói, +Y cima, +Z direita; origem no pé); s = s do clipe; t_real = s de tempo real desde o acerto; aabb = [posição, tamanho] nos eixos da própria malha, sem a escala do nó; os números lidos do nó são float32";
        body["clipe"] = new Dictionary<string, object?>
        {
            ["nome"] = _c.Clip, ["nome_no_jogo"] = _c.GameName, ["duracao_s"] = _duration, ["acerto_fracao"] = _handHit / _duration, ["acerto_s"] = _handHit, ["acerto_vem_de"] = _handHitFrom,
        };
        body["efeito"] = _handEffect;
        body["mapeamento"] = _handMap;
        body["quadros"] = _handFrames;
        body["faiscas"] = _handSparks;
        body["malhas_da_composicao"] = _handComposed;
        body["catalogo_pecas"] = _catalog is null ? null : new Dictionary<string, object?> { ["sha256"] = _catalogSha, ["pecas"] = _catalog.Count };
        body["nao_lido"] = ByHandNotRead;
        body["tudo_ok"] = _handOk;
        body["linhas"] = _handLines;
        body["versao_godot"] = Engine.GetVersionInfo()["string"].AsString();
        var screen = GetViewport().GetVisibleRect().Size;
        body["tela_px"] = new[] { (int)screen.X, (int)screen.Y };
        body["avisos"] = _warnings.Concat(_c.Warnings).ToList();
        RestoreQuality();
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["texto"] = HandText(body), ["linhas"] = new Godot.Collections.Array<string>(_handLines), ["tudo_ok"] = _handOk, ["nos"] = left,
        };
    });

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
