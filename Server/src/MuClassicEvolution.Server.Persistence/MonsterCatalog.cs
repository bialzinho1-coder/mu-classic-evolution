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
    };
}
