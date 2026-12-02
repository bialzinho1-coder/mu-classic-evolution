using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #111: bloqueados, anúncios, convite de party só de perto e a hostilidade na janela da guilda.</summary>
public sealed class SocialTests111
{
    private static (MonsterWorld World, Guid[] Ids) World(params (string Name, int Map, int X, int Y)[] people)
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var ids = people.Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < people.Length; i++)
        {
            world.UpdatePresence(ids[i], people[i].Map, people[i].X, people[i].Y);
            world.UpdateIdentity(ids[i], people[i].Name, 1);
            world.UpdateStats(ids[i], new DefenderStats(50, 20, 25, 0));
        }
        return (world, ids);
    }

    [Fact]
    public void BlockCommands_AreParsed()
    {
        Assert.Equal((ChatRules.Block, "Bia"), ChatRules.ParseBlock("/bloquear  Bia"));
        Assert.Equal((ChatRules.Unblock, "Bia"), ChatRules.ParseBlock("/desbloquear Bia"));
        Assert.Equal((ChatRules.ListBlocked, ""), ChatRules.ParseBlock("/bloqueados"));
        Assert.Null(ChatRules.ParseBlock("oi pessoal"));
        Assert.Null(ChatRules.ParseBlock("/w Bia oi"));
    }

    [Fact]
    public void World_KnowsWhoBlockedWhom_AndAnnouncesToEveryone()
    {
        var (world, ids) = World(("Ana", 1, 500, 575), ("Bia", 2, 300, 300));
        world.SetBlocked(ids[0], ["bia"]);
        Assert.True(world.Blocks(ids[0], "Bia"));
        Assert.False(world.Blocks(ids[1], "Ana"));
        world.Announce("O Blood Castle abriu!");
        Assert.All(ids, id => Assert.Contains(world.Poll(id).Chat!, l => l.Kind == (byte)ChatKind.Announcement && l.Text == "O Blood Castle abriu!"));
    }

    [Fact]
    public void PartyInvite_NeedsToBeNear_AndNotBlocked()
    {
        var (world, ids) = World(("Ana", 1, 500, 575), ("Bia", 1, 520, 580), ("Cris", 1, 900, 900), ("Duda", 2, 500, 575));
        var service = new PartyService(new PartyRegistry(), world);
        Assert.False(service.Act(ids[0], PartyAction.Invite, "Cris", Guid.Empty).Success); // longe
        Assert.False(service.Act(ids[0], PartyAction.Invite, "Duda", Guid.Empty).Success); // outro mapa
        world.SetBlocked(ids[1], ["Ana"]);
        Assert.False(service.Act(ids[0], PartyAction.Invite, "Bia", Guid.Empty).Success); // a Bia bloqueou a Ana
        world.SetBlocked(ids[1], []);
        Assert.True(service.Act(ids[0], PartyAction.Invite, "Bia", Guid.Empty).Success);
    }

    [Fact]
    public void GuildView_CarriesTheHostility()
    {
        var view = new GuildView(true, "Lobos", "", "", true, [], Hostile: "Corvos, Ursos", PendingHostilityFrom: "Raposas");
        var (_, _, read) = GuildResponseMessage.Read(GuildResponseMessage.Write(true, "", view));
        Assert.Equal("Corvos, Ursos", read.Hostile);
        Assert.Equal("Raposas", read.PendingHostilityFrom);
    }
}
