using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ISkillService"/> (Etapa 4e, decisão #45,
/// Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md). Escopo desta primeira etapa: só os tiers
/// de dano single-target (Básico/Avançado/Assinatura) contra monstro (PvE). AoE, Mobilidade/
/// Controle, Buff e uso contra jogador (Chaos Castle/Castle Siege) ficam pendentes — rejeitados
/// explicitamente com uma mensagem clara, não ignorados silenciosamente.
/// </summary>
public sealed class SkillService(
    IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry, IEventService eventService,
    SkillCooldownRegistry skillCooldown, ManaRegistry manaRegistry, AbilityGaugeRegistry abilityGauge) : ISkillService
{
    private readonly Random _random = new();

    public async Task<AttackResult> UseSkillOnMonsterAsync(Guid characterId, int skillId, int spawnId, CancellationToken cancellationToken)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill))
        {
            return Fail("Habilidade não encontrada.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return Fail("Personagem não encontrado.");
        }

        if (character.Class != skill.Class)
        {
            return Fail("Essa habilidade não é da sua classe.");
        }

        if (skill.Type is not (SkillType.Basic or SkillType.Advanced or SkillType.Signature))
        {
            return Fail($"Habilidade do tipo {skill.Type} ainda não implementada em combate.");
        }

        if (!skillCooldown.TryConsumeSkill(characterId, skillId, CombatFormulas.SkillCooldownMs(skill.CooldownBaseMs, character.Agility)))
        {
            return Fail("Aguarde o cooldown da habilidade.");
        }

        if (character.Level < skill.UnlockLevel)
        {
            return Fail($"Requer nível {skill.UnlockLevel} para usar essa habilidade.");
        }

        var attributeValue = skill.RequiredAttribute switch
        {
            AttributeType.Strength => character.Strength,
            AttributeType.Energy => character.Energy,
            AttributeType.Agility => character.Agility,
            AttributeType.Vitality => character.Vitality,
            _ => int.MaxValue,
        };
        if (attributeValue < skill.RequiredAttributeAmount)
        {
            return Fail($"Requer {skill.RequiredAttributeAmount} de {skill.RequiredAttribute} para usar essa habilidade.");
        }

        var maxMana = CombatFormulas.MP(character.Level, character.Energy);
        var manaCost = (int)(maxMana * skill.ManaCostFraction);
        var currentMana = manaRegistry.GetCurrentMana(characterId, maxMana);
        if (currentMana < manaCost)
        {
            return Fail($"Mana insuficiente ({currentMana}/{manaCost} necessário).");
        }

        var maxAg = CombatFormulas.AbilityGaugeMax(character.Level);
        var agCost = (int)(maxAg * skill.AgCostFraction);
        var currentAg = abilityGauge.GetCurrentAg(characterId);
        if (skill.AgCostFraction > 0 && currentAg < agCost)
        {
            return Fail($"Ability Gauge insuficiente ({currentAg}/{agCost} necessário).");
        }

        if (!MonsterCatalog.SpawnsByMap.TryGetValue(character.MapId, out var spawns))
        {
            return Fail("Este mapa ainda não tem monstros definidos.");
        }

        var monster = spawns.Find(s => s.SpawnId == spawnId);
        if (monster.Name is null)
        {
            return Fail("Monstro não encontrado neste mapa.");
        }

        // Só consome Mana/AG depois de confirmar que o alvo existe — evita gastar recurso num pedido inválido.
        manaRegistry.TryConsume(characterId, maxMana, manaCost);
        if (skill.AgCostFraction > 0)
        {
            abilityGauge.TryConsume(characterId, agCost);
        }

        var maxHp = CombatFormulas.MonsterHp(monster.Level);
        var currentHp = spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp;
        }

        var equippedWeapon = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == characterId && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);
        var weaponDamage = CombatFormulas.PlaceholderWeaponDamage;
        if (equippedWeapon is not null && ItemCatalog.Templates.TryGetValue(equippedWeapon.TemplateId, out var weaponTemplate))
        {
            weaponDamage = ItemCatalog.EffectiveDamage(weaponTemplate, equippedWeapon.UpgradeLevel, _random);
        }

        var baseAttack = skill.RequiredAttribute == AttributeType.Energy
            ? CombatFormulas.MagicAttack(character.Energy, weaponDamage)
            : CombatFormulas.PhysicalAttack(character.Strength, weaponDamage);
        var skillAttack = (int)(baseAttack * skill.DamageMultiplier);

        var defense = CombatFormulas.MonsterDefense(monster.Level);
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(skillAttack, defense, character.Agility, _random);

        currentHp -= damage;
        var killed = currentHp <= 0;

        long xpGained = 0;
        long zenGained = 0;
        var leveledUp = false;
        string? droppedItemName = null;
        var droppedItemIsExcellent = false;

        if (killed)
        {
            xpGained = CombatFormulas.MonsterXpReward(monster.Level);
            zenGained = CombatFormulas.ZenDrop(monster.Level, _random);

            character.Experience += xpGained;
            character.Zen += zenGained;

            while (character.Level < 400 && character.Experience >= CombatFormulas.ExpNeeded(character.Level))
            {
                character.Experience -= CombatFormulas.ExpNeeded(character.Level);
                character.Level++;
                leveledUp = true;
            }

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
            var (exitOk, exitMessage) = await eventService.ExitEventAsync(characterId, cancellationToken);
            eventExitNote = exitOk ? " Você voltou ao mapa anterior." : $" ({exitMessage})";
        }

        var message = killed
            ? $"{skill.Name} derrotou {monster.Name}! +{xpGained} XP, +{zenGained} Zen." + (droppedItemName is not null ? $" Dropou: {droppedItemName}{(droppedItemIsExcellent ? " (Excelente!)" : "")}." : "") + eventExitNote
            : $"{skill.Name} acertou {monster.Name} por {damage} de dano.";

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level,
            droppedItemName, droppedItemIsExcellent);
    }

    private static AttackResult Fail(string message) =>
        new(false, message, 0, false, false, false, 0, 0, 0, 0, false, 0);
}
