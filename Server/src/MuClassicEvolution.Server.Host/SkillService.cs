using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ISkillService"/> (Etapas 4e/4f, decisões #45/#46,
/// Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md). Escopo: só os tiers de dano single-target
/// (Básico/Avançado/Assinatura), contra monstro (PvE) ou jogador no Chaos Castle/Castle Siege
/// (PvP). AoE, Mobilidade/Controle e Buff ficam pendentes — rejeitados explicitamente com uma
/// mensagem clara, não ignorados silenciosamente.
/// </summary>
public sealed class SkillService(
    IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry, IEventService eventService,
    EventSessionRegistry eventSessions, SkillCooldownRegistry skillCooldown, ManaRegistry manaRegistry,
    AbilityGaugeRegistry abilityGauge) : ISkillService
{
    private readonly Random _random = new();

    private readonly record struct SkillValidation(bool Success, string? ErrorMessage, int WeaponDamage, int SkillAttack);

    /// <summary>
    /// Checagens comuns ao PvE e ao PvP (decisões #45/#46): classe, tipo implementado, cooldown
    /// por habilidade, nível, atributo requerido, Mana e Ability Gauge — nessa ordem, igual ao
    /// que já era feito antes da Etapa 4f separar PvE/PvP em dois métodos.
    /// </summary>
    private async Task<SkillValidation> ValidateAndConsumeAsync(MuDbContext db, Character character, int skillId, CancellationToken cancellationToken)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill))
        {
            return new SkillValidation(false, "Habilidade não encontrada.", 0, 0);
        }

        if (character.Class != skill.Class)
        {
            return new SkillValidation(false, "Essa habilidade não é da sua classe.", 0, 0);
        }

        if (skill.Type is not (SkillType.Basic or SkillType.Advanced or SkillType.Signature))
        {
            return new SkillValidation(false, $"Habilidade do tipo {skill.Type} ainda não implementada em combate.", 0, 0);
        }

        if (!skillCooldown.TryConsumeSkill(character.Id, skillId, CombatFormulas.SkillCooldownMs(skill.CooldownBaseMs, character.Agility)))
        {
            return new SkillValidation(false, "Aguarde o cooldown da habilidade.", 0, 0);
        }

        if (character.Level < skill.UnlockLevel)
        {
            return new SkillValidation(false, $"Requer nível {skill.UnlockLevel} para usar essa habilidade.", 0, 0);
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
            return new SkillValidation(false, $"Requer {skill.RequiredAttributeAmount} de {skill.RequiredAttribute} para usar essa habilidade.", 0, 0);
        }

        var maxMana = CombatFormulas.MP(character.Level, character.Energy);
        var manaCost = (int)(maxMana * skill.ManaCostFraction);
        var currentMana = manaRegistry.GetCurrentMana(character.Id, maxMana);
        if (currentMana < manaCost)
        {
            return new SkillValidation(false, $"Mana insuficiente ({currentMana}/{manaCost} necessário).", 0, 0);
        }

        var maxAg = CombatFormulas.AbilityGaugeMax(character.Level);
        var agCost = (int)(maxAg * skill.AgCostFraction);
        var currentAg = abilityGauge.GetCurrentAg(character.Id);
        if (skill.AgCostFraction > 0 && currentAg < agCost)
        {
            return new SkillValidation(false, $"Ability Gauge insuficiente ({currentAg}/{agCost} necessário).", 0, 0);
        }

        var equippedWeapon = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == character.Id && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);
        var weaponDamage = CombatFormulas.PlaceholderWeaponDamage;
        if (equippedWeapon is not null && ItemCatalog.Templates.TryGetValue(equippedWeapon.TemplateId, out var weaponTemplate))
        {
            weaponDamage = ItemCatalog.EffectiveDamage(weaponTemplate, equippedWeapon.UpgradeLevel, _random);
        }

        var baseAttack = skill.RequiredAttribute == AttributeType.Energy
            ? CombatFormulas.MagicAttack(character.Energy, weaponDamage)
            : CombatFormulas.PhysicalAttack(character.Strength, weaponDamage);
        var skillAttack = (int)(baseAttack * skill.DamageMultiplier);

        // Só consome Mana/AG depois de toda checagem passar — evita gastar recurso num pedido inválido.
        manaRegistry.TryConsume(character.Id, maxMana, manaCost);
        if (skill.AgCostFraction > 0)
        {
            abilityGauge.TryConsume(character.Id, agCost);
        }

        return new SkillValidation(true, null, weaponDamage, skillAttack);
    }

    public async Task<AttackResult> UseSkillOnMonsterAsync(Guid characterId, int skillId, int spawnId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return Fail("Personagem não encontrado.");
        }

        var validation = await ValidateAndConsumeAsync(db, character, skillId, cancellationToken);
        if (!validation.Success)
        {
            return Fail(validation.ErrorMessage!);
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

        SkillCatalog.Templates.TryGetValue(skillId, out var skill);

        var maxHp = CombatFormulas.MonsterHp(monster.Level);
        var currentHp = spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp;
        }

        var defense = CombatFormulas.MonsterDefense(monster.Level);
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(validation.SkillAttack, defense, character.Agility, _random);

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

    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> UseSkillOnPlayerAsync(
        Guid characterId, int skillId, string targetCharacterName, CancellationToken cancellationToken)
    {
        if (!eventSessions.TryGet(characterId, out var attackerSession) ||
            attackerSession.EventType is not (EventType.ChaosCastle or EventType.CastleSiege))
        {
            return (false, "Você precisa estar no Chaos Castle ou no Castle Siege para usar uma habilidade contra outro jogador.", 0, false);
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var attacker = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetCharacterName, cancellationToken);
        if (attacker is null || target is null)
        {
            return (false, "Personagem não encontrado.", 0, false);
        }

        if (target.Id == attacker.Id)
        {
            return (false, "Você não pode usar uma habilidade contra si mesmo.", 0, false);
        }

        if (!eventSessions.TryGet(target.Id, out var targetSession) || targetSession.EventType != attackerSession.EventType)
        {
            return (false, "Esse jogador não está no mesmo evento que você.", 0, false);
        }

        if (attackerSession.EventType == EventType.CastleSiege)
        {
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
                return (false, "Você não pode usar uma habilidade contra alguém da sua própria aliança.", 0, false);
            }
        }

        var validation = await ValidateAndConsumeAsync(db, attacker, skillId, cancellationToken);
        if (!validation.Success)
        {
            return (false, validation.ErrorMessage!, 0, false);
        }

        SkillCatalog.Templates.TryGetValue(skillId, out var skill);

        var armorDefenseTotal = await db.Items
            .Where(i => i.CharacterId == target.Id && i.EquippedSlot != null && i.EquippedSlot != EquipmentSlot.WeaponRight && i.EquippedSlot != EquipmentSlot.WeaponLeft)
            .ToListAsync(cancellationToken);
        var armorDefenseSum = armorDefenseTotal
            .Where(i => ItemCatalog.Templates.ContainsKey(i.TemplateId))
            .Sum(i => ItemCatalog.EffectiveDefense(ItemCatalog.Templates[i.TemplateId], i.UpgradeLevel));

        var defense = CombatFormulas.CharacterPhysicalDefense(target.Agility, armorDefenseSum);
        var (damage, _, _) = CombatFormulas.ComputeDamage(validation.SkillAttack, defense, attacker.Agility, _random);

        abilityGauge.GainOnAttackTaken(target.Id, CombatFormulas.AbilityGaugeMax(target.Level));

        var pvpReduction = 1 - skill.PvpDamageReduction;
        var damageAfterPvpSkillReduction = (int)(damage * pvpReduction);

        var (remainingDamage, newShieldDefense) = CombatFormulas.ApplyDamageWithShieldDefense(damageAfterPvpSkillReduction, targetSession.ArenaShieldDefense);
        targetSession.ArenaShieldDefense = newShieldDefense;

        var targetMaxHp = CombatFormulas.CharacterMaxHp(target.Level, target.Vitality);
        var cappedDamage = CombatFormulas.ApplyPvpDamageCap(remainingDamage, targetMaxHp);
        targetSession.ArenaHp -= cappedDamage;
        var eliminated = targetSession.ArenaHp <= 0;

        if (eliminated)
        {
            target.MapId = targetSession.PreviousMapId;
            target.PositionX = targetSession.PreviousX;
            target.PositionY = targetSession.PreviousY;

            var scoreNote = "";
            if (attackerSession.EventType == EventType.CastleSiege)
            {
                var attackerGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == attacker.GuildId, cancellationToken);
                if (attackerGuild is not null)
                {
                    attackerGuild.Score += 10; // mesmo valor de GuildScoreForKill em SiegeService
                    scoreNote = " +10 pontos de guilda.";
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            eventSessions.Remove(target.Id);

            return (true, $"{skill.Name} eliminou {targetCharacterName}! Dano: {cappedDamage}.{scoreNote}", cappedDamage, true);
        }

        eventSessions.Set(target.Id, targetSession);
        return (true, $"{skill.Name} acertou {targetCharacterName} por {cappedDamage} de dano (SD restante: {Math.Max(0, targetSession.ArenaShieldDefense)}, HP restante: {Math.Max(0, targetSession.ArenaHp)}).", cappedDamage, false);
    }

    private static AttackResult Fail(string message) =>
        new(false, message, 0, false, false, false, 0, 0, 0, 0, false, 0);
}
