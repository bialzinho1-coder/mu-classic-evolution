using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Effects.Composicao;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (F2-E5b: a medida de custo do efeito de habilidade composto contra o feito à mão, dez efeitos no mesmo
/// quadro). Não faz parte do jogo: fica em Tools/Efeitos/ e é copiado para Client/Scripts só na cópia de teste, para o
/// roteiro custo_habilidade_composta.gd.
/// É MEDIDA, NÃO CONFERÊNCIA: não há orçamento de quadro escrito no projeto, então nada aqui aprova ou reprova; os
/// números saem lado a lado (base, feito à mão, composto), com a unidade e o jeito de medir de cada um.
/// O QUE ESTE AJUDANTE FAZ: marca o relógio de cada quadro (três instantes do Stopwatch: o começo do passo de processo,
/// o começo do desenho e o fim do desenho), dispara os dez efeitos no mesmo quadro pelas duas entradas que o jogo usa
/// (WeaponStrikeVfx.Play e SkillEffectTable.TryPlay), cronometra cada chamada, lê os contadores do motor a cada quadro
/// da janela e junta as amostras por condição. A CHAVE NÃO É MEXIDA AQUI (é static readonly, lida do ambiente do
/// processo): com ela desligada, o disparo composto é recusado.
/// As opções de gráfico são trocadas só na memória (GraphicsSettings.Apply, nunca Save) e restauradas no fim: o arquivo
/// de opções do jogador não é gravado.
/// Não depende dos outros ajudantes de teste.
/// </summary>
public partial class AjudanteCustoHabilidade : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>O nome que o Vfx.Spawn dá à raiz do golpe de arma feito à mão ("Vfx_Strike" + estilo).</summary>
    private const string HandRootMark = "Strike";

    /// <summary>Quadros que cabem numa janela (0,40 s a 20 mil quadros por segundo); acima disso a janela é marcada como estourada.</summary>
    private const int Capacity = 8192;

    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

    private static FieldInfo F(string name) => typeof(Game).GetField(name, Any) ?? throw new MissingFieldException("Game", name);

    private static object? Get(Node game, string name) => F(name).GetValue(game);

    private static T? Read<T>(object from, string field) => (T?)from.GetType().GetField(field, Any)?.GetValue(from);

    private static Godot.Collections.Dictionary Guard(Func<Godot.Collections.Dictionary> body)
    {
        try { return body(); }
        catch (Exception e)
        {
            var inner = e is TargetInvocationException { InnerException: { } cause } ? cause : e;
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = inner.GetType().Name + ": " + inner.Message };
        }
    }

    // ---- o relógio do quadro ----------------------------------------------------------------------------------------------
    // Três marcas por quadro, todas do mesmo Stopwatch:
    //   A = o sinal process_frame da árvore (o começo do passo de processo). A ordem em que o motor chama os ouvintes do
    //       mesmo sinal não é garantida (o roteiro, que dispara os efeitos, ouve o mesmo sinal): no quadro do disparo, se
    //       este ajudante ainda não marcou o quadro, a marca A é a entrada do próprio disparo (antes de criar qualquer
    //       efeito), e o sinal que chegar depois no mesmo quadro é ignorado. Assim a criação dos efeitos fica sempre
    //       dentro do processo do quadro 0;
    //   B = o sinal frame_pre_draw do RenderingServer (acabou o processo de todos os nós, tweens e chamadas adiadas);
    //   C = o sinal frame_post_draw (acabou o desenho do quadro na CPU, com a entrega da imagem).
    // intervalo = A do quadro seguinte − A; processo = B − A; desenho = C − B. O que sobra do intervalo é o resto do laço
    // do motor (física, áudio, espera de sincronia ou de limite de quadros, se houver).

    private long _frameStart, _drawStart;
    private ulong _markedFrame = ulong.MaxValue; // o quadro do motor (Engine.GetProcessFrames) que já tem a marca A
    private bool _recording, _closed, _overflow;
    private long _windowStart, _windowTicks;
    private int _frames;
    private readonly double[] _interval = new double[Capacity], _process = new double[Capacity], _draw = new double[Capacity];
    private readonly double[] _renderCpu = new double[Capacity], _renderGpu = new double[Capacity];
    private readonly int[] _nodes = new int[Capacity], _calls = new int[Capacity], _resources = new int[Capacity], _objects = new int[Capacity], _primitives = new int[Capacity];
    private Rid _viewport;
    private int _gc0, _gc2;

    public override void _Ready()
    {
        _viewport = GetTree().Root.GetViewportRid();
        GetTree().ProcessFrame += OnProcessFrame;
        RenderingServer.FramePreDraw += OnPreDraw;
        RenderingServer.FramePostDraw += OnPostDraw;
    }

    public override void _ExitTree()
    {
        GetTree().ProcessFrame -= OnProcessFrame;
        RenderingServer.FramePreDraw -= OnPreDraw;
        RenderingServer.FramePostDraw -= OnPostDraw;
    }

    private void OnProcessFrame()
    {
        var now = Stopwatch.GetTimestamp();
        var frame = Engine.GetProcessFrames();
        if (_markedFrame == frame) return; // o disparo deste quadro já marcou o começo dele
        _markedFrame = frame;
        if (_recording)
        {
            // fecha o quadro que acabou; a janela fecha quando o quadro que começaria agora já está fora dela
            if (_frames < Capacity) _interval[_frames] = (now - _frameStart) * TicksToMs;
            else _overflow = true;
            _frames++;
            if (now - _windowStart >= _windowTicks) (_recording, _closed) = (false, true);
        }
        _frameStart = now;
    }

    private void OnPreDraw()
    {
        _drawStart = Stopwatch.GetTimestamp();
        if (_recording && _frames < Capacity) _process[_frames] = (_drawStart - _frameStart) * TicksToMs;
    }

    private void OnPostDraw()
    {
        if (!_recording || _frames >= Capacity) return;
        var i = _frames;
        _draw[i] = (Stopwatch.GetTimestamp() - _drawStart) * TicksToMs;
        _renderCpu[i] = RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport);
        _renderGpu[i] = RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport);
        _nodes[i] = (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        _resources[i] = (int)Performance.GetMonitor(Performance.Monitor.ObjectResourceCount);
        _calls[i] = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        _objects[i] = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
        _primitives[i] = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame);
    }

    /// <summary>Abre a janela no quadro em curso. <paramref name="entered"/>: o instante da entrada do disparo. Devolve quem marcou o começo do quadro.</summary>
    private string StartWindow(double seconds, long entered)
    {
        // o quadro 0 da janela é o quadro em curso (o do disparo): a marca A dele é a do sinal, se já chegou; senão, a entrada do disparo
        var frame = Engine.GetProcessFrames();
        var by = "sinal";
        if (_markedFrame != frame)
        {
            (_frameStart, _markedFrame, by) = (entered, frame, "disparo");
        }
        (_frames, _closed, _overflow) = (0, false, false);
        (_windowStart, _windowTicks) = (_frameStart, (long)(seconds * Stopwatch.Frequency));
        (_gc0, _gc2) = (GC.CollectionCount(0), GC.CollectionCount(2));
        _recording = true;
        return by;
    }

    /// <summary>A janela aberta pelo último disparo já fechou?</summary>
    public bool WindowDone() => _closed;

    // ---- as amostras por condição -------------------------------------------------------------------------------------------

    private sealed class Pool
    {
        public readonly List<double> Interval = new(), Process = new(), Draw = new(), RenderCpu = new(), RenderGpu = new();
        public readonly List<double> ShotInterval = new(), ShotProcess = new(), ShotDraw = new();
        public readonly List<double> Calls = new(), FirstCall = new(), Burst = new();
        public readonly List<double> NodePeak = new(), ResourcePeak = new(), DrawCallsPeak = new(), DrawCallsMedian = new(), ObjectsPeak = new(), PrimitivesPeak = new();
        public int Windows, Frames, Overflowed, Gc0, Gc2;
    }

    private readonly Dictionary<string, Pool> _pools = new();

    /// <summary>
    /// O posto mais próximo (nearest-rank): ordena as amostras e devolve a da posição teto(q × n), contada de 1. q = 0,5 é
    /// a mediana (com n par, a de baixo das duas do meio); q = 0,95 o percentil 95; q = 1 o máximo.
    /// </summary>
    private static double Rank(List<double> sorted, double q) =>
        sorted.Count == 0 ? 0 : sorted[Math.Clamp((int)Math.Ceiling(q * sorted.Count) - 1, 0, sorted.Count - 1)];

    private static Godot.Collections.Dictionary Stats(IEnumerable<double> samples)
    {
        var sorted = samples.ToList();
        sorted.Sort();
        return new Godot.Collections.Dictionary
        {
            ["amostras"] = sorted.Count, ["mediana"] = Rank(sorted, 0.5), ["p95"] = Rank(sorted, 0.95), ["maximo"] = Rank(sorted, 1),
            ["media"] = sorted.Count == 0 ? 0 : sorted.Average(),
        };
    }

    /// <summary>
    /// Fecha a janela do último disparo: devolve o resumo dela e, com <paramref name="store"/>, junta as amostras na
    /// condição <paramref name="key"/> (o disparo de aquecimento não entra). <paramref name="nodesBefore"/> e
    /// <paramref name="resourcesBefore"/>: os contadores do motor lidos logo antes do disparo, para o pico sair em diferença.
    /// O quadro 0 é o do disparo (os efeitos são criados nele); os tempos de desenho que o MOTOR informa (render_cpu,
    /// render_gpu) são do último quadro que ele terminou de medir, alguns quadros atrás.
    /// </summary>
    public Godot.Collections.Dictionary Collect(string key, bool store, int nodesBefore, int resourcesBefore) => Guard(() =>
    {
        if (!_closed) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "a janela ainda não fechou" };
        var n = Math.Min(_frames, Capacity);
        var (gc0, gc2) = (GC.CollectionCount(0) - _gc0, GC.CollectionCount(2) - _gc2);
        var (nodePeak, resourcePeak) = (n == 0 ? 0 : _nodes.Take(n).Max() - nodesBefore, n == 0 ? 0 : _resources.Take(n).Max() - resourcesBefore);
        var calls = _calls.Take(n).Select(c => (double)c).ToList();
        calls.Sort();
        var summary = new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["quadros"] = _frames, ["estourou"] = _overflow,
            ["intervalo_ms"] = Stats(_interval.Take(n)), ["processo_ms"] = Stats(_process.Take(n)), ["desenho_ms"] = Stats(_draw.Take(n)),
            ["quadro_do_disparo"] = new Godot.Collections.Dictionary
            {
                ["intervalo_ms"] = n > 0 ? _interval[0] : 0, ["processo_ms"] = n > 0 ? _process[0] : 0, ["desenho_ms"] = n > 0 ? _draw[0] : 0,
            },
            ["nos_pico_sobre_antes"] = nodePeak, ["recursos_pico_sobre_antes"] = resourcePeak,
            ["chamadas_de_desenho_pico"] = Rank(calls, 1), ["chamadas_de_desenho_mediana"] = Rank(calls, 0.5),
            ["objetos_desenhados_pico"] = n == 0 ? 0 : _objects.Take(n).Max(), ["primitivas_pico"] = n == 0 ? 0 : _primitives.Take(n).Max(),
            ["coletas_de_lixo_gen0"] = gc0, ["coletas_de_lixo_gen2"] = gc2,
        };
        if (store)
        {
            if (!_pools.TryGetValue(key, out var pool)) _pools[key] = pool = new Pool();
            pool.Interval.AddRange(_interval.Take(n));
            pool.Process.AddRange(_process.Take(n));
            pool.Draw.AddRange(_draw.Take(n));
            pool.RenderCpu.AddRange(_renderCpu.Take(n));
            pool.RenderGpu.AddRange(_renderGpu.Take(n));
            if (n > 0)
            {
                pool.ShotInterval.Add(_interval[0]);
                pool.ShotProcess.Add(_process[0]);
                pool.ShotDraw.Add(_draw[0]);
            }
            pool.NodePeak.Add(nodePeak);
            pool.ResourcePeak.Add(resourcePeak);
            pool.DrawCallsPeak.Add(Rank(calls, 1));
            pool.DrawCallsMedian.Add(Rank(calls, 0.5));
            pool.ObjectsPeak.Add(n == 0 ? 0 : _objects.Take(n).Max());
            pool.PrimitivesPeak.Add(n == 0 ? 0 : _primitives.Take(n).Max());
            pool.Windows++;
            pool.Frames += n;
            if (_overflow) pool.Overflowed++;
            pool.Gc0 += gc0;
            pool.Gc2 += gc2;
            foreach (var ms in _lastCalls) pool.Calls.Add(ms);
            if (_lastCalls.Count > 0)
            {
                pool.FirstCall.Add(_lastCalls[0]);
                pool.Burst.Add(_lastCalls.Sum());
            }
        }
        _closed = false;
        return summary;
    });

    /// <summary>
    /// Tudo o que foi juntado na condição: os tempos de quadro de todas as janelas juntas (mediana, percentil 95 e
    /// máximo, em ms), o quadro do disparo de cada janela, os picos por janela (mediana e máximo entre as janelas) e o
    /// cronômetro das chamadas (cada chamada, a primeira de cada disparo, e as dez juntas).
    /// </summary>
    public Godot.Collections.Dictionary Pooled(string key)
    {
        if (!_pools.TryGetValue(key, out var p)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "nenhuma janela guardada nesta condição" };
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["janelas"] = p.Windows, ["quadros"] = p.Frames, ["janelas_estouradas"] = p.Overflowed,
            ["quadros_por_segundo_na_janela"] = p.Interval.Count == 0 ? 0 : 1000.0 * p.Interval.Count / p.Interval.Sum(),
            ["intervalo_ms"] = Stats(p.Interval), ["processo_ms"] = Stats(p.Process), ["desenho_ms"] = Stats(p.Draw),
            ["render_cpu_do_motor_ms"] = Stats(p.RenderCpu), ["render_gpu_do_motor_ms"] = Stats(p.RenderGpu),
            ["quadro_do_disparo"] = new Godot.Collections.Dictionary
            {
                ["intervalo_ms"] = Stats(p.ShotInterval), ["processo_ms"] = Stats(p.ShotProcess), ["desenho_ms"] = Stats(p.ShotDraw),
            },
            ["nos_pico_sobre_antes"] = Stats(p.NodePeak), ["recursos_pico_sobre_antes"] = Stats(p.ResourcePeak),
            ["chamadas_de_desenho_pico"] = Stats(p.DrawCallsPeak), ["chamadas_de_desenho_mediana_da_janela"] = Stats(p.DrawCallsMedian),
            ["objetos_desenhados_pico"] = Stats(p.ObjectsPeak), ["primitivas_pico"] = Stats(p.PrimitivesPeak),
            ["cronometro_cada_chamada_ms"] = Stats(p.Calls), ["cronometro_primeira_chamada_do_disparo_ms"] = Stats(p.FirstCall),
            ["cronometro_as_chamadas_do_disparo_juntas_ms"] = Stats(p.Burst),
            ["coletas_de_lixo_gen0"] = p.Gc0, ["coletas_de_lixo_gen2"] = p.Gc2,
        };
    }

    // ---- o jogo: cena, mãos, gráficos -------------------------------------------------------------------------------------

    /// <summary>Antes de abrir a cena do jogo: Lorencia e o cavaleiro.</summary>
    public void Setup()
    {
        GameSession.MapId = 1;
        GameSession.ActiveCharacterClass = (byte)CharacterClass.DarkKnight;
    }

    /// <summary>A chave como o jogo a leu no nascimento do processo (só MU_HABILIDADE_COMPOSTA=1 ou --habilidade-composta ligam).</summary>
    public bool Enabled() => SkillEffectTable.Enabled;

    /// <summary>O estado da tabela, sem provocar leitura.</summary>
    public Godot.Collections.Dictionary Table()
    {
        var notes = new Godot.Collections.Array();
        foreach (var note in SkillEffectTable.LastNotes) notes.Add(note);
        var broken = new Godot.Collections.Array();
        foreach (var id in SkillEffectTable.Broken) broken.Add(id);
        return new Godot.Collections.Dictionary
        {
            ["ligada"] = SkillEffectTable.Enabled, ["pasta"] = SkillEffectTable.Folder, ["leituras"] = SkillEffectTable.LoadCount,
            ["montados"] = SkillEffectTable.PlayCount, ["avisos"] = notes, ["quebradas"] = broken,
        };
    }

    /// <summary>Faz a tabela esquecer o que leu (a pasta continua a do jogo): a próxima consulta com a chave ligada lê de novo.</summary>
    public void ForgetTable() => SkillEffectTable.Reload();

    private static IDictionary MonstersOf(Node game) => (IDictionary)Get(game, "_monsters")!;

    private static MonsterState StateOf(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    public Godot.Collections.Array Monsters(Node game)
    {
        var list = new Godot.Collections.Array();
        foreach (DictionaryEntry entry in MonstersOf(game))
        {
            var s = StateOf(entry.Value!);
            var at = (Vector3)entry.Value!.GetType().GetProperty("Position")!.GetValue(entry.Value)!;
            list.Add(new Godot.Collections.Dictionary { ["id"] = s.SpawnId, ["alive"] = s.Alive, ["dormant"] = s.Dormant, ["at"] = at });
        }
        return list;
    }

    /// <summary>Adormece um monstro (some da cena): o campo da medida fica sem monstro por perto.</summary>
    public void Sleep(Node game, int id)
    {
        var all = MonstersOf(game);
        if (all.Contains(id)) StateOf(all[id]!).SetDormant(true);
    }

    public void Stop(Node game)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, null);
    }

    public bool InTown(Node game) => (bool)typeof(Game).GetProperty("InTown", Any)!.GetValue(game)!;

    /// <summary>Põe a arma na mão direita do herói (0 = vazia), direto no inventário offline, e reaplica pelo caminho do jogo.</summary>
    public Godot.Collections.Dictionary Hands(Node game, int right) => Guard(() =>
    {
        if (Get(game, "_offlineInventory") is not OfflineInventory inv)
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o jogo não está no modo desconectado" };
        var items = Read<List<InventoryItemData>>(inv, "_items")!;
        items.RemoveAll(i => i.EquippedSlot == Slots.Weapon || i.EquippedSlot == Slots.Shield);
        var make = typeof(OfflineInventory).GetMethod("Make", Any)!;
        if (right > 0) items.Add((InventoryItemData)make.Invoke(null, new object[] { right, Slots.Weapon, -1, -1, 1 })!);
        Func<System.Threading.Tasks.Task<(bool Success, string Message, InventoryData Inventory)>> refresh = () => inv.GetAsync();
        var task = (System.Threading.Tasks.Task<bool>)typeof(Game).GetMethod("RunInventoryActionAsync", Any)!.Invoke(game, new object[] { refresh, false })!;
        var ok = task.IsCompleted && task.Result;
        var result = new Godot.Collections.Dictionary { ["ok"] = ok, ["cavaleiro"] = Get(game, "_gear") is HeroGearView };
        if (!ok) result["erro"] = "o jogo não reaplicou o inventário na hora";
        return result;
    });

    private bool _graphicsKept;
    private GraphicsQuality _qualityBefore;
    private bool _vsyncBefore;
    private int _fpsLimitBefore;

    private static Godot.Collections.Dictionary GraphicsNow() => new()
    {
        ["nivel"] = GraphicsSettings.Level.Name, ["sincronia_vertical"] = GraphicsSettings.VSync, ["limite_de_quadros"] = GraphicsSettings.FpsLimit,
        ["sincronia_vertical_da_janela"] = DisplayServer.WindowGetVsyncMode().ToString(), ["limite_de_quadros_do_motor"] = Engine.MaxFps,
    };

    /// <summary>
    /// Põe o nível de gráficos (0 Baixo, 1 Médio, 2 Alto, 3 Ultra) PARA A MEDIDA: sincronia vertical desligada e sem
    /// limite de quadros (com a sincronia ligada o intervalo entre quadros é o da tela, e não o custo), pelo caminho do
    /// jogo (GraphicsSettings.Apply). Só na memória: NUNCA chama Save, o arquivo de opções do jogador não muda. Guarda o
    /// que estava para o <see cref="RestoreGraphics"/>. Devolve { ok, antes, agora }.
    /// </summary>
    public Godot.Collections.Dictionary SetGraphics(Node game, int level) => Guard(() =>
    {
        if (level < 0 || level >= GraphicsSettings.Levels.Length) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"nível de gráficos {level} não existe" };
        GraphicsSettings.Load(); // lê as opções salvas uma vez (o jogo já leu); depois disto o Apply não relê o arquivo
        var before = GraphicsNow();
        if (!_graphicsKept)
        {
            (_qualityBefore, _vsyncBefore, _fpsLimitBefore) = (GraphicsSettings.Quality, GraphicsSettings.VSync, GraphicsSettings.FpsLimit);
            _graphicsKept = true;
        }
        (GraphicsSettings.Quality, GraphicsSettings.VSync, GraphicsSettings.FpsLimit) = ((GraphicsQuality)level, false, 0);
        GraphicsSettings.Apply(game);
        RenderingServer.ViewportSetMeasureRenderTime(_viewport, true);
        return new Godot.Collections.Dictionary { ["ok"] = true, ["antes"] = before, ["agora"] = GraphicsNow() };
    });

    /// <summary>Volta as opções de gráfico ao que estavam antes do primeiro <see cref="SetGraphics"/> (na memória e na janela).</summary>
    public Godot.Collections.Dictionary RestoreGraphics(Node game) => Guard(() =>
    {
        RenderingServer.ViewportSetMeasureRenderTime(_viewport, false);
        if (_graphicsKept)
        {
            (GraphicsSettings.Quality, GraphicsSettings.VSync, GraphicsSettings.FpsLimit) = (_qualityBefore, _vsyncBefore, _fpsLimitBefore);
            GraphicsSettings.Apply(game);
            _graphicsKept = false;
        }
        return new Godot.Collections.Dictionary { ["ok"] = true, ["agora"] = GraphicsNow() };
    });

    // ---- o golpe: o clipe, o acerto e os dez efeitos ------------------------------------------------------------------------

    private static string ClipOf(Node game, int skillId)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var s)) return "";
        string? name = AnimationRules.SkillClip(s);
        if (Get(game, "_anim") is not AnimationPlayer anim) return name;
        while (name is not null && !anim.HasAnimation(name)) name = AnimationRules.Fallback(name);
        return name ?? "";
    }

    /// <summary>
    /// Toca no herói o clipe da habilidade pela função do jogo (PlaySkill): a mesma entrada nas três condições (o herói
    /// golpeia igual; a animação custa igual nos dois lados). Não lança habilidade: sem rastro, sem dano, sem MP.
    /// </summary>
    public Godot.Collections.Dictionary PlayClip(Node game, int skillId) => Guard(() =>
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"o jogo não tem a habilidade {skillId}" };
        typeof(Game).GetMethod("PlaySkill", Any)!.Invoke(game, new object[] { skill });
        return new Godot.Collections.Dictionary { ["ok"] = true, ["clipe"] = ClipOf(game, skillId) };
    });

    /// <summary>O clipe da habilidade está tocando e já passou do instante do acerto (a fração que o jogo usa, ImpactFraction)?</summary>
    public bool AtImpact(Node game, int skillId)
    {
        var clip = ClipOf(game, skillId);
        if (Get(game, "_anim") is not AnimationPlayer anim || !anim.IsPlaying() || anim.CurrentAnimation != clip) return false;
        var fraction = (double)typeof(Game).GetMethod("ImpactFraction", Any)!.Invoke(game, new object[] { clip })!;
        return anim.CurrentAnimationPosition >= anim.CurrentAnimationLength * fraction;
    }

    /// <summary>O clipe da habilidade ainda está tocando?</summary>
    public bool ClipBusy(Node game, int skillId) =>
        Get(game, "_anim") is AnimationPlayer anim && anim.IsPlaying() && anim.CurrentAnimation == ClipOf(game, skillId);

    private readonly List<double> _lastCalls = new();

    /// <summary>
    /// O DISPARO, no quadro em curso, e a abertura da janela de <paramref name="windowSeconds"/> s a partir do começo deste
    /// quadro. <paramref name="kind"/>: "base" (nada é criado), "a_mao" (<paramref name="count"/> chamadas de
    /// WeaponStrikeVfx.Play, o estilo de StrikeStyleOf da habilidade) ou "composto" (<paramref name="count"/> chamadas de
    /// SkillEffectTable.TryPlay; recusado com a chave desligada, e uma chamada que devolve falso NÃO é trocada pelo feito
    /// à mão: fica contada em <c>falhas</c>).
    /// OS ALVOS: <paramref name="count"/> pontos no chão, num círculo de <paramref name="radius"/> m em volta dos pés do
    /// herói, um a cada 360°/count a partir de para onde ele olha. No feito à mão cada chamada recebe a frente apontada
    /// para o seu ponto; no composto o nó do modelo é virado para o ponto antes de cada chamada e devolvido no fim (o
    /// efeito composto tira os eixos do herói do próprio nó; as peças da composição de prova não seguem o herói).
    /// Cada chamada é cronometrada sozinha (Stopwatch); virar o modelo fica fora do cronômetro.
    /// Devolve { ok, erro, feitos, falhas, por_chamada_ms, juntas_ms, marca_do_quadro_0 ("sinal" ou "disparo") }.
    /// </summary>
    public Godot.Collections.Dictionary Fire(Node game, string kind, int skillId, int count, double radius, double windowSeconds) => Guard(() =>
    {
        var entered = Stopwatch.GetTimestamp();
        _lastCalls.Clear();
        var (made, failed) = (0, 0);
        if (kind is "a_mao" or "composto")
        {
            if (kind == "composto" && !SkillEffectTable.Enabled)
                return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "a chave MU_HABILIDADE_COMPOSTA está desligada neste processo: a condição composta não roda" };
            var player = (Node3D)Get(game, "_player")!;
            var model = (Node3D)Get(game, "_model")!;
            var anim = Get(game, "_anim") as AnimationPlayer;
            var camera = (Camera3D)Get(game, "_camera")!;
            var style = typeof(Game).GetMethod("StrikeStyleOf", Any)!.Invoke(null, new object[] { skillId }) as StrikeStyle
                ?? throw new InvalidOperationException($"a habilidade {skillId} não tem golpe de arma feito à mão (StrikeStyleOf)");
            var feet = player.GlobalPosition;
            var view = -camera.GlobalTransform.Basis.Z;
            var facing = model.Rotation;
            for (var i = 0; i < count; i++)
            {
                var yaw = facing.Y + Mathf.Tau * i / count;
                var forward = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                var target = new Vector3(feet.X + forward.X * (float)radius, 0, feet.Z + forward.Z * (float)radius);
                long ticks;
                if (kind == "a_mao")
                {
                    var start = Stopwatch.GetTimestamp();
                    WeaponStrikeVfx.Play(game, feet, forward, target, style, view);
                    ticks = Stopwatch.GetTimestamp() - start;
                    made++;
                }
                else
                {
                    model.Rotation = new Vector3(facing.X, yaw, facing.Z);
                    var start = Stopwatch.GetTimestamp();
                    var mounted = SkillEffectTable.TryPlay(game, skillId, model, anim, target);
                    ticks = Stopwatch.GetTimestamp() - start;
                    if (mounted) made++;
                    else failed++;
                }
                _lastCalls.Add(ticks * TicksToMs);
            }
            model.Rotation = facing;
        }
        else if (kind != "base") return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"condição desconhecida: {kind}" };

        var markedBy = StartWindow(windowSeconds, entered);
        var calls = new Godot.Collections.Array();
        foreach (var ms in _lastCalls) calls.Add(ms);
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["feitos"] = made, ["falhas"] = failed, ["por_chamada_ms"] = calls, ["juntas_ms"] = _lastCalls.Sum(), ["marca_do_quadro_0"] = markedBy,
        };
    });

    // ---- o que está em cena -----------------------------------------------------------------------------------------------

    private static bool Live(Node n) => IsInstanceValid(n) && !n.IsQueuedForDeletion();

    private static IEnumerable<Node> EffectRoots(Node game) =>
        game.GetChildren().Where(n => Live(n) && (n is ComposedSkillEffect || (n is VfxNode && n.Name.ToString().Contains(HandRootMark, StringComparison.Ordinal))));

    /// <summary>Quantas raízes de efeito de golpe (feitas à mão ou compostas) ainda estão em cena.</summary>
    public int Alive(Node game) => EffectRoots(game).Count();

    /// <summary>Os contadores do motor agora: nós, recursos e nós órfãos (Performance), e os contadores de vazamento das duas raízes.</summary>
    public Godot.Collections.Dictionary Counts() => new()
    {
        ["nos"] = (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
        ["recursos"] = (int)Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
        ["nos_orfaos"] = (int)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount),
        ["vfx_vivos"] = VfxNode.Live, ["condutores_vivos"] = ComposedSkillEffect.Live,
    };

    /// <summary>
    /// O censo dos efeitos em cena, lido dos nós (só no disparo de aquecimento: andar pela árvore custa, e esse custo não
    /// pode entrar na janela medida): raízes feitas à mão, condutores compostos, todos os nós debaixo delas (com elas),
    /// luzes, emissores de partículas, malhas, e as peças, rajadas e clarões compostos.
    /// </summary>
    public Godot.Collections.Dictionary Census(Node game)
    {
        int hand = 0, conductors = 0, nodes = 0, lights = 0, emitters = 0, meshes = 0, pieces = 0, bursts = 0, flashes = 0, particles = 0;
        void Walk(Node n)
        {
            if (!Live(n)) return;
            nodes++;
            switch (n)
            {
                case ComposedPieceView: pieces++; break;
                case ComposedBurstView: bursts++; break;
                case ComposedFlashView: flashes++; break;
            }
            if (n is Light3D) lights++;
            if (n is MeshInstance3D) meshes++;
            if (n is CpuParticles3D cpu) { emitters++; particles += cpu.Amount; }
            if (n is GpuParticles3D gpu) { emitters++; particles += gpu.Amount; }
            foreach (var child in n.GetChildren()) Walk(child);
        }
        foreach (var root in EffectRoots(game))
        {
            if (root is ComposedSkillEffect) conductors++;
            else hand++;
            Walk(root);
        }
        return new Godot.Collections.Dictionary
        {
            ["raizes_a_mao"] = hand, ["condutores"] = conductors, ["nos_dos_efeitos"] = nodes, ["luzes"] = lights, ["emissores_de_particulas"] = emitters,
            ["particulas_no_teto"] = particles, ["malhas"] = meshes, ["pecas"] = pieces, ["rajadas"] = bursts, ["claroes"] = flashes,
        };
    }

    // ---- o cronômetro à parte: o que o condutor paga por disparo antes de criar nó -----------------------------------------------

    /// <summary>
    /// O custo, em ms, das partes de um disparo composto que não criam nó, cada uma repetida <paramref name="times"/>
    /// vezes com o herói como está (média e máximo; a primeira vez à parte, porque paga a compilação do código):
    /// ler o arquivo da habilidade (o texto), interpretá-lo (EffectComposition.Parse), montar o CompositionRig do herói
    /// (com os eixos e a troca do alvo: CompositionSpace, WithTarget, new CompositionRig) e tirar a pose (Snapshot).
    /// Não precisa da chave: usa as classes direto e não passa pela tabela.
    /// </summary>
    public Godot.Collections.Dictionary RigCost(Node game, int skillId, int times, double radius) => Guard(() =>
    {
        var path = $"{SkillEffectTable.Folder}/{skillId}.json";
        var hero = game.GetNode<Node3D>("Player/Model/" + SkillEffectTable.HeroNode);
        var player = (Node3D)Get(game, "_player")!;
        var model = (Node3D)Get(game, "_model")!;
        var forward = new Vector3(Mathf.Sin(model.Rotation.Y), 0, Mathf.Cos(model.Rotation.Y));
        var target = new Vector3(player.GlobalPosition.X + forward.X * (float)radius, 0, player.GlobalPosition.Z + forward.Z * (float)radius);
        List<double> read = new(), parse = new(), rig = new(), pose = new();
        EffectComposition? composition = null;
        for (var i = 0; i < times; i++)
        {
            var a = Stopwatch.GetTimestamp();
            var text = Godot.FileAccess.GetFileAsString(path);
            var b = Stopwatch.GetTimestamp();
            if (text.Length == 0) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"não li {path}" };
            composition = EffectComposition.Parse(text);
            var c = Stopwatch.GetTimestamp();
            var space = new CompositionSpace(hero);
            var at = space.FromWorld(target);
            var aimed = composition.WithTarget(at.X, at.Z);
            var built = new CompositionRig(hero);
            var d = Stopwatch.GetTimestamp();
            built.Snapshot(aimed, 0);
            var e = Stopwatch.GetTimestamp();
            read.Add((b - a) * TicksToMs);
            parse.Add((c - b) * TicksToMs);
            rig.Add((d - c) * TicksToMs);
            pose.Add((e - d) * TicksToMs);
        }
        Godot.Collections.Dictionary Part(List<double> all) => new()
        {
            ["primeira_ms"] = all.Count > 0 ? all[0] : 0, ["media_das_outras_ms"] = all.Count > 1 ? all.Skip(1).Average() : 0,
            ["maximo_das_outras_ms"] = all.Count > 1 ? all.Skip(1).Max() : 0, ["vezes"] = all.Count,
        };
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["arquivo"] = path, ["ler_o_arquivo"] = Part(read), ["interpretar"] = Part(parse), ["montar_o_rig"] = Part(rig), ["tirar_a_pose"] = Part(pose),
            ["ancoras"] = composition?.Anchors.Count ?? 0, ["pecas"] = composition?.Pieces.Count ?? 0,
        };
    });
}
