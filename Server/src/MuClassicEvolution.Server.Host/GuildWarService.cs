using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Guerra de guildas (decisão #98, Era 13b, Documentation/GUILDS.md): o mestre declara guerra a outra guilda e o mestre dela
/// aceita (como no original); por 60 minutos os membros das duas se atacam fora da cidade sem virar PK e sem penalidade
/// de morte; cada abate conta pro placar e vence quem matou mais. Entre as mesmas duas guildas, 24 h de espera. Em memória.
/// </summary>
public sealed class GuildWarService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, Func<DateTimeOffset>? clock = null)
{
    public static readonly TimeSpan Duration = TimeSpan.FromMinutes(60);
    public static readonly TimeSpan Cooldown = TimeSpan.FromHours(24);
    public static readonly TimeSpan RequestLifetime = TimeSpan.FromMinutes(2);

    public sealed class War(Guid a, string aName, Guid b, string bName, DateTimeOffset ends)
    {
        public Guid A { get; } = a;
        public string AName { get; } = aName;
        public Guid B { get; } = b;
        public string BName { get; } = bName;
        public DateTimeOffset Ends { get; } = ends;
        public int KillsA { get; set; }
        public int KillsB { get; set; }
        public bool Has(Guid guild) => guild == A || guild == B;
    }

