namespace MuClassicEvolution.Server.Gameplay.Tests;

public class CombatFormulasTests
{
    [Theory]
    [InlineData(1, 100)] // decisão #112: a curva do original
    [InlineData(100, 314_920)]
    [InlineData(400, 70_101_920)]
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
    public void RollsMiss_UsesPvpAttackAndDefenseRates()
    {
        // Decisão #109: DK nível 100, Agi 200 → ataque 3×100 + 4,5×200 = 1200; alvo DK nível 100, Agi 200 → defesa 2×100 + 100 = 300.
        // Acerto = 1 − 300/1200 = 75% (sorteio abaixo de 0,25 erra).
        Assert.False(CombatFormulas.RollsMiss(CharacterClass.DarkKnight, 100, 200, CharacterClass.DarkKnight, 100, 200, 0, 0, new FixedRandom(0.26)));
        Assert.True(CombatFormulas.RollsMiss(CharacterClass.DarkKnight, 100, 200, CharacterClass.DarkKnight, 100, 200, 0, 0, new FixedRandom(0.24)));
        // Defesa acima do ataque: só 3% de acerto.
        Assert.True(CombatFormulas.RollsMiss(CharacterClass.FairyElf, 1, 10, CharacterClass.DarkKnight, 400, 2000, 0, 0, new FixedRandom(0.95)));
        Assert.False(CombatFormulas.RollsMiss(CharacterClass.FairyElf, 1, 10, CharacterClass.DarkKnight, 400, 2000, 0, 0, new FixedRandom(0.98)));
    }

    [Fact]
    public void PercentHelpers_ApplyAndReduce()
    {
        Assert.Equal(130, CombatFormulas.ApplyPercentBonus(100, 0.30));
        Assert.Equal(80, CombatFormulas.ReduceByPercent(100, 0.20));
        Assert.Equal(0, CombatFormulas.ReduceByPercent(100, 1.5));
    }
}
