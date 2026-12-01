namespace MuClassicEvolution.Server.Gameplay.Tests;

public class CombatFormulasTests
{
    [Theory]
    [InlineData(1, 1_500)]
    [InlineData(100, 5_100_000)]
    [InlineData(400, 80_400_000)]
    public void ExpNeeded_MatchesApprovedCurve(int level, long expected) =>
        Assert.Equal(expected, CombatFormulas.ExpNeeded(level));

    [Fact]
    public void CharacterMaxHpAndMp_MatchApprovedFormulas()
    {
        // Decisão #83: o DK continua com o HP de antes; as classes modernas, com HP e MP de antes.
        Assert.Equal(100 + 25 * 3 + 10 * 2, CombatFormulas.CharacterMaxHp(CharacterClass.DarkKnight, level: 10, vitality: 25));
        Assert.Equal(100 + 25 * 3 + 10 * 2, CombatFormulas.CharacterMaxHp(CharacterClass.GrowLancer, level: 10, vitality: 25));
        Assert.Equal(50 + 30 * 3 + 10, CombatFormulas.MP(CharacterClass.GrowLancer, level: 10, energy: 30));
    }

    [Fact]
    public void Attacks_MatchApprovedFormulas()
    {
        Assert.Equal(28 * 2 + 15, CombatFormulas.PhysicalAttack(CharacterClass.DarkKnight, 28, 20, 10, 15));
        Assert.Equal(30 * 3 + 15, CombatFormulas.MagicAttack(CharacterClass.RuneMage, 30, 15));
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(100, 0.2)]
    [InlineData(150, 0.30)]
    [InlineData(2000, 0.30)]
    public void CriticalChance_IsCappedAt30Percent(int agility, double expected) =>
        Assert.Equal(expected, CombatFormulas.CriticalChance(agility), precision: 10);

    [Fact]
    public void ComputeDamage_NeverGoesBelowOne()
    {
        var (damage, _, _) = CombatFormulas.ComputeDamage(attack: 5, defense: 500, attackerAgility: 0, new FixedRandom(0.99));
        Assert.Equal(1, damage);
    }

    [Fact]
    public void ComputeDamage_WithoutCritOrExcellent_IsAttackMinusDefense()
    {
        var (damage, crit, excellent) = CombatFormulas.ComputeDamage(400, 100, attackerAgility: 0, new FixedRandom(0.99));
        Assert.Equal(300, damage);
        Assert.False(crit);
        Assert.False(excellent);
    }

    [Fact]
    public void ComputeDamage_CritAndExcellentStack()
    {
        // NextDouble = 0 → passa em qualquer chance > 0: crítico (x2) e excelente (+30%).
        // Decisão #91: o dano Excelente só vem da opção da arma (chance passada por quem chama).
        var (damage, crit, excellent) = CombatFormulas.ComputeDamage(400, 100, attackerAgility: 100, new FixedRandom(0.0), excellentChance: 0.1);
        Assert.True(crit);
        Assert.True(excellent);
        Assert.Equal((int)(300 * 2 * 1.3), damage);
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(200, 700)]
    [InlineData(10_000, 300)]
    public void AttackCooldown_HasFloorOf300ms(int agility, int expected) =>
        Assert.Equal(expected, CombatFormulas.AttackCooldownMs(CharacterClass.DarkKnight, agility));

    [Theory]
    [InlineData(10_000, 0, 10_000)]
    [InlineData(10_000, 30, 7_000)]
    [InlineData(10_000, 5_000, 5_000)]
    public void SkillCooldown_NeverDropsBelowHalf(int baseMs, int agility, int expected) =>
        Assert.Equal(expected, CombatFormulas.SkillCooldownMs(baseMs, agility));

    [Fact]
    public void ShieldDefense_AbsorbsBeforeHp()
    {
        Assert.Equal((0, 50), CombatFormulas.ApplyDamageWithShieldDefense(incomingDamage: 100, currentShieldDefense: 150));
        Assert.Equal((60, 0), CombatFormulas.ApplyDamageWithShieldDefense(incomingDamage: 200, currentShieldDefense: 140));
        Assert.Equal((200, 0), CombatFormulas.ApplyDamageWithShieldDefense(incomingDamage: 200, currentShieldDefense: 0));
    }

    [Fact]
    public void MaxShieldDefense_IsEightTimesWingsPlusShield() =>
        Assert.Equal((10 + 8) * 8, CombatFormulas.MaxShieldDefense(10, 8));

    [Fact]
    public void PvpDamageCap_NeverExceeds40PercentOfMaxHp()
    {
        // Valores reais medidos nos testes ao vivo das decisões #46-#49: HP máximo 645 → teto 258.
        Assert.Equal(258, CombatFormulas.ApplyPvpDamageCap(damageAfterShieldDefense: 5_000, targetMaxHp: 645));
        Assert.Equal(100, CombatFormulas.ApplyPvpDamageCap(damageAfterShieldDefense: 100, targetMaxHp: 645));
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(400, 0.30)]
    public void BaseEvasion_IsCappedAt30Percent(int agility, double expected) =>
        Assert.Equal(expected, CombatFormulas.BaseEvasionChance(CharacterClass.DarkKnight, agility), precision: 10);

    [Fact]
    public void RollsMiss_IsClampedBetween0And75Percent()
    {
        // Esquiva enorme (base 30% + buff 100%) ainda fica em 75% — um sorteio de 0,80 nunca erra.
        Assert.False(CombatFormulas.RollsMiss(CharacterClass.DarkKnight, targetAgility: 400, evasionBuff: 1.0, accuracyBuff: 0, new FixedRandom(0.80)));
        Assert.True(CombatFormulas.RollsMiss(CharacterClass.DarkKnight, targetAgility: 400, evasionBuff: 1.0, accuracyBuff: 0, new FixedRandom(0.70)));
        // Acerto maior que a esquiva vira 0%, nunca negativo — nenhum sorteio erra.
        Assert.False(CombatFormulas.RollsMiss(CharacterClass.DarkKnight, targetAgility: 0, evasionBuff: 0, accuracyBuff: 1.0, new FixedRandom(0.0)));
    }

    [Fact]
    public void AbilityGaugeMax_IsTwicePerLevel() => Assert.Equal(760, CombatFormulas.AbilityGaugeMax(380));

    [Fact]
    public void PercentHelpers_ApplyAndReduce()
    {
        Assert.Equal(130, CombatFormulas.ApplyPercentBonus(100, 0.30));
        Assert.Equal(80, CombatFormulas.ReduceByPercent(100, 0.20));
        Assert.Equal(0, CombatFormulas.ReduceByPercent(100, 1.5));
    }
}
