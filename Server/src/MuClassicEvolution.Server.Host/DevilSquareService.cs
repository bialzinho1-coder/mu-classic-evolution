using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Devil Square (decisão #101, Era 14b): o relógio (a cada 2 h nas horas ímpares, 5 min de entrada, 20 de jogo, 3 de saída),
/// quem entrou em cada praça, as ondas no tempo (acordam e param de renascer na hora do original), os pontos por abate e o
/// ranking com as recompensas no fim. Com <c>MU_EVENTS_DEBUG=1</c>, a Charon abre na hora e o tempo anda 6× mais rápido (teste).
/// </summary>
public sealed class DevilSquareService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, ILogger<DevilSquareService> logger)
    : IDevilSquareService
{
    private static bool Debug => BloodCastleService.DebugAllowed;
    private static double Speed => Debug ? 6 : 1;

    private sealed class Square(int number)
    {
        public int Number { get; } = number;
        public Dictionary<Guid, int> Scores { get; } = new();
        public int WavesStarted { get; set; }
        public int WavesStopped { get; set; }
        public void Reset() { Scores.Clear(); (WavesStarted, WavesStopped) = (0, 0); }
    }

    private readonly object _lock = new();
    private readonly Square[] _squares = Enumerable.Range(0, DevilSquareRules.Squares + 1).Select(s => new Square(s)).ToArray();
    private BloodCastlePhase _phase = BloodCastlePhase.Closed;
    private DateTimeOffset _start = DevilSquareRules.NextStart(DateTimeOffset.Now);
    private DateTimeOffset _phaseEnds;
    private bool _subscribed;

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        if (!_subscribed) { _subscribed = true; world.MonsterKilled += OnMonsterKilled; }
        var now = DateTimeOffset.Now;
        BloodCastlePhase phase;
        lock (_lock) phase = _phase;
        switch (phase)
        {
            case BloodCastlePhase.Closed when now >= _start - DevilSquareRules.EntryDuration:
                OpenEntry(now, _start);
                break;
            case BloodCastlePhase.Entry when now >= _start:
                lock (_lock) { _phase = BloodCastlePhase.Running; _phaseEnds = now + DevilSquareRules.GameDuration / Speed; }
                break;
            case BloodCastlePhase.Running when now >= _phaseEnds:
                await FinishAsync(cancellationToken);
                break;
            case BloodCastlePhase.Running:
                StepWaves(now);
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
            foreach (var s in _squares) s.Reset();
        }
        world.EnqueueChat(world.OnlineIds(), System($"O Devil Square abriu! Fale com a Charon, em Noria — começa em {(int)Math.Ceiling((start - now).TotalMinutes)} min."));
    }

    /// <summary>As ondas acordam e param de renascer nos minutos do original (contando do início).</summary>
    private void StepWaves(DateTimeOffset now)
    {
        var minutes = (now - _start).TotalMinutes * Speed;
        List<(int Square, int Wave, bool Start, List<Guid> Players)> changes = [];
        lock (_lock)
            foreach (var s in _squares.Where(s => s.Number > 0 && s.Scores.Count > 0))
            {
                while (s.WavesStarted < DevilSquareRules.Waves.Length && minutes >= DevilSquareRules.Waves[s.WavesStarted].Start)
                    changes.Add((s.Number, s.WavesStarted++, true, s.Scores.Keys.ToList()));
                while (s.WavesStopped < s.WavesStarted && minutes >= DevilSquareRules.Waves[s.WavesStopped].End)
                    changes.Add((s.Number, s.WavesStopped++, false, s.Scores.Keys.ToList()));
            }
        foreach (var (square, wave, start, players) in changes)
        {
            var map = DevilSquareRules.MapId(square);
            if (start)
            {
                world.SetAwake(map, m => !m.Dormant || DevilSquareRules.WaveOf(m.SpawnId) == wave);
                world.EnqueueChat(players, System(wave switch
                {
                    0 => $"O Devil Square {square} começou! Cada abate vale pontos (20 min).",
                    1 => "Vamos continuar com inimigos mais fortes!",
                    2 => "Ainda de pé? Tenho mais pra você!",
                    _ => "Cuidado com os chefes — faltam 5 minutos!",
                }));
            }
            else world.StopRespawning(map, m => DevilSquareRules.WaveOf(m.SpawnId) == wave);
        }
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
            _ => (false, "Ação do Devil Square desconhecida."),
        };
        return (result.Item1, result.Item2, View(me));
    }

    private (bool, string) DebugOpen()
    {
        lock (_lock) if (_phase != BloodCastlePhase.Closed) return (false, "O Devil Square já está aberto.");
        var now = DateTimeOffset.Now;
        OpenEntry(now, now + TimeSpan.FromSeconds(45));
        return (true, "Devil Square aberto pra teste (começa em 45 s; o tempo anda 6× mais rápido).");
    }

    private async Task<(bool, string)> EnterAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        lock (_lock)
            if (_phase != BloodCastlePhase.Entry) return (false, $"O Devil Square não está aberto. Próximo: {_start.ToLocalTime():HH:mm} (entrada 5 min antes).");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[DevilSquareRules.CharonNpcId], me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com a Charon, em Noria.");
        var square = DevilSquareRules.SquareFor(me.Class, me.Level);
        if (square == 0) return (false, "Você precisa de pelo menos nível 15 (MG/DL 10) pro Devil Square.");
        var invite = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == me.Id && i.TemplateId == DevilSquareRules.Invitation
            && (i.UpgradeLevel == square || (square == 1 && i.UpgradeLevel == 0)), cancellationToken);
        if (invite is null) return (false, $"Você precisa do Convite do Diabo +{square} (Devil Square {square}, níveis {DevilSquareRules.LevelRange(square)}).");
        lock (_lock)
        {
            var s = _squares[square];
            if (s.Scores.Count >= DevilSquareRules.MaxPlayers) return (false, $"O Devil Square {square} já está cheio.");
            s.Scores.TryAdd(me.Id, 0);
        }
        if (invite.Quantity > 1) invite.Quantity--;
        else db.Items.Remove(invite);
        var (x, y) = DevilSquareRules.Entrance;
        (me.MapId, me.PositionX, me.PositionY) = (DevilSquareRules.MapId(square), x, y);
        await db.SaveChangesAsync(cancellationToken);
        world.Relocate(me.Id, me.MapId, x, y);
        return (true, $"Você entrou no Devil Square {square}. Começa às {_start.ToLocalTime():HH:mm}.");
    }

    private void OnMonsterKilled(int mapId, int spawnId, Guid killer)
    {
        var square = DevilSquareRules.SquareOfMap(mapId);
        if (square == 0) return;
        lock (_lock)
            if (_phase == BloodCastlePhase.Running && _squares[square].Scores.ContainsKey(killer))
                _squares[square].Scores[killer] += DevilSquareRules.Points(spawnId);
    }

    /// <summary>Fim dos 20 minutos: ranking por praça e as recompensas do original.</summary>
    private async Task FinishAsync(CancellationToken cancellationToken)
    {
        List<(int Square, List<KeyValuePair<Guid, int>> Ranking)> results;
        lock (_lock)
        {
            results = _squares.Where(s => s.Number > 0 && s.Scores.Count > 0)
                .Select(s => (s.Number, s.Scores.OrderByDescending(kv => kv.Value).ToList())).ToList();
            _phase = BloodCastlePhase.Ending;
            _phaseEnds = DateTimeOffset.Now + DevilSquareRules.ExitDuration / Speed;
        }
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var (square, ranking) in results)
        {
            world.SetAwake(DevilSquareRules.MapId(square), _ => false);
            var podium = string.Join(" · ", ranking.Take(3).Select((kv, i) => $"{i + 1}º {world.Info(kv.Key)?.Name ?? "?"} ({kv.Value})"));
            for (var i = 0; i < ranking.Count; i++)
            {
                var (id, score) = (ranking[i].Key, ranking[i].Value);
                var ch = await db.Characters.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
                if (ch is null) continue;
                var (xp, zen) = score > 0 ? DevilSquareRules.Rewards[square][DevilSquareRules.RewardTier(i + 1, ranking.Count) - 1] : (0, 0);
                LevelProgression.ApplyExperience(ch, xp);
                ch.Zen += zen;
                world.EnqueueChat([id], System($"Devil Square {square} terminou! Você ficou em {i + 1}º com {score} pontos: +{xp:N0} XP, +{zen:N0} Zen. {podium}"));
            }
            logger.LogInformation("Devil Square {Square} terminou: {Podium}.", square, podium);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ExitAllAsync(CancellationToken cancellationToken)
    {
        List<Guid> players;
        lock (_lock)
        {
            players = _squares.SelectMany(s => s.Scores.Keys).ToList();
            foreach (var s in _squares) s.Reset();
            _phase = BloodCastlePhase.Closed;
            _start = DevilSquareRules.NextStart(DateTimeOffset.Now);
        }
        for (var s = 1; s <= DevilSquareRules.Squares; s++) world.SetAwake(DevilSquareRules.MapId(s), _ => false);
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var id in players)
        {
            var ch = await db.Characters.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (ch is null || !DevilSquareRules.IsDevilSquare(ch.MapId)) continue;
            var (map, x, y) = MapCatalog.RespawnPoint(ch.MapId);
            (ch.MapId, ch.PositionX, ch.PositionY) = (map, x, y);
            world.Teleport(id, map, x, y);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    public BloodCastleView View(Character me)
    {
        lock (_lock)
        {
            var inside = DevilSquareRules.SquareOfMap(me.MapId);
            var square = inside > 0 ? inside : DevilSquareRules.SquareFor(me.Class, me.Level);
            var now = DateTimeOffset.Now;
            var seconds = _phase is BloodCastlePhase.Closed or BloodCastlePhase.Entry
                ? (int)Math.Max(0, (_start - now).TotalSeconds)
                : (int)Math.Max(0, (_phaseEnds - now).TotalSeconds * Speed);
            var status = "";
            if (inside > 0 && _phase == BloodCastlePhase.Running && _squares[inside].Scores.TryGetValue(me.Id, out var score))
            {
                var rank = _squares[inside].Scores.Values.Count(v => v > score) + 1;
                status = $"{score} pontos · {rank}º de {_squares[inside].Scores.Count}";
            }
            return new BloodCastleView((byte)_phase, square, seconds, status, Debug, _start.ToLocalTime().ToString("HH:mm"));
        }
    }
}

/// <summary>Relógio do Devil Square (1 passo por segundo).</summary>
public sealed class DevilSquareTicker(DevilSquareService service, ILogger<DevilSquareTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await service.TickAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha no relógio do Devil Square."); }
        }
    }
}
