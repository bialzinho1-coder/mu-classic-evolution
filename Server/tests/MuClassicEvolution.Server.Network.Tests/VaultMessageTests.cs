namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #69 — mensagens do baú da conta.</summary>
public class VaultMessageTests
{
    [Fact]
    public void Request_RoundTrip()
    {
        var id = Guid.NewGuid();
        Assert.Equal((3, id, 4, 13, -2_500L), VaultRequestMessage.Read(VaultRequestMessage.Write(3, id, 4, 13, -2_500)));
        Assert.Equal((3, Guid.Empty, 0, 0, 0L), VaultRequestMessage.Read(VaultRequestMessage.Write(3)));
    }

    [Fact]
    public void ApplyJewelRequest_RoundTrip()
    {
        var (jewel, target) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal((jewel, target), ApplyJewelRequestMessage.Read(ApplyJewelRequestMessage.Write(jewel, target)));
        Assert.Equal(1152, (int)GameOpcode.ApplyJewelRequest);
        Assert.Equal(1153, (int)GameOpcode.ApplyJewelResponse);
    }

    [Fact]
    public void Response_CarriesInventoryAndVault()
    {
        var inventory = new InventorySnapshot(1_234, [new InventoryItemInfo(Guid.NewGuid(), 31, "Poção de Vida Pequena", 0, false, 0, 4, 0, 1, 1, 13, Quantity: 7)]);
        var vault = new VaultSnapshot(999_999_999, [new InventoryItemInfo(Guid.NewGuid(), 2, "Armadura", 3, true, 0, 6, 12, 2, 3, 2, Defense: 20)]);

        var (success, message, readInventory, readVault) = VaultResponseMessage.Read(VaultResponseMessage.Write(true, "ok", inventory, vault));

        Assert.True(success);
        Assert.Equal("ok", message);
        Assert.Equal(1_234, readInventory.Zen);
        Assert.Equal(inventory.Items, readInventory.Items);
        Assert.Equal(999_999_999, readVault.Zen);
        Assert.Equal(vault.Items, readVault.Items);
    }
}
