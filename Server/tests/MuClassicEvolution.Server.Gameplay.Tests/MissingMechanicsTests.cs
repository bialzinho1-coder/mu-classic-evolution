using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #107: opção Skill, Empalar e Defesa, duas mãos, bônus Ancient e opções das asas.</summary>
public class MissingMechanicsTests
{
    private static Character Knight(int level = 380, int strength = 950) =>
        new() { Id = Guid.NewGuid(), Name = "Teste", Class = CharacterClass.DarkKnight, Level = level, Strength = strength, Agility = 100, Vitality = 100, Energy = 100 };

    private static Item Bag(int templateId, int x = 0, int y = 0, int options = 0) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y, Options = options };

    private static Item Worn(int templateId, EquipmentSlot slot, int options = 0) => new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, Options = options };

    [Fact]
    public void SkillOption_HalfOfCommonDropsLackIt_AndOldItemsKeepIt()
    {
        Assert.True(ItemOptions.HasSkill(0));                                     // itens que já existiam
        Assert.False(ItemOptions.HasSkill(ItemOptions.RollDrop(45, excellent: false, new FixedRandom(0.9))));
        Assert.True(ItemOptions.HasSkill(ItemOptions.RollDrop(45, excellent: false, new FixedRandom(0.1))));
        Assert.True(ItemOptions.HasSkill(ItemOptions.RollDrop(45, excellent: true, new FixedRandom(0.1)))); // Excelente sempre com Skill
        Assert.False(ItemOptions.CanHaveSkill(3000));                             // Escudo Pequeno não dá a Defesa
        Assert.True(ItemOptions.CanHaveSkill(3013) && ItemOptions.CanHaveSkill(25));
        Assert.Contains("Sem a opção Skill", ItemOptions.ExtraLines(45, ItemOptions.WithSkill(0, false), 0).First());
    }

    [Fact]
    public void Bar_FollowsTheSkillOptionAndTheShield()
    {
        Assert.Equal(ClassicSkills.Impale, ClassicSkills.Bar(CharacterClass.DarkKnight, 26)[0]);
        Assert.Null(ClassicSkills.Bar(CharacterClass.DarkKnight, 26, weaponHasSkill: false)[0]);
        Assert.DoesNotContain((int?)ClassicSkills.Defense, ClassicSkills.Bar(CharacterClass.DarkKnight, 45));
        Assert.Equal(ClassicSkills.Defense, ClassicSkills.Bar(CharacterClass.DarkKnight, 45, shieldGivesDefense: true)[^1]);
        Assert.Equal(ClassicSkills.Impale, ClassicSkills.Bar(CharacterClass.MagicGladiator, 27)[0]); // o MG também usa lança
        Assert.Equal((0.50, 4.0), (BuffEffectCatalog.Definitions[ClassicSkills.Defense].Magnitude, BuffEffectCatalog.Definitions[ClassicSkills.Defense].DurationSeconds));
        Assert.Equal((28, 8), (SkillCatalog.Templates[ClassicSkills.Impale].UnlockLevel, SkillCatalog.Templates[ClassicSkills.Impale].ManaCost));
    }

    [Fact]
    public void TwoHandedWeapons_DoNotGoWithAShield()
    {
        var shield = Worn(3013, EquipmentSlot.WeaponLeft);
        var spear = Bag(27);
        var (ok, message) = InventoryRules.Equip(Knight(), [shield, spear], spear.Id, EquipmentSlot.WeaponRight);
        Assert.False(ok);
        Assert.Contains("duas mãos", message);

        var giant = Worn(904, EquipmentSlot.WeaponRight);
        var newShield = Bag(3013);
        Assert.False(InventoryRules.Equip(Knight(), [giant, newShield], newShield.Id, EquipmentSlot.WeaponLeft).Success);

        var sword = Worn(903, EquipmentSlot.WeaponRight); // uma mão: escudo pode
        Assert.True(InventoryRules.Equip(Knight(), [sword, newShield], newShield.Id, EquipmentSlot.WeaponLeft).Success);
    }

    [Fact]
    public void AncientBonuses_NowWork()
    {
        var g = AncientRules.Apply(new GearBonuses(), new AncientOption(AncientEffect.MaxAbility, 30));
        g = AncientRules.Apply(g, new AncientOption(AncientEffect.AbilityRecovery, 5));
        g = AncientRules.Apply(g, new AncientOption(AncientEffect.AttackRate, 50));
        g = AncientRules.Apply(g, new AncientOption(AncientEffect.TwoHanded, 0.20));
        Assert.Equal((30, 5, 50, 0.20), (g.AgMax, g.AgRecovery, g.AttackRate, g.TwoHandedPercent));
        Assert.Equal(1000, ItemOptions.ApplyDamage(1000, g, 0));                          // sem arma de duas mãos
        Assert.Equal(1200, ItemOptions.ApplyDamage(1000, g with { TwoHandedEquipped = true }, 0));
        Assert.True(ItemOptions.Gear([new GearPiece(26, 0, false)]).TwoHandedEquipped);
    }

    [Fact]
    public void Wings_LifeOptionByWing_AndSecondWingExtras()
    {
        GearBonuses Wing(int id, int options, int level = 0) => ItemOptions.Gear([new GearPiece(id, options, false, Level: level)]);
        Assert.Equal(8, Wing(WingRules.Satan, ItemOptions.WithLife(0, 2)).FinalDamage);           // dano
        Assert.Equal(8, Wing(WingRules.Heaven, ItemOptions.WithLife(0, 2)).WizardryDamage);       // magia
        Assert.Equal(0.01, Wing(WingRules.Elf, ItemOptions.WithLife(0, 1)).HpRecovery);           // recuperação de HP
        Assert.Equal(0.01, Wing(WingRules.Spirits, ItemOptions.WithLife(0, 1)).HpRecovery);
        Assert.Equal(4, Wing(WingRules.Spirits, ItemOptions.WithWingAlt(ItemOptions.WithLife(0, 1), true)).FinalDamage);
        Assert.Equal(75, Wing(WingRules.Dragon, ItemOptions.WithWingExtra(0, 1), level: 5).HpFlat);        // +HP 50 + 5 × 5
        Assert.Equal(0.03, Wing(WingRules.Darkness, ItemOptions.WithWingExtra(0, 3)).IgnoreDefense);
        Assert.Equal(20, Wing(WingRules.CapeOfLord, ItemOptions.WithWingExtra(0, 1), level: 2).Command);  // +Comando 10 + 5 × 2
        // A Joia da Vida na asa não dá mais defesa.
        var wing = ItemCatalog.Templates[WingRules.Satan];
        Assert.Equal(DurabilityRules.Defense(wing, Bag(WingRules.Satan)), DurabilityRules.Defense(wing, Bag(WingRules.Satan, options: ItemOptions.WithLife(0, 3))));
        // Ao criar: 2º nível sorteia o tipo e às vezes a extra; 1º nível, nada.
        var crafted = WingRules.RollCraftOptions(WingRules.Spirits, new FixedRandom(0.05));
        Assert.True(ItemOptions.WingAlt(crafted));
        Assert.Equal(1, ItemOptions.WingExtra(crafted));
        Assert.Equal(0, WingRules.RollCraftOptions(WingRules.Satan, new FixedRandom(0.05)));
    }
}