    private readonly object _lock = new();
    private readonly List<War> _wars = new();
    private readonly Dictionary<Guid, (Guid From, string FromName, DateTimeOffset At)> _requests = new(); // alvo → quem declarou
    private readonly Dictionary<(Guid, Guid), DateTimeOffset> _lastEnded = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    private static (Guid, Guid) Pair(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

    // --- Decisão #111: hostilidade entre alianças ----------------------------------------------------------------------------
    // Fica no banco (GuildHostility) e num cache aqui; o "lado" é a aliança ou, sem aliança, a guilda.

    private HashSet<(Guid, Guid)>? _hostile;

    public static Guid SideOf(Guild guild) => guild.AllianceId ?? guild.Id;

    private async Task<HashSet<(Guid, Guid)>> HostileSetAsync(MuDbContext db, CancellationToken cancellationToken)
    {
        lock (_lock) if (_hostile is not null) return _hostile;
        var rows = await db.Hostilities.Select(h => new { h.SideA, h.SideB }).ToListAsync(cancellationToken);
        var set = rows.Select(r => Pair(r.SideA, r.SideB)).ToHashSet();
        lock (_lock) return _hostile ??= set;
    }

    /// <summary>Os dois personagens (pelas guildas) estão em lados hostis?</summary>
    public async Task<bool> HostileAsync(MuDbContext db, Guid? guildA, Guid? guildB, CancellationToken cancellationToken)
    {
        if (guildA is not { } a || guildB is not { } b || a == b) return false;
        var set = await HostileSetAsync(db, cancellationToken);
        lock (_lock) if (set.Count == 0) return false;
        var guilds = await db.Guilds.Where(g => g.Id == a || g.Id == b).ToListAsync(cancellationToken);
        if (guilds.Count != 2) return false;
        var (sa, sb) = (SideOf(guilds.First(g => g.Id == a)), SideOf(guilds.First(g => g.Id == b)));
        lock (_lock) return sa != sb && set.Contains(Pair(sa, sb));
    }

    /// <summary>O lado hostil a esse (nulo = nenhum).</summary>
    public async Task<Guid?> RivalSideAsync(MuDbContext db, Guid side, CancellationToken cancellationToken)
    {
        var set = await HostileSetAsync(db, cancellationToken);
        lock (_lock)
            foreach (var (x, y) in set)
                if (x == side || y == side) return x == side ? y : x;
        return null;
    }

    public async Task SetHostileAsync(MuDbContext db, Guid sideA, Guid sideB, CancellationToken cancellationToken)
    {
        await HostileSetAsync(db, cancellationToken);
        db.Hostilities.Add(new GuildHostility { Id = Guid.NewGuid(), SideA = sideA, SideB = sideB, CreatedAt = _clock() });
        await db.SaveChangesAsync(cancellationToken);
        lock (_lock) _hostile!.Add(Pair(sideA, sideB));
    }

    public async Task EndHostileAsync(MuDbContext db, Guid side, CancellationToken cancellationToken)
    {
        await HostileSetAsync(db, cancellationToken);
        var rows = await db.Hostilities.Where(h => h.SideA == side || h.SideB == side).ToListAsync(cancellationToken);
        db.Hostilities.RemoveRange(rows);
        await db.SaveChangesAsync(cancellationToken);
        lock (_lock) _hostile!.RemoveWhere(p => p.Item1 == side || p.Item2 == side);
    }

    public War? WarOf(Guid guildId)
    {
        lock (_lock) return _wars.Find(w => w.Has(guildId) && w.Ends > _clock());
    }

    /// <summary>As duas guildas estão em guerra uma com a outra?</summary>
    public bool AtWar(Guid? a, Guid? b) =>
        a is { } ga && b is { } gb && ga != gb && WarOf(ga) is { } w && w.Has(gb);

    public (Guid From, string FromName)? PendingFor(Guid guildId)
    {
        lock (_lock)
            return _requests.TryGetValue(guildId, out var r) && _clock() - r.At < RequestLifetime ? (r.From, r.FromName) : null;
    }

    /// <summary>Por que essas guildas não podem entrar em guerra agora (nulo = podem).</summary>
    public string? DeclareProblem(Guid from, Guid to)
    {
        if (from == to) return "Não dá pra declarar guerra à própria guilda.";
        lock (_lock)
        {
            if (_wars.Exists(w => w.Ends > _clock() && (w.Has(from) || w.Has(to)))) return "Uma das guildas já está em guerra.";
            if (_lastEnded.TryGetValue(Pair(from, to), out var ended) && _clock() - ended < Cooldown)
                return $"Essas guildas guerrearam há pouco — esperem {Math.Ceiling((Cooldown - (_clock() - ended)).TotalHours)} h.";
        }
        return null;
    }

    public string? Declare(Guid from, string fromName, Guid to)
    {
        if (DeclareProblem(from, to) is { } problem) return problem;
        lock (_lock) _requests[to] = (from, fromName, _clock());
        return null;
    }

    /// <summary>O mestre da guilda desafiada responde. Devolve a guerra se começou.</summary>
    public (War? War, string? Error) Respond(Guid guildId, string guildName, bool accept)
    {
        (Guid From, string FromName, DateTimeOffset At) request;
        lock (_lock)
        {
            if (!_requests.TryGetValue(guildId, out request) || _clock() - request.At >= RequestLifetime)
                return (null, "Não há declaração de guerra pendente.");
            _requests.Remove(guildId);
            if (!accept) return (null, null);
        }
        if (DeclareProblem(request.From, guildId) is { } problem) return (null, problem);
        var war = new War(request.From, request.FromName, guildId, guildName, _clock() + Duration);
        lock (_lock) _wars.Add(war);
        return (war, null);
    }

    /// <summary>Abate na guerra: soma pro lado de quem matou.</summary>
    public War? RecordKill(Guid killerGuild, Guid victimGuild)
    {
        lock (_lock)
        {
            var war = _wars.Find(w => w.Ends > _clock() && w.Has(killerGuild) && w.Has(victimGuild));
            if (war is null) return null;
            if (war.A == killerGuild) war.KillsA++;
            else war.KillsB++;
            return war;
        }
    }

    /// <summary>Guerras que acabaram (o relógio chama): saem da lista e entram na espera de 24 h.</summary>
    public List<War> TakeFinished()
    {
        lock (_lock)
        {
            var done = _wars.Where(w => w.Ends <= _clock()).ToList();
            foreach (var w in done)
            {
                _wars.Remove(w);
                _lastEnded[Pair(w.A, w.B)] = w.Ends;
            }
            return done;
        }
    }

    public static string Result(War w) =>
        w.KillsA == w.KillsB ? $"Guerra {w.AName} × {w.BName} terminou empatada ({w.KillsA} × {w.KillsB})."
        : $"Guerra {w.AName} × {w.BName} terminou: {(w.KillsA > w.KillsB ? w.AName : w.BName)} venceu ({w.KillsA} × {w.KillsB})!";

    /// <summary>Avisa os membros conectados das guildas.</summary>
    public async Task AnnounceAsync(IEnumerable<Guid> guilds, string text, CancellationToken cancellationToken)
    {
        var ids = guilds.ToList();
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var online = world.OnlineIds();
        var members = await db.Characters.Where(c => c.GuildId != null && ids.Contains(c.GuildId.Value)).Select(c => c.Id).ToListAsync(cancellationToken);
        world.EnqueueChat(members.Where(online.Contains), new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", text));
    }
}

/// <summary>Relógio da guerra de guildas: a cada 10 s anuncia as que acabaram.</summary>
public sealed class GuildWarTicker(GuildWarService wars, ILogger<GuildWarTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                foreach (var war in wars.TakeFinished())
                {
                    await wars.AnnounceAsync([war.A, war.B], GuildWarService.Result(war), stoppingToken);
                    logger.LogInformation("{Result}", GuildWarService.Result(war));
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Falha no relógio da guerra de guildas.");
            }
        }
    }
}
