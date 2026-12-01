namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #68 — mensagens de loja e quantidade de itens.</summary>
public class ShopMessageTests
{
    [Fact]
    public void Shop_RoundTrip()
    {
        var items = new List<ShopItemInfo>
        {
            new(new InventoryItemInfo(Guid.Empty, 1, "Espada Curta", 0, false, 0, -1, -1, 1, 3, 7, 12, 18, 0, 1, 0, 0), 800),
            new(new InventoryItemInfo(Guid.Empty, 31, "Poção de Vida Pequena", 0, false, 0, -1, -1, 1, 1, 13, 0, 0, 0, 1, 0, 0), 40),
        };

        var (success, message, npcId, read) = ShopResponseMessage.Read(ShopResponseMessage.Write(true, "Hanzo, Ferreiro", 1, items));

        Assert.True(success);
        Assert.Equal(("Hanzo, Ferreiro", 1), (message, npcId));
        Assert.Equal(items, read);
    }

    [Fact]
    public void BuyAndSellRequests_RoundTrip()
    {
        Assert.Equal((2, 31, 15), ShopRequestMessage.ReadBuy(ShopRequestMessage.WriteBuy(2, 31, 15)));
        var id = Guid.NewGuid();
        Assert.Equal((1, id), ShopRequestMessage.ReadSell(ShopRequestMessage.WriteSell(1, id)));
        Assert.Equal(2, ShopRequestMessage.ReadNpc(ShopRequestMessage.WriteNpc(2)));
    }

    [Fact]
    public void InventoryAndGround_KeepQuantity()
    {
        var item = new InventoryItemInfo(Guid.NewGuid(), 31, "Poção de Vida Pequena", 0, false, 0, 2, 3, 1, 1, 13, 0, 0, 0, 1, 0, 0, Quantity: 17);
        var (_, _, inventory) = GetInventoryResponseMessage.Read(GetInventoryResponseMessage.Write(true, "OK", new InventorySnapshot(10, [item])));
        Assert.Equal(17, inventory.Items[0].Quantity);

        var ground = new GroundItemInfo(Guid.NewGuid(), 31, "Poção de Vida Pequena", 0, false, 500, 560, 13, Quantity: 4);
        var (_, _, groundRead) = GroundItemsResponseMessage.Read(GroundItemsResponseMessage.Write(true, "OK", [ground]));
        Assert.Equal(4, groundRead[0].Quantity);
    }
}
