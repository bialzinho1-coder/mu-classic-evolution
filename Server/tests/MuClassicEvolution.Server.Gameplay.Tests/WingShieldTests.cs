using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #92 (Era 10d): asas, capa e escudos com efeito, como no original.</summary>
public class WingShieldTests
{
    private static Item Equipped(int templateId, EquipmentSlot slot, int level = 0, int durability = DurabilityRules.Full) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, UpgradeLevel = level, Durability = durability };

    [Fact]
    public void Wings_GiveDamageAndAbsorb_GrowingWithTheItemLevel()
    {
        Assert.Equal((0.12, 0.12), (WingRules.Damage(WingRules.Satan, 0), WingRules.Absorb(WingRules.Satan, 0)));
        Assert.Equal(0.30, WingRules.Damage(WingRules.Satan, 9), 6);       // 1º nível: +2%/nível
        Assert.Equal(0.37, WingRules.Damage(WingRules.Dragon, 5), 6);      // 2º nível: 32% +1%/nível
        Assert.Equal(0.35, WingRules.Absorb(WingRules.Dragon, 5), 6);      // 25% +2%/nível
        Assert.Equal((0.24, 0.14), (WingRules.Damage(WingRules.CapeOfLord, 2), WingRules.Absorb(WingRules.CapeOfLord, 2)));

        var g = PlayerGear.Of([Equipped(WingRules.Dragon, EquipmentSlot.Wings)]);
        Assert.Equal(1320, ItemOptions.ApplyDamage(1000, g, 1));
        Assert.Equal(0, PlayerGear.Of([Equipped(WingRules.Dragon, EquipmentSlot.Wings, durability: 0)]).WingDamage); // quebrada não conta
    }

    [Fact]
    public void Shields_CountInDefense_AndBlock()
    {
        var dragonShield = ItemCatalog.Templates[3013];
        Assert.Equal(17, ItemCatalog.EffectiveDefense(dragonShield, 3)); // 14 +1/nível
        Assert.Equal(0.06, ShieldRules.Block(3013, 0), 6);
        Assert.Equal(0.126, ShieldRules.Block(3013, 15), 6);
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[3014])); // Escudo Lendário

        // Sorteio 0,05 e Agilidade 0 (o monstro sempre acerta pela taxa, #109): sem escudo o golpe entra; com o Escudo do Dragão (6%), bloqueia.
        var resolver = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.05));
        var agile = new DefenderStats(50, 0, 50, 0);
        Assert.False(resolver.Resolve(Guid.NewGuid(), agile, 60).Missed);
        Assert.True(resolver.Resolve(Guid.NewGuid(), agile with { ShieldBlock = 0.06 }, 60).Missed);

        // As asas absorvem o golpe.
        var r2 = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99));
        var plain = new DefenderStats(50, 0, 50, 0);
        var hit = r2.Resolve(Guid.NewGuid(), plain, 60).Damage;
        Assert.Equal(Math.Max(1, (int)(hit * 0.88)), r2.Resolve(Guid.NewGuid(), plain with { WingAbsorb = 0.12 }, 60).Damage);
    }

    [Fact]
    public void Classes_FollowTheOriginal()
    {
        Character Who(CharacterClass c) => new() { Name = "T", Class = c, Level = 400, Strength = 1000, Agility = 1000, Energy = 1000, Vitality = 100 };
        Assert.Null(InventoryRules.RequirementError(Who(CharacterClass.MagicGladiator), ItemCatalog.Templates[WingRules.Satan]));
        Assert.Null(InventoryRules.RequirementError(Who(CharacterClass.MagicGladiator), ItemCatalog.Templates[WingRules.Heaven]));
        Assert.NotNull(InventoryRules.RequirementError(Who(CharacterClass.DarkLord), ItemCatalog.Templates[WingRules.Satan]));
        Assert.Null(InventoryRules.RequirementError(Who(CharacterClass.DarkLord), ItemCatalog.Templates[WingRules.CapeOfLord]));
        Assert.Null(InventoryRules.RequirementError(Who(CharacterClass.FairyElf), ItemCatalog.Templates[3003]));   // Escudo Élfico
        Assert.NotNull(InventoryRules.RequirementError(Who(CharacterClass.DarkWizard), ItemCatalog.Templates[3013])); // Escudo do Dragão: só DK
    }

    [Fact]
    public void ChaosMachine_MakesSecondWingsAndTheCape()
    {
        var plan = ChaosMixRules.Evaluate([new(WingRules.Satan), new(WingRules.LochFeather), new(ChaosMixRules.Chaos)]);
        Assert.True(plan.Valid, plan.Error);
        Assert.Equal((ChaosRecipe.SecondWings, 22), (plan.Recipe, plan.ChancePercent));
        Assert.Contains(ChaosMixRules.ResultTemplate(ChaosRecipe.SecondWings, new FixedRandom(0.5, 2)), WingRules.SecondLevel);

        var cape = ChaosMixRules.Evaluate([new(WingRules.Elf, 3), new(WingRules.MonarchCrest), new(ChaosMixRules.Chaos)]);
        Assert.Equal(ChaosRecipe.CapeOfLord, cape.Recipe);
        Assert.Equal(WingRules.CapeOfLord, ChaosMixRules.ResultTemplate(ChaosRecipe.CapeOfLord, new FixedRandom(0.5)));

        Assert.False(ChaosMixRules.Evaluate([new(WingRules.LochFeather), new(ChaosMixRules.Chaos)]).Valid);  // sem asas
        Assert.False(ChaosMixRules.Evaluate([new(WingRules.Satan), new(WingRules.Heaven), new(WingRules.LochFeather), new(ChaosMixRules.Chaos)]).Valid);
        Assert.True(ChaosMixRules.IsCraftedOnly(WingRules.Dragon));
    }
}
