using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #102 (Era 14c): Chaos Castle.</summary>
public class ChaosCastleTests
{
    [Fact]
    public void Castles_FollowTheOriginalLevelsAndFees()
    {
        Assert.Equal(0, ChaosCastleRules.CastleFor(CharacterClass.DarkKnight, 14));
        Assert.Equal(1, ChaosCastleRules.CastleFor(CharacterClass.DarkKnight, 49));
        Assert.Equal(2, ChaosCastleRules.CastleFor(CharacterClass.DarkKnight, 50));
        Assert.Equal(2, ChaosCastleRules.CastleFor(CharacterClass.MagicGladiator, 30));
        Assert.Equal(6, ChaosCastleRules.CastleFor(CharacterClass.DarkWizard, 400));
        Assert.Equal((25_000L, 650_000L), (ChaosCastleRules.Fee[1], ChaosCastleRules.Fee[6]));
        Assert.Equal(1, MapCatalog.RespawnPoint(ChaosCastleRules.MapId(4)).MapId); // cai e volta pra Lorencia
    }

    [Fact]
    public void Opens_AtHalfPastEvenHours()
    {
        var at = new DateTimeOffset(2026, 12, 1, 13, 10, 0, TimeSpan.Zero);
        var next = ChaosCastleRules.NextStart(at);
        Assert.Equal((14, 30), (next.Hour, next.Minute));
        Assert.Equal((14, 30), (ChaosCastleRules.NextStart(at.AddHours(1)).Hour, ChaosCastleRules.NextStart(at.AddHours(1)).Minute));
        Assert.Equal(16, ChaosCastleRules.NextStart(new DateTimeOffset(2026, 12, 1, 14, 30, 0, TimeSpan.Zero)).Hour);
    }

    [Fact]
    public void TheCastleShrinks_AsFewerAreLeft()
    {
        Assert.Equal(0, ChaosCastleRules.StageFor(50, 100));
        Assert.Equal(1, ChaosCastleRules.StageFor(39, 100));
        Assert.Equal(2, ChaosCastleRules.StageFor(29, 100));
        Assert.Equal(3, ChaosCastleRules.StageFor(19, 100));
        Assert.True(ChaosCastleRules.InSafeArea(0, 310, 690));
        Assert.False(ChaosCastleRules.InSafeArea(3, 310, 690)); // estágio 3: 450–550
        Assert.True(ChaosCastleRules.InSafeArea(3, 500, 500));
        Assert.Equal(ChaosCastleRules.MonsterCount, ChaosCastleRules.Spawns(1).Count);
        Assert.All(ChaosCastleRules.Spawns(1), s => Assert.True(ChaosCastleRules.InSafeArea(0, s.HomeX, s.HomeY)));
    }

    [Fact]
    public void World_PullsMonstersInside()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var map = ChaosCastleRules.MapId(1);
        world.SetAwake(map, _ => true);
        world.ClampMonsters(map, ChaosCastleRules.SafeArea(3));
        Assert.All(world.Monsters(map).Where(m => m.Alive), m => Assert.True(ChaosCastleRules.InSafeArea(3, m.X, m.Y)));
        // A casa também vem pra dentro: passeando um minuto, ninguém volta pra fora da borda.
        for (var i = 0; i < 600; i++) world.Tick(0.1);
        var (x0, y0, x1, y1) = ChaosCastleRules.SafeArea(3);
        var slack = MonsterBrain.WanderRadius;
        Assert.All(world.Monsters(map).Where(m => m.Alive), m => Assert.True(m.X >= x0 - slack && m.X <= x1 + slack && m.Y >= y0 - slack && m.Y <= y1 + slack));
    }
}
