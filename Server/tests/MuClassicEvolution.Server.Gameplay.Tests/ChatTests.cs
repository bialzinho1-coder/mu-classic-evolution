using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #73 (Era 6b): chat normal (quem está perto), sussurro, guilda e anti-spam.</summary>
public class ChatTests
{
    [Fact]
    public void Parse_UnderstandsEachKind_AndCleansTheText()
    {
        Assert.Equal(new ChatCommand(ChatKind.Normal, "", "olá pessoal"), ChatRules.Parse("  olá   pessoal\n").Command);
        Assert.Equal(new ChatCommand(ChatKind.Whisper, "TesteHeroi", "vem pra Lorencia"), ChatRules.Parse("/w TesteHeroi vem pra Lorencia").Command);
        Assert.Equal(new ChatCommand(ChatKind.Whisper, "Ana", "oi"), ChatRules.Parse("/W Ana oi").Command);
        Assert.Equal(new ChatCommand(ChatKind.Guild, "", "reunião"), ChatRules.Parse("@reunião").Command);
        Assert.Equal(ChatKind.Party, ChatRules.Parse("~bora").Command!.Value.Kind);

        Assert.NotNull(ChatRules.Parse("   ").Error);
        Assert.NotNull(ChatRules.Parse("/w Ana").Error);
        Assert.NotNull(ChatRules.Parse("/w").Error);
        Assert.NotNull(ChatRules.Parse("@").Error);
        Assert.NotNull(ChatRules.Parse("/kick Ana").Error);
        Assert.NotNull(ChatRules.Parse(new string('a', ChatRules.MaxLength + 1)).Error);
        Assert.Null(ChatRules.Parse(new string('a', ChatRules.MaxLength)).Error);
    }

    [Fact]
    public void Rate_AllowsFourEveryTwoSeconds()
    {
        var now = DateTimeOffset.UtcNow;
        var recent = new[] { now.AddSeconds(-0.1), now.AddSeconds(-0.5), now.AddSeconds(-1), now.AddSeconds(-1.5) };
        Assert.False(ChatRules.WithinRate(recent, now));
        Assert.True(ChatRules.WithinRate(recent.Take(3), now));
        Assert.True(ChatRules.WithinRate(recent.Select(t => t.AddSeconds(-1)), now)); // uma já passou dos 2 s
    }

    private static (MonsterWorld World, Guid Me, Guid Near, Guid Far, Guid Noria) World()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var ids = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var (id, name, map, x, y) in new[] { (ids.Item1, "Eu", 1, 500, 575), (ids.Item2, "Perto", 1, 530, 590), (ids.Item3, "Longe", 1, 500, 150), (ids.Item4, "Elfa", 2, 500, 500) })
        {
            world.UpdatePresence(id, map, x, y);
            world.UpdateIdentity(id, name, 1);
        }
        return (world, ids.Item1, ids.Item2, ids.Item3, ids.Item4);
    }

    [Fact]
    public void Normal_GoesToWhoIsNear_AndArrivesOnTheNextPoll()
    {
        var (world, me, near, far, noria) = World();
        var (recipients, line, error) = ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Normal, "", "oi"), []);
        Assert.Null(error);
        Assert.Equal(new HashSet<Guid> { me, near }, recipients.ToHashSet());

        world.EnqueueChat(recipients, line);
        Assert.Equal("oi", Assert.Single(world.Poll(near).Chat!).Text);
        Assert.Empty(world.Poll(near).Chat!);   // entregue uma vez só
        Assert.Empty(world.Poll(far).Chat!);
        Assert.Empty(world.Poll(noria).Chat!);
        Assert.Single(world.Poll(me).Chat!);    // o autor vê a própria fala
    }

    [Fact]
    public void Whisper_FindsByNameInAnyMap_AndRefusesOffline()
    {
        var (world, me, _, _, noria) = World();
        var (recipients, line, error) = ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Whisper, "elfa", "vem"), []);
        Assert.Null(error);
        Assert.Equal(new HashSet<Guid> { me, noria }, recipients.ToHashSet());
        Assert.Equal(("Eu", "Elfa", (byte)ChatKind.Whisper), (line.From, line.To, line.Kind));

        Assert.NotNull(ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Whisper, "Fantasma", "oi"), []).Error);
        Assert.NotNull(ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Whisper, "eu", "oi"), []).Error);
    }

    [Fact]
    public void Guild_GoesToOnlineMembers_AndNeedsAGuild()
    {
        var (world, me, near, far, _) = World();
        var offlineMember = Guid.NewGuid();
        var guild = Guid.NewGuid();
        var (recipients, _, error) = ChatService.Route(world, me, "Eu", guild, new ChatCommand(ChatKind.Guild, "", "oi"), [me, far, offlineMember]);
        Assert.Null(error);
        Assert.Equal(new HashSet<Guid> { me, far }, recipients.ToHashSet()); // "Perto" não é da guilda; o desconectado não recebe
        Assert.DoesNotContain(near, recipients);

        Assert.NotNull(ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Guild, "", "oi"), []).Error);
        Assert.NotNull(ChatService.Route(world, me, "Eu", null, new ChatCommand(ChatKind.Party, "", "oi"), []).Error);
    }
}
