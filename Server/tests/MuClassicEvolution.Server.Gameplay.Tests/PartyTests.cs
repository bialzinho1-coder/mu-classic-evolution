using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #74 (Era 6c): party de até 5, convite de 15 s, líder, XP dividida e chat ~.</summary>
public class PartyTests
{
    private static (MonsterWorld World, Guid[] Ids) World(params (string Name, int Map, int X, int Y, int Level)[] people)
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var ids = people.Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < people.Length; i++)
        {
            world.UpdatePresence(ids[i], people[i].Map, people[i].X, people[i].Y);
            world.UpdateIdentity(ids[i], people[i].Name, 1);
            world.UpdateStats(ids[i], new DefenderStats(people[i].Level, 20, 25, 0));
        }
        return (world, ids);
    }

    [Fact]
    public void Invite_Accept_BuildsAPartyWithTheInviterAsLeader()
    {
        var parties = new PartyRegistry();
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.Null(parties.Invite(a, b));
        Assert.Equal(a, parties.PendingInvite(b));
        var (members, error) = parties.Accept(b, a);
        Assert.Null(error);
        Assert.Equal(new[] { a, b }, members);
        Assert.Null(parties.PendingInvite(b));

        Assert.NotNull(parties.Invite(b, c));  // só o líder convida
        Assert.NotNull(parties.Invite(a, b));  // já está numa party
        Assert.NotNull(parties.Invite(a, a));
        Assert.Equal(new[] { a, b }, parties.MembersOf(b));
    }

    [Fact]
    public void Invite_ExpiresAfter15s_AndPartyCapsAt5()
    {
        var now = DateTimeOffset.UtcNow;
        var parties = new PartyRegistry(() => now);
        var leader = Guid.NewGuid();
        var late = Guid.NewGuid();
        parties.Invite(leader, late);
        now += TimeSpan.FromSeconds(16);
        Assert.Null(parties.PendingInvite(late));
        Assert.NotNull(parties.Accept(late, leader).Error);

        for (var i = 0; i < 4; i++)
        {
            var member = Guid.NewGuid();
            parties.Invite(leader, member);
            Assert.Null(parties.Accept(member, leader).Error);
        }
        Assert.Equal(5, parties.MembersOf(leader).Count);
        Assert.NotNull(parties.Invite(leader, Guid.NewGuid()));
    }

    [Fact]
    public void Leave_PassesLeadership_AndTwoBecomeNone()
    {
        var parties = new PartyRegistry();
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        parties.Invite(a, b); parties.Accept(b, a);
        parties.Invite(a, c); parties.Accept(c, a);

        Assert.Equal(new[] { b, c }, parties.Leave(a)); // b vira líder
        Assert.Null(parties.Kick(b, c) is null ? null : "erro");
        Assert.Empty(parties.MembersOf(b));              // sobrou um: acabou
        Assert.Empty(parties.MembersOf(c));
        Assert.NotNull(parties.Kick(b, c));
    }

    [Fact]
    public void Shares_SplitByLevel_WithBonusPerExtraMember()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(1_000, PartyRegistry.Shares(1_000, [(a, 50)])[a]);
        var shares = PartyRegistry.Shares(1_000, [(a, 300), (b, 100)]); // total 1.050
        Assert.Equal(787, shares[a]);
        Assert.Equal(262, shares[b]);
        var five = Enumerable.Range(0, 5).Select(_ => (Guid.NewGuid(), 10)).ToList();
        Assert.All(PartyRegistry.Shares(1_000, five).Values, v => Assert.Equal(243, v)); // #108: 1.000 × 1,05⁴ = 1.215 / 5
    }

    [Fact]
    public void Eligible_IsAliveSameMapAndNear()
    {
        var (world, ids) = World(("Matador", 1, 500, 575, 100), ("Perto", 1, 520, 600, 50), ("Longe", 1, 500, 150, 50), ("Noria", 2, 500, 575, 50));
        var eligible = world.PartyEligible(ids[0], ids);
        Assert.Equal(new HashSet<Guid> { ids[0], ids[1] }, eligible.Select(e => e.Id).ToHashSet());
        Assert.Contains((ids[1], 50), eligible);
    }

    [Fact]
    public void Service_InviteByName_Accept_PartyChat_AndNotices()
    {
        var (world, ids) = World(("Ana", 1, 500, 575, 10), ("Bia", 1, 510, 580, 12), ("Cris", 1, 500, 575, 8));
        var parties = new PartyRegistry();
        var service = new PartyService(parties, world);

        Assert.False(service.Act(ids[0], PartyAction.Invite, "Fantasma", Guid.Empty).Success);
        Assert.True(service.Act(ids[0], PartyAction.Invite, "bia", Guid.Empty).Success);
        Assert.True(service.Act(ids[1], PartyAction.Accept, "", ids[0]).Success);
        Assert.Contains(world.Poll(ids[1]).Chat!, l => l.Kind == (byte)ChatKind.System && l.Text.Contains("Bia entrou"));

        var (recipients, _, error) = ChatService.Route(world, ids[0], "Ana", null, new ChatCommand(ChatKind.Party, "", "bora"), [], parties.MembersOf(ids[0]));
        Assert.Null(error);
        Assert.Equal(new HashSet<Guid> { ids[0], ids[1] }, recipients.ToHashSet());
        Assert.NotNull(ChatService.Route(world, ids[2], "Cris", null, new ChatCommand(ChatKind.Party, "", "oi"), [], parties.MembersOf(ids[2])).Error);

        Assert.True(service.Act(ids[0], PartyAction.Kick, "Bia", Guid.Empty).Success);
        Assert.Empty(parties.MembersOf(ids[0]));
        Assert.False(service.Act(ids[0], PartyAction.Leave, "", Guid.Empty).Success);
    }

    [Fact]
    public void OfflineMember_LeavesTheParty()
    {
        var now = DateTimeOffset.UtcNow;
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), () => now, new FixedRandom(0.5));
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        foreach (var (id, name) in new[] { (a, "Ana"), (b, "Bia") })
        {
            world.UpdatePresence(id, 1, 500, 575);
            world.UpdateIdentity(id, name, 1);
        }
        var parties = new PartyRegistry(() => now);
        parties.Invite(a, b); parties.Accept(b, a);

        now += TimeSpan.FromSeconds(7);
        world.UpdatePresence(a, 1, 500, 575); // Ana continua; Bia some (sem sinal há 7 s)
        world.Tick(0.1);
        PartyService.DropOffline(parties, world, a);
        Assert.Empty(parties.MembersOf(a));
    }
}
