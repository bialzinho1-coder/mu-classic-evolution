using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #95 (Era 12a): troca entre jogadores.</summary>
public class TradeTests
{
    private static Item Bag(int templateId, int x, int y) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y };

    [Fact]
    public void TradeGrid_Is8x4_LikeTheOriginal()
    {
        var armors = Enumerable.Range(0, 5).Select(_ => Bag(2, 0, 0)).ToList(); // armadura 2×3
        Assert.NotNull(TradeRules.Layout(armors.Take(4)));
        Assert.Null(TradeRules.Layout(armors)); // a 5ª não cabe numa grade de 4 linhas
        Assert.NotNull(TradeRules.Layout(Enumerable.Range(0, 32).Select(_ => Bag(31, 0, 0)))); // 32 poções 1×1
        Assert.NotNull(TradeRules.OfferProblem(new Item { Id = Guid.NewGuid(), TemplateId = 2, EquippedSlot = EquipmentSlot.Armor }));
        Assert.Null(TradeRules.OfferProblem(Bag(2, 0, 0)));
    }

    [Fact]
    public void Receiving_NeedsSpace_ButWhatYouGiveFreesIt()
    {
        // Mochila 8×8 cheia de armaduras 2×3 (4 por fileira × 2 fileiras = 8) e poções no resto.
        var receiver = new List<Item>();
        for (var row = 0; row < 2; row++)
        for (var col = 0; col < 4; col++) receiver.Add(Bag(2, col * 2, row * 3));
        for (var x = 0; x < 8; x++) { receiver.Add(Bag(31, x, 6)); receiver.Add(Bag(31, x, 7)); }
        var incoming = new[] { Bag(2, 0, 0) };

        Assert.Null(TradeRules.PlanReceive(receiver, [], incoming));
        var plan = TradeRules.PlanReceive(receiver, [receiver[0].Id], incoming); // dá a primeira armadura: cabe no lugar dela
        Assert.NotNull(plan);
        Assert.Equal((0, 0), plan![incoming[0].Id]);
    }

    [Fact]
    public void Messages_CarryTheTrade()
    {
        var mine = new InventorySnapshot(500, [new InventoryItemInfo(Guid.NewGuid(), 2, "Armadura de Couro", 0, false, 0, 0, 0)]);
        var view = new TradeView(true, "Outro", mine, InventorySnapshot.Empty, 500, 1200, true, false);
        var (ok, message, read, bag) = TradeResponseMessage.Read(TradeResponseMessage.Write(true, "oi", view, mine));
        Assert.True(ok);
        Assert.Equal("oi", message);
        Assert.Equal(("Outro", 500L, 1200L, true, false), (read.Partner, read.MyZen, read.TheirZen, read.MyOk, read.TheirOk));
        Assert.Equal("Armadura de Couro", read.Mine.Items.Single().TemplateName);
        Assert.Single(bag.Items);

        var (action, name, id, amount) = TradeRequestMessage.Read(TradeRequestMessage.Write(TradeAction.SetZen, "", Guid.Empty, 777));
        Assert.Equal((TradeAction.SetZen, "", Guid.Empty, 777L), (action, name, id, amount));

        var snapshot = new MonstersSnapshot([], [], null, TradeInvite: new PartyInviteView(Guid.Empty, "Fulano"), TradeOpen: true);
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal(("Fulano", true), (back.TradeInvite!.Value.InviterName, back.TradeOpen));
    }
}
