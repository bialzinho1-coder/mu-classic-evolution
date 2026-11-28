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
    ActiveControlRegistry activeControlRegistry) : ICombatService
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

        var maxHp = CombatFormulas.MonsterHp(template.Level);
        var currentHp = spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp; // "respawn" simplificado — ver pendência em MonsterSpawnRegistry
        }

        var equippedWeapon = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == characterId && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);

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

        currentHp -= damage;
        var killed = currentHp <= 0;

        long xpGained = 0;
        long zenGained = 0;
        var leveledUp = false;
        string? droppedItemName = null;
        var droppedItemIsExcellent = false;

        if (killed)
        {
            xpGained = CombatFormulas.MonsterXpReward(template.Level);
            zenGained = CombatFormulas.ZenDrop(template.Level, _random);

            character.Experience += xpGained;
            character.Zen += zenGained;

            while (character.Level < 400 && character.Experience >= CombatFormulas.ExpNeeded(character.Level))
            {
                character.Experience -= CombatFormulas.ExpNeeded(character.Level);
                character.Level++;
                leveledUp = true;
            }

            // Taxa de drop de item "normal" (3%) e, dentro dela, chance de nascer Excelente (~1%) — decisão #25.
            if (_random.NextDouble() < 0.03)
            {
                var templateIds = ItemCatalog.Templates.Keys.ToArray();
                var chosenTemplateId = templateIds[_random.Next(templateIds.Length)];
                droppedItemIsExcellent = _random.NextDouble() < 0.01;

                db.Items.Add(new Item
                {
                    Id = Guid.NewGuid(),
                    CharacterId = characterId,
                    TemplateId = chosenTemplateId,
                    UpgradeLevel = 0,
                    IsExcellent = droppedItemIsExcellent,
                    EquippedSlot = null,
                    CreatedAt = DateTimeOffset.UtcNow,
                });

                droppedItemName = ItemCatalog.Templates[chosenTemplateId].Name;
            }

            await db.SaveChangesAsync(cancellationToken);

            spawnRegistry.SetCurrentHp(character.MapId, spawnId, maxHp); // respawn instantâneo
        }
        else
        {
            spawnRegistry.SetCurrentHp(character.MapId, spawnId, currentHp);
        }

        var eventExitNote = "";
        if (killed && (character.MapId == EventMapIds.BloodCastle || character.MapId == EventMapIds.DevilSquare))
        {
            // Chefe de evento derrotado — sai automaticamente de volta para o mapa anterior.
            var (exitOk, exitMessage) = await eventService.ExitEventAsync(characterId, cancellationToken);
            eventExitNote = exitOk ? " Você voltou ao mapa anterior." : $" ({exitMessage})";
        }

        var message = killed
            ? $"{template.Name} derrotado! +{xpGained} XP, +{zenGained} Zen." + (droppedItemName is not null ? $" Dropou: {droppedItemName}{(droppedItemIsExcellent ? " (Excelente!)" : "")}." : "") + eventExitNote
            : $"Acertou {template.Name} por {damage} de dano.";

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level,
            droppedItemName, droppedItemIsExcellent);
    }
}
