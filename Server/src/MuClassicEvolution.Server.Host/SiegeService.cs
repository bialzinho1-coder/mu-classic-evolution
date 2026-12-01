using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ISiegeService"/> (decisão #19/#33, Documentation/RESET_AND_EVENTS.md
/// e GUILDS.md). Esqueleto bem simplificado: sem janela real de inscrição de 48h, sem
/// agendamento semanal — inscrição e início do siege acontecem "na hora", sob comando manual.
/// Uma guilda sem aliança usa o próprio Id de guilda como "chave de aliança" (aliança solo).
/// </summary>
public sealed class SiegeService(
    IDbContextFactory<MuDbContext> dbContextFactory, EventSessionRegistry eventSessions, SiegeRegistry siegeRegistry,
    AttackCooldownRegistry attackCooldown, AbilityGaugeRegistry abilityGauge, ActiveBuffRegistry activeBuffRegistry,
    ActiveControlRegistry activeControlRegistry) : ISiegeService
{
    private const long RegistrationFee = 100_000;
    private const int GuildScoreForWin = 100;
    private const int GuildScoreForKill = 10;

    private static async Task<int> ComputeMaxShieldDefenseAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var shieldItems = await db.Items
            .Where(i => i.CharacterId == characterId && (i.EquippedSlot == EquipmentSlot.Wings || i.EquippedSlot == EquipmentSlot.WeaponLeft))
            .ToListAsync(cancellationToken);

        var wingDefense = shieldItems
            .Where(i => i.EquippedSlot == EquipmentSlot.Wings && ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => ItemCatalog.EffectiveDefense(ItemCatalog.Templates[i.TemplateId], i.UpgradeLevel));
        var shieldDefense = shieldItems
            .Where(i => i.EquippedSlot == EquipmentSlot.WeaponLeft && ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => ItemCatalog.EffectiveDefense(ItemCatalog.Templates[i.TemplateId], i.UpgradeLevel));

        return CombatFormulas.MaxShieldDefense(wingDefense, shieldDefense);
    }

    public async Task<(bool Success, string Message)> RegisterForSiegeAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var (character, guild, errorMessage) = await RequireGuildMasterAsync(db, characterId, cancellationToken);
        if (character is null)
        {
            return (false, errorMessage!);
        }

        var castle = await GetOrCreateCastleAsync(db, cancellationToken);
        var allianceKey = guild!.AllianceId ?? guild.Id;
        var ownerAllianceKey = await GetCastleOwnerAllianceKeyAsync(db, castle, cancellationToken);

        if (ownerAllianceKey == allianceKey)
        {
            return (false, "Sua aliança já é dona do castelo — não precisa se inscrever para atacar.");
        }

        if (siegeRegistry.IsRegistered(allianceKey))
        {
            return (false, "Sua aliança já está inscrita para este siege.");
        }

        if (character.Zen < RegistrationFee)
        {
            return (false, $"Requer {RegistrationFee:N0} Zen para se inscrever.");
        }

        if (!siegeRegistry.TryRegister(allianceKey))
        {
            return (false, $"Já há o máximo de {SiegeRegistry.MaxAttackingAlliances} alianças atacantes inscritas.");
        }

        character.Zen -= RegistrationFee;
        await db.SaveChangesAsync(cancellationToken);

        return (true, "Inscrição no Castle Siege confirmada.");
    }

    public async Task<(bool Success, string Message, int MapId)> EnterSiegeAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.", 0);
        }

        var guild = character.GuildId is null ? null : await db.Guilds.FirstOrDefaultAsync(g => g.Id == character.GuildId, cancellationToken);
        if (guild is null)
        {
            return (false, "Você precisa estar em uma guilda para participar do Castle Siege.", 0);
        }

        var castle = await GetOrCreateCastleAsync(db, cancellationToken);
        var allianceKey = guild.AllianceId ?? guild.Id;
        var ownerAllianceKey = await GetCastleOwnerAllianceKeyAsync(db, castle, cancellationToken);

        var isDefender = ownerAllianceKey == allianceKey;
        var isAttacker = siegeRegistry.IsRegistered(allianceKey);
        if (!isDefender && !isAttacker)
        {
            return (false, "Sua aliança não está participando deste siege (registre-se como atacante, ou seja a dona do castelo).", 0);
        }

        if (eventSessions.TryGet(characterId, out _))
        {
            return (false, "Você já está em um evento.", 0);
        }

        var session = new EventSession
        {
            EventType = EventType.CastleSiege,
            Deadline = DateTimeOffset.UtcNow + TimeSpan.FromMinutes(30),
            PreviousMapId = character.MapId,
            PreviousX = character.PositionX,
            PreviousY = character.PositionY,
            ArenaHp = CombatFormulas.CharacterMaxHp(character.Class, character.Level, character.Vitality),
            ArenaShieldDefense = await ComputeMaxShieldDefenseAsync(db, characterId, cancellationToken),
        };
        eventSessions.Set(characterId, session);

        character.MapId = EventMapIds.CastleSiege;
        character.PositionX = 100;
        character.PositionY = 100;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"Entrou no Castle Siege como {(isDefender ? "defensor" : "atacante")}.", EventMapIds.CastleSiege);
    }

    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackInSiegeAsync(
        Guid attackerCharacterId, string targetCharacterName, CancellationToken cancellationToken)
    {
        if (!eventSessions.TryGet(attackerCharacterId, out var attackerSession) || attackerSession.EventType != EventType.CastleSiege)
        {
            return (false, "Você precisa estar no Castle Siege para atacar.", 0, false);
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var attacker = await db.Characters.FirstOrDefaultAsync(c => c.Id == attackerCharacterId, cancellationToken);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetCharacterName, cancellationToken);
        if (attacker is null || target is null)
        {
            return (false, "Personagem não encontrado.", 0, false);
        }

        if (!eventSessions.TryGet(target.Id, out var targetSession) || targetSession.EventType != EventType.CastleSiege)
        {
            return (false, "Esse jogador não está no Castle Siege.", 0, false);
        }

        var attackerGuild = attacker.GuildId is null ? null : await db.Guilds.FirstOrDefaultAsync(g => g.Id == attacker.GuildId, cancellationToken);
        var targetGuild = target.GuildId is null ? null : await db.Guilds.FirstOrDefaultAsync(g => g.Id == target.GuildId, cancellationToken);
        if (attackerGuild is null || targetGuild is null)
        {
            return (false, "Ambos precisam estar em uma guilda.", 0, false);
        }

        var attackerAllianceKey = attackerGuild.AllianceId ?? attackerGuild.Id;
        var targetAllianceKey = targetGuild.AllianceId ?? targetGuild.Id;
        if (attackerAllianceKey == targetAllianceKey)
        {
            return (false, "Você não pode atacar alguém da sua própria aliança.", 0, false);
        }

        if (activeControlRegistry.IsStunned(attackerCharacterId))
        {
            return (false, "Você está atordoado/confuso e não pode agir agora.", 0, false);
        }

        var cooldownReductionBuff = activeBuffRegistry.GetMagnitude(attackerCharacterId, BuffEffectType.AttackCooldownReductionPercent);
        var attackCooldownMs = CombatFormulas.AttackCooldownMs(attacker.Class, attacker.Agility);
        if (cooldownReductionBuff > 0)
        {
            attackCooldownMs = CombatFormulas.ReduceByPercent(attackCooldownMs, cooldownReductionBuff);
        }

        var slowMagnitude = activeControlRegistry.GetMagnitude(attackerCharacterId, ControlType.Slow);
        if (slowMagnitude is > 0)
        {
            attackCooldownMs = CombatFormulas.ApplyPercentBonus(attackCooldownMs, slowMagnitude.Value);
        }

        if (!attackCooldown.TryConsumeAttack(attackerCharacterId, attackCooldownMs))
        {
            return (false, "Aguarde o cooldown de ataque.", 0, false);
        }

        var random = new Random();
        var equippedWeapon = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == attackerCharacterId && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);
        var weaponDamage = CombatFormulas.PlaceholderWeaponDamage;
        if (equippedWeapon is not null && ItemCatalog.Templates.TryGetValue(equippedWeapon.TemplateId, out var weaponTemplate))
        {
            weaponDamage = ItemCatalog.EffectiveDamage(weaponTemplate, equippedWeapon.UpgradeLevel, random);
        }

        var armorItems = await db.Items
            .Where(i => i.CharacterId == target.Id && i.EquippedSlot != null && i.EquippedSlot != EquipmentSlot.WeaponRight && i.EquippedSlot != EquipmentSlot.WeaponLeft)
            .ToListAsync(cancellationToken);
        var armorDefenseTotal = armorItems
            .Where(i => ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => ItemCatalog.EffectiveDefense(ItemCatalog.Templates[i.TemplateId], i.UpgradeLevel));

        var attack = CombatFormulas.PhysicalAttack(attacker.Class, attacker.Strength, attacker.Agility, attacker.Energy, weaponDamage, equippedWeapon is not null && ArcheryRules.IsBow(equippedWeapon.TemplateId));
        var attackerDamageBuff = activeBuffRegistry.GetMagnitude(attackerCharacterId, BuffEffectType.DamagePercent);
        if (attackerDamageBuff > 0)
        {
            attack = CombatFormulas.ApplyPercentBonus(attack, attackerDamageBuff);
        }
        attack += (int)activeBuffRegistry.GetMagnitude(attackerCharacterId, BuffEffectType.DamageFlat); // decisão #84: Dano Maior da elfa

        var defense = CombatFormulas.CharacterPhysicalDefense(target.Class, target.Agility, armorDefenseTotal);
        var targetDefenseBuff = activeBuffRegistry.GetMagnitude(target.Id, BuffEffectType.PhysicalDefensePercent);
        if (targetDefenseBuff > 0)
        {
            defense = CombatFormulas.ApplyPercentBonus(defense, targetDefenseBuff);
        }
        defense += (int)activeBuffRegistry.GetMagnitude(target.Id, BuffEffectType.DefenseFlat); // decisão #84: Defesa Maior da elfa

        var evasionBuff = activeBuffRegistry.GetMagnitude(target.Id, BuffEffectType.EvasionPercent);
        var accuracyBuff = activeBuffRegistry.GetMagnitude(attackerCharacterId, BuffEffectType.AccuracyPercent);
        if (CombatFormulas.RollsMiss(target.Class, target.Agility, evasionBuff, accuracyBuff, random))
        {
            return (true, $"Errou o ataque contra {targetCharacterName} (esquiva).", 0, false);
        }

        var (damage, _, _) = CombatFormulas.ComputeDamage(attack, defense, attacker.Agility, random);

        abilityGauge.GainOnAttackDealt(attackerCharacterId, CombatFormulas.AbilityGaugeMax(attacker.Level));
        abilityGauge.GainOnAttackTaken(target.Id, CombatFormulas.AbilityGaugeMax(target.Level));

        var (remainingDamage, newShieldDefense) = CombatFormulas.ApplyDamageWithShieldDefense(damage, targetSession.ArenaShieldDefense);
        targetSession.ArenaShieldDefense = newShieldDefense;

        var targetMaxHp = CombatFormulas.CharacterMaxHp(target.Class, target.Level, target.Vitality);
        var cappedDamage = CombatFormulas.ApplyPvpDamageCap(remainingDamage, targetMaxHp);
        targetSession.ArenaHp -= cappedDamage;
        var eliminated = targetSession.ArenaHp <= 0;

        if (eliminated)
        {
            target.MapId = targetSession.PreviousMapId;
            target.PositionX = targetSession.PreviousX;
            target.PositionY = targetSession.PreviousY;
            attackerGuild.Score += GuildScoreForKill;
            await db.SaveChangesAsync(cancellationToken);
            eventSessions.Remove(target.Id);

            return (true, $"{targetCharacterName} foi eliminado! Dano: {cappedDamage}. +{GuildScoreForKill} pontos de guilda.", cappedDamage, true);
        }

        eventSessions.Set(target.Id, targetSession);
        return (true, $"Acertou {targetCharacterName} por {cappedDamage} de dano (SD restante: {Math.Max(0, targetSession.ArenaShieldDefense)}, HP restante: {Math.Max(0, targetSession.ArenaHp)}).", cappedDamage, false);
    }

    public async Task<(bool Success, string Message)> ClaimCastleAsync(Guid characterId, CancellationToken cancellationToken)
    {
        if (!eventSessions.TryGet(characterId, out var session) || session.EventType != EventType.CastleSiege)
        {
            return (false, "Você precisa estar no Castle Siege para reivindicar o castelo.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        var guild = character?.GuildId is null ? null : await db.Guilds.FirstOrDefaultAsync(g => g.Id == character!.GuildId, cancellationToken);
        if (character is null || guild is null)
        {
            return (false, "Você precisa estar em uma guilda.");
        }

        var castle = await GetOrCreateCastleAsync(db, cancellationToken);
        var allianceKey = guild.AllianceId ?? guild.Id;
        var ownerAllianceKey = await GetCastleOwnerAllianceKeyAsync(db, castle, cancellationToken);

        if (ownerAllianceKey == allianceKey)
        {
            return (false, "Sua aliança já é dona do castelo.");
        }

        if (!siegeRegistry.IsRegistered(allianceKey))
        {
            return (false, "Só uma aliança inscrita como atacante pode reivindicar o castelo.");
        }

        // Verifica se ainda há algum defensor (membro da aliança dona atual) presente no siege.
        if (ownerAllianceKey is not null)
        {
            var participantIds = eventSessions.GetActiveCharacterIds(EventType.CastleSiege);
            foreach (var participantId in participantIds)
            {
                if (participantId == characterId) continue;
                var participant = await db.Characters.FirstOrDefaultAsync(c => c.Id == participantId, cancellationToken);
                var participantGuild = participant?.GuildId is null ? null : await db.Guilds.FirstOrDefaultAsync(g => g.Id == participant!.GuildId, cancellationToken);
                var participantAllianceKey = participantGuild is null ? (Guid?)null : participantGuild.AllianceId ?? participantGuild.Id;
                if (participantAllianceKey == ownerAllianceKey)
                {
                    return (false, "Ainda há defensores no castelo — elimine-os antes de reivindicar.");
                }
            }
        }

        // Guarda o Id estável da guilda reivindicante (não a chave de aliança computada agora),
        // para que a posse não fique órfã se essa guilda entrar/sair de uma aliança depois
        // (a chave de aliança do dono é sempre recomputada na hora via GetCastleOwnerAllianceKeyAsync).
        castle.OwnerAllianceId = guild.Id;
        guild.Score += GuildScoreForWin;
        siegeRegistry.ClearAll();
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"{guild.Name} conquistou o castelo! +{GuildScoreForWin} pontos de guilda.");
    }

    public async Task<(bool Success, string Message, string CastleName, string OwnerGuildName, int RegisteredAttackers)> GetCastleInfoAsync(CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var castle = await GetOrCreateCastleAsync(db, cancellationToken);

        var ownerGuildName = "";
        if (castle.OwnerAllianceId is not null)
        {
            var ownerGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == castle.OwnerAllianceId, cancellationToken);
            ownerGuildName = ownerGuild?.Name ?? "(desconhecido)";
        }

        return (true, "Informações do castelo carregadas.", castle.Name, ownerGuildName, siegeRegistry.Count);
    }

    /// <summary>
    /// Recomputa, na hora, a chave de aliança atual da guilda dona do castelo (ou null se
    /// ninguém é dono). <see cref="Castle.OwnerAllianceId"/> guarda o Id estável da guilda
    /// reivindicante — nunca uma chave de aliança já computada — para não ficar órfão se essa
    /// guilda entrar/sair de uma aliança depois de conquistar o castelo.
    /// </summary>
    private static async Task<Guid?> GetCastleOwnerAllianceKeyAsync(MuDbContext db, Castle castle, CancellationToken cancellationToken)
    {
        if (castle.OwnerAllianceId is null)
        {
            return null;
        }

        var ownerGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == castle.OwnerAllianceId, cancellationToken);
        return ownerGuild is null ? castle.OwnerAllianceId : ownerGuild.AllianceId ?? ownerGuild.Id;
    }

    private static async Task<Castle> GetOrCreateCastleAsync(MuDbContext db, CancellationToken cancellationToken)
    {
        var castle = await db.Castles.FirstOrDefaultAsync(cancellationToken);
        if (castle is not null)
        {
            return castle;
        }

        castle = new Castle { Id = Guid.NewGuid(), Name = "Castelo de Kanturu", OwnerAllianceId = null };
        db.Castles.Add(castle);
        await db.SaveChangesAsync(cancellationToken);
        return castle;
    }

    private static async Task<(Character? Character, Guild? Guild, string? ErrorMessage)> RequireGuildMasterAsync(
        MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character?.GuildId is null)
        {
            return (null, null, "Você não está em nenhuma guilda.");
        }

        if (character.GuildRank != Persistence.GuildRank.Master)
        {
            return (null, null, "Só o Guild Master pode fazer isso.");
        }

        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == character.GuildId, cancellationToken);
        return (character, guild, null);
    }
}
