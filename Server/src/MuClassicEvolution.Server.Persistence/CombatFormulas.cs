namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Fórmulas aprovadas em Documentation/CHARACTER_SYSTEMS.md (decisão #23), WORLD_CONTENT.md
/// (decisão #24) e COMBAT_AND_ITEMS.md (decisão #25). Design próprio do projeto, não dados
/// históricos verificados do MU original.
/// </summary>
public static class CombatFormulas
{
    /// <summary>
    /// Decisão #112: XP total pra chegar ao nível, como no original (OpenMU): 10 × (L + 8) × (L − 1)²; do 256 em diante soma
    /// 1000 × (L − 247) × (L − 256)².
    /// </summary>
    public static long TotalExperience(int level)
    {
        if (level <= 1) return 0;
        long l = level;
        var total = 10 * (l + 8) * (l - 1) * (l - 1);
        if (l >= 256) total += 1000 * (l - 247) * (l - 256) * (l - 256);
        return total;
    }

    /// <summary>XP pra passar do nível L pro L+1 (o jogo guarda a XP dentro do nível): a diferença entre os totais do original.</summary>
    public static long ExpNeeded(int level) => TotalExperience(level + 1) - TotalExperience(level);

    /// <summary>Decisão #112: taxa de XP do servidor (1× = o original; o servidor pode mudar em "Game:ExperienceRate").</summary>
    public static double ExperienceRate { get; set; } = 1.0;

    /// <summary>HP de um monstro do nível informado (WORLD_CONTENT.md).</summary>
    public static int MonsterHp(int level) => 50 + level * 15;

    /// <summary>HP máximo de um personagem (decisão #23; por classe desde a #83 — ver <see cref="ClassFormulas"/>).</summary>
    public static int CharacterMaxHp(CharacterClass characterClass, int level, int vitality) => ClassFormulas.MaxHp(characterClass, level, vitality);

    /// <summary>
    /// MP máximo de um personagem (CHARACTER_SYSTEMS.md §4, decisão #23) — aprovado desde então,
    /// mas só precisou de implementação agora que habilidades existem (Etapa 4e, decisão #45).
    /// </summary>
    public static int MP(CharacterClass characterClass, int level, int energy) => ClassFormulas.MaxMp(characterClass, level, energy);

    /// <summary>Defesa física de um personagem — a parte da Agilidade (por classe, decisão #83) + defesa dos itens equipados.</summary>
    public static int CharacterPhysicalDefense(CharacterClass characterClass, int agility, int equippedArmorDefense) =>
        ClassFormulas.AgilityDefense(characterClass, agility) + equippedArmorDefense;

    /// <summary>
    /// Defesa de um monstro — não coberta explicitamente por WORLD_CONTENT.md; proposta
    /// complementar simples para permitir o cálculo de dano (COMBAT_AND_ITEMS.md).
    /// </summary>
    public static int MonsterDefense(int level) => level * 2;

    /// <summary>
    /// Decisão #112: XP de um monstro, como no original (OpenMU): (nível + 25) × nível / 3; se quem matou está mais de 10 níveis
    /// acima, × (nível + 10) / nível de quem matou; do 65 em diante, + (nível − 64) × (nível / 4); tudo × 1,25 × a taxa.
    /// </summary>
    public static double BaseMonsterExperience(int monsterLevel, int killerLevel)
    {
        double target = monsterLevel;
        var xp = (target + 25) * target / 3.0;
        if (killerLevel > monsterLevel + 10) xp *= (target + 10) / killerLevel;
        if (monsterLevel >= 65) xp += (target - 64) * (monsterLevel / 4);
        return Math.Max(xp, 0) * 1.25 * ExperienceRate;
    }

    /// <summary>XP do abate, com o sorteio de 80% a 120% do original.</summary>
    public static long MonsterXpReward(int monsterLevel, int killerLevel, Random random)
    {
        var xp = BaseMonsterExperience(monsterLevel, killerLevel);
        var (min, max) = ((long)(xp * 0.8), (long)(xp * 1.2));
        return min < max ? min + (long)(random.NextDouble() * (max - min)) : (long)xp;
    }

    /// <summary>Zen dropado ao abater um monstro do nível informado, ±20% (WORLD_CONTENT.md).</summary>
    public static long ZenDrop(int level, Random random)
    {
        var baseZen = level * 50;
        var variance = baseZen * 0.2;
        return (long)(baseZen + random.NextDouble() * variance * 2 - variance);
    }

    /// <summary>Ataque físico — placeholder de dano de arma, já que não há itens/equipamentos ainda (COMBAT_AND_ITEMS.md).</summary>
    public const int PlaceholderWeaponDamage = 10;

    /// <summary>Ataque físico: a parte dos atributos (por classe, decisão #83 — a elfa com arco usa Agilidade) + a arma.</summary>
    public static int PhysicalAttack(CharacterClass characterClass, int strength, int agility, int energy, int weaponDamage = PlaceholderWeaponDamage, bool withBow = false) =>
        ClassFormulas.AttributeAttack(characterClass, strength, agility, energy, withBow) + weaponDamage;

    /// <summary>Ataque mágico (COMBAT_AND_ITEMS.md §1) — usado pelas habilidades das classes mágicas (Etapa 4e).</summary>
    public static int MagicAttack(CharacterClass characterClass, int energy, int skillDamage = PlaceholderWeaponDamage) =>
        ClassFormulas.AttributeMagic(characterClass, energy) + skillDamage;

    public static double CriticalChance(int agility) => Math.Min(0.30, agility / 500.0);

    public const double ExcellentChance = 0.10;
    public const double ExcellentDamageBonus = 0.30;

    /// <summary>
    /// Taxa de esquiva base de um personagem (decisão #51) — mesma escala/teto de
    /// <see cref="CriticalChance"/> (0-30% por AGI), só para PvP (monstro não tem conceito de
    /// esquiva no modelo atual — <see cref="MonsterTemplate"/> não tem AGI). Resolve a pendência
    /// dos Buffs de acerto/esquiva (decisão #47) sem precisar de uma fórmula nova: "Mira
    /// Calibrada" (Gun Crusher) reduz essa chance para quem ataca o alvo, "Máscara da Ilusão"
    /// (Illusion Knight) aumenta.
    /// </summary>
    public static double BaseEvasionChance(CharacterClass targetClass, int targetAgility) =>
        Math.Min(0.30, ClassFormulas.EvasionAgility(targetClass, targetAgility) / 500.0);

    /// <summary>
    /// Decide se um ataque em PvP errou completamente (decisão #51). <paramref name="evasionBuff"/>
    /// é a magnitude de "Máscara da Ilusão" ativa no alvo (<see cref="BuffEffectType.EvasionPercent"/>,
    /// soma à esquiva); <paramref name="accuracyBuff"/> é a magnitude de "Mira Calibrada" ativa em
    /// quem ataca (<see cref="BuffEffectType.AccuracyPercent"/>, subtrai da esquiva do
    /// alvo). O resultado final é limitado a 0-75% para nunca garantir erro total.
    /// </summary>
    /// <remarks>Decisão #109: agora é a taxa de ataque PvP de quem bate contra a taxa de defesa PvP do alvo (como no original).
    /// A esquiva (Máscara da Ilusão, opção Excelente) aumenta a taxa de defesa; a precisão (Mira Calibrada) a de ataque;
    /// <paramref name="flatAttackRate"/> é a "taxa de ataque +N" dos sets Ancient.</remarks>
    public static bool RollsMiss(CharacterClass attackerClass, int attackerLevel, int attackerAgility,
        CharacterClass targetClass, int targetLevel, int targetAgility, double evasionBuff, double accuracyBuff, Random random, int flatAttackRate = 0)
    {
        var attackRate = ClassFormulas.AttackRatePvp(attackerClass, attackerLevel, attackerAgility) * (1 + accuracyBuff) + flatAttackRate;
        var defenseRate = ClassFormulas.DefenseRatePvp(targetClass, targetLevel, targetAgility) * (1 + evasionBuff);
        return random.NextDouble() < 1 - ClassFormulas.HitChance(attackRate, defenseRate); // sorteio baixo = erra (como a esquiva de antes)
    }

    /// <summary>Decisão #109: golpe de personagem em monstro — acertou? E o fator de dano (30% se a defesa do monstro passa do ataque).</summary>
    public static (bool Hit, double DamageFactor) RollPvmHit(CharacterClass c, int level, int strength, int agility, int command, int monsterDefenseRate,
        double accuracyBuff, int flatAttackRate, Random random) // #112: a taxa de defesa vem da ficha do monstro
    {
        var attackRate = ClassFormulas.AttackRatePvm(c, level, strength, agility, command) * (1 + accuracyBuff) + flatAttackRate;
        double defenseRate = monsterDefenseRate;
        var hit = random.NextDouble() >= 1 - ClassFormulas.HitChance(attackRate, defenseRate);
        return (hit, defenseRate > attackRate ? ClassFormulas.OverratedDamageFactor : 1);
    }

    /// <summary>Decisão #109: golpe de monstro em personagem (taxa de ataque do monstro contra a taxa de defesa do personagem).</summary>
    public static (bool Hit, double DamageFactor) RollMonsterHit(int monsterLevel, CharacterClass targetClass, int targetAgility, double evasionBonus, Random random) =>
        RollMonsterHitByRate(ClassFormulas.MonsterAttackRate(monsterLevel), targetClass, targetAgility, evasionBonus, random);

    /// <summary>Decisão #112: com a taxa de ataque da ficha do monstro.</summary>
    public static (bool Hit, double DamageFactor) RollMonsterHitByRate(int monsterAttackRate, CharacterClass targetClass, int targetAgility, double evasionBonus, Random random)
    {
        double attackRate = monsterAttackRate;
        var defenseRate = ClassFormulas.DefenseRatePvm(targetClass, targetAgility) * (1 + evasionBonus);
        var hit = random.NextDouble() >= 1 - ClassFormulas.HitChance(attackRate, defenseRate);
        return (hit, defenseRate > attackRate ? ClassFormulas.OverratedDamageFactor : 1);
    }

    /// <summary>
    /// Dano final de um ataque, já aplicando crítico (baseado em AGI) e excelente (independentes
    /// entre si). Decisão #41 (revisão da #25, Opção B): o multiplicador aleatório final de
    /// 0,8-1,2× foi removido — a variância do golpe agora vem só do sorteio MinDamage-MaxDamage
    /// da arma (<see cref="ItemCatalog.EffectiveDamage"/>), que não escala com builds extremos de
    /// atributo como o multiplicador antigo escalava.
    /// </summary>
    /// <summary>Buff "Aumentar Dano Crítico" do Dark Lord (decisão #82): golpe crítico ganha a % do buff.</summary>
    public static int ApplyCriticalBonus(int damage, bool wasCritical, double criticalDamageBonus) =>
        wasCritical && criticalDamageBonus > 0 ? (int)(damage * (1 + criticalDamageBonus)) : damage;

    /// <param name="excellentChance">Decisão #91: como no original, dano Excelente só sai da opção "chance de dano Excelente +10%" da arma.</param>
    public static (int Damage, bool WasCritical, bool WasExcellent) ComputeDamage(int attack, int defense, int attackerAgility, Random random, double criticalBonus = 0,
        double excellentChance = 0)
    {
        double baseDamage = Math.Max(1, attack - defense);

        var wasCritical = random.NextDouble() < CriticalChance(attackerAgility) + criticalBonus; // decisão #90: + Sorte dos itens
        if (wasCritical)
            baseDamage *= 2;

        var wasExcellent = random.NextDouble() < excellentChance;
        if (wasExcellent)
            baseDamage *= 1 + ExcellentDamageBonus;

        return ((int)Math.Max(1, baseDamage), wasCritical, wasExcellent);
    }

    /// <summary>
    /// Cooldown mínimo entre ataques do mesmo personagem, em ms (decisão #34,
    /// CLASSES_MODERNAS_LVL400.md §4) — piso de 300ms evita que AGI alta vire ataque sem limite.
    /// </summary>
    public static int AttackCooldownMs(CharacterClass characterClass, int agility) =>
        Math.Max(300, 1000 - (int)(ClassFormulas.SpeedAgility(characterClass, agility) * 1.5));

    /// <summary>Shield Defense máximo, a partir da defesa de Asas + Escudo equipados (decisão #34, §3).</summary>
    public static int MaxShieldDefense(int wingDefense, int shieldDefense) => (wingDefense + shieldDefense) * 8;

    /// <summary>
    /// Aplica dano ao Shield Defense antes do HP (decisão #34, §3). Retorna o dano que resta
    /// para o HP e o Shield Defense atualizado — sem usar <c>ref</c> em propriedade, que o C#
    /// não permite diretamente.
    /// </summary>
    public static (int RemainingDamage, int NewShieldDefense) ApplyDamageWithShieldDefense(int incomingDamage, int currentShieldDefense)
    {
        var absorbed = Math.Min(incomingDamage, Math.Max(0, currentShieldDefense));
        return (incomingDamage - absorbed, currentShieldDefense - absorbed);
    }

    /// <summary>
    /// Teto de dano por golpe em PvP (decisão #37/#39, SKILLS_CLASSES_MODERNAS_LVL400.md §2) —
    /// nenhum golpe único (normal ou de habilidade) pode remover mais de 40% do HP MÁXIMO do
    /// alvo. Aplicado depois do Shield Defense, só em PvP (Chaos Castle/Castle Siege).
    /// </summary>
    public const double PvpMaxDamagePerHitFraction = 0.40;

    public static int ApplyPvpDamageCap(int damageAfterShieldDefense, int targetMaxHp) =>
        Math.Min(damageAfterShieldDefense, (int)(targetMaxHp * PvpMaxDamagePerHitFraction));

    /// <summary>
    /// Cooldown de uma habilidade (Etapa 4c, decisão #44, SKILLS_CLASSES_MODERNAS_LVL400.md §2) —
    /// mesmo piso de 50% de redução do cooldown normal de ataque, aplicado ao cooldown base do
    /// tier da habilidade (<see cref="SkillTemplate.CooldownBaseMs"/>).
    /// </summary>
    public static int SkillCooldownMs(int baseCooldownMs, int agility) =>
        (int)(baseCooldownMs * Math.Max(0.5, 1 - agility / 100.0));

    /// <summary>
    /// Ability Gauge (Etapa 4d, decisão #37/#44) — não depende de atributo, só de nível. Ganho
    /// só em combate (não regenera parado); gasto só pelas habilidades Avançado/Assinatura.
    /// </summary>

    // --- Personagem vivo (decisão #64, Era 3) -------------------------------------------------

    /// <summary>Ataque de um monstro do nível informado — quando ele revida. Menos a defesa do personagem (mínimo 1).</summary>
    public static int MonsterAttack(int level) => 30 + level * 6;

    /// <summary>Um monstro revida no máximo uma vez a cada 1,6 s por personagem.</summary>
    public const int MonsterAttackCooldownMs = 1600;

    /// <summary>Decisão #112: dano do monstro pela ficha — sorteio entre o mínimo e o máximo, menos a defesa (mínimo 1).</summary>
    public static int MonsterDamage(MonsterStats stats, int characterDefense, Random random) =>
        Math.Max(1, random.Next(stats.MinDamage, stats.MaxDamage + 1) - characterDefense);

    /// <summary>Dano do revide de um monstro, já descontada a defesa (mínimo 1 — sempre arranha).</summary>
    public static int MonsterDamage(int monsterLevel, int characterDefense) => Math.Max(1, MonsterAttack(monsterLevel) - characterDefense);

    /// <summary>HP regenera 1% do máximo por segundo, mas só depois de 5 s sem levar dano.</summary>
    public const double HpRegenFractionPerSecond = 0.01;
    public static readonly TimeSpan HpRegenDelayAfterDamage = TimeSpan.FromSeconds(5);

    /// <summary>MP regenera 2% do máximo por segundo, sempre (resolve a pendência da decisão #42).</summary>
    public const double MpRegenFractionPerSecond = 0.02;


    /// <summary>Aplica um bônus percentual (Buffs de dano/defesa, decisão #47) — ex.: +30% = fator 0,30.</summary>
    public static int ApplyPercentBonus(int baseValue, double percent) => (int)(baseValue * (1 + percent));

    /// <summary>Reduz um valor por um percentual (ex.: cooldown reduzido pela Fúria de Combate, decisão #47), sem passar de 0.</summary>
    public static int ReduceByPercent(int baseValue, double percent) => (int)(baseValue * Math.Max(0, 1 - percent));
}
