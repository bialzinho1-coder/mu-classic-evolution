using Microsoft.Extensions.Logging.Abstractions;
using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #115: invasões, caixas e o Golden Archer.</summary>
public sealed class InvasionTests115
{
    [Fact]
    public void Schedule_IsEveryFourHours_FromTheOriginalTimes()
    {
        var day = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.FromHours(-3));
        Assert.Equal(day.AddHours(0.5), InvasionRules.NextStart(InvasionKind.Golden, day));
        Assert.Equal(day.AddHours(0.5), InvasionRules.NextStart(InvasionKind.Golden, day.AddMinutes(45))); // ainda acontecendo
        Assert.Equal(day.AddHours(4.5), InvasionRules.NextStart(InvasionKind.Golden, day.AddHours(1)));
        Assert.Equal(day.AddHours(1.5), InvasionRules.NextStart(InvasionKind.RedDragon, day));
    }

    [Fact]
    public void Spawns_AreDormant_OutsideTown_AndOnFreeGround()
    {
        foreach (var map in InvasionRules.Maps)
        {
            var spawns = MonsterCatalog.SpawnsByMap[map].Where(s => InvasionRules.IsInvasionSpawn(s.SpawnId)).ToList();
            Assert.Equal(map == 3 ? 45 : 35, spawns.Count); // 20 (+10 Titans em Devias) + 10 Golden Dragons + 5 Red Dragons
            Assert.All(spawns, s => Assert.True(s.StartsDormant && s.NoRespawn));
            Assert.All(spawns, s => Assert.False(MapObstacles.IsBlocked(map, s.HomeX, s.HomeY) || PkRules.IsSafe(map, s.HomeX, s.HomeY)));
            Assert.Equal(MonsterCatalog.SpawnsByMap[map].Count, MonsterCatalog.SpawnsByMap[map].Select(s => s.SpawnId).Distinct().Count());
        }
    }

    [Fact]
    public void GoldenInvasion_WakesAtItsTime_AndTheSurvivorsVanishAtTheEnd()
    {
        var now = new DateTimeOffset(2026, 12, 2, 0, 29, 0, TimeSpan.FromHours(-3));
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        var service = new InvasionService(world, NullLogger<InvasionService>.Instance, () => now);
        int Awake(int map, string name) => world.Monsters(map).Count(m => m.Name == name && m.Alive);

        service.Tick();
        Assert.Equal(0, Awake(1, "Golden Budge Dragon"));
        now = now.AddMinutes(1);                      // 00:30
        service.Tick();
        Assert.True(service.IsActive(InvasionKind.Golden));
        Assert.Equal(20, Awake(1, "Golden Budge Dragon"));
        Assert.Equal(20, Awake(2, "Golden Goblin"));
        Assert.Equal(10, Awake(3, "Golden Titan"));
        Assert.Equal(10, InvasionRules.Maps.Sum(m => Awake(m, "Golden Dragon"))); // num mapa só
        Assert.Equal(0, InvasionRules.Maps.Sum(m => Awake(m, "Red Dragon")));
        Assert.True(world.Monsters(1).Count(m => m.Name == "Spider" && m.Alive) > 0); // os de sempre continuam

        now = now.AddMinutes(31);                     // 01:01: acabou
        service.Tick();
        Assert.False(service.IsActive(InvasionKind.Golden));
        Assert.Equal(0, Awake(1, "Golden Budge Dragon"));
        now = now.AddMinutes(30);                     // 01:31: Dragão Vermelho
        service.Tick();
        Assert.Equal(5, InvasionRules.Maps.Sum(m => Awake(m, "Red Dragon")));
    }

    [Fact]
    public void Drops_Boxes_AndTheGoldenArcher()
    {
        var random = new Random(1);
        Assert.Contains(InvasionRules.Drops("Golden Budge Dragon", random), d => d.TemplateId == InvasionRules.BoxOfLuck);
        Assert.Contains(InvasionRules.Drops("Golden Dragon", random), d => d == (InvasionRules.BoxOfKundun, 3));
        Assert.All(InvasionRules.Drops("Golden Titan", random), d => Assert.True(d.TemplateId is InvasionRules.Rena or InvasionRules.BoxOfKundun));
        Assert.Contains(InvasionRules.Drops("Red Dragon", random).Single().TemplateId, new[] { JewelRules.Bless, JewelRules.Soul, ChaosMixRules.Chaos });
        Assert.Empty(InvasionRules.Drops("Spider", random));

        for (var seed = 0; seed < 30; seed++)
        {
            var (zen, prize, _) = InvasionRules.OpenBox(InvasionRules.BoxOfLuck, 0, new Random(seed));
            Assert.True(zen > 0 || prize is not null);
            var (kZen, kPrize, excellent) = InvasionRules.OpenBox(InvasionRules.BoxOfKundun, 2, new Random(seed));
            Assert.True(kZen == 100_000 && excellent && kPrize is { } id && ItemCatalog.Templates[id].LevelRequirement <= 100);
        }
        Assert.Equal(0, InvasionRules.PrizesFor(0, 9));
        Assert.Equal(1, InvasionRules.PrizesFor(9, 10));
        Assert.Equal(2, InvasionRules.PrizesFor(5, 25));
        Assert.Equal(NpcKind.GoldenArcher, ShopCatalog.Npcs[InvasionRules.GoldenArcherNpcId].Kind);
        Assert.Equal(3, ShopCatalog.Npcs[InvasionRules.GoldenArcherNpcId].MapId);
    }
}
