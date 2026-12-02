using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #70 (Era 5c), revisada na #71: Joia da Bênção e Joia da Alma, com as regras do MU original.</summary>
public class JewelTests
{
    private static Item Bag(int templateId, int x, int y, int level = 0) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y, UpgradeLevel = level };

    [Fact]
    public void Chances_FollowTheOriginal()
    {
        for (var level = 0; level < 6; level++) Assert.Equal(1.0, JewelRules.SuccessChance(JewelRules.Bless, level));
        Assert.Equal(0, JewelRules.SuccessChance(JewelRules.Bless, 6));

        Assert.Equal(0, JewelRules.SuccessChance(JewelRules.Soul, 5));
        for (var level = 6; level < 9; level++) Assert.Equal(0.5, JewelRules.SuccessChance(JewelRules.Soul, level));
        for (var level = 9; level <= 15; level++) Assert.Equal(0, JewelRules.SuccessChance(JewelRules.Soul, level)); // decisão #71: +10 em diante é na máquina
    }

    [Fact]
    public void Problem_PicksTheRightJewelForTheLevel_AndOnlyEquipment()
    {
        var sword = ItemCatalog.Templates[1];
        Assert.Null(JewelRules.Problem(JewelRules.Bless, sword, 0));
        Assert.Null(JewelRules.Problem(JewelRules.Bless, sword, 5));
        Assert.NotNull(JewelRules.Problem(JewelRules.Bless, sword, 6));
        Assert.NotNull(JewelRules.Problem(JewelRules.Soul, sword, 5));
        Assert.Null(JewelRules.Problem(JewelRules.Soul, sword, 6));
        Assert.Null(JewelRules.Problem(JewelRules.Soul, sword, 8));
        Assert.NotNull(JewelRules.Problem(JewelRules.Soul, sword, 9));   // máquina do Caos
        Assert.NotNull(JewelRules.Problem(ChaosMixRules.Chaos, sword, 0)); // Caos não vai direto no item
        Assert.NotNull(JewelRules.Problem(JewelRules.Bless, ItemCatalog.Templates[31], 0)); // poção
        Assert.NotNull(JewelRules.Problem(31, sword, 0));                                     // poção não é joia
    }

    [Fact]
    public void Bless_AlwaysUpgrades_AndIsConsumed()
    {
        var jewel = Bag(JewelRules.Bless, 0, 0);
        var sword = Bag(1, 1, 0, level: 3);
        var items = new List<Item> { jewel, sword };

        var (success, message, outcome, consumed) = InventoryRules.ApplyJewel(items, jewel.Id, sword.Id, new FixedRandom(0.999));

        Assert.True(success, message);
        Assert.Equal(JewelOutcome.Upgraded, outcome);
        Assert.Equal(4, sword.UpgradeLevel);
        Assert.Same(jewel, consumed);
        Assert.DoesNotContain(jewel, items);
    }

    [Fact]
    public void Soul_FailureResetsToZero_SuccessGoesUp()
    {
        var armor = Bag(2, 2, 0, level: 8);
        var soul = Bag(JewelRules.Soul, 0, 0);
        var items = new List<Item> { soul, armor };
        var (_, _, outcome, _) = InventoryRules.ApplyJewel(items, soul.Id, armor.Id, new FixedRandom(0.5)); // 0,5 não é < 50%
        Assert.Equal(JewelOutcome.Failed, outcome);
        Assert.Equal(0, armor.UpgradeLevel);
        Assert.Single(items);

        armor.UpgradeLevel = 7;
        var soul2 = Bag(JewelRules.Soul, 0, 0);
        items.Add(soul2);
        (_, _, outcome, _) = InventoryRules.ApplyJewel(items, soul2.Id, armor.Id, new FixedRandom(0.49));
        Assert.Equal(JewelOutcome.Upgraded, outcome);
        Assert.Equal(8, armor.UpgradeLevel);
    }

    [Fact]
    public void WrongJewelOrTarget_IsRefused_AndKeepsTheJewel()
    {
        var bless = Bag(JewelRules.Bless, 0, 0);
        var high = Bag(1, 1, 0, level: 6);
        var potion = Bag(31, 2, 0);
        var worn = new Item { Id = Guid.NewGuid(), TemplateId = 3, EquippedSlot = EquipmentSlot.Helm };
        var items = new List<Item> { bless, high, potion, worn };

        foreach (var target in new[] { high.Id, potion.Id, worn.Id, bless.Id, Guid.NewGuid() })
        {
            var (success, _, outcome, consumed) = InventoryRules.ApplyJewel(items, bless.Id, target, new FixedRandom(0));
            Assert.False(success);
            Assert.Null(outcome);
            Assert.Null(consumed);
        }
        Assert.Contains(bless, items);
        Assert.Equal(6, high.UpgradeLevel);

        // Poção não é joia.
        Assert.False(InventoryRules.ApplyJewel(items, potion.Id, high.Id, new FixedRandom(0)).Success);
    }

    [Fact]
    public void Drops_AreRare_AndJewelsStayOutOfTheNormalPool()
    {
        Assert.Equal(JewelRules.Bless, ItemCatalog.RollSpecialDrop(new FixedRandom(0.004)));
        Assert.Equal(JewelRules.Soul, ItemCatalog.RollSpecialDrop(new FixedRandom(0.006)));
        Assert.Equal(ChaosMixRules.Chaos, ItemCatalog.RollSpecialDrop(new FixedRandom(0.0076)));
        Assert.Equal(ChaosMixRules.DevilEye, ItemCatalog.RollSpecialDrop(new FixedRandom(0.014)));
        Assert.Equal(ChaosMixRules.DevilKey, ItemCatalog.RollSpecialDrop(new FixedRandom(0.017)));
        Assert.Equal(PetRules.SpiritRaven, ItemCatalog.RollSpecialDrop(new FixedRandom(0.02)));   // decisão #82
        Assert.Equal(PetRules.SpiritHorse, ItemCatalog.RollSpecialDrop(new FixedRandom(0.022)));
        Assert.Equal(WingRules.LochFeather, ItemCatalog.RollSpecialDrop(new FixedRandom(0.025)));   // decisão #92
        Assert.Equal(WingRules.MonarchCrest, ItemCatalog.RollSpecialDrop(new FixedRandom(0.0258)));
        Assert.Equal(BloodCastleRules.BloodBone, ItemCatalog.RollSpecialDrop(new FixedRandom(0.027)));   // decisão #100
        Assert.Equal(CastleSiegeRules.SignOfLord, ItemCatalog.RollSpecialDrop(new FixedRandom(0.031)));   // decisão #103
        var total = ItemCatalog.SpecialDrops.Sum(d => d.Chance);
        Assert.Equal(FruitRules.Creation, ItemCatalog.RollSpecialDrop(new FixedRandom(total - 0.0005))); // decisão #110
        Assert.Null(ItemCatalog.RollSpecialDrop(new FixedRandom(total + 0.0005)));

        // Monstro derruba joia antes do sorteio normal…
        Assert.Equal((JewelRules.Bless, false, 0), ItemCatalog.RollMonsterDrop(5, new FixedRandom(0.001)));

        // …e o sorteio normal nunca escolhe joia.
        for (var index = 0; index < 60; index++)
        {
            var drop = ItemCatalog.RollMonsterDrop(10, new SequenceRandom([0.9, 0.0], index));
            Assert.NotNull(drop);
            Assert.False(ItemCatalog.IsSpecialOrCrafted(drop!.Value.TemplateId));
        }
    }

    [Fact]
    public void Jewels_AreSmallUnstackableAndSellable()
    {
        foreach (var id in new[] { JewelRules.Bless, JewelRules.Soul, ChaosMixRules.Chaos, ChaosMixRules.DevilEye, ChaosMixRules.DevilKey })
        {
            Assert.Equal((1, 1), ItemCatalog.SizeOf(ItemCatalog.Templates[id]));
            Assert.False(ConsumableCatalog.IsStackable(id));
            Assert.True(ShopCatalog.SellPriceOf(id, 0, false, 1) >= 2_000);
        }
    }

    /// <summary>NextDouble devolve a sequência dada (repetindo a última); Next devolve um índice fixo.</summary>
    private sealed class SequenceRandom(double[] doubles, int nextInt) : Random
    {
        private int _index;
        public override double NextDouble() => doubles[Math.Min(_index++, doubles.Length - 1)];
        public override int Next(int minValue, int maxValue) => Math.Clamp(minValue + nextInt, minValue, maxValue - 1);
    }
}
