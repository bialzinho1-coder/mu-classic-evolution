using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ICombatService"/> usando as fórmulas aprovadas
/// (CombatFormulas, decisões #23/#24/#25). Servidor é autoritativo: todo o cálculo de dano,
/// XP e level-up acontece aqui, nunca no cliente (ver Documentation/ARCHITECTURE.md).
/// </summary>
public sealed class CombatService(
    IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry, IEventService eventService,
    AttackCooldownRegistry attackCooldown, AbilityGaugeRegistry abilityGauge, ActiveBuffRegistry activeBuffRegistry,
    ActiveControlRegistry activeControlRegistry, GroundItemRegistry groundItems, MonsterWorld monsterWorld, PartyExperience partyExperience) : ICombatService
{
    private readonly Random _random = new();

    public async Task<AttackResult> AttackMonsterAsync(Guid characterId, int spawnId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return new AttackResult(false, "Personagem não encontrado.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        if (activeControlRegistry.IsStunned(characterId))
        {
            return new AttackResult(false, "Você está atordoado/confuso e não pode agir agora.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        var cooldownReductionBuff = activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.AttackCooldownReductionPercent);
        var attackCooldownMs = CombatFormulas.AttackCooldownMs(character.Agility);
        if (cooldownReductionBuff > 0)
        {
            attackCooldownMs = CombatFormulas.ReduceByPercent(attackCooldownMs, cooldownReductionBuff);
        }

        var slowMagnitude = activeControlRegistry.GetMagnitude(characterId, ControlType.Slow);
        if (slowMagnitude is > 0)
        {
            attackCooldownMs = CombatFormulas.ApplyPercentBonus(attackCooldownMs, slowMagnitude.Value);
        }

        if (!attackCooldown.TryConsumeAttack(characterId, attackCooldownMs))
        {
            return new AttackResult(false, "Aguarde o cooldown de ataque.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        if (!MonsterCatalog.SpawnsByMap.TryGetValue(character.MapId, out var spawns))
        {
            return new AttackResult(false, "Este mapa ainda não tem monstros definidos.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        var template = spawns.Find(s => s.SpawnId == spawnId);
        if (template.Name is null)
        {
            return new AttackResult(false, "Monstro não encontrado neste mapa.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        // Decisão #78: com arco, o tiro vai de longe e gasta uma flecha; sem flechas, não atira.
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (arrowProblem, isBow, emptiedArrows) = InventoryRules.ShootArrow(items);
        if (arrowProblem is not null)
            return new AttackResult(false, arrowProblem, 0, false, false, false, 0, 0, 0, 0, false, 0);
        var reach = isBow ? ArcheryRules.BowReach : PlayerReach.Melee;

        // Decisão #65: nos mapas com monstros vivos, o monstro tem posição e pode estar morto
        // (esperando renascer); o golpe só vale de perto (ou no alcance do arco). Mapas de evento seguem o registro antigo.
        var living = monsterWorld.Manages(character.MapId);
        var (dropX, dropY) = (character.PositionX, character.PositionY);
        if (living)
        {
            if (monsterWorld.Get(character.MapId, spawnId) is not { } view)
                return new AttackResult(false, "Monstro não encontrado neste mapa.", 0, false, false, false, 0, 0, 0, 0, false, 0);
            if (!view.Alive)
                return new AttackResult(false, $"{template.Name} já foi derrotado — espere ele voltar.", 0, false, false, false, 0, view.MaxHp, 0, 0, false, 0);
            if (MonsterBrain.Distance(character.PositionX, character.PositionY, view.X, view.Y) > reach)
                return new AttackResult(false, $"Chegue mais perto de {template.Name}.", 0, false, false, false, view.Hp, view.MaxHp, 0, 0, false, 0);
            (dropX, dropY) = ((int)view.X, (int)view.Y);
        }

        var maxHp = CombatFormulas.MonsterHp(template.Level);
        var currentHp = living ? monsterWorld.Get(character.MapId, spawnId)!.Value.Hp : spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp; // mapas de evento: "respawn" simplificado — ver pendência em MonsterSpawnRegistry
        }

        var equippedWeapon = items.Find(i => i.EquippedSlot == EquipmentSlot.WeaponRight);
        if (emptiedArrows is not null) db.Items.Remove(emptiedArrows);

        var weaponDamage = CombatFormulas.PlaceholderWeaponDamage;
        if (equippedWeapon is not null && ItemCatalog.Templates.TryGetValue(equippedWeapon.TemplateId, out var weaponTemplate))
        {
            weaponDamage = ItemCatalog.EffectiveDamage(weaponTemplate, equippedWeapon.UpgradeLevel, _random);
        }

        var attack = CombatFormulas.PhysicalAttack(character.Strength, weaponDamage);
        var damageBuff = activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamagePercent);
        if (damageBuff > 0)
        {
            attack = CombatFormulas.ApplyPercentBonus(attack, damageBuff);
        }

        var defense = CombatFormulas.MonsterDefense(template.Level);
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(attack, defense, character.Agility, _random);
        abilityGauge.GainOnAttackDealt(characterId, CombatFormulas.AbilityGaugeMax(character.Level));

        bool killed;
        if (living)
        {
            if (monsterWorld.Hit(character.MapId, spawnId, damage, characterId) is not { } hit)
                return new AttackResult(false, $"{template.Name} já foi derrotado — espere ele voltar.", 0, false, false, false, 0, maxHp, 0, 0, false, 0);
            (currentHp, killed) = (hit.Hp, hit.Killed);
        }
        else
        {
            currentHp -= damage;
            killed = currentHp <= 0;
        }

        long xpGained = 0;
        long zenGained = 0;
        var leveledUp = false;
        string? droppedItemName = null;
        var droppedItemIsExcellent = false;

        if (killed)
        {
            xpGained = CombatFormulas.MonsterXpReward(template.Level);
            zenGained = CombatFormulas.ZenDrop(template.Level, _random);

            character.Zen += zenGained;
            // Decisão #74: com party, a XP é dividida com os membros perto (quem matou fica com a parte dele).
            (xpGained, leveledUp) = await partyExperience.AwardAsync(db, character, xpGained, cancellationToken);

            // Taxa de drop de item "normal" (3%) e, dentro dela, chance de nascer Excelente (~1%) — decisão #25.
            // Desde a decisão #63 o item cai no chão (reservado por 15 s pra quem matou), não direto na mochila.
            if (ItemCatalog.RollMonsterDrop(template.Level, _random) is { } drop)
            {
                droppedItemIsExcellent = drop.IsExcellent;
                groundItems.Drop(character.MapId, dropX + _random.Next(-4, 5), dropY + _random.Next(-4, 5),
                    drop.TemplateId, 0, drop.IsExcellent, reservedFor: characterId);
                droppedItemName = ItemCatalog.Templates[drop.TemplateId].Name;
            }

            await db.SaveChangesAsync(cancellationToken);

            if (!living) spawnRegistry.SetCurrentHp(character.MapId, spawnId, maxHp); // evento: respawn instantâneo
        }
        else
        {
            if (!living) spawnRegistry.SetCurrentHp(character.MapId, spawnId, currentHp);
            if (isBow) await db.SaveChangesAsync(cancellationToken); // a flecha gasta
        }

        // Desde a decisão #65 o monstro ataca sozinho (MonsterWorld) — não há mais revide "na hora".
        MonsterCounter? counter = null;

        var eventExitNote = "";
        if (killed && (character.MapId == EventMapIds.BloodCastle || character.MapId == EventMapIds.DevilSquare))
        {
            // Chefe de evento derrotado — sai automaticamente de volta para o mapa anterior.
            var (exitOk, exitMessage) = await eventService.ExitEventAsync(characterId, cancellationToken);
            eventExitNote = exitOk ? " Você voltou ao mapa anterior." : $" ({exitMessage})";
        }

        var message = killed
            ? $"{template.Name} derrotado! +{xpGained} XP, +{zenGained} Zen." + (droppedItemName is not null ? $" Dropou: {droppedItemName}{(droppedItemIsExcellent ? " (Excelente!)" : "")}." : "") + eventExitNote
            : $"Acertou {template.Name} por {damage} de dano."
              + (counter is { PlayerDied: true } ? $" {template.Name} revidou e você morreu — renasceu na cidade." : "");

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level,
            droppedItemName, droppedItemIsExcellent, counter);
    }
}
