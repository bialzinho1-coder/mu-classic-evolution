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
        // Decisão #100: os 7 Blood Castles.
        [110] = "Blood Castle 1", [111] = "Blood Castle 2", [112] = "Blood Castle 3", [113] = "Blood Castle 4",
        [114] = "Blood Castle 5", [115] = "Blood Castle 6", [116] = "Blood Castle 7",
        // Decisão #101: as 6 praças do Devil Square.
        [120] = "Devil Square 1", [121] = "Devil Square 2", [122] = "Devil Square 3", [123] = "Devil Square 4", [124] = "Devil Square 5", [125] = "Devil Square 6",
        // Decisão #102: os 6 Chaos Castles.
        [CastleSiegeRules.MapId] = "Vale de Loren", // decisão #103: o castelo do Castle Siege
        [130] = "Chaos Castle 1", [131] = "Chaos Castle 2", [132] = "Chaos Castle 3", [133] = "Chaos Castle 4", [134] = "Chaos Castle 5", [135] = "Chaos Castle 6",
    };

    /// <summary>
    /// Tamanho de mapa provisório — Documentation/WORLD_CONTENT.md não define dimensões reais
    /// ainda (pendência). Usado só para colocar um limite básico de movimentação.
    /// </summary>
    public const int PlaceholderMapSize = 1000;

    /// <summary>
    /// Onde o personagem renasce ao morrer (decisão #64) e aonde o Pergaminho de Retorno leva:
    /// a cidade do mapa — Noria tem a sua desde a decisão #76 (na frente da grande árvore) e Devias
    /// desde a #77; os mapas sem cidade ainda mandam pra praça de Lorencia, perto da fonte.
    /// </summary>
    public static (int MapId, int X, int Y) RespawnPoint(int mapId) => mapId switch
    {
        >= 110 and <= 116 => (3, 500, 585), // decisão #100: quem cai no Blood Castle volta pra Devias
        >= 120 and <= 125 => (2, 500, 585), // decisão #101: do Devil Square volta pra Noria
        2 => (2, 500, 585),
        3 => (3, 500, 585),
        _ => (1, 500, 575),
    };

    /// <summary>Mapas que já têm cenário (o cliente carrega o de cada um).</summary>
    public static bool HasScenery(int mapId) => mapId is 1 or 2 or 3;
}
