using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Consulta de monstros (decisão #65): garante que o personagem está no <see cref="MonsterWorld"/>
/// com a ficha de combate em dia (relida do banco a cada 2 s, ou quando ele reaparece) e devolve
/// o que o cliente precisa pra desenhar o mapa e o próprio HP.
/// </summary>
public sealed class MonsterService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, PlayerHealthRegistry health, PartyRegistry parties,
    ActiveBuffRegistry buffs, TradeService trades, GuildWorldService guildWorld, SocialService social, ActiveControlRegistry controls) : IMonsterService
{
    private static readonly TimeSpan StatsMaxAge = TimeSpan.FromSeconds(2);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, int> _unread = new();

    public async Task<(MonstersSnapshot Snapshot, int PlayerHp, int PlayerMaxHp)> PollAsync(Guid characterId, CancellationToken cancellationToken)
    {
        if (world.NeedsStats(characterId, StatsMaxAge))
        {
            _unread[characterId] = await social.UnreadAsync(characterId, cancellationToken); // decisão #99: junto com a ficha (a cada 2 s)
            await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
            if (character is null) return (new MonstersSnapshot([], [], null), 0, 0);
            var equipped = await db.Items.Where(i => i.CharacterId == characterId && i.EquippedSlot != null).ToListAsync(cancellationToken);
            if (world.RecentRelocation(characterId) is null)
                world.UpdatePresence(characterId, character.MapId, character.PositionX, character.PositionY);
            world.UpdateIdentity(characterId, character.Name, (byte)character.Class, character.QuestState); // #108: 2ª classe
            world.UpdatePk(characterId, character.PkLevel); // decisão #94
            var guild = character.GuildId is { } guildId ? await db.Guilds.FirstOrDefaultAsync(g => g.Id == guildId, cancellationToken) : null;
            world.UpdateGuild(characterId, guild?.Name ?? "", guild?.Emblem ?? ""); // decisão #97
            // Decisão #82: montado no Cavalo Sombrio (vivo), o Dark Lord ganha defesa e absorve parte do dano.
            var horse = equipped.Find(i => i.TemplateId == PetRules.Horse && i.EquippedSlot == EquipmentSlot.Pet && i.PetLife > 0);
            var gear = character.Gear = PlayerGear.Of(equipped); // decisões #91/#93: opções Excelentes e itens Ancient
            var armorDefense = InventoryRules.EquippedArmorDefense(equipped);
            health.SetRegenBonus(characterId, gear.HpRecovery); // decisão #107: asas com recuperação de HP
            world.UpdateStats(characterId, new DefenderStats(character.Level, character.TotalAgility, character.TotalVitality, armorDefense + ItemOptions.ExtraDefense(armorDefense, gear),
                (horse is null ? 0 : PetRules.HorseDefense(character.TotalAgility)) + (int)buffs.GetMagnitude(characterId, BuffEffectType.DefenseFlat), // decisão #84: Defesa Maior
                horse is null ? 0 : PetRules.HorseAbsorb, character.Class, buffs.GetMagnitude(characterId, BuffEffectType.SoulBarrier), character.TotalEnergy,
                buffs.GetMagnitude(characterId, BuffEffectType.MaxHpPercent) + gear.HpPercent, // decisão #85: Fortaleza Maior; #91: HP +4%
                gear.MpPercent, gear.DamageReduction + buffs.GetMagnitude(characterId, BuffEffectType.DamageTakenReduction), // #107: Defesa do escudo
                gear.Reflect, gear.EvasionBonus, gear.WingAbsorb, gear.ShieldBlock, // #92: asas e escudo
                gear.HpFlat, gear.MpFlat, // #93: HP/MP dos sets Ancient
                gear.IceResist, gear.PoisonResist)); // #114: anéis
        }

        if (world.TakeArmorWear(characterId) is var armorWear and > 0) // decisão #89: peças gastando por apanhar
        {
            await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            var equipped = await db.Items.Where(i => i.CharacterId == characterId && i.EquippedSlot != null).ToListAsync(cancellationToken);
            var random = Random.Shared;
            for (var i = 0; i < armorWear; i++) DurabilityRules.WearRandomArmor(equipped, random);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (world.TakeMountWear(characterId) is var wear and > 0)
        {
            await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            var horse = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == characterId && i.EquippedSlot == EquipmentSlot.Pet && i.TemplateId == PetRules.Horse, cancellationToken);
            if (horse is not null)
            {
                for (var i = 0; i < wear; i++)
                    (horse.PetLife, horse.PetExperience, _) = PetRules.Wear(horse.PetLife, Math.Max(1, horse.PetLevel), horse.PetExperience);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        PartyService.DropOffline(parties, world, characterId);
        var snapshot = world.Poll(characterId) with { Party = PartyView(characterId), Invite = InviteView(characterId),
            TradeInvite = trades.InviteFor(characterId), TradeOpen = trades.IsOpen(characterId), // decisão #95
            GuildInvite = guildWorld.InviteFor(characterId), // decisão #97
            FriendInvite = social.InviteFor(characterId), UnreadLetters = _unread.GetValueOrDefault(characterId), // decisão #99
            Control = (byte)(controls.IsStunned(characterId) ? 2 : controls.GetMagnitude(characterId, ControlType.Slow) is not null ? 1 : 0) }; // #106
        var maxHp = world.MaxHpOf(characterId);
        return (snapshot, maxHp > 0 ? health.GetCurrentHp(characterId, maxHp) : 0, maxHp);
    }

    /// <summary>A party de quem consulta (decisão #74): nome, nível, HP e se está perto (divide a XP).</summary>
    private List<PartyMemberView> PartyView(Guid viewerId)
    {
        var members = parties.MembersOf(viewerId);
        if (members.Count == 0) return [];
        var me = world.Info(viewerId);
        var list = new List<PartyMemberView>();
        for (var i = 0; i < members.Count; i++)
        {
            if (world.Info(members[i]) is not { } info) continue;
            var maxHp = world.MaxHpOf(members[i]);
            var near = me is { } m && info.MapId == m.MapId
                       && (info.X - m.X) * (info.X - m.X) + (info.Y - m.Y) * (info.Y - m.Y) <= MonsterWorld.PlayerViewRange * MonsterWorld.PlayerViewRange;
            list.Add(new PartyMemberView(members[i], info.Name, info.Level, maxHp > 0 ? health.GetCurrentHp(members[i], maxHp) : 0, maxHp, near, i == 0,
                info.MapId, info.X, info.Y));
        }
        return list;
    }

    private PartyInviteView? InviteView(Guid viewerId) =>
        parties.PendingInvite(viewerId) is { } inviter && world.Info(inviter) is { } info ? new PartyInviteView(inviter, info.Name) : null;
}

/// <summary>Relógio do mundo dos monstros: 10 passos por segundo; grava no banco a ida pra cidade de quem morreu.</summary>
public sealed class MonsterWorldTicker(MonsterWorld world, IDbContextFactory<MuDbContext> dbContextFactory, ILogger<MonsterWorldTicker> logger,
    PartyExperience partyExperience, GroundItemRegistry groundItems, PersonalStoreService stores, ChaosCastleService chaosCastle,
    WorldPvpService worldPvp) : BackgroundService
{
    private readonly Random _random = new();

    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        var last = DateTimeOffset.UtcNow;
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = DateTimeOffset.UtcNow;
            var dt = Math.Min(0.5, (now - last).TotalSeconds);
            last = now;
            try
            {
                foreach (var (characterId, mapId, x, y) in world.Tick(dt))
                {
                    await using var db = await dbContextFactory.CreateDbContextAsync(stoppingToken);
                    var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, stoppingToken);
                    if (character is null) continue;
                    (character.MapId, character.PositionX, character.PositionY) = (mapId, x, y);
                    stores.Close(characterId); // decisão #96: morreu, a loja fecha
                    // Decisão #94: penalidade de morte (XP, Zen e, pro PK, um item equipado no chão).
                    var spot = world.TakeDeathSpot(characterId) ?? (mapId, x, y);
                    var equipped = await db.Items.Where(i => i.CharacterId == characterId && i.EquippedSlot != null).ToListAsync(stoppingToken);
                    var inCastle = ChaosCastleRules.IsChaosCastle(spot.MapId); // decisão #102: cair no Chaos Castle não tem penalidade
                    if (inCastle) chaosCastle.OnPlayerDied(characterId);
                    var penalty = inCastle ? "" : DeathPenalty.Apply(character, equipped, spot.MapId, (int)spot.X, (int)spot.Y, groundItems, db, _random);
                    await db.SaveChangesAsync(stoppingToken);
                    world.EnqueueChat([characterId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"Você morreu e renasceu na cidade.{penalty}"));
                    logger.LogInformation("{Name} morreu pra um monstro e renasceu na cidade.", character.Name);
                }

                // Decisão #106: golpe de invocação num jogador — o PvP de sempre resolve (SD, defesa, morte, PK).
                foreach (var (ownerId, targetId, level, summonName) in world.TakeSummonPvpHits())
                {
                    await using var db = await dbContextFactory.CreateDbContextAsync(stoppingToken);
                    var owner = await db.Characters.FirstOrDefaultAsync(c => c.Id == ownerId, stoppingToken);
                    var target = await db.Characters.FirstOrDefaultAsync(c => c.Id == targetId, stoppingToken);
                    if (owner is null || target is null || worldPvp.Problem(owner, target, float.MaxValue) is not null) continue;
                    await worldPvp.HitAsync(db, owner, target, SummonRules.Damage(level, 0), default, summonName, stoppingToken); // o ataque da invocação; a defesa do jogador entra no PvP
                }

                // Decisão #86: o que as invocações mataram vale XP, Zen e drop pra dona (como se ela tivesse matado).
                foreach (var kill in world.TakeSummonKills())
                {
                    await using var db = await dbContextFactory.CreateDbContextAsync(stoppingToken);
                    var owner = await db.Characters.FirstOrDefaultAsync(c => c.Id == kill.Owner, stoppingToken);
                    if (owner is null || kill.MapId == CastleSiegeRules.MapId) continue; // decisão #103: o Vale de Loren só tem portões e estátuas
                    var zen = CombatFormulas.ZenDrop(kill.MonsterLevel, _random);
                    owner.Zen += zen;
                    var (xp, _) = await partyExperience.AwardAsync(db, owner, CombatFormulas.MonsterXpReward(kill.MonsterLevel, owner.Level, _random), stoppingToken);
                    foreach (var (dropId, dropLevel) in InvasionRules.Drops(kill.MonsterName, _random)) // decisão #115
                        groundItems.Drop(kill.MapId, (int)kill.X, (int)kill.Y, dropId, dropLevel, false, reservedFor: owner.Id);
                    if (QuestRules.RollQuestDrop(owner.Class, owner.QuestState, kill.MonsterLevel, _random) is { } questItem) // decisão #87
                        groundItems.Drop(kill.MapId, (int)kill.X, (int)kill.Y, questItem, 0, false, reservedFor: owner.Id);
                    if (ItemCatalog.RollMonsterDrop(kill.MonsterLevel, _random) is { } drop)
                        groundItems.Drop(kill.MapId, (int)kill.X, (int)kill.Y, drop.TemplateId, drop.Level, drop.IsExcellent, reservedFor: owner.Id, options: ItemOptions.RollDrop(drop.TemplateId, drop.IsExcellent, _random));
                    await db.SaveChangesAsync(stoppingToken);
                    world.EnqueueChat([owner.Id], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "",
                        kill.SummonName == MonsterWorld.PoisonKill ? $"{kill.MonsterName} morreu envenenado: +{xp} XP, +{zen} Zen." // decisão #113
                        : kill.SummonName == "" ? $"{kill.MonsterName} caiu com o dano refletido: +{xp} XP, +{zen} Zen." // decisão #91
                                          : $"{kill.SummonName} derrotou {kill.MonsterName}: +{xp} XP, +{zen} Zen."));
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Falha no passo do mundo dos monstros.");
            }
        }
    }
}
