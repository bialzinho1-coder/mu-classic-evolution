using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #96 (Era 12b): loja pessoal.</summary>
public class StoreTests
{
    [Fact]
    public void Messages_CarryTheStore_AndPrices()
    {
        var itemId = Guid.NewGuid();
        var items = new InventorySnapshot(0, [new InventoryItemInfo(itemId, 48, "Asas de Satã", 9, false, 0, 0, 0, 3, 2)]);
        var view = new StoreView(true, "Asas baratas", "Fulano", items, new Dictionary<Guid, long> { [itemId] = 1_500_000 });
        var (ok, _, read, bag) = StoreResponseMessage.Read(StoreResponseMessage.Write(true, "", view, InventorySnapshot.Empty));
        Assert.True(ok);
        Assert.Equal((true, "Asas baratas", "Fulano"), (read.Open, read.Name, read.Owner));
        Assert.Equal(1_500_000, read.Prices[itemId]);
        Assert.Equal(itemId, read.Items.Items.Single().ItemId);
        Assert.Empty(bag.Items);

        var (action, text, id, price) = StoreRequestMessage.Read(StoreRequestMessage.Write(StoreAction.Buy, "Fulano", itemId, 0));
        Assert.Equal((StoreAction.Buy, "Fulano", itemId, 0L), (action, text, id, price));
    }

    [Fact]
    public void OthersSeeTheStoreName()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        Guid seller = Guid.NewGuid(), viewer = Guid.NewGuid();
        world.UpdatePresence(seller, 1, 500, 575);
        world.UpdateIdentity(seller, "Vendedor", 1);
        world.UpdatePresence(viewer, 1, 520, 575);
        world.UpdateIdentity(viewer, "Cliente", 1);
        world.UpdateStore(seller, "Asas baratas");
        var seen = world.PlayersNear(viewer).Single();
        Assert.Equal("Asas baratas", seen.StoreName);

        var snapshot = new MonstersSnapshot([], [], null, Players: [seen]);
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal("Asas baratas", back.Players!.Single().StoreName);

        world.UpdateStore(seller, "");
        Assert.Equal("", world.PlayersNear(viewer).Single().StoreName);
    }
}
