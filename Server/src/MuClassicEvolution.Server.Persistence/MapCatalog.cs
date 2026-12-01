using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Os 12 mapas aprovados (decisão #24, ver Documentation/WORLD_CONTENT.md). IDs são só a ordem da tabela — não fazem parte da decisão original.</summary>
public static class MapCatalog
{
    public static readonly Dictionary<int, string> Names = new()
    {
        [1] = "Lorencia",
        [2] = "Noria",
        [3] = "Devias",
        [4] = "Dungeon",
        [5] = "Lost Tower",
        [6] = "Atlans",
        [7] = "Tarkan",
        [8] = "Icarus",
        [9] = "Aida",
        [10] = "Kalima",
        [11] = "Kanturu",
        [12] = "Swamp of Calmness",
    };

    /// <summary>
    /// Tamanho de mapa provisório — Documentation/WORLD_CONTENT.md não define dimensões reais
    /// ainda (pendência). Usado só para colocar um limite básico de movimentação.
    /// </summary>
    public const int PlaceholderMapSize = 1000;

    /// <summary>
    /// Onde o personagem renasce ao morrer (decisão #64): a praça de Lorencia, perto da fonte. Por
    /// enquanto vale pra todo mapa (só Lorencia tem cenário); cada cidade ganha o seu ponto quando
    /// Noria/Devias chegarem (Era 6).
    /// </summary>
    public static (int MapId, int X, int Y) RespawnPoint(int mapId) => (1, 500, 575);
}
