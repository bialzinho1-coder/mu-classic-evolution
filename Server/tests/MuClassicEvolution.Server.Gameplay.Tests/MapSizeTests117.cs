using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #117: tamanho por mapa, tiles do original e a grade de obstáculos de cada mapa.</summary>
public class MapSizeTests117
{
    [Fact]
    public void Maps_not_yet_rebuilt_keep_the_provisional_size()
    {
        Assert.Equal(MapCatalog.DefaultMapSize, MapCatalog.SizeOf(2));
        Assert.Equal(500, MapCatalog.CenterOf(2));
        Assert.False(MapCatalog.IsFaithful(2));
        Assert.Equal(MapCatalog.DefaultMapSize / MapObstacles.Cell, MapObstacles.GridSize(2));
    }

    [Fact]
    public void Original_tiles_map_to_the_middle_of_eight_logical_units()
    {
        Assert.Equal(2048, MapCatalog.OriginalTiles * MapCatalog.UnitsPerTile);
        Assert.Equal(4, MapCatalog.FromTile(0));
        Assert.Equal(135 * 8 + 4, MapCatalog.FromTile(135));
    }

    [Fact]
    public void Clamp_keeps_positions_inside_the_map()
    {
        var max = MapCatalog.SizeOf(2) - 1;
        Assert.Equal((0, max), MapCatalog.Clamp(2, -50, 5000));
        Assert.Equal((10, 20), MapCatalog.Clamp(2, 10, 20));
    }
}
