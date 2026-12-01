namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #63 — mensagens de inventário da Era 2.</summary>
public class InventoryMessageTests
{
    [Fact]
    public void InventorySnapshot_RoundTrip()
    {
        var items = new List<InventoryItemInfo>
        {
            new(Guid.NewGuid(), 1, "Espada Curta", 3, true, 7, -1, -1, 1, 3, 7, 18, 24, 0, 1, 0, 0),
            new(Guid.NewGuid(), 2, "Armadura de Couro", 0, false, 0, 4, 2, 2, 3, 2, 0, 0, 10, 1, 1, 912),
        };

        var (success, message, inventory) = GetInventoryResponseMessage.Read(
            GetInventoryResponseMessage.Write(true, "OK", new InventorySnapshot(123_456, items)));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal(123_456, inventory.Zen);
        Assert.Equal(items, inventory.Items);
    }

    [Fact]
    public void MoveItemRequest_RoundTrip()
    {
        var id = Guid.NewGuid();
        Assert.Equal((id, MoveItemRequestMessage.TargetEquipment, 0, 0, 7),
            MoveItemRequestMessage.Read(MoveItemRequestMessage.Write(id, MoveItemRequestMessage.TargetEquipment, 0, 0, 7)));
        Assert.Equal((id, MoveItemRequestMessage.TargetGrid, 5, 6, 0),
            MoveItemRequestMessage.Read(MoveItemRequestMessage.Write(id, MoveItemRequestMessage.TargetGrid, 5, 6, 0)));
    }

    [Fact]
    public void GroundItems_RoundTrip()
    {
        var items = new List<GroundItemInfo> { new(Guid.NewGuid(), 3, "Elmo de Couro", 0, true, 431, 877, 1) };

        var (success, message, read) = GroundItemsResponseMessage.Read(GroundItemsResponseMessage.Write(true, "OK", items));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal(items, read);
    }
}
