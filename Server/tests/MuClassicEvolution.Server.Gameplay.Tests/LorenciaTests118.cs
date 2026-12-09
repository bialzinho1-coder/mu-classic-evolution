using System;
using System.Linq;
using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #118: Lorencia no tamanho e na disposição do original.</summary>
public class LorenciaTests118
{
    [Fact]
    public void Lorencia_Has256TilesOfTheOriginal_AndTheTownInTheMiddle()
    {
        Assert.Equal(2048, MapCatalog.SizeOf(1));
        Assert.True(MapCatalog.IsFaithful(1));
        var (x, y) = MapCatalog.LorenciaSpawn;
        Assert.True(PkRules.IsSafe(1, x, y));
        Assert.True(PkRules.IsSafe(1, MapCatalog.FromTile(135), MapCatalog.FromTile(127))); // o centro da cidade do original
        Assert.False(PkRules.IsSafe(1, MapCatalog.FromTile(60), MapCatalog.FromTile(127)));  // campo dos Hounds
    }

    [Fact]
    public void Lorencia_HasThe290MonstersOfTheOriginal_InTheirAreas_OutsideTheTown()
    {
        var spawns = MonsterCatalog.SpawnsByMap[1].Where(s => !s.Guard && !InvasionRules.IsInvasionSpawn(s.SpawnId)).ToList();
        Assert.Equal(290, spawns.Count);
        Assert.Equal(spawns.Count, spawns.Select(s => s.SpawnId).Distinct().Count());
        foreach (var (name, x1, x2, y1, y2, count) in MonsterCatalog.LorenciaAreas.GroupBy(a => a.Name).Select(g => g.First()))
            Assert.Equal(MonsterCatalog.LorenciaAreas.Where(a => a.Name == name).Sum(a => a.Count), spawns.Count(s => s.Name == name));
        Assert.All(spawns, s =>
        {
            Assert.False(PkRules.IsSafe(1, s.HomeX, s.HomeY), $"{s.Name} {s.SpawnId} nasce na cidade");
            Assert.Contains(MonsterCatalog.LorenciaAreas, a => a.Name == s.Name
                && s.HomeX >= a.X1 * 8 && s.HomeX < (a.X2 + 1) * 8 && s.HomeY >= a.Y1 * 8 && s.HomeY < (a.Y2 + 1) * 8);
            Assert.Equal(MonsterStatsCatalog.ByName[s.Name].Level, s.Level);
        });
        Assert.Equal(45, spawns.Count(s => s.Name == "Hound"));
        Assert.Equal(60, spawns.Count(s => s.Name == "Budge Dragon"));
    }

    [Fact]
    public void Lorencia_NpcsAreInTown_AndTheFiveGuardsStandAtTheEntrances()
    {
        // O Armeiro fica fora da cidade por pedido do Diretor (2026-12-09, como no MU original): ArmorerShopTests confere o lugar dele.
        var npcs = ShopCatalog.Npcs.Values.Where(n => n.MapId == 1 && n.NpcId != ShopCatalog.ArmorerNpcId).ToList();
        Assert.All(npcs, n => Assert.True(PkRules.IsSafe(1, n.X, n.Y), $"{n.Name} fora da cidade"));
        Assert.Equal((MapCatalog.FromTile(116), MapCatalog.FromTile(141)), (ShopCatalog.Npcs[1].X, ShopCatalog.Npcs[1].Y)); // Hanzo
        var guards = MonsterCatalog.SpawnsByMap[1].Where(s => s.Guard).ToList();
        Assert.Equal(5, guards.Count);
        Assert.All(guards, g => Assert.False(PkRules.IsSafe(1, g.HomeX, g.HomeY)));
        Assert.All(guards, g => Assert.True(MapCatalog.TownArea(1) is { } t
            && g.HomeX >= t.MinX - 16 && g.HomeX <= t.MaxX + 16 && g.HomeY >= t.MinY - 16 && g.HomeY <= t.MaxY + 16)); // na beirada da cidade
    }

    [Fact]
    public void Client_GetsOnlyTheMonstersNearby()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var hero = Guid.NewGuid();
        var (x, y) = MapCatalog.LorenciaSpawn;
        world.UpdatePresence(hero, 1, x, y);
        var seen = world.Poll(hero).Monsters;
        Assert.InRange(seen.Count, 1, 289);
        Assert.All(seen, m => Assert.True((m.X - x) * (m.X - x) + (m.Y - y) * (m.Y - y) <= MonsterWorld.MonsterViewRange * MonsterWorld.MonsterViewRange));
    }
}
