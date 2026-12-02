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
    IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry,
    SkillCooldownRegistry skillCooldown, ManaRegistry manaRegistry,
    AbilityGaugeRegistry abilityGauge, ActiveBuffRegistry activeBuffRegistry, ActiveControlRegistry activeControlRegistry,
    GroundItemRegistry groundItems, MonsterWorld monsterWorld, PartyExperience partyExperience, PartyRegistry parties,
    PlayerHealthRegistry health, ComboRegistry combos, WorldPvpService worldPvp, CastleSiegeService siege, ChaosCastleService chaosCastle,
    ShieldRegistry? shield = null) : ISkillService
{
    private static bool InReach(Character character, MonsterView monster, float reach) =>
        MonsterBrain.Distance(character.PositionX, character.PositionY, monster.X, monster.Y) <= reach;

    private readonly Random _random = new();

    private readonly record struct SkillValidation(bool Success, string? ErrorMessage, int WeaponDamage, int SkillAttack, double CriticalBonus = 0,
        GearBonuses Gear = default);

    /// <summary>Decisão #91: "Recupera HP/MP ao matar" — 1/8 do máximo.</summary>
    /// <summary>Decisão #109: o golpe de habilidade num monstro pode errar (taxa de ataque × taxa de defesa) — 0 = "Errou".</summary>
    private int PvmHitDamage(Character character, GearBonuses gear, MonsterTemplate monster, int damage)
    {
        var (landed, factor) = CombatFormulas.RollPvmHit(character.Class, character.Level, character.TotalStrength, character.TotalAgility, character.TotalCommand,
            MonsterStatsCatalog.For(monster.Name, monster.Level).DefenseRate, activeBuffRegistry.GetMagnitude(character.Id, BuffEffectType.AccuracyPercent), gear.AttackRate, _random);
        return landed ? Math.Max(1, (int)(damage * factor)) : 0;
    }

    private void RecoverOnKill(Character character, GearBonuses gear)
    {
        if (gear.HpOnKill) { var maxHp = PlayerGear.MaxHp(character, gear, activeBuffRegistry); health.Heal(character.Id, maxHp, maxHp / 8); }
        if (gear.MpOnKill) { var maxMp = PlayerGear.MaxMp(character, gear); manaRegistry.Restore(character.Id, maxMp, maxMp / 8); }
    }

    /// <summary>Drop de monstro abatido por habilidade: cai no chão perto do personagem, reservado pra ele (decisão #63).</summary>
    private (int TemplateId, bool IsExcellent, int Level)? DropOnGround(Character character, int monsterLevel, string monsterName = "")
    {
        foreach (var (dropId, dropLevel) in InvasionRules.Drops(monsterName, _random)) // decisão #115
            groundItems.Drop(character.MapId, character.PositionX + _random.Next(-4, 5), character.PositionY + _random.Next(-4, 5), dropId, dropLevel, false, reservedFor: character.Id);
        if (QuestRules.RollQuestDrop(character.Class, character.QuestState, monsterLevel, _random) is { } questItem) // decisão #87
            groundItems.Drop(character.MapId, character.PositionX, character.PositionY, questItem, 0, false, reservedFor: character.Id);
        if (ItemCatalog.RollMonsterDrop(monsterLevel, _random) is not { } drop) return null;
        groundItems.Drop(character.MapId, character.PositionX + _random.Next(-4, 5), character.PositionY + _random.Next(-4, 5),
            drop.TemplateId, drop.Level, drop.IsExcellent, reservedFor: character.Id, options: ItemOptions.RollDrop(drop.TemplateId, drop.IsExcellent, _random));
        return drop;
    }

    /// <summary>
    /// Checagens comuns ao PvE e ao PvP (decisões #45/#46/#48): atordoamento/confusão ativo,
    /// classe, tipo implementado, nível, atributo requerido, Mana, Ability Gauge e, por último,
    /// cooldown por habilidade (decisão #66) — nessa ordem.
    /// </summary>
    private async Task<SkillValidation> ValidateAndConsumeAsync(MuDbContext db, Character character, int skillId, CancellationToken cancellationToken)
    {
        if (activeControlRegistry.IsStunned(character.Id))
        {
            return new SkillValidation(false, "Você está atordoado/confuso e não pode agir agora.", 0, 0);
        }

        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill))
        {
            return new SkillValidation(false, "Habilidade não encontrada.", 0, 0);
        }

        if (!ClassicSkills.UsableBy(skill, character.Class)) // decisão #85: o MG usa golpes do DK e magias do mago
        {
            return new SkillValidation(false, "Essa habilidade não é da sua classe.", 0, 0);
        }

        // Decisão #79: mago e elfa só usam o que aprenderam com pergaminho/orbe.
        if (!SkillLearningRules.Knows(character.Class, character.LearnedSkills, skillId))
        {
            return new SkillValidation(false, $"Você ainda não aprendeu {skill.Name}. {SkillLearningRules.WhereToLearn(skillId)}", 0, 0);
        }

        // Decisão #85: golpe da arma só sai com a arma que o dá.
        if (ClassicSkills.IsWeaponSkill(skillId))
        {
            var weapon = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == character.Id && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);
            if (weapon is null || ClassicSkills.WeaponSkill(weapon.TemplateId) != skillId)
                return new SkillValidation(false, $"{skill.Name} vem com a arma: equipe {ClassicSkills.WeaponSkillSource(skillId)}.", 0, 0);
            if (!ItemOptions.HasSkill(weapon.Options)) // decisão #107
                return new SkillValidation(false, "Essa arma veio sem a opção Skill — ela não dá o golpe.", 0, 0);
        }
        if (skillId == ClassicSkills.Defense) // decisão #107: a Defesa vem com o escudo
        {
            var shield = await db.Items.FirstOrDefaultAsync(i => i.CharacterId == character.Id && i.EquippedSlot == EquipmentSlot.WeaponLeft, cancellationToken);
            if (shield is null || !ShieldRules.GivesDefense(shield.TemplateId) || !ItemOptions.HasSkill(shield.Options))
                return new SkillValidation(false, $"A Defesa vem com {ClassicSkills.WeaponSkillSource(skillId)}.", 0, 0);
        }

        if (skill.Type is not (SkillType.Basic or SkillType.Advanced or SkillType.Signature or SkillType.Buff or SkillType.Mobility or SkillType.Aoe))
        {
            return new SkillValidation(false, $"Habilidade do tipo {skill.Type} ainda não implementada em combate.", 0, 0);
        }

        if (character.Level < skill.UnlockLevel)
        {
            return new SkillValidation(false, $"Requer nível {skill.UnlockLevel} para usar essa habilidade.", 0, 0);
        }

        var gear = await PlayerGear.LoadAsync(db, character, cancellationToken); // decisões #91/#93: opções e itens Ancient
        var attributeValue = skill.RequiredAttribute switch
        {
            AttributeType.Strength => character.TotalStrength,
            AttributeType.Energy => character.TotalEnergy,
            AttributeType.Agility => character.TotalAgility,
            AttributeType.Vitality => character.TotalVitality,
            _ => int.MaxValue,
        };
        if (attributeValue < skill.RequiredAttributeAmount)
        {
            return new SkillValidation(false, $"Requer {skill.RequiredAttributeAmount} de {InventoryRules.AttributeName(skill.RequiredAttribute)} para usar essa habilidade.", 0, 0);
        }

        // Decisão #79: os tiros da elfa (habilidades de ataque) pedem arco e gastam uma flecha, como o ataque normal.
        List<Item>? archery = null;
        if (character.Class == CharacterClass.FairyElf && skill.Type is SkillType.Basic or SkillType.Aoe or SkillType.Advanced or SkillType.Signature)
        {
            archery = await db.Items.Where(i => i.CharacterId == character.Id && i.EquippedSlot != null).ToListAsync(cancellationToken);
            if (archery.Find(i => i.EquippedSlot == EquipmentSlot.WeaponRight) is not { } bow || !ArcheryRules.IsBow(bow.TemplateId))
                return new SkillValidation(false, $"Equipe um arco pra usar {skill.Name}.", 0, 0);
            if (!archery.Any(i => i.EquippedSlot == EquipmentSlot.WeaponLeft && i.TemplateId == ArcheryRules.Arrows && i.Quantity > 0))
                return new SkillValidation(false, ArcheryRules.NoArrows, 0, 0);
        }

        // Decisão #82: o Terremoto só sai montado no Cavalo Sombrio (vivo).
        if (skillId == DarkLordSkills.Earthquake
            && !await db.Items.AnyAsync(i => i.CharacterId == character.Id && i.EquippedSlot == EquipmentSlot.Pet && i.TemplateId == PetRules.Horse && i.PetLife > 0, cancellationToken))
        {
            return new SkillValidation(false, "O Terremoto só sai montado no Cavalo Sombrio.", 0, 0);
        }

        var maxMana = PlayerGear.MaxMp(character, gear);
        var manaCost = skill.ManaCostFor(maxMana); // decisão #84: MP fixo do original no mago e na elfa
        var currentMana = manaRegistry.GetCurrentMana(character.Id, maxMana);
        if (currentMana < manaCost)
        {
            return new SkillValidation(false, $"Mana insuficiente ({currentMana}/{manaCost} necessário).", 0, 0);
        }

        var maxAg = PlayerGear.MaxAg(character, gear); // decisão #105: AG do original
        var agCost = skill.AgCostFor(maxAg);
        var currentAg = abilityGauge.GetCurrentAg(character.Id, maxAg, character.Class, gear.AgRecovery);
        if (agCost > 0 && currentAg < agCost)
        {
            return new SkillValidation(false, $"Ability Gauge insuficiente ({currentAg}/{agCost} necessário).", 0, 0);
        }

        // Decisão #66: o cooldown só começa depois de todas as checagens — antes ele era consumido
        // logo no início, e um pedido recusado (nível/atributo/MP/AG) travava a habilidade à toa.
        if (!skillCooldown.TryConsumeSkill(character.Id, skillId, CombatFormulas.SkillCooldownMs(skill.CooldownBaseMs, character.TotalAgility)))
        {
            return new SkillValidation(false, "Aguarde o cooldown da habilidade.", 0, 0);
        }

        var equippedWeapon = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == character.Id && i.EquippedSlot == EquipmentSlot.WeaponRight, cancellationToken);
        var weaponDamage = CombatFormulas.PlaceholderWeaponDamage;
        if (equippedWeapon is not null && ItemCatalog.Templates.TryGetValue(equippedWeapon.TemplateId, out var weaponTemplate))
        {
            weaponDamage = DurabilityRules.WeaponDamage(weaponTemplate, equippedWeapon, _random);
        }

        var baseAttack = skill.RequiredAttribute == AttributeType.Energy
            ? CombatFormulas.MagicAttack(character.Class, character.TotalEnergy, weaponDamage)
            : CombatFormulas.PhysicalAttack(character.Class, character.TotalStrength, character.TotalAgility, character.TotalEnergy, weaponDamage, equippedWeapon is not null && ArcheryRules.IsBow(equippedWeapon.TemplateId));
        // Decisão #84: + dano próprio da magia/tiro; #85: golpes do DK/MG = físico × 2 (o DK ganha + Energia/1000).
        var skillAttack = (int)((baseAttack + skill.BonusDamage) * ClassicSkills.Multiplier(skill, character.Class, character.TotalEnergy));

        // Decisão #87: o Combo do Blade Knight — golpe da arma e dois golpes de orbe diferentes em 3 s; o 3º ganha o dano do Combo.
        if (QuestRules.HasCombo(character.Class, character.QuestState) && combos.Register(character.Id, skillId))
            skillAttack += QuestRules.ComboDamage(character.TotalStrength, character.TotalAgility, character.TotalEnergy);

        // Decisão #89: cada golpe de habilidade também gasta a arma, às vezes.
        if (equippedWeapon is not null && DurabilityRules.WearWeapon([equippedWeapon], _random) is not null) await db.SaveChangesAsync(cancellationToken);

        // Só consome Mana/AG depois de toda checagem passar — evita gastar recurso num pedido inválido.
        manaRegistry.TryConsume(character.Id, maxMana, manaCost);
        if (agCost > 0)
        {
            abilityGauge.TryConsume(character.Id, agCost);
        }

        if (archery is not null)
        {
            var (_, _, emptied) = InventoryRules.ShootArrow(archery,
                consume: activeBuffRegistry.GetMagnitude(character.Id, BuffEffectType.InfiniteArrows) <= 0); // decisão #87: Flecha Infinita
            if (emptied is not null) db.Items.Remove(emptied);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Decisão #90/#91: Sorte (crítico) e as opções Excelentes de dano.
        skillAttack = ItemOptions.ApplyDamage(ItemOptions.ApplySkill(skillAttack, gear, skill.RequiredAttribute == AttributeType.Energy), gear, character.Level); // #93
        return new SkillValidation(true, null, weaponDamage, skillAttack, gear.CriticalBonus, gear);
    }

    public async Task<AttackResult> UseSkillOnMonsterAsync(Guid characterId, int skillId, int spawnId, CancellationToken cancellationToken, bool forcePvp = false)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return Fail("Personagem não encontrado.");
        }

        // Decisão #65: com monstros vivos, confere alvo vivo e distância ANTES de cobrar MP/AG/cooldown.
        var living = monsterWorld.Manages(character.MapId);
        if (living && SkillCatalog.Templates.TryGetValue(skillId, out var preCheck))
        {
            if (!ClassicSkills.NeedsTarget(skillId, preCheck.Type))
            {
                if (!monsterWorld.Monsters(character.MapId).Any(m => m.Alive && InReach(character, m, PlayerReach.AreaRadius))
                    && PlayersInShape(character, SkillShape.AroundCaster, character.PositionX, character.PositionY, forcePvp).Count == 0) // #106
                    return Fail("Ninguém perto o bastante pra habilidade em área.");
            }
            else
            {
                if (monsterWorld.Get(character.MapId, spawnId) is not { } target) return Fail("Monstro não encontrado neste mapa.");
                if (!target.Alive) return Fail($"{target.Name} já foi derrotado — espere ele voltar.");
                if (!InReach(character, target, PlayerReach.Skill)) return Fail($"Chegue mais perto de {target.Name}.");
            }
        }

        var validation = await ValidateAndConsumeAsync(db, character, skillId, cancellationToken);
        if (!validation.Success)
        {
            return Fail(validation.ErrorMessage!);
        }

        SkillCatalog.Templates.TryGetValue(skillId, out var skillForTypeCheck);
        var shape = ClassicSkills.ShapeOf(skillId, skillForTypeCheck.Type);
        if (shape != SkillShape.Single)
        {
            // Decisão #84: em volta do alvo, em linha ou em leque — a direção é a do monstro escolhido.
            var aim = living ? monsterWorld.Get(character.MapId, spawnId) : null;
            var (aimX, aimY) = (aim?.X ?? character.PositionX, aim?.Y ?? character.PositionY);
            var onMonsters = await ApplyAoeToMonstersAsync(db, character, skillForTypeCheck, validation.SkillAttack, cancellationToken,
                shape, aimX, aimY, validation.CriticalBonus, validation.Gear);
            // Decisão #106: a área também acerta jogadores — inimigos no Chaos Castle e no cerco; no mundo aberto, só com Ctrl.
            var (playerHits, playerDetails) = await AoeOnPlayersAsync(db, character, skillForTypeCheck, validation.SkillAttack, shape, aimX, aimY, validation.Gear, forcePvp, cancellationToken);
            if (playerHits == 0) return onMonsters;
            var onPlayers = $"{skillForTypeCheck.Name} acertou {playerHits} jogador(es): {playerDetails}.";
            return onMonsters with { Success = true, Message = onMonsters.Success && onMonsters.DamageDealt > 0 ? $"{onMonsters.Message} {onPlayers}" : onPlayers };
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

        var maxHp = MonsterStatsCatalog.For(monster.Name, monster.Level).Hp; // #112
        var currentHp = living ? monsterWorld.Get(character.MapId, spawnId)?.Hp ?? 0 : spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp;
        }

        var skillAttack = validation.SkillAttack;
        if (skillId == DarkLordSkills.ElectricSpike) // decisão #82: mais forte com a party por perto e com o Comando
        {
            var near = monsterWorld.PartyEligible(characterId, parties.MembersOf(characterId)).Count(m => m.Id != characterId);
            skillAttack = (int)(skillAttack * DarkLordSkills.ElectricSpikeMultiplier(near, character.TotalCommand));
        }
        var damageBuff = activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamagePercent);
        if (damageBuff > 0)
        {
            skillAttack = CombatFormulas.ApplyPercentBonus(skillAttack, damageBuff);
        }
        skillAttack += (int)activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamageFlat); // decisão #84: Dano Maior da elfa

        var defense = ItemOptions.TargetDefense((CastleSiegeRules.IsStructure(character.MapId, monster.SpawnId) ? CastleSiegeRules.StructureDefense(monster.SpawnId) : MonsterStatsCatalog.For(monster.Name, monster.Level).Defense), validation.Gear, _random); // #93
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(skillAttack, defense, character.TotalAgility, _random, validation.CriticalBonus, validation.Gear.ExcellentChance); // #90/#91
        damage = ItemOptions.AfterHit(damage, wasCritical, wasExcellent, validation.Gear, _random); // #93
        damage = CombatFormulas.ApplyCriticalBonus(damage, wasCritical, activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.CriticalDamagePercent));
        damage = PvmHitDamage(character, validation.Gear, monster, damage); // decisão #109: pode errar (0 = "Errou")

        bool killed;
        if (living)
        {
            if (monsterWorld.Hit(character.MapId, spawnId, damage, characterId) is not { } hit)
                return Fail($"{monster.Name} já foi derrotado — espere ele voltar.");
            (currentHp, killed) = (hit.Hp, hit.Killed);
            if (!killed && damage > 0) ChillIfIce(character.MapId, spawnId, skillId, characterId); // #109: errou, não gela; #113: veneno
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

        if (killed && !CastleSiegeRules.IsStructure(character.MapId, monster.SpawnId)) // decisão #103: portão/estátua não dão nada
        {
            xpGained = CombatFormulas.MonsterXpReward(monster.Level, character.Level, _random); // #112
            zenGained = ItemOptions.ApplyZen(CombatFormulas.ZenDrop(monster.Level, _random), validation.Gear); // decisão #91
            RecoverOnKill(character, validation.Gear);

            character.Zen += zenGained;
            (xpGained, leveledUp) = await partyExperience.AwardAsync(db, character, xpGained, cancellationToken); // decisão #74

            if (DropOnGround(character, monster.Level, monster.Name) is { } drop)
            {
                droppedItemIsExcellent = drop.IsExcellent;
                droppedItemName = ItemCatalog.Templates[drop.TemplateId].Name;
            }

            await db.SaveChangesAsync(cancellationToken);
            if (!living) spawnRegistry.SetCurrentHp(character.MapId, spawnId, maxHp); // evento: respawn instantâneo
        }
        else if (!living)
        {
            spawnRegistry.SetCurrentHp(character.MapId, spawnId, currentHp);
        }

        // Desde a decisão #65 o monstro ataca sozinho (MonsterWorld) — não há mais revide "na hora".
        MonsterCounter? counter = null;


        var message = killed
            ? $"{skill.Name} derrotou {monster.Name}! +{xpGained} XP, +{zenGained} Zen." + (droppedItemName is not null ? $" Dropou: {droppedItemName}{(droppedItemIsExcellent ? " (Excelente!)" : "")}." : "")
            : $"{skill.Name} acertou {monster.Name} por {damage} de dano."
              + (counter is { PlayerDied: true } ? $" {monster.Name} revidou e você morreu — renasceu na cidade." : "");

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level,
            droppedItemName, droppedItemIsExcellent, counter);
    }

    /// <summary>
    /// Decisão #49 — habilidade de tipo AoE contra monstros: sem posição real de monstro no
    /// modelo atual (<see cref="MonsterTemplate"/> só tem SpawnId/Nome/Nível), então a "área"
    /// vira "todo o grupo de monstros do mapa atual" — consistente com a descrição do catálogo
    /// ("ataque em área, 'up' de grupo de monstros"). Mana/cooldown/AG já foram cobrados uma
    /// única vez em <see cref="ValidateAndConsumeAsync"/>, antes deste método ser chamado.
    /// </summary>
    private async Task<AttackResult> ApplyAoeToMonstersAsync(MuDbContext db, Character character, SkillTemplate skill, int skillAttack, CancellationToken cancellationToken,
        SkillShape shape = SkillShape.AroundCaster, float aimX = 0, float aimY = 0, double criticalBonus = 0, GearBonuses gear = default)
    {
        if (!MonsterCatalog.SpawnsByMap.TryGetValue(character.MapId, out var spawns) || spawns.Count == 0)
        {
            return Fail("Este mapa não tem monstros para atingir em área.");
        }

        var damageBuff = activeBuffRegistry.GetMagnitude(character.Id, BuffEffectType.DamagePercent);
        if (damageBuff > 0)
        {
            skillAttack = CombatFormulas.ApplyPercentBonus(skillAttack, damageBuff);
        }
        skillAttack += (int)activeBuffRegistry.GetMagnitude(character.Id, BuffEffectType.DamageFlat); // decisão #84: Dano Maior da elfa

        var totalDamage = 0;
        var anyCritical = false;
        var anyExcellent = false;
        var anyKilled = false;
        long totalXp = 0;
        long totalZen = 0;
        var leveledUp = false;
        string? firstDropName = null;
        var firstDropExcellent = false;
        var extraDrops = 0;
        var lastRemainingHp = 0;
        var lastMaxHp = 0;
        var hitDetails = new List<string>();

        var living = monsterWorld.Manages(character.MapId);
        var hitCount = 0;
        // Decisão #84: quem está dentro do formato do golpe (em volta, no alvo, em linha, em leque); o leque pega no máximo 3, os mais perto.
        var inShape = living
            ? monsterWorld.Monsters(character.MapId)
                .Where(v => v.Alive && ClassicSkills.InShape(shape, character.PositionX, character.PositionY, aimX, aimY, v.X, v.Y, PlayerReach.AreaRadius))
                .OrderBy(v => MonsterBrain.Distance(character.PositionX, character.PositionY, v.X, v.Y))
                .Take(shape == SkillShape.Cone ? ClassicSkills.TripleShotTargets : int.MaxValue)
                .Select(v => v.SpawnId).ToHashSet()
            : null;
        foreach (var monster in spawns)
        {
            // Decisão #65: com monstros vivos, a área é de verdade — só os vivos dentro do formato.
            if (inShape is not null && !inShape.Contains(monster.SpawnId))
                continue;
            hitCount++;

            var maxHp = MonsterStatsCatalog.For(monster.Name, monster.Level).Hp; // #112
            var currentHp = living ? monsterWorld.Get(character.MapId, monster.SpawnId)!.Value.Hp : spawnRegistry.GetCurrentHp(character.MapId, monster.SpawnId, maxHp);
            if (currentHp <= 0)
            {
                currentHp = maxHp;
            }

            var defense = ItemOptions.TargetDefense((CastleSiegeRules.IsStructure(character.MapId, monster.SpawnId) ? CastleSiegeRules.StructureDefense(monster.SpawnId) : MonsterStatsCatalog.For(monster.Name, monster.Level).Defense), gear, _random); // #93
            var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(skillAttack, defense, character.TotalAgility, _random, criticalBonus, gear.ExcellentChance); // #90/#91
            damage = ItemOptions.AfterHit(damage, wasCritical, wasExcellent, gear, _random); // #93
            damage = CombatFormulas.ApplyCriticalBonus(damage, wasCritical, activeBuffRegistry.GetMagnitude(character.Id, BuffEffectType.CriticalDamagePercent));
            damage = PvmHitDamage(character, gear, monster, damage); // decisão #109
            anyCritical |= wasCritical;
            anyExcellent |= wasExcellent;
            totalDamage += damage;

            bool killed;
            if (living)
            {
                var hit = monsterWorld.Hit(character.MapId, monster.SpawnId, damage, character.Id);
                (currentHp, killed) = hit is { } h ? (h.Hp, h.Killed) : (0, false);
                if (!killed && damage > 0) ChillIfIce(character.MapId, monster.SpawnId, skill.SkillId, character.Id);
            }
            else
            {
                currentHp -= damage;
                killed = currentHp <= 0;
            }
            lastMaxHp = maxHp;
            lastRemainingHp = Math.Max(0, currentHp);

            if (killed) anyKilled = true;
            if (killed && !CastleSiegeRules.IsStructure(character.MapId, monster.SpawnId)) // decisão #103
            {
                var zen = ItemOptions.ApplyZen(CombatFormulas.ZenDrop(monster.Level, _random), gear); // decisão #91
                RecoverOnKill(character, gear);
                var (xp, up) = await partyExperience.AwardAsync(db, character, CombatFormulas.MonsterXpReward(monster.Level, character.Level, _random), cancellationToken); // decisão #74
                totalXp += xp;
                totalZen += zen;
                character.Zen += zen;
                if (up) leveledUp = true;

                if (DropOnGround(character, monster.Level, monster.Name) is { } drop)
                {
                    if (firstDropName is null)
                    {
                        firstDropName = ItemCatalog.Templates[drop.TemplateId].Name;
                        firstDropExcellent = drop.IsExcellent;
                    }
                    else
                    {
                        extraDrops++;
                    }
                }

                if (!living) spawnRegistry.SetCurrentHp(character.MapId, monster.SpawnId, maxHp); // evento: respawn instantâneo
                hitDetails.Add($"{monster.Name} (derrotado, {damage})");
            }
            else
            {
                if (!living) spawnRegistry.SetCurrentHp(character.MapId, monster.SpawnId, currentHp);
                hitDetails.Add($"{monster.Name} ({damage})");
            }
        }

        if (anyKilled)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        var dropNote = firstDropName is not null
            ? $" Dropou: {firstDropName}{(firstDropExcellent ? " (Excelente!)" : "")}{(extraDrops > 0 ? $" (+{extraDrops} outro(s) item(ns))" : "")}."
            : "";

        var message = $"{skill.Name} acertou {hitCount} monstro(s) em área: {string.Join(", ", hitDetails)}. Total: {totalDamage} de dano." +
            (anyKilled ? $" +{totalXp} XP, +{totalZen} Zen." : "") + dropNote;

        return new AttackResult(
            true, message, totalDamage, anyCritical, anyExcellent, anyKilled,
            lastRemainingHp, lastMaxHp, totalXp, totalZen, leveledUp, character.Level,
            firstDropName, firstDropExcellent);
    }

    /// <summary>Decisão #94: habilidade de alvo único em outro jogador no mundo aberto (o dano é resolvido pelo <see cref="WorldPvpService"/>).</summary>
    private async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> UseSkillOnPlayerInWorldAsync(
        Guid characterId, int skillId, string targetName, CancellationToken cancellationToken)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return (false, "Habilidade desconhecida.", 0, false);
        if (skill.Type is SkillType.Buff || ClassicSkills.TargetsAlly(skillId) || ClassicSkills.HitsMany(skillId, skill.Type))
            return (false, $"{skill.Name} não se usa em outro jogador.", 0, false);
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var attacker = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetName, cancellationToken);
        if (attacker is null || target is null) return (false, "Personagem não encontrado.", 0, false);
        if (worldPvp.Problem(attacker, target, PlayerReach.Skill) is { } problem) return (false, problem, 0, false);
        var validation = await ValidateAndConsumeAsync(db, attacker, skillId, cancellationToken);
        if (!validation.Success) return (false, validation.ErrorMessage!, 0, false);
        var attack = validation.SkillAttack + (int)activeBuffRegistry.GetMagnitude(characterId, BuffEffectType.DamageFlat);
        var result = await worldPvp.HitAsync(db, attacker, target, attack, validation.Gear, skill.Name, cancellationToken);
        if (result.Success && result.DamageDealt > 0 && !result.TargetEliminated) ChillPlayerIfIce(target.Id, skillId); // decisão #106
        return result;
    }

    /// <summary>Decisão #106: Gelo deixa o jogador lento e a Flecha de Gelo congela — com o teto anti-trava de 1,5 s do PvP (#48).</summary>
    private void ChillPlayerIfIce(Guid targetId, int skillId)
    {
        if (skillId == ClassicSkills.Poison && monsterWorld.PoisonPlayer(targetId)) // decisão #113
            monsterWorld.EnqueueChat([targetId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", "Você foi envenenado!"));
        else if (skillId == ClassicSkills.Ice && !monsterWorld.PlayerResistsIce(targetId) && activeControlRegistry.TryApplyControl(targetId, ControlType.Slow, 0.5))
            monsterWorld.EnqueueChat([targetId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", "O Gelo te deixou lento!"));
        else if (skillId == ClassicSkills.IceArrow && activeControlRegistry.TryApplyControl(targetId, ControlType.Stun, 1))
            monsterWorld.EnqueueChat([targetId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", "A Flecha de Gelo te congelou!"));
    }

    /// <summary>Decisão #106: jogadores dentro do formato do golpe que podem apanhar (inimigos do evento, ou todos com Ctrl).</summary>
    private List<(Guid Id, string Name)> PlayersInShape(Character attacker, SkillShape shape, float aimX, float aimY, bool force) =>
        monsterWorld.PlayersNear(attacker.Id)
            .Where(p => !p.Dead && ClassicSkills.InShape(shape, attacker.PositionX, attacker.PositionY, aimX, aimY, p.X, p.Y, PlayerReach.AreaRadius))
            .Where(p => force || siege.Enemies(attacker.Id, p.CharacterId) == true || (chaosCastle.Fighting(attacker.Id) && chaosCastle.Fighting(p.CharacterId)))
            .OrderBy(p => MonsterBrain.Distance(attacker.PositionX, attacker.PositionY, p.X, p.Y))
            .Take(shape == SkillShape.Cone ? ClassicSkills.TripleShotTargets : int.MaxValue)
            .Select(p => (p.CharacterId, p.Name)).ToList();

    private async Task<(int Hits, string Details)> AoeOnPlayersAsync(MuDbContext db, Character attacker, SkillTemplate skill, int skillAttack,
        SkillShape shape, float aimX, float aimY, GearBonuses gear, bool force, CancellationToken cancellationToken)
    {
        var details = new List<string>();
        var attack = skillAttack + (int)activeBuffRegistry.GetMagnitude(attacker.Id, BuffEffectType.DamageFlat);
        foreach (var (id, _) in PlayersInShape(attacker, shape, aimX, aimY, force))
        {
            var target = await db.Characters.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (target is null || worldPvp.Problem(attacker, target, float.MaxValue) is not null) continue; // cidade, party, aliança, evento sem PvP
            var result = await worldPvp.HitAsync(db, attacker, target, attack, gear, skill.Name, cancellationToken);
            if (!result.Success) continue;
            details.Add(result.TargetEliminated ? $"{target.Name} (derrotado)" : result.DamageDealt > 0 ? $"{target.Name} ({result.DamageDealt})" : $"{target.Name} (esquivou)");
            if (result.DamageDealt > 0 && !result.TargetEliminated) ChillPlayerIfIce(target.Id, skill.SkillId);
        }
        return (details.Count, string.Join(", ", details));
    }

    /// <summary>Habilidade num jogador: o PvP do mundo (decisões #94/#106). Decisão #111: o caminho antigo das arenas saiu.</summary>
    public Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> UseSkillOnPlayerAsync(
        Guid characterId, int skillId, string targetCharacterName, CancellationToken cancellationToken) =>
        UseSkillOnPlayerInWorldAsync(characterId, skillId, targetCharacterName, cancellationToken);

    /// <summary>Decisão #47 — habilidade de tipo Buff: sem alvo, afeta o próprio e, quando de grupo, aliados.</summary>
    public async Task<(bool Success, string Message)> UseBuffSkillAsync(Guid characterId, int skillId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.");
        }

        if (skillId == DarkLordSkills.Summon)
        {
            return await SummonPartyAsync(db, character, cancellationToken);
        }

        if (ClassicSkills.TargetsAlly(skillId))
        {
            return await UseAllySkillAsync(characterId, skillId, "", cancellationToken); // sem alvo: nela mesma
        }

        if (skillId == SummonRules.SummonSkill)
        {
            return await SummonAsync(db, character, cancellationToken); // decisão #86
        }

        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill) || skill.Type != SkillType.Buff)
        {
            return (false, "Essa habilidade não é um Buff.");
        }

        if (!BuffEffectCatalog.Definitions.TryGetValue(skillId, out var effect))
        {
            return (false, "Esse Buff ainda não tem efeito configurado.");
        }

        var validation = await ValidateAndConsumeAsync(db, character, skillId, cancellationToken);
        if (!validation.Success)
        {
            return (false, validation.ErrorMessage!);
        }

        var targetIds = new List<Guid> { characterId };

        // Decisões #82/#111: buff de grupo vale pra party por perto.
        if (effect.IsGroupScope)
        {
            foreach (var (memberId, _) in monsterWorld.PartyEligible(characterId, parties.MembersOf(characterId)))
                if (memberId != characterId) targetIds.Add(memberId);
        }

        // Decisão #111: recupera o SD/HP de verdade (antes só funcionava dentro das arenas antigas de evento).
        if (effect.IsInstantShieldRestore || effect.IsInstantHeal)
        {
            foreach (var targetId in targetIds)
            {
                var targetCharacter = targetId == characterId ? character : await db.Characters.FirstOrDefaultAsync(c => c.Id == targetId, cancellationToken);
                if (targetCharacter is null) continue;
                var equipped = await db.Items.Where(i => i.CharacterId == targetId && i.EquippedSlot != null).ToListAsync(cancellationToken);
                var gear = PlayerGear.Of(equipped);
                if (effect.IsInstantShieldRestore && shield is not null)
                {
                    var maxSd = PlayerGear.MaxSd(targetCharacter, gear, InventoryRules.EquippedArmorDefense(equipped));
                    shield.Restore(targetId, maxSd, (int)(maxSd * effect.Magnitude));
                }
                else if (effect.IsInstantHeal)
                {
                    var maxHp = PlayerGear.MaxHp(targetCharacter, gear, activeBuffRegistry);
                    health.Heal(targetId, maxHp, (int)(maxHp * effect.Magnitude));
                }
            }
            return (true, $"{skill.Name} aplicado em {targetIds.Count} personagem(ns).");
        }

        // Efeitos com duração (decisão #47): aplica/renova no ActiveBuffRegistry, sem empilhar
        // (reaplicar o mesmo skillId só renova a duração — ver ActiveBuffRegistry.Apply).
        // Decisão #82: o Dano Crítico do Dark Lord fica mais forte e dura mais com o Comando (e a Energia).
        // Decisão #84: a Barreira de Alma segura mais com Agilidade/Energia e dura mais com Energia.
        var magnitude = skillId switch
        {
            DarkLordSkills.CriticalDamage => DarkLordSkills.CriticalDamageBonus(character.TotalCommand, character.TotalEnergy),
            ClassicSkills.SoulBarrier => ClassicSkills.SoulBarrierReduction(character.TotalEnergy, character.TotalAgility),
            ClassicSkills.GreaterFortitude => ClassicSkills.GreaterFortitudeBonus(character.TotalVitality, character.TotalEnergy), // decisão #85
            _ => effect.Magnitude,
        };
        var duration = skillId switch
        {
            DarkLordSkills.CriticalDamage => DarkLordSkills.CriticalDamageSeconds(character.TotalCommand),
            ClassicSkills.SoulBarrier => ClassicSkills.SoulBarrierSeconds(character.TotalEnergy),
            ClassicSkills.GreaterFortitude => ClassicSkills.GreaterFortitudeSeconds(character.TotalEnergy),
            _ => effect.DurationSeconds,
        };
        foreach (var targetId in targetIds)
        {
            activeBuffRegistry.Apply(targetId, skillId, effect.EffectType, magnitude, duration);
        }

        return (true, $"{skill.Name} ativado em {targetIds.Count} personagem(ns) por {duration}s.");
    }

    /// <summary>
    /// Decisão #86 — "Invocar" da elfa: chama a invocação mais forte que ela aprendeu e tem Energia pra usar, pagando o
    /// MP dela (o do original). Só nos mapas com monstros vivos; troca a que já estava.
    /// </summary>
    private async Task<(bool Success, string Message)> SummonAsync(MuDbContext db, Character character, CancellationToken cancellationToken)
    {
        if (!monsterWorld.Manages(character.MapId)) return (false, "Não dá pra invocar aqui.");
        if (SummonRules.Best(character.LearnedSkills, character.TotalEnergy) is not { } kind)
            return (false, "Você ainda não sabe nenhuma invocação (ou falta Energia). Compre um orbe com a Elf Lala, em Noria.");
        var maxMana = PlayerGear.MaxMp(character, await PlayerGear.LoadAsync(db, character.Id, cancellationToken)); // decisão #91
        var current = manaRegistry.GetCurrentMana(character.Id, maxMana);
        if (current < kind.Mana) return (false, $"Mana insuficiente pra invocar {kind.Name} ({current}/{kind.Mana}).");

        var validation = await ValidateAndConsumeAsync(db, character, SummonRules.SummonSkill, cancellationToken);
        if (!validation.Success) return (false, validation.ErrorMessage!);
        manaRegistry.TryConsume(character.Id, maxMana, kind.Mana);
        if (monsterWorld.Summon(character.Id, kind) is { } problem) return (false, problem);
        return (true, $"Você invocou {kind.Name} (nível {kind.Level}).");
    }

    /// <summary>Decisão #84: Gelo deixa o monstro lento; Flecha de Gelo o congela.</summary>
    private void ChillIfIce(int mapId, int spawnId, int skillId, Guid attacker = default)
    {
        // Decisão #113: o Veneno envenena; o gelo respeita a resistência do monstro (chance 1/(resistência + 1), como no original).
        if (skillId == ClassicSkills.Poison) { monsterWorld.Poison(mapId, spawnId, attacker); return; }
        if (skillId is not (ClassicSkills.Ice or ClassicSkills.IceArrow) || monsterWorld.ResistsIce(mapId, spawnId)) return;
        if (skillId == ClassicSkills.Ice) monsterWorld.Chill(mapId, spawnId, ClassicSkills.IceSlowSeconds, freeze: false);
        else monsterWorld.Chill(mapId, spawnId, ClassicSkills.IceArrowFreezeSeconds, freeze: true);
    }

    /// <summary>
    /// Decisão #84 — Cura, Defesa Maior e Dano Maior da elfa: num jogador perto (pelo nome) ou nela mesma
    /// (nome vazio). A força vem da Energia da elfa; quem recebe é avisado no chat.
    /// </summary>
    public async Task<(bool Success, string Message)> UseAllySkillAsync(Guid characterId, int skillId, string targetName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var caster = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (caster is null) return (false, "Personagem não encontrado.");
        if (!ClassicSkills.TargetsAlly(skillId) || !SkillCatalog.Templates.TryGetValue(skillId, out var skill))
            return (false, "Essa habilidade não se usa em outro jogador.");

        var target = caster;
        if (!string.IsNullOrWhiteSpace(targetName) && !string.Equals(targetName, caster.Name, StringComparison.OrdinalIgnoreCase))
        {
            target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetName, cancellationToken);
            if (target is null || !monsterWorld.IsOnline(target.Id)) return (false, $"{targetName} não está conectado.");
            if (target.MapId != caster.MapId || MonsterBrain.Distance(caster.PositionX, caster.PositionY, target.PositionX, target.PositionY) > ClassicSkills.AllyRange)
                return (false, $"Chegue mais perto de {target.Name}.");
        }

        var validation = await ValidateAndConsumeAsync(db, caster, skillId, cancellationToken);
        if (!validation.Success) return (false, validation.ErrorMessage!);

        string effectText;
        if (skillId == ClassicSkills.Heal)
        {
            var maxHp = PlayerGear.MaxHp(target, await PlayerGear.LoadAsync(db, target.Id, cancellationToken), activeBuffRegistry); // #85/#91
            var amount = ClassicSkills.HealAmount(caster.TotalEnergy);
            health.Heal(target.Id, maxHp, amount);
            effectText = $"+{amount} de HP";
        }
        else
        {
            var defense = skillId == ClassicSkills.GreaterDefense;
            var bonus = defense ? ClassicSkills.GreaterDefenseBonus(caster.TotalEnergy) : ClassicSkills.GreaterDamageBonus(caster.TotalEnergy);
            activeBuffRegistry.Apply(target.Id, skillId, defense ? BuffEffectType.DefenseFlat : BuffEffectType.DamageFlat, bonus, ClassicSkills.ElfBuffSeconds);
            effectText = $"+{bonus} de {(defense ? "defesa" : "dano")} por {ClassicSkills.ElfBuffSeconds}s";
        }

        if (target.Id != caster.Id)
            monsterWorld.EnqueueChat([target.Id], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"{caster.Name} usou {skill.Name} em você ({effectText})."));
        return (true, target.Id == caster.Id ? $"{skill.Name}: {effectText}." : $"{skill.Name} em {target.Name}: {effectText}.");
    }

    /// <summary>
    /// Decisão #84 — Teleporte do mago: vai na hora pro ponto escolhido, até 6 m (o cliente manda um ponto
    /// do chão andável). Só nos mapas normais.
    /// </summary>
    public async Task<(bool Success, string Message, int X, int Y)> TeleportAsync(Guid characterId, int skillId, int x, int y, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", 0, 0);
        if (skillId != ClassicSkills.Teleport) return (false, "Essa habilidade não é o Teleporte.", character.PositionX, character.PositionY);
        if (!MapCatalog.Names.ContainsKey(character.MapId)) return (false, "Não dá pra se teleportar aqui.", character.PositionX, character.PositionY);
        var (toX, toY) = (Math.Clamp(x, 0, MapCatalog.PlaceholderMapSize - 1), Math.Clamp(y, 0, MapCatalog.PlaceholderMapSize - 1));
        if (ClassicSkills.TeleportProblem(character.PositionX, character.PositionY, toX, toY) is { } problem)
            return (false, problem, character.PositionX, character.PositionY);

        var validation = await ValidateAndConsumeAsync(db, character, skillId, cancellationToken);
        if (!validation.Success) return (false, validation.ErrorMessage!, character.PositionX, character.PositionY);

        (character.PositionX, character.PositionY) = (toX, toY);
        await db.SaveChangesAsync(cancellationToken);
        monsterWorld.UpdatePresence(character.Id, character.MapId, toX, toY);
        return (true, "Teleporte!", toX, toY);
    }

    /// <summary>
    /// Decisão #82 — "Convocar" do Dark Lord: traz os membros da party (online, fora de evento) pra perto
    /// dele, em qualquer mapa normal. Cobra MP/cooldown como as outras habilidades.
    /// </summary>
    private async Task<(bool Success, string Message)> SummonPartyAsync(MuDbContext db, Character caster, CancellationToken cancellationToken)
    {
        if (!MapCatalog.Names.ContainsKey(caster.MapId)) return (false, "Não dá pra convocar dentro de um evento.");
        var members = parties.MembersOf(caster.Id).Where(id => id != caster.Id && monsterWorld.IsOnline(id)).ToList();
        if (members.Count == 0) return (false, "Ninguém da sua party pode ser convocado agora.");
        var validation = await ValidateAndConsumeAsync(db, caster, DarkLordSkills.Summon, cancellationToken);
        if (!validation.Success) return (false, validation.ErrorMessage!);

        var summoned = await db.Characters.Where(c => members.Contains(c.Id)).ToListAsync(cancellationToken);
        var i = 0;
        foreach (var member in summoned)
        {
            var (x, y) = (caster.PositionX + (i % 3 - 1) * 8, caster.PositionY + 8 + i / 3 * 8);
            (member.MapId, member.PositionX, member.PositionY) = (caster.MapId, x, y);
            monsterWorld.Teleport(member.Id, caster.MapId, x, y);
            i++;
        }
        await db.SaveChangesAsync(cancellationToken);
        monsterWorld.EnqueueChat(summoned.Select(m => m.Id), new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"{caster.Name} convocou você."));
        return (true, $"Convocou {summoned.Count} {(summoned.Count == 1 ? "membro" : "membros")} da party.");
    }

    private static AttackResult Fail(string message) =>
        new(false, message, 0, false, false, false, 0, 0, 0, 0, false, 0);
}
