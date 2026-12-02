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
    IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry,
    AttackCooldownRegistry attackCooldown, AbilityGaugeRegistry abilityGauge, ActiveBuffRegistry activeBuffRegistry,
    ActiveControlRegistry activeControlRegistry, GroundItemRegistry groundItems, MonsterWorld monsterWorld, PartyExperience partyExperience,
    RavenCooldownRegistry ravenCooldown, PlayerHealthRegistry health, ManaRegistry mana, CastleSiegeService siege) : ICombatService
{
    private readonly Random _random = new();

    /// <summary>Decisão #91: "Recupera HP/MP ao matar" — 1/8 do máximo.</summary>
    private void RecoverOnKill(Character character, GearBonuses gear)
    {
        if (gear.HpOnKill) { var maxHp = PlayerGear.MaxHp(character, gear, activeBuffRegistry); health.Heal(character.Id, maxHp, maxHp / 8); }
        if (gear.MpOnKill) { var maxMp = PlayerGear.MaxMp(character, gear); mana.Restore(character.Id, maxMp, maxMp / 8); }
    }

    /// <summary>
    /// Decisão #82 — o Corvo Sombrio ataca: Dark Lord com o corvo na mão esquerda, vivo e com Comando pro
    /// nível dele; intervalo próprio (Comando), alcance de 8,4 m, dano pelo Comando e pelo nível, chances de
    /// golpe excelente, dano dobrado e de ignorar a defesa. A cada ataque o corvo pode perder 1 de vida.
    /// </summary>
    public async Task<AttackResult> RavenAttackAsync(Guid characterId, int spawnId, CancellationToken cancellationToken)
    {
        static AttackResult Fail(string message, int hp = 0, int maxHp = 0) => new(false, message, 0, false, false, false, hp, maxHp, 0, 0, false, 0);
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return Fail("Personagem não encontrado.");
        await PlayerGear.LoadAsync(db, character, cancellationToken); // decisão #93: Comando dos itens Ancient
        var raven = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == characterId && i.EquippedSlot == EquipmentSlot.WeaponLeft && i.TemplateId == PetRules.Raven, cancellationToken);
        if (raven is null) return Fail("Equipe o Corvo Sombrio na mão esquerda.");
        if (PetRules.RavenProblem(character.Class, character.TotalCommand, raven.PetLevel, raven.PetLife) is { } problem) return Fail(problem);
        if (!monsterWorld.Manages(character.MapId) || monsterWorld.Get(character.MapId, spawnId) is not { } view)
            return Fail("Monstro não encontrado neste mapa.");
        if (!view.Alive) return Fail($"{view.Name} já foi derrotado.");
        if (MonsterBrain.Distance(character.PositionX, character.PositionY, view.X, view.Y) > PetRules.RavenReach)
            return Fail($"O corvo não alcança {view.Name}.", view.Hp, view.MaxHp);
        if (!ravenCooldown.TryConsume(characterId, PetRules.RavenAttackIntervalMs(character.TotalCommand)))
            return Fail("O corvo ainda está voltando.", view.Hp, view.MaxHp);

        var template = MonsterCatalog.SpawnsByMap[character.MapId].Find(s => s.SpawnId == spawnId);
        var (min, max) = PetRules.RavenDamage(raven.PetLevel, character.TotalCommand);
        var defense = _random.NextDouble() < PetRules.RavenIgnoreDefenseChance(raven.PetLevel, character.TotalCommand) ? 0 : MonsterStatsCatalog.For(template.Name, template.Level).Defense; // #112
        double damage = Math.Max(1, _random.Next(min, max + 1) - defense);
        var excellent = _random.NextDouble() < PetRules.RavenExcellentChance(raven.PetLevel, character.TotalCommand);
        if (excellent) damage *= 1 + CombatFormulas.ExcellentDamageBonus;
        var doubled = _random.NextDouble() < PetRules.RavenDoubleChance(raven.PetLevel, character.TotalCommand);
        if (doubled) damage *= 2;
        var dealt = (int)damage;
        if (monsterWorld.Hit(character.MapId, spawnId, dealt, characterId) is not { } hit) return Fail($"{view.Name} já foi derrotado.");

        var note = "";
        if (_random.NextDouble() < PetRules.WearChance)
        {
            var (life, xp, died) = PetRules.Wear(raven.PetLife, raven.PetLevel, raven.PetExperience);
            (raven.PetLife, raven.PetExperience) = (life, xp);
            if (died) note = " O corvo ficou sem vida e perdeu experiência — leve-o ao Treinador.";
        }

        long xpGained = 0, zenGained = 0;
        var leveledUp = false;
        string? dropName = null;
        var dropExcellent = false;
        if (hit.Killed && !CastleSiegeRules.IsStructure(character.MapId, spawnId)) // decisão #103
        {
            xpGained = CombatFormulas.MonsterXpReward(template.Level, character.Level, _random); // #112
            zenGained = CombatFormulas.ZenDrop(template.Level, _random);
            character.Zen += zenGained;
            (xpGained, leveledUp) = await partyExperience.AwardAsync(db, character, xpGained, cancellationToken);
            foreach (var (dropId, dropLevel) in InvasionRules.Drops(template.Name, _random)) // decisão #115
                groundItems.Drop(character.MapId, (int)view.X + _random.Next(-4, 5), (int)view.Y + _random.Next(-4, 5), dropId, dropLevel, false, reservedFor: characterId);
            if (QuestRules.RollQuestDrop(character.Class, character.QuestState, template.Level, _random) is { } questItem) // decisão #87
                groundItems.Drop(character.MapId, (int)view.X, (int)view.Y, questItem, 0, false, reservedFor: characterId);
            if (ItemCatalog.RollMonsterDrop(template.Level, _random) is { } drop)
            {
                dropExcellent = drop.IsExcellent;
                groundItems.Drop(character.MapId, (int)view.X + _random.Next(-4, 5), (int)view.Y + _random.Next(-4, 5), drop.TemplateId, drop.Level, drop.IsExcellent, reservedFor: characterId, options: ItemOptions.RollDrop(drop.TemplateId, drop.IsExcellent, _random));
                dropName = ItemCatalog.Templates[drop.TemplateId].Name;
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        var message = hit.Killed
            ? $"O corvo derrotou {template.Name}! +{xpGained} XP, +{zenGained} Zen." + (dropName is not null ? $" Dropou: {dropName}." : "") + note
            : $"O corvo acertou {template.Name} por {dealt}{(doubled ? " (dano dobrado)" : "")}." + note;
        return new AttackResult(true, message, dealt, doubled, excellent, hit.Killed, Math.Max(0, hit.Hp), view.MaxHp,
            xpGained, zenGained, leveledUp, character.Level, dropName, dropExcellent, null);
    }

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

        var gear = await PlayerGear.LoadAsync(db, character, cancellationToken); // decisões #91/#93: opções e itens Ancient
        var cooldownReductionBuff = activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.AttackCooldownReductionPercent);
        var attackCooldownMs = CombatFormulas.AttackCooldownMs(character.Class, character.TotalAgility);
        if (cooldownReductionBuff > 0)
        {
            attackCooldownMs = CombatFormulas.ReduceByPercent(attackCooldownMs, cooldownReductionBuff);
        }

        var slowMagnitude = activeControlRegistry.GetMagnitude(characterId, ControlType.Slow);
        if (slowMagnitude is > 0)
        {
            attackCooldownMs = CombatFormulas.ApplyPercentBonus(attackCooldownMs, slowMagnitude.Value);
        }

        // Decisão #91: as opções dos itens equipados (velocidade, dano, Excelente, Sorte, HP/MP ao matar, Zen).
        attackCooldownMs = Math.Max(300, attackCooldownMs - gear.SpeedMs);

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

        if (template.Guard) // decisão #108
            return new AttackResult(false, "Os guardas da cidade não lutam com você.", 0, false, false, false, 0, 0, 0, 0, false, 0);

        // Decisão #103: portões e estátuas do castelo só apanham dos atacantes, durante o cerco.
        var structure = CastleSiegeRules.IsStructure(character.MapId, spawnId);
        if (structure && siege.StructureProblem(characterId) is { } siegeProblem)
            return new AttackResult(false, siegeProblem, 0, false, false, false, 0, 0, 0, 0, false, 0);

        // Decisão #78: com arco, o tiro vai de longe e gasta uma flecha; sem flechas, não atira.
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (arrowProblem, isBow, emptiedArrows) = InventoryRules.ShootArrow(items,
            consume: activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.InfiniteArrows) <= 0); // decisão #87: Flecha Infinita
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

        var sheet = MonsterStatsCatalog.For(template.Name, template.Level); // decisão #112
        var maxHp = sheet.Hp;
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
            weaponDamage = DurabilityRules.WeaponDamage(weaponTemplate, equippedWeapon, _random);
        }

        var attack = CombatFormulas.PhysicalAttack(character.Class, character.TotalStrength, character.TotalAgility, character.TotalEnergy, weaponDamage, equippedWeapon is not null && ArcheryRules.IsBow(equippedWeapon.TemplateId));
        var damageBuff = activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamagePercent);
        if (damageBuff > 0)
        {
            attack = CombatFormulas.ApplyPercentBonus(attack, damageBuff);
        }
        attack += (int)activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamageFlat); // decisão #84: Dano Maior da elfa

        attack = ItemOptions.ApplyDamage(attack, gear, character.Level); // decisão #91: "Dano +nível/20" e "Dano +2%"
        var defense = ItemOptions.TargetDefense(structure ? CastleSiegeRules.StructureDefense(spawnId) : sheet.Defense, gear, _random); // #93: ignora a defesa; #103
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(attack, defense, character.TotalAgility, _random, gear.CriticalBonus, gear.ExcellentChance);
        damage = ItemOptions.AfterHit(damage, wasCritical, wasExcellent, gear, _random); // #93: dano crítico/Excelente e dano dobrado
        damage = CombatFormulas.ApplyCriticalBonus(damage, wasCritical, activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.CriticalDamagePercent)); // decisão #82
        // Decisão #109: taxa de ataque × taxa de defesa do monstro — errou = 0 (o monstro percebe e vem do mesmo jeito).
        var (landed, factor) = CombatFormulas.RollPvmHit(character.Class, character.Level, character.TotalStrength, character.TotalAgility, character.TotalCommand,
            sheet.DefenseRate, activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.AccuracyPercent), gear.AttackRate, _random);
        damage = landed ? Math.Max(1, (int)(damage * factor)) : 0;
        if (damage > 0 && DurabilityRules.WearWeapon(items, _random) is not null) await db.SaveChangesAsync(cancellationToken); // decisão #89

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

        if (killed && !structure) // decisão #103: portão/estátua não dão XP, Zen nem drop
        {
            xpGained = CombatFormulas.MonsterXpReward(template.Level, character.Level, _random); // #112
            zenGained = ItemOptions.ApplyZen(CombatFormulas.ZenDrop(template.Level, _random), gear); // decisão #91: Zen +40%
            RecoverOnKill(character, gear);

            character.Zen += zenGained;
            // Decisão #74: com party, a XP é dividida com os membros perto (quem matou fica com a parte dele).
            (xpGained, leveledUp) = await partyExperience.AwardAsync(db, character, xpGained, cancellationToken);

            // Taxa de drop de item "normal" (3%) e, dentro dela, chance de nascer Excelente (~1%) — decisão #25.
            // Desde a decisão #63 o item cai no chão (reservado por 15 s pra quem matou), não direto na mochila.
            foreach (var (dropId, dropLevel) in InvasionRules.Drops(template.Name, _random)) // decisão #115
                groundItems.Drop(character.MapId, dropX + _random.Next(-4, 5), dropY + _random.Next(-4, 5), dropId, dropLevel, false, reservedFor: characterId);
            if (QuestRules.RollQuestDrop(character.Class, character.QuestState, template.Level, _random) is { } questItem) // decisão #87
                groundItems.Drop(character.MapId, dropX, dropY, questItem, 0, false, reservedFor: characterId);
            if (ItemCatalog.RollMonsterDrop(template.Level, _random) is { } drop)
            {
                droppedItemIsExcellent = drop.IsExcellent;
                var dropOptions = ItemOptions.RollDrop(drop.TemplateId, drop.IsExcellent, _random);
                groundItems.Drop(character.MapId, dropX + _random.Next(-4, 5), dropY + _random.Next(-4, 5),
                    drop.TemplateId, drop.Level, drop.IsExcellent, reservedFor: characterId, options: dropOptions);
                droppedItemName = AncientRules.Name(ItemCatalog.Templates[drop.TemplateId].Name, dropOptions); // #93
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


        var message = killed
            ? $"{template.Name} derrotado! +{xpGained} XP, +{zenGained} Zen." + (droppedItemName is not null ? $" Dropou: {droppedItemName}{(droppedItemIsExcellent ? " (Excelente!)" : "")}." : "")
            : $"Acertou {template.Name} por {damage} de dano."
              + (counter is { PlayerDied: true } ? $" {template.Name} revidou e você morreu — renasceu na cidade." : "");

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level,
            droppedItemName, droppedItemIsExcellent, counter);
    }
}
