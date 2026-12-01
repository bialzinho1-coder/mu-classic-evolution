using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

public enum BloodCastlePhase : byte { Closed = 0, Entry = 1, Running = 2, Ending = 3 }

/// <summary>
/// Blood Castle (decisão #100, Era 14a): o relógio (a cada 2 h, 5 min de entrada, 20 de jogo, 1 de saída), quem entrou em
/// cada castelo, as fases (abates → portão → Feiticeiros → Estátua → Arma do Arcanjo → Arcanjo) e as recompensas do original.
/// Os monstros de cada castelo ficam adormecidos no <see cref="MonsterWorld"/> e acordam conforme a fase. Com a variável de
/// ambiente <c>MU_EVENTS_DEBUG=1</c>, o Mensageiro também abre o evento na hora (pra testar).
/// </summary>
public sealed class BloodCastleService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, GroundItemRegistry groundItems,
    PartyRegistry parties, ILogger<BloodCastleService> logger) : IBloodCastleService
{
    public static bool DebugAllowed => Environment.GetEnvironmentVariable("MU_EVENTS_DEBUG") == "1";

    private sealed class Castle(int tier)
    {
        public int Tier { get; } = tier;
        public HashSet<Guid> Players { get; } = new();
        public int Kills { get; set; }
        public int KillQuota { get; set; }
        public int Sorcerers { get; set; }
        public int SorcererQuota { get; set; }
        public bool GateOpen { get; set; }
        public bool GateDown { get; set; }
        public bool StatueUp { get; set; }
        public bool StatueDown { get; set; }
        public Guid? GateKiller { get; set; }
        public Guid? StatueKiller { get; set; }
        public Guid? Winner { get; set; }
        public DateTimeOffset? ExitAt { get; set; } // terminou: todo mundo sai 1 min depois
        public void Reset()
        {
            ExitAt = null;
            Players.Clear();
            (Kills, KillQuota, Sorcerers, SorcererQuota) = (0, 0, 0, 0);
            (GateOpen, GateDown, StatueUp, StatueDown) = (false, false, false, false);
            (GateKiller, StatueKiller, Winner) = (null, null, null);
        }
    }

    private readonly object _lock = new();
    private readonly Castle[] _castles = Enumerable.Range(0, BloodCastleRules.Tiers + 1).Select(t => new Castle(t)).ToArray();
    private BloodCastlePhase _phase = BloodCastlePhase.Closed;
    private DateTimeOffset _start = BloodCastleRules.NextStart(DateTimeOffset.Now);
    private DateTimeOffset _phaseEnds;
    private bool _subscribed;

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    private void EnsureSubscribed()
    {
        if (_subscribed) return;
        _subscribed = true;
        world.MonsterKilled += OnMonsterKilled;
    }

    // --- relógio -------------------------------------------------------------------------------

    /// <summary>Chamado a cada segundo pelo <see cref="BloodCastleTicker"/>.</summary>
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        EnsureSubscribed();
        var now = DateTimeOffset.Now;
        BloodCastlePhase phase;
        lock (_lock) phase = _phase;
        switch (phase)
        {
            case BloodCastlePhase.Closed when now >= _start - BloodCastleRules.EntryDuration:
                OpenEntry(now, _start);
                break;
            case BloodCastlePhase.Entry when now >= _start:
                StartGame(now);
                break;
            case BloodCastlePhase.Running when now >= _phaseEnds:
                await FinishAllAsync(cancellationToken);
                break;
            case BloodCastlePhase.Running:
                // Castelo que terminou antes (arma entregue): os jogadores saem 1 min depois, cada castelo por si.
                List<int> done;
                lock (_lock) done = _castles.Where(c => c.ExitAt is { } at && at <= now).Select(c => c.Tier).ToList();
                foreach (var tier in done) await ExitCastleAsync(tier, cancellationToken);
                bool anyLeft;
                lock (_lock) anyLeft = _castles.Any(c => c.Players.Count > 0);
                if (!anyLeft) await ExitAllAsync(cancellationToken);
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
        world.EnqueueChat(world.OnlineIds(), System($"O Blood Castle abriu! Fale com o Mensageiro do Arcanjo, em Devias — começa em {(int)Math.Ceiling((start - now).TotalMinutes)} min."));
    }

    private void StartGame(DateTimeOffset now)
    {
        List<(Castle Castle, List<Guid> Players)> running;
        lock (_lock)
        {
            _phase = BloodCastlePhase.Running;
            _phaseEnds = now + BloodCastleRules.GameDuration;
            running = _castles.Where(c => c.Tier > 0 && c.Players.Count > 0).Select(c => (c, c.Players.ToList())).ToList();
            foreach (var (c, players) in running)
            {
                c.KillQuota = (DebugAllowed ? 5 : BloodCastleRules.KillsPerPlayerBeforeGate) * players.Count; // em teste, cota menor
                c.SorcererQuota = BloodCastleRules.SorcerersPerPlayerAfterGate * players.Count;
            }
        }
        foreach (var (c, players) in running)
        {
            world.SetAwake(BloodCastleRules.MapId(c.Tier), m => BloodCastleRules.IsWave(m.SpawnId));
            world.EnqueueChat(players, System($"O Blood Castle {c.Tier} começou! Derrubem {c.KillQuota} monstros pra abrir o portão (20 min)."));
        }
        logger.LogInformation("Blood Castle começou ({Castles} castelo(s) com jogadores).", running.Count);
    }

    // --- entrada e entrega ---------------------------------------------------------------------

    public async Task<(bool Success, string Message, BloodCastleView View)> HandleAsync(Guid characterId, byte action, CancellationToken cancellationToken)
    {
        EnsureSubscribed();
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", View(null));
        (bool, string) result = action switch
        {
            0 => (true, ""),
            1 => await EnterAsync(db, me, cancellationToken),
            2 => await DeliverAsync(db, me, cancellationToken),
            3 when DebugAllowed => DebugOpen(),
            _ => (false, "Ação do Blood Castle desconhecida."),
        };
        return (result.Item1, result.Item2, View(me));
    }

    private (bool, string) DebugOpen()
    {
        lock (_lock)
            if (_phase != BloodCastlePhase.Closed) return (false, "O Blood Castle já está aberto.");
        var now = DateTimeOffset.Now;
        OpenEntry(now, now + TimeSpan.FromSeconds(60)); // teste: 1 min de entrada
        return (true, "Blood Castle aberto pra teste (começa em 1 min).");
    }

    private async Task<(bool, string)> EnterAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        lock (_lock)
            if (_phase != BloodCastlePhase.Entry) return (false, $"O Blood Castle não está aberto. Próximo: {_start.ToLocalTime():HH:mm} (entrada 5 min antes).");
        var npc = ShopCatalog.Npcs[BloodCastleRules.MessengerNpcId];
        if (!ShopCatalog.IsNear(npc, me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com o Mensageiro do Arcanjo, em Devias.");
        var tier = BloodCastleRules.TierFor(me.Class, me.Level);
        if (tier == 0) return (false, "Você precisa de pelo menos nível 15 (MG/DL 10) pro Blood Castle.");
        var cloak = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == me.Id && i.TemplateId == BloodCastleRules.Cloak && i.UpgradeLevel == tier, cancellationToken);
        if (cloak is null) return (false, $"Você precisa da Capa da Invisibilidade +{tier} (Blood Castle {tier}, níveis {BloodCastleRules.LevelRange(tier)}).");
        lock (_lock)
        {
            var castle = _castles[tier];
            if (castle.Players.Count >= BloodCastleRules.MaxPlayers) return (false, $"O Blood Castle {tier} já está cheio.");
            castle.Players.Add(me.Id);
        }
        if (cloak.Quantity > 1) cloak.Quantity--;
        else db.Items.Remove(cloak);
        var (x, y) = BloodCastleRules.Entrance;
        (me.MapId, me.PositionX, me.PositionY) = (BloodCastleRules.MapId(tier), x, y);
        await db.SaveChangesAsync(cancellationToken);
        world.Relocate(me.Id, me.MapId, x, y);
        return (true, $"Você entrou no Blood Castle {tier}. Começa às {_start.ToLocalTime():HH:mm}.");
    }

    /// <summary>Entregar a Arma do Arcanjo ao Arcanjo: vitória.</summary>
    private async Task<(bool, string)> DeliverAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        var tier = BloodCastleRules.TierOfMap(me.MapId);
        if (tier == 0) return (false, "O Arcanjo está dentro do Blood Castle.");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[BloodCastleRules.ArchangelNpcId(tier)], me.MapId, me.PositionX, me.PositionY)) return (false, "Chegue mais perto do Arcanjo.");
        var weapon = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == me.Id && i.TemplateId == BloodCastleRules.ArchangelWeapon, cancellationToken);
        if (weapon is null) return (false, "Arcanjo: \"Traga a minha arma — a Estátua do Santo a guarda.\"");
        lock (_lock)
        {
            if (_phase != BloodCastlePhase.Running || _castles[tier].Winner is not null) return (false, "O Blood Castle já terminou.");
            _castles[tier].Winner = me.Id;
        }
        db.Items.Remove(weapon);
        await db.SaveChangesAsync(cancellationToken);
        await FinishAsync(tier, cancellationToken);
        return (true, "Arcanjo: \"Obrigado, herói! Minha arma voltou.\"");
    }

    // --- fases ---------------------------------------------------------------------------------

    private void OnMonsterKilled(int mapId, int spawnId, Guid killer)
    {
        var tier = BloodCastleRules.TierOfMap(mapId);
        if (tier == 0) return;
        string? announce = null;
        Action? wake = null;
        List<Guid> players;
        lock (_lock)
        {
            var c = _castles[tier];
            if (_phase != BloodCastlePhase.Running || c.Winner is not null) return;
            players = c.Players.ToList();
            if (BloodCastleRules.IsWave(spawnId) && !c.GateOpen && ++c.Kills >= c.KillQuota)
            {
                c.GateOpen = true;
                announce = "O portão do castelo está vulnerável — derrubem o Portão do Castelo!";
                wake = () =>
                {
                    world.SetAwake(mapId, m => m.SpawnId == BloodCastleRules.GateSpawn || BloodCastleRules.IsWave(m.SpawnId));
                    world.StopRespawning(mapId, m => BloodCastleRules.IsWave(m.SpawnId)); // a ponte abriu: as ondas não voltam mais
                };
            }
            else if (spawnId == BloodCastleRules.GateSpawn && !c.GateDown)
            {
                (c.GateDown, c.GateKiller) = (true, killer);
                announce = $"O portão caiu! Agora os Feiticeiros Espirituais ({c.SorcererQuota}).";
                wake = () => world.SetAwake(mapId, m => BloodCastleRules.IsSorcerer(m.SpawnId));
            }
            else if (BloodCastleRules.IsSorcerer(spawnId) && c.GateDown && !c.StatueUp && ++c.Sorcerers >= c.SorcererQuota)
            {
                c.StatueUp = true;
                announce = "A Estátua do Santo apareceu! Quebrem-na pra achar a Arma do Arcanjo.";
                wake = () =>
                {
                    world.SetAwake(mapId, m => m.SpawnId == BloodCastleRules.StatueSpawn || BloodCastleRules.IsSorcerer(m.SpawnId));
                    world.StopRespawning(mapId, m => BloodCastleRules.IsSorcerer(m.SpawnId));
                };
            }
            else if (spawnId == BloodCastleRules.StatueSpawn && !c.StatueDown)
            {
                (c.StatueDown, c.StatueKiller) = (true, killer);
                announce = "A estátua caiu e a Arma do Arcanjo está no chão! Levem-na ao Arcanjo.";
                var (x, y) = BloodCastleRules.Statue;
                groundItems.Drop(mapId, x, y, BloodCastleRules.ArchangelWeapon, 0, false);
            }
        }
        wake?.Invoke();
        if (announce is not null) world.EnqueueChat(players, System(announce));
    }

    /// <summary>O tempo acabou: fecha todos os castelos em andamento (sem vencedor onde ninguém entregou a arma).</summary>
    private async Task FinishAllAsync(CancellationToken cancellationToken)
    {
        List<int> tiers;
        lock (_lock) tiers = _castles.Where(c => c.Tier > 0 && c.Players.Count > 0 && c.Winner is null).Select(c => c.Tier).ToList();
        foreach (var tier in tiers) await FinishAsync(tier, cancellationToken);
        lock (_lock)
        {
            _phase = BloodCastlePhase.Ending;
            _phaseEnds = DateTimeOffset.Now + BloodCastleRules.ExitDuration;
        }
    }

    /// <summary>Recompensas do original (OpenMU) e fim do castelo.</summary>
    private async Task FinishAsync(int tier, CancellationToken cancellationToken)
    {
        Castle c;
        List<Guid> players;
        double secondsLeft;
        lock (_lock)
        {
            c = _castles[tier];
            players = c.Players.ToList();
            secondsLeft = Math.Max(0, (_phaseEnds - DateTimeOffset.Now).TotalSeconds);
        }
        world.SetAwake(BloodCastleRules.MapId(tier), _ => false);
        var reward = BloodCastleRules.Rewards[tier];
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var winners = c.Winner is { } w ? parties.MembersOf(w).Append(w).Where(players.Contains).ToHashSet() : [];
        foreach (var id in players)
        {
            var ch = await db.Characters.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (ch is null) continue;
            long xp = 0, zen;
            if (c.GateKiller == id) xp += reward.GateXp;
            if (c.StatueKiller == id) xp += reward.StatueXp;
            if (winners.Contains(id))
            {
                xp += reward.SuccessXp + (long)(reward.XpPerSecondLeft * secondsLeft);
                zen = reward.WinnerZen;
                var items = await db.Items.Where(i => i.CharacterId == id).ToListAsync(cancellationToken);
                if (InventoryRules.PlanAdd(items, ChaosMixRules.Chaos, 1) is { } plan)
                    foreach (var created in InventoryRules.ApplyAdd(items, plan, id, ChaosMixRules.Chaos)) db.Items.Add(created);
            }
            else zen = reward.LoserZen;
            LevelProgression.ApplyExperience(ch, xp);
            ch.Zen += zen;
            world.EnqueueChat([id], System(winners.Contains(id)
                ? $"Vitória no Blood Castle {tier}! +{xp:N0} XP, +{zen:N0} Zen e uma Joia do Caos."
                : $"Blood Castle {tier} terminou{(c.Winner is null ? " sem a arma entregue" : "")}. +{xp:N0} XP, +{zen:N0} Zen."));
        }
        await db.SaveChangesAsync(cancellationToken);
        lock (_lock) c.ExitAt = DateTimeOffset.Now + BloodCastleRules.ExitDuration;
        world.EnqueueChat(players, System("Você sai do castelo em 1 minuto."));
        logger.LogInformation("Blood Castle {Tier} terminou: {Result}.", tier, c.Winner is null ? "sem vencedor" : "vitória");
    }

    /// <summary>Fim do tempo de saída: todo mundo volta pra Devias, as Armas do Arcanjo somem e o próximo horário é marcado.</summary>
    private async Task ExitAllAsync(CancellationToken cancellationToken)
    {
        for (var tier = 1; tier <= BloodCastleRules.Tiers; tier++) await ExitCastleAsync(tier, cancellationToken);
        lock (_lock)
        {
            _phase = BloodCastlePhase.Closed;
            _start = BloodCastleRules.NextStart(DateTimeOffset.Now);
        }
    }

    /// <summary>Os jogadores de um castelo voltam pra Devias e as Armas do Arcanjo somem.</summary>
    private async Task ExitCastleAsync(int tier, CancellationToken cancellationToken)
    {
        List<Guid> players;
        lock (_lock)
        {
            players = _castles[tier].Players.ToList();
            _castles[tier].Reset();
        }
        world.SetAwake(BloodCastleRules.MapId(tier), _ => false);
        if (players.Count == 0) return;
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var id in players)
        {
            var ch = await db.Characters.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (ch is null || !BloodCastleRules.IsBloodCastle(ch.MapId)) continue;
            var (map, x, y) = MapCatalog.RespawnPoint(ch.MapId);
            (ch.MapId, ch.PositionX, ch.PositionY) = (map, x, y);
            world.Teleport(id, map, x, y);
        }
        db.Items.RemoveRange(db.Items.Where(i => players.Contains(i.CharacterId) && i.TemplateId == BloodCastleRules.ArchangelWeapon));
        await db.SaveChangesAsync(cancellationToken);
    }

    // --- visão ---------------------------------------------------------------------------------

    public BloodCastleView View(Character? me)
    {
        lock (_lock)
        {
            var tier = me is null ? 0 : BloodCastleRules.TierOfMap(me.MapId) is > 0 and var t ? t : BloodCastleRules.TierFor(me.Class, me.Level);
            var c = _castles[Math.Clamp(tier, 0, BloodCastleRules.Tiers)];
            var now = DateTimeOffset.Now;
            var seconds = _phase switch
            {
                BloodCastlePhase.Closed or BloodCastlePhase.Entry => (int)Math.Max(0, (_start - now).TotalSeconds),
                _ => (int)Math.Max(0, (_phaseEnds - now).TotalSeconds),
            };
            var status = _phase != BloodCastlePhase.Running || c.Players.Count == 0 ? ""
                : c.Winner is not null ? "Arma entregue — vitória!"
                : c.StatueDown ? "Leve a Arma do Arcanjo ao Arcanjo"
                : c.StatueUp ? "Quebrem a Estátua do Santo"
                : c.GateDown ? $"Feiticeiros: {c.Sorcerers}/{c.SorcererQuota}"
                : c.GateOpen ? "Derrubem o Portão do Castelo"
                : $"Monstros: {c.Kills}/{c.KillQuota}";
            return new BloodCastleView((byte)_phase, tier, seconds, status, DebugAllowed, _start.ToLocalTime().ToString("HH:mm"));
        }
    }
}

/// <summary>Relógio do Blood Castle (1 passo por segundo).</summary>
public sealed class BloodCastleTicker(BloodCastleService service, ILogger<BloodCastleTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await service.TickAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha no relógio do Blood Castle."); }
        }
    }
}
