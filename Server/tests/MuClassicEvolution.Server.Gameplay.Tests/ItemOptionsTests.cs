using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #90 (Era 10b): Sorte, Joia da Vida e as opções Excelentes guardadas no item.</summary>
public class ItemOptionsTests
{
    private static Item Bag(int templateId, int x, int options = 0, int level = 0) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = 0, Options = options, UpgradeLevel = level };

    [Fact]
    public void Options_LiveInOneNumber()
    {
        var o = ItemOptions.WithExcellent(ItemOptions.WithLife(ItemOptions.WithLuck(0, true), 3), 0b101);
        Assert.True(ItemOptions.HasLuck(o));
        Assert.Equal(3, ItemOptions.Life(o));
        Assert.Equal(0b101, ItemOptions.Excellent(o));
        Assert.Equal(12, ItemOptions.LifeBonus(o));
        Assert.Equal(["Chance de dano Excelente +10%", "Dano +2%"], ItemOptions.ExcellentNames(901, o));
        Assert.Equal(["HP máximo +4%", "Dano recebido −4%"], ItemOptions.ExcellentNames(2, o));
        Assert.Equal(OptionGroup.None, ItemOptions.GroupOf(31));  // poção
        Assert.Equal(1, ItemOptions.Excellent(ItemOptions.Effective(0, isExcellent: true))); // Excelente antigo ganha a 1ª opção
    }

    [Fact]
    public void Drops_ComeWithLuckSometimes_AndExcellentWithOneOrTwoOptions()
    {
        Assert.True(ItemOptions.HasLuck(ItemOptions.RollDrop(901, false, new FixedRandom(0.1))));
        Assert.False(ItemOptions.HasLuck(ItemOptions.RollDrop(901, false, new FixedRandom(0.5))));
        var one = ItemOptions.RollDrop(901, true, new FixedRandom(0.5, 2));
        Assert.Equal(1 << 2, ItemOptions.Excellent(one));
        Assert.Equal(0, ItemOptions.RollDrop(31, true, new FixedRandom(0.0)));  // poção não tem opção
    }

    [Fact]
    public void JewelOfLife_AddsFourPerLevel_UpTo16_AndFailingRemovesIt()
    {
        var sword = Bag(901, 1);
        var items = new List<Item> { Bag(JewelRules.Life, 0), sword };
        var (ok, msg, outcome, _) = InventoryRules.ApplyJewel(items, items[0].Id, sword.Id, new FixedRandom(0.1));
        Assert.True(ok, msg);
        Assert.Equal(JewelOutcome.Upgraded, outcome);
        Assert.Equal(1, ItemOptions.Life(sword.Options));
        Assert.Contains("+4 de dano", msg);

        sword.Options = ItemOptions.WithLife(sword.Options, 3);
        var jewel2 = Bag(JewelRules.Life, 2); items.Add(jewel2);
        InventoryRules.ApplyJewel(items, jewel2.Id, sword.Id, new FixedRandom(0.9));
        Assert.Equal(0, ItemOptions.Life(sword.Options)); // errou: a opção some

        Assert.NotNull(JewelRules.Problem(JewelRules.Life, ItemCatalog.Templates[901], 0, ItemOptions.LifeMaxLevel));
        Assert.NotNull(JewelRules.Problem(JewelRules.Life, ItemCatalog.Templates[31], 0)); // poção não

        // A opção adicional entra no dano da arma e na defesa da peça.
        var armed = new Item { Id = Guid.NewGuid(), TemplateId = 2, EquippedSlot = EquipmentSlot.Armor, Options = ItemOptions.WithLife(0, 2) };
        Assert.Equal(ItemCatalog.EffectiveDefense(ItemCatalog.Templates[2], 0) + 8, DurabilityRules.Defense(ItemCatalog.Templates[2], armed));
    }

    [Fact]
    public void Luck_GivesCritical_AndHelpsTheJewelOfSoul()
    {
        Assert.Equal(0.75, JewelRules.SuccessChance(JewelRules.Soul, 7, luck: true));
        Assert.Equal(0.5, JewelRules.SuccessChance(JewelRules.Soul, 7));
        var lucky = ItemOptions.WithLuck(0, true);
        Assert.Equal(0.10, ItemOptions.CriticalBonus([lucky, 0, lucky]), 6);

        // Com a Sorte, um sorteio de 0,32 (acima dos 30% de crítico pela Agilidade) vira crítico.
        Assert.False(CombatFormulas.ComputeDamage(100, 0, 1000, new FixedRandom(0.32)).WasCritical);
        Assert.True(CombatFormulas.ComputeDamage(100, 0, 1000, new FixedRandom(0.32), 0.05).WasCritical);

        // A Alma no item com Sorte passa a 75%.
        var armor = Bag(2, 1, ItemOptions.WithLuck(0, true), level: 7);
        var items = new List<Item> { Bag(JewelRules.Soul, 0), armor };
        InventoryRules.ApplyJewel(items, items[0].Id, armor.Id, new FixedRandom(0.7));
        Assert.Equal(8, armor.UpgradeLevel);
    }

    [Fact]
    public void GroundAndBag_KeepOptionsAndDurability()
    {
        var ground = new GroundItemRegistry().Drop(1, 10, 10, 901, 3, true, options: 77, durability: 12);
        Assert.Equal((77, 12), (ground.Options, ground.Durability));
        var items = new List<Item>();
        var plan = InventoryRules.PlanAdd(items, 901, 1)!.Value;
        var created = InventoryRules.ApplyAdd(items, plan, Guid.NewGuid(), 901, 3, true, ground.Options, ground.Durability).Single();
        Assert.Equal((77, 12), (created.Options, created.Durability));

        var info = new InventoryItemInfo(Guid.NewGuid(), 901, "Lâmina", 0, true, 7, Options: 77);
        var (_, _, read) = GetInventoryResponseMessage.Read(GetInventoryResponseMessage.Write(true, "ok", new InventorySnapshot(1, [info])));
        Assert.Equal(77, read.Items[0].Options);
    }
}
