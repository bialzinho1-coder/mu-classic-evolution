using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Decisão #115: as invasões do original nos mapas atuais — a dourada e a do Dragão Vermelho (ver <see cref="InvasionRules"/>).
/// A cada segundo confere a hora: na hora certa acorda os monstros (adormecidos no catálogo) e anuncia pra todos; 30 minutos
/// depois os que sobraram somem. Com MU_EVENTS_DEBUG=1, "/invasao" e "/invasao dragao" no chat começam uma agora (teste).
/// </summary>
public sealed class InvasionService(MonsterWorld world, ILogger<InvasionService> logger, Func<DateTimeOffset>? clock = null) : BackgroundService
{
    private sealed class State
    {
        public bool Active;
        public DateTimeOffset Next;
        public DateTimeOffset Ends;
        public int Map;
    }

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.Now);
    private readonly Dictionary<InvasionKind, State> _states = new()
    {
        [InvasionKind.Golden] = new(),
        [InvasionKind.RedDragon] = new(),
    };
    private readonly Random _random = new();
    private readonly Lock _lock = new();

    public bool IsActive(InvasionKind kind)
    {
        lock (_lock) return _states[kind].Active;
    }

    /// <summary>Um passo do relógio (o teste chama direto).</summary>
    public void Tick()
    {
        var now = _clock();
        lock (_lock)
            foreach (var (kind, s) in _states)
            {
                if (s.Next == default) s.Next = InvasionRules.NextStart(kind, now);
                if (!s.Active && now >= s.Next) Start(kind, s, now);
                else if (s.Active && now >= s.Ends) End(kind, s, now);
            }
    }

    /// <summary>Teste (MU_EVENTS_DEBUG): começa a invasão agora.</summary>
    public (bool, string) StartNow(InvasionKind kind)
    {
        if (!BloodCastleService.DebugAllowed) return (false, "Comando de teste desligado.");
        lock (_lock)
        {
            var s = _states[kind];
            if (s.Active) return (false, "Essa invasão já está acontecendo.");
            Start(kind, s, _clock());
        }
        return (true, "Invasão começou (teste).");
    }

    private void Start(InvasionKind kind, State s, DateTimeOffset now)
    {
        s.Map = InvasionRules.Maps[_random.Next(InvasionRules.Maps.Length)];
        (s.Active, s.Ends) = (true, now + InvasionRules.Duration);
        foreach (var map in InvasionRules.Maps) world.SetAwake(map, InvasionRules.Awake(kind, map, s.Map));
        var where = MapCatalog.Names[s.Map];
        world.Announce(kind == InvasionKind.Golden
            ? $"Invasão dourada! Monstros dourados em Lorencia, Noria e Devias — e os Golden Dragons em {where}! (30 min)"
            : $"[{where}] Invasão do Dragão Vermelho! (30 min)");
        logger.LogInformation("Invasão {Kind} começou (mapa sorteado: {Map}).", kind, where);
    }

    private void End(InvasionKind kind, State s, DateTimeOffset now)
    {
        s.Active = false;
        s.Next = InvasionRules.NextStart(kind, now);
        // Os da outra invasão (se estiver acontecendo) continuam acordados.
        var other = kind == InvasionKind.Golden ? InvasionKind.RedDragon : InvasionKind.Golden;
        foreach (var map in InvasionRules.Maps)
            world.SetAwake(map, _states[other].Active ? InvasionRules.Awake(other, map, _states[other].Map) : m => !InvasionRules.IsInvasionSpawn(m.SpawnId));
        world.Announce(kind == InvasionKind.Golden ? "A invasão dourada acabou." : $"[{MapCatalog.Names[s.Map]}] A invasão do Dragão Vermelho acabou.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { Tick(); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha no relógio das invasões."); }
        }
    }
}
