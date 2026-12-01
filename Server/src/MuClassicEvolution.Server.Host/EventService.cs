using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IEventService"/> (decisões #15/#17/#19/#32,
/// Documentation/RESET_AND_EVENTS.md). Esqueleto simplificado: eventos são "instâncias"
/// trocando o MapId do personagem, sem sala/grupo isolado de verdade — múltiplos jogadores no
/// mesmo evento compartilham o mesmo chefe (via MonsterSpawnRegistry), o que é uma
/// simplificação das instâncias reais do jogo original (pendência).
/// </summary>
public sealed class EventService(
    IDbContextFactory<MuDbContext> dbContextFactory, EventSessionRegistry sessions, AttackCooldownRegistry attackCooldown,
    AbilityGaugeRegistry abilityGauge, ActiveBuffRegistry activeBuffRegistry, ActiveControlRegistry activeControlRegistry,
    WorldPvpService worldPvp) : IEventService
{
    private static async Task<int> ComputeMaxShieldDefenseAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var shieldItems = await db.Items
            .Where(i => i.CharacterId == characterId && (i.EquippedSlot == EquipmentSlot.Wings || i.EquippedSlot == EquipmentSlot.WeaponLeft))
            .ToListAsync(cancellationToken);

        var wingDefense = shieldItems
            .Where(i => i.EquippedSlot == EquipmentSlot.Wings && ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => DurabilityRules.Defense(ItemCatalog.Templates[i.TemplateId], i));
        var shieldDefense = shieldItems
            .Where(i => i.EquippedSlot == EquipmentSlot.WeaponLeft && ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => DurabilityRules.Defense(ItemCatalog.Templates[i.TemplateId], i));

        return CombatFormulas.MaxShieldDefense(wingDefense, shieldDefense);
    }

    public async Task<(bool Success, string Message, int MapId)> EnterEventAsync(Guid characterId, EventType eventType, CancellationToken cancellationToken)
    {
        if (sessions.TryGet(characterId, out _))
        {
            return (false, "Você já está em um evento.", 0);
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.", 0);
        }

        int targetMapId;
        TimeSpan duration;
        var arenaHp = 0;

        switch (eventType)
        {
            case EventType.BloodCastle:
                targetMapId = EventMapIds.BloodCastle;
                duration = TimeSpan.FromMinutes(10); // decisão #17
                break;

            case EventType.DevilSquare:
                var ticket = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == characterId && i.TemplateId == 6, cancellationToken);
                if (ticket is null)
                {
                    return (false, "Requer um \"Convite do Diabo\" para entrar no Devil Square.", 0);
                }

                db.Items.Remove(ticket);
                targetMapId = EventMapIds.DevilSquare;
                duration = TimeSpan.FromMinutes(18); // decisão #17 (15-20 min)
                break;

            case EventType.ChaosCastle:
                targetMapId = EventMapIds.ChaosCastle;
                duration = TimeSpan.FromMinutes(15); // rede de segurança — battle royale não tem prazo fixo no design original
                arenaHp = CombatFormulas.CharacterMaxHp(character.Class, character.Level, character.Vitality);
                break;

            default:
                return (false, "Evento desconhecido.", 0);
        }

        var arenaShieldDefense = eventType == EventType.ChaosCastle
            ? await ComputeMaxShieldDefenseAsync(db, characterId, cancellationToken)
            : 0;

        var session = new EventSession
        {
            EventType = eventType,
            Deadline = DateTimeOffset.UtcNow + duration,
            PreviousMapId = character.MapId,
            PreviousX = character.PositionX,
            PreviousY = character.PositionY,
            ArenaHp = arenaHp,
            ArenaShieldDefense = arenaShieldDefense,
        };
        sessions.Set(characterId, session);

        character.MapId = targetMapId;
        character.PositionX = 100;
        character.PositionY = 100;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"Entrou no evento {eventType}.", targetMapId);
    }

    public async Task<(bool Success, string Message)> ExitEventAsync(Guid characterId, CancellationToken cancellationToken)
    {
        if (!sessions.TryGet(characterId, out var session))
        {
            return (false, "Você não está em nenhum evento.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is not null)
        {
            character.MapId = session.PreviousMapId;
            character.PositionX = session.PreviousX;
            character.PositionY = session.PreviousY;
            await db.SaveChangesAsync(cancellationToken);
        }

        sessions.Remove(characterId);
        return (true, "Saiu do evento.");
    }

    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackPlayerAsync(
        Guid attackerCharacterId, string targetCharacterName, CancellationToken cancellationToken)
    {
        if (!sessions.TryGet(attackerCharacterId, out var attackerSession))
            return await worldPvp.AttackAsync(attackerCharacterId, targetCharacterName, cancellationToken); // decisão #94: PvP no mundo aberto
        if (attackerSession.EventType != EventType.ChaosCastle)
        {
            return (false, "Você precisa estar no Chaos Castle para atacar outro jogador.", 0, false);
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var attacker = await db.Characters.FirstOrDefaultAsync(c => c.Id == attackerCharacterId, cancellationToken);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetCharacterName, cancellationToken);
        if (attacker is null || target is null)
        {
            return (false, "Personagem não encontrado.", 0, false);
        }

        if (!sessions.TryGet(target.Id, out var targetSession) || targetSession.EventType != EventType.ChaosCastle)
        {
            return (false, "Esse jogador não está no Chaos Castle.", 0, false);
        }

        if (target.Id == attacker.Id)
        {
            return (false, "Você não pode atacar a si mesmo.", 0, false);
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
            weaponDamage = DurabilityRules.WeaponDamage(weaponTemplate, equippedWeapon, random);
        }

        var equippedArmorDefense = await db.Items
            .Where(i => i.CharacterId == target.Id && i.EquippedSlot != null && i.EquippedSlot != EquipmentSlot.WeaponRight && i.EquippedSlot != EquipmentSlot.WeaponLeft)
            .ToListAsync(cancellationToken);
        var armorDefenseTotal = equippedArmorDefense
            .Where(i => ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => DurabilityRules.Defense(ItemCatalog.Templates[i.TemplateId], i));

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
            await db.SaveChangesAsync(cancellationToken);
            sessions.Remove(target.Id);

            return (true, $"{targetCharacterName} foi eliminado! Dano: {cappedDamage}.", cappedDamage, true);
        }

        sessions.Set(target.Id, targetSession);
        return (true, $"Acertou {targetCharacterName} por {cappedDamage} de dano (SD restante: {Math.Max(0, targetSession.ArenaShieldDefense)}, HP restante: {Math.Max(0, targetSession.ArenaHp)}).", cappedDamage, false);
    }
}
