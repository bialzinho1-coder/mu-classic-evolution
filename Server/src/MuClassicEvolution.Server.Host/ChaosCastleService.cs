using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Chaos Castle (decisão #102, Era 14c): relógio (a cada 2 h às :30 das horas pares, 5 min de entrada, 10 de jogo, 1 de saída),
/// quem está vivo em cada castelo, os pontos, a área que encolhe (quem fica de fora cai; monstro de fora é puxado pra dentro),
/// as joias dos monstros e o vencedor. Lá dentro o PvP é livre, sem PK e sem penalidade. Com <c>MU_EVENTS_DEBUG=1</c>, abre na hora.
/// </summary>
public sealed class ChaosCastleService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, GroundItemRegistry groundItems,
    ILogger<ChaosCastleService> logger) : IChaosCastleService
{
    private static bool Debug => BloodCastleService.DebugAllowed;

    private sealed class Castle(int number)
    {
        public int Number { get; } = number;
        public HashSet<Guid> Alive { get; } = new();
        public Dictionary<Guid, int> Scores { get; } = new();
        public int Monsters { get; set; }
        public int Initial { get; set; }
        public int Stage { get; set; }
        public int Kills { get; set; }
        public Dictionary<int, int> JewelAtKill { get; } = new();
        public bool Done { get; set; }
        public DateTimeOffset? ExitAt { get; set; }
        public DateTimeOffset? ShrinkAt { get; set; }
        public void Reset()
        {
            Alive.Clear(); Scores.Clear(); JewelAtKill.Clear();
            (Monsters, Initial, Stage, Kills, Done, ExitAt, ShrinkAt) = (0, 0, 0, 0, false, null, null);
        }
    }

    private readonly object _lock = new();
    private readonly Random _random = new();
    private readonly Castle[] _castles = Enumerable.Range(0, ChaosCastleRules.Castles + 1).Select(c => new Castle(c)).ToArray();
    private BloodCastlePhase _phase = BloodCastlePhase.Closed;
    private DateTimeOffset _start = ChaosCastleRules.NextStart(DateTimeOffset.Now);
    private DateTimeOffset _phaseEnds;
    private bool _subscribed;

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    /// <summary>O personagem está jogando um Chaos Castle em andamento (PvP livre, sem PK)?</summary>
    public bool Fighting(Guid characterId)
    {
        lock (_lock) return _phase == BloodCastlePhase.Running && _castles.Any(c => !c.Done && c.Alive.Contains(characterId));
    }

    public bool Inside(Guid characterId)
    {
        lock (_lock) return _castles.Any(c => c.Scores.ContainsKey(characterId));
    }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        if (!_subscribed) { _subscribed = true; world.MonsterKilled += OnMonsterKilled; }
        var now = DateTimeOffset.Now;
        BloodCastlePhase phase;
        lock (_lock) phase = _phase;
        switch (phase)
        {
            case BloodCastlePhase.Closed when now >= _start - ChaosCastleRules.EntryDuration:
                OpenEntry(now, _start);
                break;
            case BloodCastlePhase.Entry when now >= _start:
                StartGame(now);
                break;
            case BloodCastlePhase.Running:
                await StepAsync(now >= _phaseEnds, cancellationToken);
                break;
            case BloodCastlePhase.Ending when now >= _phaseEnds:
                await ExitAllAsync(cancellationToken);
                break;
        }
    }

    private void OpenEntry(DateTimeOffset now, DateTimeOffset start)
    {
        lock (_lock)
        {
            _phase = BloodCastlePhase.Entry;
            _start = start;
            foreach (var c in _castles) c.Reset();
        }
        world.EnqueueChat(world.OnlineIds(), System($"O Chaos Castle abriu! Fale com o Guarda do Caos, em Lorencia — começa em {(int)Math.Ceiling((start - now).TotalMinutes)} min."));
    }

    private void StartGame(DateTimeOffset now)
    {
        List<(int Castle, List<Guid> Players)> started;
        lock (_lock)
        {
            _phase = BloodCastlePhase.Running;
            _phaseEnds = now + ChaosCastleRules.GameDuration;
            started = _castles.Where(c => c.Number > 0 && c.Alive.Count > 0).Select(c => (c.Number, c.Alive.ToList())).ToList();
            foreach (var (number, players) in started)
            {
                var c = _castles[number];
                (c.Monsters, c.Initial) = (ChaosCastleRules.MonsterCount, ChaosCastleRules.MonsterCount + players.Count);
                // Joias dos monstros (OpenMU): cada uma num abate sorteado.
                var (bless, soul) = ChaosCastleRules.MonsterJewels[number];
                var kills = Enumerable.Range(1, ChaosCastleRules.MonsterCount).OrderBy(_ => _random.Next()).ToList();
                for (var i = 0; i < bless + soul; i++) c.JewelAtKill[kills[i]] = i < bless ? JewelRules.Bless : JewelRules.Soul;
            }
        }
        foreach (var (number, players) in started)
        {
            var map = ChaosCastleRules.MapId(number);
            world.SetAwake(map, _ => true);
            world.StopRespawning(map, _ => true); // ninguém renasce no Chaos Castle
            world.EnqueueChat(players, System($"O Chaos Castle {number} começou! Todos contra todos — o último de pé vence (10 min)."));
        }
    }

    private async Task StepAsync(bool timeUp, CancellationToken cancellationToken)
    {
        List<(int Castle, int Stage, List<Guid> Players)> shrinks = [];
        List<(int Castle, int Stage, List<Guid> Players)> warnings = [];
        var now = DateTimeOffset.Now;
        List<int> ended = [];
        List<int> exits = [];
        lock (_lock)
            foreach (var c in _castles.Where(c => c.Number > 0 && c.Scores.Count > 0))
            {
                if (c.ExitAt is { } at && at <= DateTimeOffset.Now) { exits.Add(c.Number); continue; }
                if (c.Done) continue;
                // Quem desconectou (ou saiu do mapa por outro caminho) sai da disputa.
                c.Alive.RemoveWhere(id => world.Info(id) is not { } p || p.MapId != ChaosCastleRules.MapId(c.Number));
                // A borda desmorona com aviso: o estágio novo aparece (faixa vermelha) e cai depois de CollapseWarning.
                if (c.ShrinkAt is { } due && due <= now) { c.ShrinkAt = null; shrinks.Add((c.Number, c.Stage, c.Alive.ToList())); }
                var stage = ChaosCastleRules.StageFor(c.Alive.Count + c.Monsters, c.Initial);
                if (stage > c.Stage) { c.Stage = stage; c.ShrinkAt = now + ChaosCastleRules.CollapseWarning; warnings.Add((c.Number, stage, c.Alive.ToList())); }
                if (timeUp || c.Alive.Count == 0 || (c.Alive.Count == 1 && c.Monsters == 0)) ended.Add(c.Number);
            }
        foreach (var (number, stage, players) in warnings)
            world.EnqueueChat(players, System($"O castelo vai desmoronar em {ChaosCastleRules.CollapseWarning.TotalSeconds:0} s (estágio {stage}/3)! Corra pro centro — quem ficar na faixa vermelha cai."));
        foreach (var (number, stage, players) in shrinks) await ShrinkAsync(number, stage, players, cancellationToken);
        foreach (var number in ended) await FinishAsync(number, cancellationToken);
        foreach (var number in exits) await ExitCastleAsync(number, cancellationToken);
        bool anyLeft;
        lock (_lock) anyLeft = _castles.Any(c => c.Scores.Count > 0);
        if (!anyLeft || timeUp)
        {
            lock (_lock) { _phase = BloodCastlePhase.Ending; _phaseEnds = DateTimeOffset.Now + ChaosCastleRules.ExitDuration; }
        }
    }

    /// <summary>A área encolhe: quem está de fora cai (sem penalidade); monstro de fora é puxado pra dentro.</summary>
    private async Task ShrinkAsync(int number, int stage, List<Guid> players, CancellationToken cancellationToken)
    {
        var map = ChaosCastleRules.MapId(number);
        world.ClampMonsters(map, ChaosCastleRules.SafeArea(stage));
        world.EnqueueChat(players, System($"A borda desmoronou (estágio {stage}/3)!"));
        foreach (var id in players)
            if (world.Info(id) is { } p && p.MapId == map && !ChaosCastleRules.InSafeArea(stage, p.X, p.Y))
            {
                world.EnqueueChat([id], System("Você caiu do castelo!"));
                await EliminateAsync(id, cancellationToken);
            }
    }

    /// <summary>Tira o personagem da disputa (caiu, morreu): renasce fora, sem penalidade.</summary>
    private async Task EliminateAsync(Guid id, CancellationToken cancellationToken)
    {
        lock (_lock) foreach (var c in _castles) c.Alive.Remove(id);
        var (map, x, y) = world.KillPlayer(id);
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        if (await db.Characters.FirstOrDefaultAsync(c => c.Id == id, cancellationToken) is { } ch)
        {
            (ch.MapId, ch.PositionX, ch.PositionY) = (map, x, y);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private void OnMonsterKilled(int mapId, int spawnId, Guid killer)
    {
        var number = ChaosCastleRules.CastleOfMap(mapId);
        if (number == 0) return;
        int? jewel = null;
        lock (_lock)
        {
            var c = _castles[number];
            if (_phase != BloodCastlePhase.Running || c.Done) return;
            c.Monsters = Math.Max(0, c.Monsters - 1);
            if (c.Scores.ContainsKey(killer)) c.Scores[killer] += ChaosCastleRules.MonsterKillPoints;
            if (c.JewelAtKill.TryGetValue(++c.Kills, out var j)) jewel = j;
        }
        if (jewel is { } template && world.Get(mapId, spawnId) is { } m)
            groundItems.Drop(mapId, (int)m.X, (int)m.Y, template, 0, false);
    }

    /// <summary>PvP lá dentro: +1 ponto pra quem derrubou; quem caiu sai da disputa (chamado pelo <see cref="WorldPvpService"/>).</summary>
    public void OnPlayerKilled(Guid killer, Guid victim)
    {
        lock (_lock)
            foreach (var c in _castles.Where(c => c.Alive.Contains(victim)))
            {
                c.Alive.Remove(victim);
                if (c.Scores.ContainsKey(killer)) c.Scores[killer] += ChaosCastleRules.PlayerKillPoints;
            }
    }

    /// <summary>Monstro matou: sai da disputa.</summary>
    public void OnPlayerDied(Guid victim)
    {
        lock (_lock) foreach (var c in _castles) c.Alive.Remove(victim);
    }

    private async Task FinishAsync(int number, CancellationToken cancellationToken)
    {
        List<(Guid Id, int Score, bool Alive)> ranking;
        lock (_lock)
        {
            var c = _castles[number];
            c.Done = true;
            c.ExitAt = DateTimeOffset.Now + ChaosCastleRules.ExitDuration;
            ranking = c.Scores.Select(kv => (kv.Key, kv.Value, c.Alive.Contains(kv.Key)))
                .OrderByDescending(r => r.Item3).ThenByDescending(r => r.Value).ToList();
        }
        world.SetAwake(ChaosCastleRules.MapId(number), _ => false);
        if (ranking.Count == 0) return;
        var winner = ranking[0].Alive ? ranking[0].Id : (Guid?)null;
        var names = string.Join(" · ", ranking.Take(3).Select((r, i) => $"{i + 1}º {world.Info(r.Id)?.Name ?? "?"} ({r.Score}{(r.Alive ? "" : ", caiu")})"));
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        if (winner is { } w && await db.Characters.FirstOrDefaultAsync(c => c.Id == w, cancellationToken) is { } champ)
        {
            var (xp, zen) = ChaosCastleRules.WinnerReward(number);
            LevelProgression.ApplyExperience(champ, xp);
            champ.Zen += zen;
            var prize = "";
            if (_random.NextDouble() < ChaosCastleRules.WinnerJewelChance)
            {
                var jewel = ChaosCastleRules.WinnerJewels[_random.Next(0, ChaosCastleRules.WinnerJewels.Length)];
                var items = await db.Items.Where(i => i.CharacterId == w).ToListAsync(cancellationToken);
                if (InventoryRules.PlanAdd(items, jewel, 1) is { } plan)
                {
                    foreach (var created in InventoryRules.ApplyAdd(items, plan, w, jewel)) db.Items.Add(created);
                    prize = $" e uma {ItemCatalog.Templates[jewel].Name}";
                }
            }
            await db.SaveChangesAsync(cancellationToken);
            world.EnqueueChat([w], System($"Você venceu o Chaos Castle {number}! +{xp:N0} XP, +{zen:N0} Zen{prize}."));
        }
        world.EnqueueChat(ranking.Select(r => r.Id), System($"Chaos Castle {number} terminou: {names}. Saída em 1 minuto."));
        logger.LogInformation("Chaos Castle {Castle} terminou: {Ranking}.", number, names);
    }

    private async Task ExitCastleAsync(int number, CancellationToken cancellationToken)
    {
        List<Guid> players;
        lock (_lock)
        {
            players = _castles[number].Scores.Keys.ToList();
            _castles[number].Reset();
        }
        world.SetAwake(ChaosCastleRules.MapId(number), _ => false);
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var id in players)
        {
            var ch = await db.Characters.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (ch is null || !ChaosCastleRules.IsChaosCastle(ch.MapId)) continue;
            var (map, x, y) = MapCatalog.RespawnPoint(ch.MapId);
            (ch.MapId, ch.PositionX, ch.PositionY) = (map, x, y);
            world.Teleport(id, map, x, y);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ExitAllAsync(CancellationToken cancellationToken)
    {
        for (var c = 1; c <= ChaosCastleRules.Castles; c++) await ExitCastleAsync(c, cancellationToken);
        lock (_lock) { _phase = BloodCastlePhase.Closed; _start = ChaosCastleRules.NextStart(DateTimeOffset.Now); }
    }

    public async Task<(bool Success, string Message, BloodCastleView View)> HandleAsync(Guid characterId, byte action, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", default);
        (bool, string) result = action switch
        {
            0 => (true, ""),
            1 => await EnterAsync(db, me, cancellationToken),
            3 when Debug => DebugOpen(),
            _ => (false, "Ação do Chaos Castle desconhecida."),
        };
        return (result.Item1, result.Item2, View(me));
    }

    private (bool, string) DebugOpen()
    {
        lock (_lock) if (_phase != BloodCastlePhase.Closed) return (false, "O Chaos Castle já está aberto.");
        var now = DateTimeOffset.Now;
        OpenEntry(now, now + TimeSpan.FromSeconds(45));
        return (true, "Chaos Castle aberto pra teste (começa em 45 s).");
    }

    private async Task<(bool, string)> EnterAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        lock (_lock)
            if (_phase != BloodCastlePhase.Entry) return (false, $"O Chaos Castle não está aberto. Próximo: {_start.ToLocalTime():HH:mm} (entrada 5 min antes).");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[ChaosCastleRules.NpcId], me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com o Guarda do Caos, em Lorencia.");
        var number = ChaosCastleRules.CastleFor(me.Class, me.Level);
        if (number == 0) return (false, "Você precisa de pelo menos nível 15 pro Chaos Castle.");
        var armor = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == me.Id && i.TemplateId == ChaosCastleRules.GuardsmanArmor && i.EquippedSlot == null, cancellationToken);
        if (armor is null) return (false, "Você precisa da Armadura do Guardião (a Lumen vende).");
        var fee = ChaosCastleRules.Fee[number];
        if (me.Zen < fee) return (false, $"A entrada do Chaos Castle {number} custa {fee:N0} Zen.");
        lock (_lock)
        {
            var c = _castles[number];
            if (c.Scores.Count >= ChaosCastleRules.MaxPlayers) return (false, $"O Chaos Castle {number} já está cheio.");
            c.Scores.TryAdd(me.Id, 0);
            c.Alive.Add(me.Id);
        }
        db.Items.Remove(armor);
        me.Zen -= fee;
        var (x, y) = ChaosCastleRules.Entrance;
        (me.MapId, me.PositionX, me.PositionY) = (ChaosCastleRules.MapId(number), x + _random.Next(-60, 61), y + _random.Next(-60, 61));
        await db.SaveChangesAsync(cancellationToken);
        world.Teleport(me.Id, me.MapId, me.PositionX, me.PositionY); // cada um num canto sorteado: o cliente vai pra lá pelo teleporte
        return (true, $"Você entrou no Chaos Castle {number} ({fee:N0} Zen). Começa às {_start.ToLocalTime():HH:mm}.");
    }

    public BloodCastleView View(Character me)
    {
        lock (_lock)
        {
            var inside = ChaosCastleRules.CastleOfMap(me.MapId);
            var number = inside > 0 ? inside : ChaosCastleRules.CastleFor(me.Class, me.Level);
            var now = DateTimeOffset.Now;
            var seconds = _phase is BloodCastlePhase.Closed or BloodCastlePhase.Entry ? (int)Math.Max(0, (_start - now).TotalSeconds) : (int)Math.Max(0, (_phaseEnds - now).TotalSeconds);
            var status = "";
            if (inside > 0 && _phase == BloodCastlePhase.Running)
            {
                var c = _castles[inside];
                status = $"estágio {c.Stage} · {c.Alive.Count} vivos · {c.Monsters} monstros · {c.Scores.GetValueOrDefault(me.Id)} pts";
            }
            return new BloodCastleView((byte)_phase, number, seconds, status, Debug, _start.ToLocalTime().ToString("HH:mm"));
        }
    }
}

/// <summary>Relógio do Chaos Castle (1 passo por segundo).</summary>
public sealed class ChaosCastleTicker(ChaosCastleService service, ILogger<ChaosCastleTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await service.TickAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha no relógio do Chaos Castle."); }
        }
    }
}
