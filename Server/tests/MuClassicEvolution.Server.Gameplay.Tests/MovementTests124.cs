using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #124: anda dentro da cidade, corre fora (como no original).</summary>
public class MovementTests124
{
    [Fact]
    public void Lorencia_WalksInTown_RunsInTheField()
    {
        var (x, y) = MapCatalog.LorenciaSpawn;
        Assert.True(MovementRules.WalksAt(1, x, y));
        Assert.Equal(MovementRules.TownWalkSpeed, MovementRules.SpeedAt(1, x, y));
        Assert.False(MovementRules.WalksAt(1, MapCatalog.FromTile(60), MapCatalog.FromTile(127))); // campo dos Hounds
        Assert.Equal(MovementRules.RunSpeed, MovementRules.SpeedAt(1, MapCatalog.FromTile(181), MapCatalog.FromTile(52))); // Bull Fighters
    }

    [Fact]
    public void ProvisionalTowns_UseTheRespawnRadius_AndMapsWithoutTownAlwaysRun()
    {
        var (map, x, y) = MapCatalog.RespawnPoint(2); // Noria
        Assert.True(MovementRules.WalksAt(map, x, y));
        Assert.False(MovementRules.WalksAt(map, x + PkRules.SafeRadius + 1, y));
        Assert.False(MovementRules.WalksAt(110, 500, 585)); // Blood Castle não tem cidade
    }

    [Fact]
    public void TownWalk_IsSlowerThanTheRun()
    {
        Assert.True(MovementRules.TownWalkSpeed < MovementRules.RunSpeed);
        Assert.True(MovementRules.TownWalkSpeed >= MovementRules.RunSpeed / 3); // ainda dá pra atravessar a cidade sem demorar demais
    }
}
