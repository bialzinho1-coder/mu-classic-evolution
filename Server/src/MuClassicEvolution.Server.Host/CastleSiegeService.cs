using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Castle Siege (decisão #103, Era 14d) — ver <see cref="CastleSiegeRules"/>. O calendário é semanal (hora local); em teste
/// (<c>MU_EVENTS_DEBUG=1</c>) o Guarda do Cerco pula pra próxima fase e o cerco dura 10 minutos. Portões e estátuas são monstros
/// parados do mapa (só os atacantes conseguem bater, durante o cerco); o lado de cada um sai da aliança da guilda.
/// </summary>
public sealed class CastleSiegeService : ICastleSiegeService
{
    private static readonly TimeSpan DebugBattle = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan DebugRest = TimeSpan.FromMinutes(1);
    private static bool Debug => BloodCastleService.DebugAllowed;

    private readonly IDbContextFactory<MuDbContext> _dbContextFactory;
    private readonly MonsterWorld _world;
    private readonly ILogger<CastleSiegeService> _logger;
    private readonly Func<DateTimeOffset> _clock;
    private readonly object _lock = new();

    private (SiegePhase Phase, DateTimeOffset Ends)? _debug;
    private SiegePhase? _last;

    // Cerco em andamento.
    private Guid? _holder;           // aliança que está com o selo (defende)
    private Guid? _holderGuild;      // guilda que registrou (ou a dona do castelo)
    private string _holderName = "";
    private readonly HashSet<Guid> _attackers = new();
    private readonly Dictionary<Guid, (Guid Alliance, Guid Guild, bool Master)> _onMap = new();
    private string _defenderNames = "", _attackerNames = "";
    private Guid? _sealer;
    private Guid _sealAlliance;
    private DateTimeOffset _sealStart;

    public CastleSiegeService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, ILogger<CastleSiegeService> logger)
    {
        (_dbContextFactory, _world, _logger, _clock) = (dbContextFactory, world, logger, () => DateTimeOffset.Now);
        world.HitAllowed = CanHit;
        world.RespawnOverride = RespawnFor;
        world.MonsterKilled += OnStructureDown;
    }

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    private static Guid AllianceKey(Guild guild) => guild.AllianceId ?? guild.Id;

    /// <summary>Chave do ciclo no banco: o domingo 0h local, gravado em UTC (o PostgreSQL só aceita offset 0).</summary>
    private static DateTimeOffset CycleKey(DateTimeOffset now) => CastleSiegeRules.CycleStart(now).ToUniversalTime();

    public (SiegePhase Phase, DateTimeOffset Ends) Phase(DateTimeOffset now)
    {
        lock (_lock)
        {
            if (_debug is { } d)
            {
                if (now < d.Ends) return d;
                _debug = null;
            }
        }
        return CastleSiegeRules.PhaseAt(now);
    }

    public bool InBattle { get { lock (_lock) return _last == SiegePhase.Battle; } }

    /// <summary>Lado de quem está no Vale de Loren durante o cerco.</summary>
    public SiegeSide SideOf(Guid characterId)
    {
        lock (_lock) return SideLocked(characterId);
    }

    private SiegeSide SideLocked(Guid characterId)
    {
        if (_last != SiegePhase.Battle || !_onMap.TryGetValue(characterId, out var me)) return SiegeSide.None;
        if (_holder == me.Alliance) return SiegeSide.Defender;
        return _attackers.Contains(me.Alliance) ? SiegeSide.Attacker : SiegeSide.None;
    }

    /// <summary>Os dois estão no cerco: inimigos (PvP sem PK) ou aliados (não se atacam)? Nulo = não é luta do cerco.</summary>
    public bool? Enemies(Guid a, Guid b)
    {
        lock (_lock)
        {
            if (SideLocked(a) == SiegeSide.None || SideLocked(b) == SiegeSide.None) return null;
            return _onMap[a].Alliance != _onMap[b].Alliance;
        }
    }

    private bool CanHit(int mapId, int spawnId, Guid attacker) =>
        !CastleSiegeRules.IsStructure(mapId, spawnId) || SideOf(attacker) == SiegeSide.Attacker;

    /// <summary>Por que esse personagem não pode bater nos portões/estátuas (nulo = pode).</summary>
    public string? StructureProblem(Guid characterId) => SideOf(characterId) switch
    {
        SiegeSide.Attacker => null,
        _ when !InBattle => "O castelo só pode ser atacado durante o Castle Siege (sábado, 21h).",
        SiegeSide.Defender => "Você defende o castelo.",
        _ => "Só as guildas inscritas no cerco atacam o castelo.",
    };

    private (int MapId, int X, int Y)? RespawnFor(Guid characterId, int mapId)
    {
        if (mapId != CastleSiegeRules.MapId) return null;
        return SideOf(characterId) switch
        {
            SiegeSide.Defender => (mapId, CastleSiegeRules.DefenderSpawn.X, CastleSiegeRules.DefenderSpawn.Y),
            SiegeSide.Attacker => (mapId, CastleSiegeRules.AttackerCamp.X, CastleSiegeRules.AttackerCamp.Y),
            _ => null,
        };
    }

    private void OnStructureDown(int mapId, int spawnId, Guid killer)
    {
        if (!CastleSiegeRules.IsStructure(mapId, spawnId)) return;
        var who = _world.Info(killer)?.Name ?? "Alguém";
        var name = CastleSiegeRules.Structures[spawnId - 1].Name;
        var statuesLeft = Enumerable.Range(4, 4).Count(s => s != spawnId && _world.Get(mapId, s) is { Alive: true });
        var text = CastleSiegeRules.IsGate(spawnId) ? $"{who} derrubou o {name}! O castelo está aberto."
            : statuesLeft > 0 ? $"{who} derrubou uma Estátua Guardiã ({4 - statuesLeft}/4)."
            : $"{who} derrubou a última Estátua Guardiã — o escudo da Torre do Dragão caiu!";
        _world.EnqueueChat(PlayersOnMap(), System(text));
    }

    private List<Guid> PlayersOnMap() =>
        _world.OnlineIds().Where(id => _world.Info(id) is { MapId: CastleSiegeRules.MapId }).ToList();

    // --- relógio ----------------------------------------------------------------------------------------------------------

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        var now = _clock();
        var (phase, _) = Phase(now);
        SiegePhase? last;
        lock (_lock) last = _last;
        if (last != phase)
        {
            if (last is not null || phase == SiegePhase.Battle) await EnterPhaseAsync(phase, last, now, cancellationToken);
            else lock (_lock) _last = phase;
        }
        if (phase == SiegePhase.Battle) await BattleStepAsync(now, cancellationToken);
    }

    private async Task EnterPhaseAsync(SiegePhase phase, SiegePhase? last, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (last == SiegePhase.Battle) await EndBattleAsync(cancellationToken);
        lock (_lock) _last = phase;
        var everyone = _world.OnlineIds();
        switch (phase)
        {
            case SiegePhase.Registration:
                _world.EnqueueChat(everyone, System("Castle Siege: as inscrições abriram! Mestres de guilda, falem com o Guarda do Cerco no Vale de Loren (saída oeste de Lorencia)."));
                break;
            case SiegePhase.Marks:
                _world.EnqueueChat(everyone, System("Castle Siege: hoje as guildas inscritas entregam as Marcas do Lorde ao Guarda do Cerco."));
                break;
            case SiegePhase.Announced:
                await using (var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken))
                {
                    var selected = (await RankingAsync(db, now, cancellationToken)).Take(CastleSiegeRules.SelectedGuilds).Select(r => r.Guild.Name).ToList();
                    _world.EnqueueChat(everyone, System(selected.Count == 0
                        ? "Castle Siege: nenhuma guilda se inscreveu — o castelo fica com quem está."
                        : $"Castle Siege: vão atacar o castelo {string.Join(", ", selected)} (e as alianças delas). Sábado, 21h!"));
                }
                break;
            case SiegePhase.Battle:
                await StartBattleAsync(now, cancellationToken);
                break;
        }
    }

    /// <summary>As guildas inscritas no ciclo, da mais bem colocada pra menos.</summary>
    private static async Task<List<(Guild Guild, int Score, int Marks)>> RankingAsync(MuDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var cycle = CycleKey(now);
        var regs = await db.SiegeRegistrations.Where(r => r.CycleStart == cycle).ToListAsync(cancellationToken);
        var list = new List<(Guild, int, int)>();
        foreach (var r in regs)
        {
            if (await db.Guilds.FirstOrDefaultAsync(g => g.Id == r.GuildId, cancellationToken) is not { } guild) continue;
            var members = await db.Characters.Where(c => c.GuildId == guild.Id).Select(c => new { c.Level, c.GuildRank }).ToListAsync(cancellationToken);
            var masterLevel = members.Where(m => m.GuildRank == GuildRank.Master).Select(m => m.Level).FirstOrDefault();
            list.Add((guild, CastleSiegeRules.RankScore(r.Marks, members.Count, masterLevel), r.Marks));
        }
        return list.OrderByDescending(x => x.Item2).ThenBy(x => x.Item1.Name).ToList();
    }

    private static async Task<Castle> CastleAsync(MuDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Castles.FirstOrDefaultAsync(cancellationToken) is { } castle) return castle;
        castle = new Castle { Id = Guid.NewGuid(), Name = "Castelo de Loren" };
        db.Castles.Add(castle);
        await db.SaveChangesAsync(cancellationToken);
        return castle;
    }

    private async Task StartBattleAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var castle = await CastleAsync(db, cancellationToken);
        var owner = castle.OwnerAllianceId is { } ownerId ? await db.Guilds.FirstOrDefaultAsync(g => g.Id == ownerId, cancellationToken) : null;
        var selected = (await RankingAsync(db, now, cancellationToken)).Take(CastleSiegeRules.SelectedGuilds).ToList();
        lock (_lock)
        {
            (_holder, _holderGuild, _holderName, _sealer) = (owner is null ? null : AllianceKey(owner), owner?.Id, owner?.Name ?? "", null);
            _attackers.Clear();
            foreach (var (guild, _, _) in selected)
                if (AllianceKey(guild) != _holder) _attackers.Add(AllianceKey(guild));
        }
        _world.SetAwake(CastleSiegeRules.MapId, m => CastleSiegeRules.IsStructure(CastleSiegeRules.MapId, m.SpawnId)); // portões e estátuas inteiros
        await RefreshAsync(db, cancellationToken);
        // Cada um pro seu lado: defensores no pátio, o resto pra fora da muralha.
        foreach (var id in PlayersOnMap())
        {
            if (_world.Info(id) is not { } p) continue;
            var side = SideOf(id);
            if (side == SiegeSide.Defender) _world.Teleport(id, CastleSiegeRules.MapId, CastleSiegeRules.DefenderSpawn.X, CastleSiegeRules.DefenderSpawn.Y);
            else if (CastleSiegeRules.InCastle(p.X, p.Y)) _world.Teleport(id, CastleSiegeRules.MapId, CastleSiegeRules.AttackerCamp.X, CastleSiegeRules.AttackerCamp.Y);
        }
        var defenders = owner is null ? "o castelo está sem dono" : $"{owner.Name} defende";
        _world.EnqueueChat(_world.OnlineIds(), System($"O Castle Siege começou! {defenders}; atacam {(selected.Count == 0 ? "ninguém" : string.Join(", ", selected.Select(s => s.Guild.Name)))}. Quebrem um portão, derrubem as 4 estátuas e registrem o selo!"));
        _logger.LogInformation("Castle Siege começou: dono {Owner}, atacantes {Attackers}.", owner?.Name ?? "-", string.Join(", ", selected.Select(s => s.Guild.Name)));
    }

    /// <summary>Quem está no mapa, de que aliança, e os nomes das guildas de cada lado.</summary>
    private async Task RefreshAsync(MuDbContext db, CancellationToken cancellationToken)
    {
        var ids = PlayersOnMap();
        var chars = await db.Characters.Where(c => ids.Contains(c.Id) && c.GuildId != null).Select(c => new { c.Id, c.GuildId, c.GuildRank }).ToListAsync(cancellationToken);
        var guildIds = chars.Select(c => c.GuildId!.Value).Distinct().ToList();
        var guilds = await db.Guilds.Where(g => guildIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, cancellationToken);
        List<Guid> keys;
        lock (_lock) keys = _attackers.Append(_holder ?? Guid.Empty).ToList();
        var sideGuilds = await db.Guilds.Where(g => keys.Contains(g.Id) || (g.AllianceId != null && keys.Contains(g.AllianceId.Value))).ToListAsync(cancellationToken);
        lock (_lock)
        {
            _onMap.Clear();
            foreach (var c in chars)
                if (guilds.TryGetValue(c.GuildId!.Value, out var g)) _onMap[c.Id] = (AllianceKey(g), g.Id, c.GuildRank == GuildRank.Master);
            _defenderNames = string.Join(", ", sideGuilds.Where(g => AllianceKey(g) == _holder).Select(g => g.Name).OrderBy(n => n));
            _attackerNames = string.Join(", ", sideGuilds.Where(g => _attackers.Contains(AllianceKey(g))).Select(g => g.Name).OrderBy(n => n));
        }
    }

    private async Task BattleStepAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        await RefreshAsync(db, cancellationToken);
        Guid sealer;
        Guid alliance;
        DateTimeOffset started;
        lock (_lock)
        {
            if (_sealer is not { } s) return;
            (sealer, alliance, started) = (s, _sealAlliance, _sealStart);
        }
        if (SealBroken(sealer, alliance) is { } why)
        {
            lock (_lock) _sealer = null;
            _world.EnqueueChat(PlayersOnMap(), System($"O selo foi interrompido: {why}"));
            return;
        }
        if (now - started < CastleSiegeRules.SealDuration) return;

        var guild = await db.Characters.Where(c => c.Id == sealer).Select(c => c.GuildId).FirstOrDefaultAsync(cancellationToken) is { } gid
            ? await db.Guilds.FirstOrDefaultAsync(g => g.Id == gid, cancellationToken) : null;
        lock (_lock)
        {
            if (_holder is { } old) _attackers.Add(old);
            _attackers.Remove(alliance);
            (_holder, _holderGuild, _holderName, _sealer) = (alliance, guild?.Id, guild?.Name ?? "?", null);
        }
        _world.EnqueueChat(_world.OnlineIds(), System($"Castle Siege: {guild?.Name ?? "?"} registrou o selo do lorde! Agora a aliança dela defende o castelo."));
        _logger.LogInformation("Castle Siege: {Guild} registrou o selo.", guild?.Name);
    }

    /// <summary>Por que o selo em andamento caiu (nulo = continua).</summary>
    private string? SealBroken(Guid sealer, Guid alliance)
    {
        if (_world.Info(sealer) is not { } m || m.Dead || m.MapId != CastleSiegeRules.MapId) return "o mestre caiu.";
        if (!CastleSiegeRules.AtSeal(m.X, m.Y)) return "o mestre saiu do pedestal.";
        if (!SwitchHeld(0, sealer, alliance)) return "soltaram o interruptor esquerdo.";
        if (!SwitchHeld(1, sealer, alliance)) return "soltaram o interruptor direito.";
        return null;
    }

    private bool SwitchHeld(int index, Guid sealer, Guid alliance)
    {
        List<Guid> allies;
        lock (_lock) allies = _onMap.Where(kv => kv.Key != sealer && kv.Value.Alliance == alliance).Select(kv => kv.Key).ToList();
        return allies.Any(id => _world.Info(id) is { Dead: false, MapId: CastleSiegeRules.MapId } p && CastleSiegeRules.OnSwitch(index, p.X, p.Y));
    }

    private bool StatuesDown() =>
        Enumerable.Range(4, 4).All(s => _world.Get(CastleSiegeRules.MapId, s) is not { Alive: true });

    private async Task EndBattleAsync(CancellationToken cancellationToken)
    {
        Guid? winner;
        string name;
        lock (_lock) (winner, name) = (_holderGuild, _holderName);
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var castle = await CastleAsync(db, cancellationToken);
        var changed = castle.OwnerAllianceId != winner;
        castle.OwnerAllianceId = winner;
        await db.SaveChangesAsync(cancellationToken);
        _world.SetAwake(CastleSiegeRules.MapId, _ => false);
        // Quem não é do lado vencedor sai de dentro da muralha.
        foreach (var id in PlayersOnMap())
            if (SideOf(id) != SiegeSide.Defender && _world.Info(id) is { } p && CastleSiegeRules.InCastle(p.X, p.Y))
                _world.Teleport(id, CastleSiegeRules.MapId, CastleSiegeRules.AttackerCamp.X, CastleSiegeRules.AttackerCamp.Y);
        lock (_lock)
        {
            (_holder, _holderGuild, _holderName, _sealer) = (null, null, "", null);
            _attackers.Clear();
            _onMap.Clear();
            (_defenderNames, _attackerNames) = ("", "");
        }
        _world.EnqueueChat(_world.OnlineIds(), System(winner is null ? "O Castle Siege terminou: ninguém registrou o selo — o castelo continua sem dono."
            : changed ? $"O Castle Siege terminou: {name} conquistou o castelo!" : $"O Castle Siege terminou: {name} defendeu o castelo!"));
        _logger.LogInformation("Castle Siege terminou: dono {Owner}.", winner is null ? "-" : name);
    }

    // --- pedidos ----------------------------------------------------------------------------------------------------------

    /// <summary>Decisão #104: a taxa do castelo (lojas ou máquina do Caos) e o castelo pra depositar; 0 sem dono ou durante o cerco.</summary>
    public async Task<(Castle? Castle, int Percent)> TaxAsync(MuDbContext db, bool chaos, CancellationToken cancellationToken)
    {
        if (InBattle) return (null, 0); // como no original: sem taxa durante o cerco
        var castle = await db.Castles.FirstOrDefaultAsync(cancellationToken);
        if (castle?.OwnerAllianceId is null) return (null, 0);
        var percent = chaos ? castle.ChaosTaxPercent : castle.StoreTaxPercent;
        return percent > 0 ? (castle, percent) : (null, 0);
    }

    /// <summary>O personagem é o lorde: mestre da guilda dona do castelo.</summary>
    private static bool IsLord(Character me, Castle castle) =>
        castle.OwnerAllianceId is { } owner && me.GuildId == owner && me.GuildRank == GuildRank.Master;

    private static bool LordMixReady(Castle castle, DateTimeOffset now) =>
        castle.LastLordMixAt is not { } last || last.ToLocalTime().Date != now.Date;

    private async Task<(bool, string)> LordAsync(MuDbContext db, Character me, CastleSiegeAction action, long value, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var castle = await CastleAsync(db, cancellationToken);
        if (!IsLord(me, castle)) return (false, "Só o lorde do castelo (o mestre da guilda dona) fala disso com o Ancião.");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[CastleSiegeRules.SeniorNpcId], me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com o Ancião do Castelo, na Torre do Dragão.");
        if (InBattle) return (false, "Durante o cerco o Ancião não atende.");
        switch (action)
        {
            case CastleSiegeAction.SetStoreTax or CastleSiegeAction.SetChaosTax:
                var percent = (int)Math.Clamp(value, 0, CastleSiegeRules.MaxTaxPercent);
                if (action == CastleSiegeAction.SetStoreTax) castle.StoreTaxPercent = percent;
                else castle.ChaosTaxPercent = percent;
                await db.SaveChangesAsync(cancellationToken);
                return (true, $"Taxa {(action == CastleSiegeAction.SetStoreTax ? "das lojas" : "da máquina do Caos")}: {percent}%.");
            case CastleSiegeAction.Withdraw:
                var amount = Math.Min(Math.Min(value, CastleSiegeRules.MaxWithdraw), castle.Treasury);
                if (amount <= 0) return (false, castle.Treasury == 0 ? "O cofre está vazio." : "Diga quanto quer sacar.");
                castle.Treasury -= amount;
                me.Zen += amount;
                await db.SaveChangesAsync(cancellationToken);
                return (true, $"Você sacou {amount:N0} Zen do cofre (sobraram {castle.Treasury:N0}).");
            case CastleSiegeAction.LordMix:
                if (!LordMixReady(castle, now)) return (false, "O Lord Mix é uma vez por dia — volte amanhã.");
                var items = await db.Items.Where(i => i.CharacterId == me.Id).ToListAsync(cancellationToken);
                var names = new List<string>();
                for (var n = 0; n < CastleSiegeRules.LordMixJewelCount; n++)
                {
                    var jewel = CastleSiegeRules.LordMixJewels[Random.Shared.Next(CastleSiegeRules.LordMixJewels.Length)];
                    if (InventoryRules.PlanAdd(items, jewel, 1) is not { } plan) break;
                    foreach (var created in InventoryRules.ApplyAdd(items, plan, me.Id, jewel)) db.Items.Add(created);
                    names.Add(ItemCatalog.Templates[jewel].Name);
                }
                if (names.Count == 0) return (false, "Abra espaço na mochila pro Lord Mix.");
                castle.LastLordMixAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
                return (true, $"Lord Mix: {string.Join(", ", names)}.");
        }
        return (false, "Ação do castelo desconhecida.");
    }

    public async Task<(bool Success, string Message, CastleSiegeView View)> HandleAsync(Guid characterId, CastleSiegeAction action, long value, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", default);
        var now = _clock();
        (bool, string) result = action switch
        {
            CastleSiegeAction.Get => (true, ""),
            CastleSiegeAction.Register => await RegisterAsync(db, me, now, cancellationToken),
            CastleSiegeAction.DeliverMarks => await DeliverMarksAsync(db, me, now, cancellationToken),
            CastleSiegeAction.Seal => await StartSealAsync(db, me, cancellationToken),
            CastleSiegeAction.SetStoreTax or CastleSiegeAction.SetChaosTax or CastleSiegeAction.Withdraw or CastleSiegeAction.LordMix
                => await LordAsync(db, me, action, value, now, cancellationToken), // decisão #104
            CastleSiegeAction.DebugNextPhase when Debug => DebugNext(now),
            _ => (false, "Ação do Castle Siege desconhecida."),
        };
        return (result.Item1, result.Item2, await ViewAsync(db, me, now, cancellationToken));
    }

    private (bool, string) DebugNext(DateTimeOffset now)
    {
        var (phase, _) = Phase(now);
        bool fresh;
        lock (_lock) fresh = _debug is null;
        var next = fresh && phase != SiegePhase.Registration ? SiegePhase.Registration : phase switch // o 1º clique começa o ciclo do zero
        {
            SiegePhase.Registration => SiegePhase.Marks,
            SiegePhase.Marks or SiegePhase.Waiting => SiegePhase.Announced,
            SiegePhase.Announced => SiegePhase.Battle,
            SiegePhase.Battle => SiegePhase.Rest,
            _ => SiegePhase.Registration,
        };
        var ends = next switch { SiegePhase.Battle => now + DebugBattle, SiegePhase.Rest => now + DebugRest, _ => now.AddDays(1) };
        lock (_lock) _debug = (next, ends);
        return (true, $"Teste: fase {CastleSiegeRules.PhaseName(next)}.");
    }

    private async Task<(bool, string)> RegisterAsync(MuDbContext db, Character me, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (Phase(now).Phase != SiegePhase.Registration) return (false, "As inscrições são no domingo e na segunda.");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[CastleSiegeRules.GuardsmanNpcId], me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com o Guarda do Cerco, no Vale de Loren.");
        if (me.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda inscreve a guilda.");
        if (me.Level < CastleSiegeRules.MasterMinLevel) return (false, $"O mestre precisa de nível {CastleSiegeRules.MasterMinLevel}.");
        var guild = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        var members = await db.Characters.CountAsync(c => c.GuildId == guild.Id, cancellationToken);
        if (members < CastleSiegeRules.MinMembers && !Debug) return (false, $"A guilda precisa de {CastleSiegeRules.MinMembers} membros (tem {members}).");
        var castle = await CastleAsync(db, cancellationToken);
        if (castle.OwnerAllianceId is { } ownerId && await db.Guilds.FirstOrDefaultAsync(g => g.Id == ownerId, cancellationToken) is { } owner
            && AllianceKey(owner) == AllianceKey(guild))
            return (false, "Sua aliança é dona do castelo — ela defende, não precisa se inscrever.");
        var cycle = CycleKey(now);
        if (await db.SiegeRegistrations.AnyAsync(r => r.CycleStart == cycle && r.GuildId == guild.Id, cancellationToken)) return (false, "Sua guilda já está inscrita nesta semana.");
        db.SiegeRegistrations.Add(new SiegeRegistration { Id = Guid.NewGuid(), GuildId = guild.Id, CycleStart = cycle });
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"{guild.Name} está inscrita no Castle Siege! Na terça, os membros entregam as Marcas do Lorde aqui.");
    }

    private async Task<(bool, string)> DeliverMarksAsync(MuDbContext db, Character me, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (Phase(now).Phase != SiegePhase.Marks) return (false, "As Marcas do Lorde são entregues na terça.");
        if (!ShopCatalog.IsNear(ShopCatalog.Npcs[CastleSiegeRules.GuardsmanNpcId], me.MapId, me.PositionX, me.PositionY)) return (false, "Fale com o Guarda do Cerco, no Vale de Loren.");
        var cycle = CycleKey(now);
        var reg = me.GuildId is { } gid ? await db.SiegeRegistrations.FirstOrDefaultAsync(r => r.CycleStart == cycle && r.GuildId == gid, cancellationToken) : null;
        if (reg is null) return (false, "Sua guilda não está inscrita no cerco desta semana.");
        var signs = await db.Items.Where(i => i.CharacterId == me.Id && i.EquippedSlot == null && i.TemplateId == CastleSiegeRules.SignOfLord).ToListAsync(cancellationToken);
        var count = signs.Sum(i => i.Quantity);
        if (count == 0) return (false, "Você não tem Marcas do Lorde na mochila (caem de qualquer monstro).");
        db.Items.RemoveRange(signs);
        reg.Marks += count;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"Você entregou {count} Marca(s) do Lorde — a guilda já tem {reg.Marks}.");
    }

    private async Task<(bool, string)> StartSealAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        await RefreshAsync(db, cancellationToken);
        Guid alliance;
        lock (_lock)
        {
            if (_sealer is not null) return (false, "Já tem um selo sendo registrado.");
            alliance = _onMap.TryGetValue(me.Id, out var mine) ? mine.Alliance : Guid.Empty;
        }
        var info = _world.Info(me.Id);
        var problem = CastleSiegeRules.SealProblem(InBattle, SideOf(me.Id) == SiegeSide.Attacker, me.GuildRank == GuildRank.Master,
            info is { MapId: CastleSiegeRules.MapId } p && CastleSiegeRules.AtSeal(p.X, p.Y), StatuesDown(),
            SwitchHeld(0, me.Id, alliance), SwitchHeld(1, me.Id, alliance));
        if (problem is not null) return (false, problem);
        lock (_lock) (_sealer, _sealAlliance, _sealStart) = (me.Id, alliance, _clock());
        _world.EnqueueChat(PlayersOnMap(), System($"{me.Name} começou a registrar o selo do lorde! Em {CastleSiegeRules.SealDuration.TotalSeconds:0} s o castelo muda de lado."));
        return (true, "Registrando o selo — fique no pedestal e mantenha os interruptores.");
    }

    private async Task<CastleSiegeView> ViewAsync(MuDbContext db, Character me, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var (phase, ends) = Phase(now);
        var castle = await CastleAsync(db, cancellationToken);
        var ownerGuild = castle.OwnerAllianceId is { } ownerId ? await db.Guilds.FirstOrDefaultAsync(g => g.Id == ownerId, cancellationToken) : null;
        var owner = ownerGuild?.Name ?? "";
        var myGuild = me.GuildId is { } myId ? await db.Guilds.FirstOrDefaultAsync(g => g.Id == myId, cancellationToken) : null;
        var ownsCastle = ownerGuild is not null && myGuild is not null && AllianceKey(ownerGuild) == AllianceKey(myGuild); // #104
        var lord = IsLord(me, castle);
        var ranking = await RankingAsync(db, now, cancellationToken);
        var mine = me.GuildId is { } gid ? ranking.FirstOrDefault(r => r.Guild.Id == gid) : default;
        var lines = string.Join("\n", ranking.Select((r, i) => $"{i + 1}. {r.Guild.Name} — {r.Score} pts ({r.Marks} marcas){(i < CastleSiegeRules.SelectedGuilds && phase >= SiegePhase.Announced ? " ★" : "")}"));
        var structures = 0;
        foreach (var (id, _, _, _) in CastleSiegeRules.Structures)
            if (phase != SiegePhase.Battle || _world.Get(CastleSiegeRules.MapId, id) is { Alive: true }) structures |= 1 << id;
        lock (_lock)
        {
            var seal = _sealer is null ? 0 : (int)(now - _sealStart).TotalSeconds;
            return new CastleSiegeView((byte)phase, (int)Math.Clamp((ends - now).TotalSeconds, 0, int.MaxValue), owner, _holderName,
                mine.Guild is not null, mine.Marks, lines, (byte)SideLocked(me.Id), structures, seal, _defenderNames, _attackerNames, Debug,
                CastleSiegeRules.NextBattle(now).ToString("ddd HH:mm", new System.Globalization.CultureInfo("pt-BR")),
                ownsCastle, lord, castle.StoreTaxPercent, castle.ChaosTaxPercent, lord ? castle.Treasury : 0, lord && LordMixReady(castle, now));
        }
    }
}

public sealed class CastleSiegeTicker(CastleSiegeService service, ILogger<CastleSiegeTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await service.TickAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha no relógio do Castle Siege."); }
        }
    }
}
