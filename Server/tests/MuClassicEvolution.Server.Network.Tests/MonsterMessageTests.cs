namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #65 — consulta de monstros.</summary>
public class MonsterMessageTests
{
    [Fact]
    public void MonstersSnapshot_RoundTrip()
    {
        var monsters = new List<MonsterView>
        {
            new(0, "Bull Fighter", 5, 433.5f, 883.25f, 65, 125, true, true, true),
            new(2, "Spider", 10, 500f, 967f, 0, 200, false, false, false),
        };
        var hits = new List<MonsterHitInfo> { new(0, 19, false), new(0, 0, true) };
        var snapshot = new MonstersSnapshot(monsters, hits, new RespawnInfo(1, 500, 575));

        var (success, message, read, hp, maxHp) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", snapshot, 158, 177));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal((158, 177), (hp, maxHp));
        Assert.Equal(monsters, read.Monsters);
        Assert.Equal(hits, read.Hits);
        Assert.Equal(snapshot.Died, read.Died);
    }

    [Fact]
    public void Snapshot_CarriesChat_AndChatRequestRoundTrips()
    {
        var chat = new List<ChatLine> { new(1, Guid.NewGuid(), "Ana", "", "olá"), new(2, Guid.NewGuid(), "Bia", "Ana", "psiu") };
        var (_, _, read, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", new MonstersSnapshot([], [], null, [], chat), 1, 1));
        Assert.Equal(chat, read.Chat);
        Assert.Equal("/w Ana oi", ChatRequestMessage.Read(ChatRequestMessage.Write("/w Ana oi")));
        Assert.Equal(1156, (int)GameOpcode.ChatRequest);
    }

    [Fact]
    public void Snapshot_CarriesPartyAndInvite_AndPartyRequestRoundTrips()
    {
        var party = new List<PartyMemberView> { new(Guid.NewGuid(), "Ana", 10, 80, 120, true, true, 1, 512.5f, 570f), new(Guid.NewGuid(), "Bia", 12, 0, 150, false, false, 2, 300f, 400f) };
        var invite = new PartyInviteView(Guid.NewGuid(), "Cris");
        var (_, _, read, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", new MonstersSnapshot([], [], null, [], [], party, invite), 1, 1));
        Assert.Equal(party, read.Party);
        Assert.Equal(invite, read.Invite);

        var id = Guid.NewGuid();
        Assert.Equal((PartyAction.Accept, "", id), PartyRequestMessage.Read(PartyRequestMessage.Write(PartyAction.Accept, "", id)));
        Assert.Equal((PartyAction.Invite, "TesteNovato", Guid.Empty), PartyRequestMessage.Read(PartyRequestMessage.Write(PartyAction.Invite, "TesteNovato")));
        Assert.Equal(1158, (int)GameOpcode.PartyRequest);
    }

    [Fact]
    public void Snapshot_CarriesOtherPlayers()
    {
        var players = new List<PlayerView> { new(Guid.NewGuid(), "TesteVeterano", 1, 380, 520.5f, 560f, false), new(Guid.NewGuid(), "Caído", 3, 12, 510f, 580f, true) };
        var snapshot = new MonstersSnapshot([], [], null, players);
        var (_, _, read, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", snapshot, 1, 1));
        Assert.Equal(players, read.Players);

        var (_, _, empty, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", new MonstersSnapshot([], [], null), 1, 1));
        Assert.Empty(empty.Players!);
    }
}
