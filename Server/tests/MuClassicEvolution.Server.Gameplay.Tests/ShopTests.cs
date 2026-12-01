using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #68 (Era 5a): lojas de NPC, preços, pilhas de poção e consumíveis.</summary>
public class ShopTests
{
    private static Item Bag(int templateId, int x, int y, int quantity = 1) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y, Quantity = quantity };

    [Fact]
    public void Lorencia_HasHanzoAndLumen_SellingExistingItems_WithPrices()
    {
        var hanzo = ShopCatalog.Npcs.Values.Single(n => n.Name == "Hanzo");
        var lumen = ShopCatalog.Npcs.Values.Single(n => n.Name == "Lumen");
        Assert.Equal(1, hanzo.MapId);
        Assert.Contains(1, hanzo.Stock);            // Espada Curta
        Assert.Contains(31, lumen.Stock);           // Poção de Vida Pequena
        Assert.Contains(35, lumen.Stock);           // Pergaminho de Retorno
        foreach (var npc in ShopCatalog.Npcs.Values)
        foreach (var id in npc.Stock)
        {
            Assert.True(ItemCatalog.Templates.ContainsKey(id), $"{npc.Name} vende item {id} que não existe");
            Assert.True(ShopCatalog.PriceOf(id) > 0);
        }
        Assert.All(ConsumableCatalog.Definitions.Keys, id => Assert.Equal(EquipmentSlot.Consumable, ItemCatalog.Templates[id].Slot));
    }

    [Fact]
    public void SellPrice_IsAThird_DoubledForExcellent_TimesQuantity()
    {
        Assert.Equal(800 / 3, ShopCatalog.SellPriceOf(1, 0, false, 1));
        Assert.Equal(800 / 3 * 2, ShopCatalog.SellPriceOf(1, 0, true, 1));
        Assert.Equal(40 / 3 * 5, ShopCatalog.SellPriceOf(31, 0, false, 5));
    }

    [Fact]
    public void IsNear_UsesSixMetersOnTheSameMap()
    {
        var hanzo = ShopCatalog.Npcs[1];
        Assert.True(ShopCatalog.IsNear(hanzo, 1, hanzo.X + 30, hanzo.Y + 30));
        Assert.False(ShopCatalog.IsNear(hanzo, 1, hanzo.X + 40, hanzo.Y + 40));
        Assert.False(ShopCatalog.IsNear(hanzo, 2, hanzo.X, hanzo.Y));
    }

    [Fact]
    public void PlanAdd_FillsExistingPotionStacks_ThenOpensNewOnes()
    {
        var stack = Bag(31, 0, 0, quantity: 18);
        var items = new List<Item> { stack };

        var plan = InventoryRules.PlanAdd(items, 31, 25)!.Value;
        var created = InventoryRules.ApplyAdd(items, plan, Guid.NewGuid(), 31);

        Assert.Equal(20, stack.Quantity);                      // completou a pilha
        Assert.Equal(new[] { 20, 3 }, created.Select(c => c.Quantity).ToArray()); // 25 - 2 = 23 → 20 + 3
        Assert.Equal(3, items.Count);
    }

    [Fact]
    public void PlanAdd_Equipment_NeedsRoom_AndRefusesEverythingWhenFull()
    {
        var full = new List<Item>();
        for (var y = 0; y < InventoryGrid.Rows; y++)
        for (var x = 0; x < InventoryGrid.Columns; x++)
            full.Add(Bag(6, x, y));

        Assert.Null(InventoryRules.PlanAdd(full, 2, 1));            // armadura 2×3 não cabe
        Assert.Null(InventoryRules.PlanAdd(full, 31, 1));           // nenhuma pilha de poção pra completar
        Assert.NotNull(InventoryRules.PlanAdd(new List<Item>(), 2, 1));
    }

    [Fact]
    public void Heal_AddsWithoutPassingMax()
    {
        var hp = new PlayerHealthRegistry();
        var id = Guid.NewGuid();
        hp.ApplyDamage(id, 200, 150);
        Assert.Equal(90, hp.Heal(id, 200, 40));
        Assert.Equal(200, hp.Heal(id, 200, 1000));
    }
}
