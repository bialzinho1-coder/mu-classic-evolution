using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #85 (Era 8c): Dark Knight e Magic Gladiator como no original — golpes da arma, orbes e o que o MG pega emprestado.</summary>
public class KnightGladiatorSkillsTests
{
    [Fact]
    public void Weapons_GiveTheirStrike_AndTheBarFollowsTheWeapon()
    {
        Assert.Null(ClassicSkills.WeaponSkill(1));                                   // Espada Curta: sem golpe, como no original
        Assert.Equal(ClassicSkills.Uppercut, ClassicSkills.WeaponSkill(901));
        Assert.Equal(ClassicSkills.Slash, ClassicSkills.WeaponSkill(904));
        Assert.Equal(ClassicSkills.FallingSlash, ClassicSkills.WeaponSkill(45));    // machado
        Assert.Equal(ClassicSkills.PowerSlash, ClassicSkills.WeaponSkill(1203));    // espadas do MG

        Assert.Equal([ClassicSkills.Cyclone, 906, 909, 908, 907], ClassicSkills.Bar(CharacterClass.DarkKnight, 903));
        Assert.Null(ClassicSkills.Bar(CharacterClass.DarkKnight, 1)[0]);            // arma sem golpe: o 1º atalho fica vazio
        var gladiator = ClassicSkills.Bar(CharacterClass.MagicGladiator, 1201);
        Assert.Equal(10, gladiator.Count);
        Assert.Equal(ClassicSkills.PowerSlash, gladiator[0]);
        Assert.DoesNotContain(ClassicSkills.Teleport, gladiator);                    // o MG não tem Teleporte, como no original
    }

    [Fact]
    public void Gladiator_BorrowsKnightStrikesAndWizardSpells_ButNotTeleportOrBarrier()
    {
        bool Can(int id, CharacterClass c) => ClassicSkills.UsableBy(SkillCatalog.Templates[id], c);
        Assert.True(Can(ClassicSkills.TwistingSlash, CharacterClass.MagicGladiator));
        Assert.True(Can(ClassicSkills.Cyclone, CharacterClass.MagicGladiator));
        Assert.True(Can(ClassicSkills.Hellfire, CharacterClass.MagicGladiator));
        Assert.False(Can(ClassicSkills.Teleport, CharacterClass.MagicGladiator));
        Assert.False(Can(ClassicSkills.SoulBarrier, CharacterClass.MagicGladiator));
        Assert.False(Can(ClassicSkills.DeathStab, CharacterClass.MagicGladiator));  // só o DK
        Assert.False(Can(ClassicSkills.PowerSlash, CharacterClass.DarkKnight));      // só o MG

        // O MG lê o pergaminho do mago e o orbe do Golpe Giratório; o DK não lê pergaminho.
        var gladiator = new Character { Name = "G", Class = CharacterClass.MagicGladiator, Level = 300, Strength = 300, Energy = 300 };
        var knight = new Character { Name = "K", Class = CharacterClass.DarkKnight, Level = 300, Strength = 300, Energy = 300 };
        Assert.Null(InventoryRules.RequirementError(gladiator, ItemCatalog.Templates[59]));   // Pergaminho: Fogo Infernal
        Assert.Null(InventoryRules.RequirementError(gladiator, ItemCatalog.Templates[74]));   // Orbe: Golpe Giratório
        Assert.NotNull(InventoryRules.RequirementError(gladiator, ItemCatalog.Templates[54])); // Pergaminho: Teleporte
        Assert.NotNull(InventoryRules.RequirementError(knight, ItemCatalog.Templates[59]));
        Assert.Null(SkillLearningRules.LearnProblem(CharacterClass.MagicGladiator, 300, 300, 50, 50, 300, [], ClassicSkills.Hellfire));
    }

    [Fact]
    public void KnightOrbs_TeachTheirStrike_WithTheOriginalLevels()
    {
        Assert.Equal(ClassicSkills.TwistingSlash, SkillLearningRules.SkillTaughtBy(74));
        Assert.Equal(78, SkillLearningRules.ItemTeaching(ClassicSkills.FireSlash));
        Assert.Equal(80, ItemCatalog.Templates[74].LevelRequirement);   // Orbe do Golpe Giratório: nível 80 (original)
        Assert.Contains("nível 170", SkillLearningRules.LearnProblem(CharacterClass.DarkKnight, 169, 500, 50, 50, 50, [], ClassicSkills.RagefulBlow));
        Assert.Contains(74, ShopCatalog.Npcs[ShopCatalog.ArmorerNpcId].Stock); // o Armeiro de Lorencia (era o Hanzo até 2026-12-09)
        Assert.True(SkillLearningRules.Knows(CharacterClass.DarkKnight, [], ClassicSkills.Slash));         // golpe da arma: não precisa aprender
        Assert.False(SkillLearningRules.Knows(CharacterClass.DarkKnight, [], ClassicSkills.TwistingSlash)); // orbe: precisa
        Assert.Contains(ShopCatalog.Npcs[ShopCatalog.ArmorerNpcId].Name, SkillLearningRules.WhereToLearn(ClassicSkills.DeathStab));
    }

    [Fact]
    public void KnightStrikes_HitTwiceTheAttack_PlusEnergy()
    {
        var cyclone = SkillCatalog.Templates[ClassicSkills.Cyclone];
        Assert.Equal(2.0, ClassicSkills.Multiplier(cyclone, CharacterClass.DarkKnight, 0));
        Assert.Equal(2.3, ClassicSkills.Multiplier(cyclone, CharacterClass.DarkKnight, 300), 6);
        Assert.Equal(2.0, ClassicSkills.Multiplier(cyclone, CharacterClass.MagicGladiator, 300)); // o MG não ganha pela Energia
        Assert.Equal((int)(70 * ClassFormulas.DamageScale), SkillCatalog.Templates[ClassicSkills.DeathStab].BonusDamage);
        Assert.Equal(SkillShape.AroundCaster, ClassicSkills.ShapeOf(ClassicSkills.RagefulBlow, SkillType.Aoe));
        Assert.Equal(SkillShape.Line, ClassicSkills.ShapeOf(ClassicSkills.PowerSlash, SkillType.Basic));
    }

    [Fact]
    public void GreaterFortitude_RaisesMaxHp_ForMonsterHitsToo()
    {
        var bonus = ClassicSkills.GreaterFortitudeBonus(vitality: 300, energy: 100);
        Assert.Equal(0.12 + 0.03 + 0.05, bonus, 6);
        Assert.Equal(0.6, ClassicSkills.GreaterFortitudeBonus(5000, 5000));
        Assert.Equal(70, ClassicSkills.GreaterFortitudeSeconds(100));
        var plain = new DefenderStats(100, 50, 300, 0);
        Assert.Equal(ClassicSkills.WithHpBonus(plain.MaxHp, bonus), (plain with { HpBonus = bonus }).MaxHp);
    }
}
