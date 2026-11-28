namespace MuClassicEvolution.Server.Persistence;

public readonly record struct MonsterTemplate(int SpawnId, string Name, int Level);

/// <summary>
/// Spawns de monstros por mapa (decisão #24, ver Documentation/WORLD_CONTENT.md, Tier 1).
/// Só o Lorencia (mapa #1) está populado por ora — os demais mapas ficam como pendência,
/// já que todo personagem novo começa lá (ver Character.MapId).
/// </summary>
public static class MonsterCatalog
{
    public static readonly Dictionary<int, List<MonsterTemplate>> SpawnsByMap = new()
    {
        [1] = new List<MonsterTemplate>
        {
            new(0, "Bull Fighter", 5),
            new(1, "Hound", 8),
            new(2, "Spider", 10),
        },

        // Mapas de evento (decisão #32, Documentation/EVENTS_IMPLEMENTATION.md) — chefes únicos.
        [EventMapIds.BloodCastle] = new List<MonsterTemplate> { new(0, "Arcanjo", 30) },
        [EventMapIds.DevilSquare] = new List<MonsterTemplate> { new(0, "Chefe do Diabo", 35) },
    };
}

/// <summary>IDs de mapa reservados para eventos (fora do range 1-12 dos mapas normais de WORLD_CONTENT.md).</summary>
public static class EventMapIds
{
    public const int BloodCastle = 101;
    public const int DevilSquare = 102;
    public const int ChaosCastle = 103;
    public const int CastleSiege = 104;
}
