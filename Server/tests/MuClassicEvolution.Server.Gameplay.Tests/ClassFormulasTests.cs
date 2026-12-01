using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #83: cada classe tira HP, MP, dano, defesa, esquiva e velocidade dos atributos como no original.</summary>
public class ClassFormulasTests
{
    [Fact]
    public void DarkKnight_StaysExactlyAsBefore()
    {
        Assert.Equal(100 + 3 * 25 + 2 * 10, ClassFormulas.MaxHp(CharacterClass.DarkKnight, 10, 25));
        Assert.Equal(300 * 2 + 40, CombatFormulas.PhysicalAttack(CharacterClass.DarkKnight, 300, 100, 50, 40));
        Assert.Equal(120 + 30, CombatFormulas.CharacterPhysicalDefense(CharacterClass.DarkKnight, 120, 30));
        Assert.Equal(700, CombatFormulas.AttackCooldownMs(CharacterClass.DarkKnight, 200));
        Assert.Equal(0.2, CombatFormulas.BaseEvasionChance(CharacterClass.DarkKnight, 100), 10);
        // MP do original: Energia + meio por nível + 10.
        Assert.Equal(10 + 10 + 5, ClassFormulas.MaxMp(CharacterClass.DarkKnight, 10, 10));
    }

    [Fact]
    public void Wizard_HitsWithEnergy_HasLessLifeAndMoreMana()
    {
        Assert.Equal(1733, ClassFormulas.AttributeMagic(CharacterClass.DarkWizard, 1000)); // Energia/9 a /4 do original, na escala do jogo
        Assert.True(ClassFormulas.MaxHp(CharacterClass.DarkWizard, 100, 100) < ClassFormulas.MaxHp(CharacterClass.DarkKnight, 100, 100));
        Assert.Equal(2 * 300 + 2 * 100, ClassFormulas.MaxMp(CharacterClass.DarkWizard, 100, 300));
        Assert.True(ClassFormulas.AttributeAttack(CharacterClass.DarkWizard, 100, 0, 0) < ClassFormulas.AttributeAttack(CharacterClass.DarkKnight, 100, 0, 0));
        Assert.Equal(75, ClassFormulas.AgilityDefense(CharacterClass.DarkWizard, 100));
    }

    [Fact]
    public void Elf_ShootsWithAgility_WhenSheHasABow()
    {
        var bow = CombatFormulas.PhysicalAttack(CharacterClass.FairyElf, 22, 25, 15, 0, withBow: true);
        Assert.Equal(68, bow); // Força/14 + Agi/7 a Força/8 + Agi/4
        var moreAgility = CombatFormulas.PhysicalAttack(CharacterClass.FairyElf, 22, 125, 15, 0, withBow: true);
        var moreStrength = CombatFormulas.PhysicalAttack(CharacterClass.FairyElf, 122, 25, 15, 0, withBow: true);
        Assert.True(moreAgility > moreStrength); // no arco, Agilidade vale o dobro da Força
        Assert.Equal(89, CombatFormulas.PhysicalAttack(CharacterClass.FairyElf, 22, 25, 15, 0)); // sem arco: (Força + Agi)/7 a /4
        Assert.Equal(30, ClassFormulas.AgilityDefense(CharacterClass.FairyElf, 100));
        Assert.Equal(910, CombatFormulas.AttackCooldownMs(CharacterClass.FairyElf, 200)); // Agi/50 no original: precisa de muita Agilidade
    }

    [Fact]
    public void Gladiator_And_Lord_MixStrengthAndEnergy()
    {
        Assert.Equal(26 * 2 + 26, ClassFormulas.AttributeAttack(CharacterClass.MagicGladiator, 26, 26, 26));
        Assert.Equal(55, ClassFormulas.AttributeAttack(CharacterClass.DarkLord, 26, 20, 15)); // Força/7 + Ene/14 a Força/5 + Ene/10
        Assert.Equal(39, ClassFormulas.MaxMp(CharacterClass.DarkLord, 1, 15));                  // 1,5 × (Ene − 15) + nível + 38
        Assert.Equal(155, ClassFormulas.MaxHp(CharacterClass.DarkLord, 1, 20));
        Assert.True(CombatFormulas.AttackCooldownMs(CharacterClass.DarkLord, 100) < CombatFormulas.AttackCooldownMs(CharacterClass.DarkKnight, 100));
        Assert.True(CombatFormulas.BaseEvasionChance(CharacterClass.DarkLord, 300) < CombatFormulas.BaseEvasionChance(CharacterClass.DarkKnight, 300));
    }

    [Fact]
    public void StartingStats_AreTheOriginalOnes()
    {
        Assert.Equal(new ClassBaseStats(26, 26, 26, 26, 0, 7), ClassBaseStatsTable.Values[CharacterClass.MagicGladiator]);
        Assert.Equal(new ClassBaseStats(26, 20, 20, 15, 25, 7), ClassBaseStatsTable.Values[CharacterClass.DarkLord]);
        Assert.Equal(new ClassBaseStats(18, 18, 15, 30, 0, 5), ClassBaseStatsTable.Values[CharacterClass.DarkWizard]);
        Assert.Equal(new ClassBaseStats(22, 25, 20, 15, 0, 5), ClassBaseStatsTable.Values[CharacterClass.FairyElf]);
    }

    [Fact]
    public void ModernClasses_KeepTheOldFormulas()
    {
        Assert.Equal(ClassFormulas.Default, ClassFormulas.For(CharacterClass.Slayer));
        Assert.Equal(50 + 3 * 30 + 10, ClassFormulas.MaxMp(CharacterClass.RuneMage, 10, 30));
    }

    [Fact]
    public void MonstersHitEachClassByItsOwnDefenseAndLife()
    {
        var knight = new DefenderStats(100, 200, 100, 50);
        var elf = knight with { Class = CharacterClass.FairyElf };
        Assert.Equal(250, knight.Defense);
        Assert.Equal(60 + 50, elf.Defense);
        Assert.True(elf.MaxHp < knight.MaxHp);
    }
}
