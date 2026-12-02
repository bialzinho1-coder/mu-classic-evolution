using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Decisão #109: paredes, casas, troncos e cercas de Lorencia, Noria e Devias, pro servidor — os monstros
/// não atravessam mais o cenário. A grade (célula de <see cref="Cell"/> unidades lógicas = 0,48 m) é gerada
/// das colisões do próprio cenário por <c>Client/Tools/export_obstacles.gd</c> (MapObstacles.Data.cs).
/// Mapas sem grade (arenas dos eventos, mapas novos) não têm obstáculos.
/// </summary>
public static partial class MapObstacles
{
    public const int Cell = 4;

    /// <summary>Células por lado da grade do mapa (decisão #117: cada mapa tem o seu tamanho).</summary>
    public static int GridSize(int mapId) => MapCatalog.SizeOf(mapId) / Cell;

    // Lazy: o Data fica no outro arquivo (a ordem de inicialização entre arquivos parciais não é garantida).
    private static readonly Lazy<Dictionary<int, byte[]>> LazyGrids = new(() => Data.ToDictionary(kv => kv.Key, kv => Convert.FromBase64String(kv.Value)));
    private static Dictionary<int, byte[]> Grids => LazyGrids.Value;

    public static bool HasGrid(int mapId) => Grids.ContainsKey(mapId);

    public static bool IsBlocked(int mapId, float x, float y)
    {
        if (!Grids.TryGetValue(mapId, out var bits)) return false;
        var size = GridSize(mapId);
        var gx = (int)MathF.Floor(x / Cell);
        var gy = (int)MathF.Floor(y / Cell);
        if (gx < 0 || gy < 0 || gx >= size || gy >= size) return true; // fora do mapa
        var i = gy * size + gx;
        return (bits[i >> 3] >> (i & 7) & 1) == 1;
    }

    /// <summary>Função pro <see cref="MonsterBrain"/> (null = mapa sem obstáculos).</summary>
    public static Func<float, float, bool>? For(int mapId) => HasGrid(mapId) ? (x, y) => IsBlocked(mapId, x, y) : null;
}
