using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #71 (Era 5d): máquina do Caos — +10 a +15, Arma do Caos, Asas e Convite do Devil Square.</summary>
public class ChaosMixTests
{
    private static Character Hero(long zen = 50_000_000) =>
        new() { Id = Guid.NewGuid(), Name = "Teste", Class = CharacterClass.DarkKnight, Level = 200, Zen = zen };

    private static Item Bag(int templateId, int x, int y, int level = 0) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y, UpgradeLevel = level };

    private static MixInput In(int templateId, int level = 0) => new(templateId, level);

    [Fact]
    public void Upgrade_NeedsMatchingJewelCounts_AndChanceFallsFrom60To35()
    {
        for (var level = 9; level < 15; level++)
        {
            var n = level - 8;
            var input = new List<MixInput> { In(1, level), In(ChaosMixRules.Chaos) };
            for (var i = 0; i < n; i++) { input.Add(In(JewelRules.Bless)); input.Add(In(JewelRules.Soul)); }
            var plan = ChaosMixRules.Evaluate(input);
            Assert.True(plan.Valid, plan.Error);
            Assert.Equal(ChaosRecipe.ItemUpgrade, plan.Recipe);
            Assert.Equal(60 - (level - 9) * 5, plan.ChancePercent);
            Assert.Equal(2_000_000L * n, plan.Zen);
        }

        // Faltando joia, item abaixo de +9, item +15, sem Caos.
        Assert.False(ChaosMixRules.Evaluate([In(1, 10), In(ChaosMixRules.Chaos), In(JewelRules.Bless), In(JewelRules.Soul)]).Valid);
        Assert.False(ChaosMixRules.Evaluate([In(1, 8), In(ChaosMixRules.Chaos), In(JewelRules.Bless), In(JewelRules.Soul)]).Valid);
        Assert.False(ChaosMixRules.Evaluate([In(1, 15), In(ChaosMixRules.Chaos), In(JewelRules.Bless), In(JewelRules.Soul)]).Valid);
        Assert.False(ChaosMixRules.Evaluate([In(1, 9), In(JewelRules.Bless), In(JewelRules.Soul)]).Valid);
    }

    [Fact]
    public void ChaosWeapon_ChanceComesFromItemValue_AndNeedsPlus4()
    {
        // Lâmina do Recruta (9.000 Zen) +4 → 9.000 × 5 / 1.000 = 45%.
        var plan = ChaosMixRules.Evaluate([In(901, 4), In(ChaosMixRules.Chaos)]);
        Assert.Equal((ChaosRecipe.ChaosWeapon, 45, 450_000L), (plan.Recipe, plan.ChancePercent, plan.Zen));
        Assert.True(plan.Valid);

        Assert.Equal(100, ChaosMixRules.Evaluate([In(902, 4), In(ChaosMixRules.Chaos)]).ChancePercent); // teto 100%
        Assert.False(ChaosMixRules.Evaluate([In(901, 3), In(ChaosMixRules.Chaos)]).Valid);                 // precisa +4
        Assert.False(ChaosMixRules.Evaluate([In(901, 4)]).Valid);                                          // precisa Caos
        Assert.False(ChaosMixRules.Evaluate([In(901, 4), In(ChaosMixRules.Chaos), In(31)]).Valid);         // poção não entra
    }

    [Fact]
    public void Wings_NeedOneChaosWeapon_ExtraItemsRaiseTheChance_CappedAt90()
    {
        var plan = ChaosMixRules.Evaluate([In(45), In(ChaosMixRules.Chaos)]); // 150.000 / 5.000 = 30%
        Assert.Equal((ChaosRecipe.Wings, 30, 600_000L), (plan.Recipe, plan.ChancePercent, plan.Zen));
        Assert.Equal(39, ChaosMixRules.Evaluate([In(46), In(901, 4), In(ChaosMixRules.Chaos)]).ChancePercent);
        Assert.Equal(90, ChaosMixRules.Evaluate([In(47, 9), In(902, 9), In(ChaosMixRules.Chaos)]).ChancePercent);
        Assert.False(ChaosMixRules.Evaluate([In(45), In(46), In(ChaosMixRules.Chaos)]).Valid);
    }

    [Fact]
    public void Invitation_NeedsEyeKeyAndChaos()
    {
        var plan = ChaosMixRules.Evaluate([In(ChaosMixRules.DevilEye), In(ChaosMixRules.DevilKey), In(ChaosMixRules.Chaos)]);
        Assert.Equal((ChaosRecipe.DevilInvitation, 80, 100_000L), (plan.Recipe, plan.ChancePercent, plan.Zen));
        Assert.False(ChaosMixRules.Evaluate([In(ChaosMixRules.DevilEye), In(ChaosMixRules.Chaos)]).Valid);
        Assert.False(ChaosMixRules.Evaluate([In(ChaosMixRules.DevilEye), In(ChaosMixRules.DevilKey), In(ChaosMixRules.Chaos), In(1, 4)]).Valid);
    }

    [Fact]
    public void Mix_UpgradeSuccess_KeepsTheItemAndRaisesIt_ChargesZen()
    {
        var hero = Hero();
        var sword = Bag(1, 0, 0, level: 9);
        var items = new List<Item> { sword, Bag(JewelRules.Bless, 1, 0), Bag(JewelRules.Soul, 2, 0), Bag(ChaosMixRules.Chaos, 3, 0) };
        var result = InventoryRules.ChaosMix(hero, items, items.Select(i => i.Id).ToList(), new FixedRandom(0.59)); // 59 < 60

        Assert.True(result.Success, result.Message);
        Assert.True(result.Succeeded);
        Assert.Equal(10, sword.UpgradeLevel);
        Assert.Equal(new[] { sword }, items);
        Assert.Equal(3, result.Removed.Count);
        Assert.Equal(48_000_000, hero.Zen);
    }

    [Fact]
    public void Mix_WithCastleTax_ChargesTheTaxToo()
    {
        var hero = Hero();
        var sword = Bag(1, 0, 0, level: 9);
        var items = new List<Item> { sword, Bag(JewelRules.Bless, 1, 0), Bag(JewelRules.Soul, 2, 0), Bag(ChaosMixRules.Chaos, 3, 0) };
        var result = InventoryRules.ChaosMix(hero, items, items.Select(i => i.Id).ToList(), new FixedRandom(0.65), taxPercent: 3); // decisão #104

        Assert.True(result.Success);
        Assert.Equal(60_000, result.TaxPaid);              // 3% de 2 milhões, mesmo falhando
        Assert.Equal(50_000_000 - 2_060_000, hero.Zen);
    }

    [Fact]
    public void Mix_UpgradeFailure_DestroysTheItem()
    {
        var hero = Hero();
        var sword = Bag(1, 0, 0, level: 9);
        var items = new List<Item> { sword, Bag(JewelRules.Bless, 1, 0), Bag(JewelRules.Soul, 2, 0), Bag(ChaosMixRules.Chaos, 3, 0) };
        var result = InventoryRules.ChaosMix(hero, items, items.Select(i => i.Id).ToList(), new FixedRandom(0.65));

        Assert.True(result.Success);
        Assert.False(result.Succeeded);
        Assert.Empty(items);
        Assert.Contains(sword, result.Removed);
        Assert.Equal(48_000_000, hero.Zen); // o Zen é cobrado mesmo falhando
    }

    [Fact]
    public void Mix_CreatesTheResultInTheBag()
    {
        var hero = Hero();
        var items = new List<Item> { Bag(ChaosMixRules.DevilEye, 0, 0), Bag(ChaosMixRules.DevilKey, 1, 0), Bag(ChaosMixRules.Chaos, 2, 0), Bag(31, 7, 7) };
        var ids = items.Take(3).Select(i => i.Id).ToList();
        var result = InventoryRules.ChaosMix(hero, items, ids, new FixedRandom(0.1));

        Assert.True(result.Succeeded);
        var invite = Assert.Single(result.Created);
        Assert.Equal(ChaosMixRules.DevilInvitation, invite.TemplateId);
        Assert.Equal(2, items.Count); // poção + convite
        Assert.Equal(49_900_000, hero.Zen);

        // Arma do Caos: um dos três, sorteado.
        var weaponItems = new List<Item> { Bag(902, 0, 0, level: 4), Bag(ChaosMixRules.Chaos, 1, 0) };
        var weapon = InventoryRules.ChaosMix(hero, weaponItems, weaponItems.Select(i => i.Id).ToList(), new FixedRandom(0.0, nextInt: 2));
        Assert.Equal(47, Assert.Single(weapon.Created).TemplateId);
    }

    [Fact]
    public void Mix_IsRefused_WithoutZen_OrEquippedItem_OrNoRoom_AndNothingChanges()
    {
        var poor = Hero(zen: 1_000);
        var items = new List<Item> { Bag(ChaosMixRules.DevilEye, 0, 0), Bag(ChaosMixRules.DevilKey, 1, 0), Bag(ChaosMixRules.Chaos, 2, 0) };
        var ids = items.Select(i => i.Id).ToList();
        Assert.False(InventoryRules.ChaosMix(poor, items, ids, new FixedRandom(0)).Success);
        Assert.Equal(3, items.Count);
        Assert.Equal(1_000, poor.Zen);

        var worn = new Item { Id = Guid.NewGuid(), TemplateId = 901, UpgradeLevel = 4, EquippedSlot = EquipmentSlot.WeaponRight };
        var chaos = Bag(ChaosMixRules.Chaos, 0, 0);
        Assert.False(InventoryRules.ChaosMix(Hero(), [worn, chaos], [worn.Id, chaos.Id], new FixedRandom(0)).Success);

        // Mochila lotada de poções: a Arma do Caos (2×3) não teria onde cair.
        var full = new List<Item>();
        for (var y = 0; y < InventoryGrid.Rows; y++)
        for (var x = 0; x < InventoryGrid.Columns; x++)
            full.Add(Bag(31, x, y));
        full[0] = Bag(902, 0, 0, level: 4);  // 1×3 por cima das 3 primeiras células da coluna 0
        full.RemoveAll(i => i.TemplateId == 31 && i.GridX == 0 && i.GridY is 1 or 2);
        full[1] = Bag(ChaosMixRules.Chaos, 1, 0);
        var noRoom = InventoryRules.ChaosMix(Hero(), full, [full[0].Id, full[1].Id], new FixedRandom(0));
        Assert.False(noRoom.Success);
        Assert.Contains("espaço", noRoom.Message);
    }

    [Fact]
    public void Npc_ChaosGoblin_IsInNoria()
    {
        var goblin = ShopCatalog.Npcs.Values.Single(n => n.Kind == NpcKind.ChaosMachine);
        Assert.Equal(2, goblin.MapId);
        Assert.Equal("Noria", MapCatalog.Names[goblin.MapId]);
    }

    [Fact]
    public void CraftedItems_NeverDrop_AndAreWellFormed()
    {
        foreach (var id in ChaosMixRules.ChaosWeapons.Concat(ChaosMixRules.Wings))
        {
            Assert.True(ItemCatalog.IsSpecialOrCrafted(id));
            Assert.NotEqual(EquipmentSlot.Consumable, ItemCatalog.Templates[id].Slot);
        }
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[45]));
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[46]));
        Assert.Equal((1, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[47]));
        Assert.Equal((3, 2), ItemCatalog.SizeOf(ItemCatalog.Templates[48]));
    }
}
