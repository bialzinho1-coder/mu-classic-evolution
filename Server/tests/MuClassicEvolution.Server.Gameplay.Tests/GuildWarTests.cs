using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #98 (Era 13b): guerra de guildas.</summary>
public class GuildWarTests
{
    private static (GuildWarService Wars, Func<DateTimeOffset> Clock, Action<TimeSpan> Advance) Make()
    {
        var now = DateTimeOffset.UnixEpoch;
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        return (new GuildWarService(null!, world, () => now), () => now, d => now += d);
    }

    [Fact]
    public void War_NeedsTheRivalToAccept_LastsAnHour_AndCountsKills()
    {
        var (wars, _, advance) = Make();
        Guid wolves = Guid.NewGuid(), bears = Guid.NewGuid(), third = Guid.NewGuid();
        Assert.Null(wars.Declare(wolves, "Lobos", bears));
        Assert.Equal(("Lobos"), wars.PendingFor(bears)!.Value.FromName);
        Assert.False(wars.AtWar(wolves, bears)); // ainda não aceitaram

        var (war, error) = wars.Respond(bears, "Ursos", accept: true);
        Assert.Null(error);
        Assert.True(wars.AtWar(wolves, bears));
        Assert.True(wars.AtWar(bears, wolves));
        Assert.False(wars.AtWar(wolves, third));
        Assert.NotNull(wars.DeclareProblem(third, wolves)); // os Lobos já estão em guerra

        wars.RecordKill(wolves, bears);
        wars.RecordKill(wolves, bears);
        wars.RecordKill(bears, wolves);
        Assert.Equal((2, 1), (war!.KillsA, war.KillsB));
        Assert.Null(wars.RecordKill(wolves, third)); // fora da guerra não conta

        advance(GuildWarService.Duration);
        Assert.False(wars.AtWar(wolves, bears));
        var finished = wars.TakeFinished().Single();
        Assert.Equal("Guerra Lobos × Ursos terminou: Lobos venceu (2 × 1)!", GuildWarService.Result(finished));
        Assert.NotNull(wars.DeclareProblem(bears, wolves)); // 24 h de espera entre as mesmas duas
        advance(GuildWarService.Cooldown);
        Assert.Null(wars.DeclareProblem(bears, wolves));
    }

    [Fact]
    public void Declining_OrWaitingTooLong_StartsNothing()
    {
        var (wars, _, advance) = Make();
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();
        wars.Declare(a, "A", b);
        var (war, error) = wars.Respond(b, "B", accept: false);
        Assert.Null(war);
        Assert.Null(error);
        Assert.False(wars.AtWar(a, b));

        wars.Declare(a, "A", b);
        advance(GuildWarService.RequestLifetime);
        Assert.Null(wars.PendingFor(b));
        Assert.NotNull(wars.Respond(b, "B", true).Error);
    }

    [Fact]
    public void GuildView_CarriesTheWar()
    {
        var view = new GuildView(true, "Lobos", "", "", true, [], "Ursos", 3, 1, 1200, "Corvos");
        var (_, _, read) = GuildResponseMessage.Read(GuildResponseMessage.Write(true, "", view));
        Assert.Equal(("Ursos", 3, 1, 1200, "Corvos"), (read.WarEnemy, read.WarMine, read.WarTheirs, read.WarSecondsLeft, read.PendingWarFrom));
    }
}
