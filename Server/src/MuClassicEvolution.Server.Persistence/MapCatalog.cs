using System;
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
    /// Decisão #117: tamanho de cada mapa em unidades lógicas (0 até o tamanho − 1). Os mapas refeitos fiéis ao original
    /// têm os 256 × 256 tiles dele, a <see cref="UnitsPerTile"/> unidades por tile (1 tile ≈ 0,96 m; Lorencia ≈ 246 m);
    /// os que ainda não foram refeitos seguem com o tamanho provisório (<see cref="DefaultMapSize"/>, 120 m).
    /// </summary>
    public const int DefaultMapSize = 1000, UnitsPerTile = 8, OriginalTiles = 256;

    /// <summary>Mapas já no tamanho e na disposição do original (decisão #117) — o resto usa <see cref="DefaultMapSize"/>.</summary>
    private static readonly Dictionary<int, int> Sizes = new()
    {
        [1] = OriginalTiles * UnitsPerTile, // decisão #118: Lorencia, 256 × 256 tiles (≈ 246 m)
    };

    public static int SizeOf(int mapId) => Sizes.TryGetValue(mapId, out var size) ? size : DefaultMapSize;

    /// <summary>O centro do mapa (fica na origem do mundo 3D no cliente).</summary>
    public static int CenterOf(int mapId) => SizeOf(mapId) / 2;

    /// <summary>
    /// Decisão #117: mapa refeito fiel ao original (tamanho e orientação dele: o y cresce pro "norte", e a câmera diagonal
    /// mostra o mapa como no MU — o cliente espelha o eixo y nesses mapas).
    /// </summary>
    public static bool IsFaithful(int mapId) => Sizes.ContainsKey(mapId);

    /// <summary>Tile do original (0–255) → unidade lógica (o meio do tile).</summary>
    public static int FromTile(int tile) => tile * UnitsPerTile + UnitsPerTile / 2;

    /// <summary>Prende a posição dentro do mapa.</summary>
    public static (int X, int Y) Clamp(int mapId, int x, int y)
    {
        var max = SizeOf(mapId) - 1;
        return (Math.Clamp(x, 0, max), Math.Clamp(y, 0, max));
    }

    /// <summary>
    /// Decisão #118: onde se nasce em Lorencia — o meio da área de chegada da cidade no original (OpenMU, licença MIT:
    /// tiles 133–151 × 118–135).
    /// </summary>
    public static readonly (int X, int Y) LorenciaSpawn = (FromTile(144), FromTile(127)); // DEC-139, etapa 4 (conflito C-1): fora da fonte

    /// <summary>
    /// DEC-139, etapa 4 (conflito C-3, decidido pelo Diretor em 2026-12-09): a cidade (zona segura) de Lorencia segue o
    /// desenho da cidade nova — o interior da muralha (com o anel e os vãos dos quatro portões) e as quatro pontes inteiras,
    /// até a cabeceira de fora. Retângulos em tiles, com as pontas incluídas; são o chão da cidade da planta
    /// (Client/Assets/Environment/Lorencia/bloqueio.json, "chao_cidade"). Antes (decisão #118) era um retângulo só,
    /// 95–172 × 89–147. Os mapas provisórios usam o raio em volta do ponto de renascer.
    /// </summary>
    private static readonly (int MinX, int MinY, int MaxX, int MaxY)[] LorenciaTownTiles =
    [
        (111, 105, 156, 150), // interior da muralha, o anel e os vãos dos portões
        (132, 89, 135, 104),  // ponte sul
        (132, 151, 135, 166), // ponte norte
        (96, 126, 110, 129),  // ponte oeste
        (157, 126, 172, 129), // ponte leste
    ];

    private static readonly (int MinX, int MinY, int MaxX, int MaxY)[] LorenciaTown = ToUnits(LorenciaTownTiles);
    private static readonly (int MinX, int MinY, int MaxX, int MaxY)[] NoTown = [];

    private static (int MinX, int MinY, int MaxX, int MaxY)[] ToUnits((int MinX, int MinY, int MaxX, int MaxY)[] tiles)
    {
        var units = new (int MinX, int MinY, int MaxX, int MaxY)[tiles.Length];
        for (var i = 0; i < tiles.Length; i++)
            units[i] = (tiles[i].MinX * UnitsPerTile, tiles[i].MinY * UnitsPerTile,
                tiles[i].MaxX * UnitsPerTile + UnitsPerTile - 1, tiles[i].MaxY * UnitsPerTile + UnitsPerTile - 1);
        return units;
    }

    /// <summary>A cidade dos mapas fiéis ao original, em unidades lógicas (vazia nos outros mapas).</summary>
    public static IReadOnlyList<(int MinX, int MinY, int MaxX, int MaxY)> TownAreas(int mapId) => mapId == 1 ? LorenciaTown : NoTown;

    /// <summary>
    /// O ponto está dentro da cidade do mapa? A única regra da forma da cidade: quem pergunta é <see cref="PkRules.IsSafe"/>.
    /// Cada retângulo vale como intervalo semiaberto [Min, Max + 1): o fim de um tile é o começo do seguinte, então uma
    /// posição fracionária (o cliente usa float) não cai numa fresta entre o interior e uma ponte. Para inteiros dá o
    /// mesmo que Min &lt;= x &lt;= Max.
    /// </summary>
    public static bool IsInTown(int mapId, float x, float y)
    {
        foreach (var a in TownAreas(mapId))
            if (x >= a.MinX && x < a.MaxX + 1 && y >= a.MinY && y < a.MaxY + 1) return true;
        return false;
    }

    /// <summary>A caixa que envolve a cidade (unidades lógicas), ou nulo se o mapa não tem cidade desenhada. Não é a zona segura: é para desenhar o chão provisório e medir a beirada.</summary>
    public static (int MinX, int MinY, int MaxX, int MaxY)? TownArea(int mapId)
    {
        var areas = TownAreas(mapId);
        if (areas.Count == 0) return null;
        var box = areas[0];
        foreach (var a in areas)
            box = (Math.Min(box.MinX, a.MinX), Math.Min(box.MinY, a.MinY), Math.Max(box.MaxX, a.MaxX), Math.Max(box.MaxY, a.MaxY));
        return box;
    }

    /// <summary>
    /// Onde o personagem renasce ao morrer (decisão #64) e aonde o Pergaminho de Retorno leva:
    /// a cidade do mapa — Noria tem a sua desde a decisão #76 (na frente da grande árvore) e Devias
    /// desde a #77; os mapas sem cidade mandam pra cidade de Lorencia (decisão #118: a área de chegada do original).
    /// </summary>
    public static (int MapId, int X, int Y) RespawnPoint(int mapId) => mapId switch
    {
        >= 110 and <= 116 => (3, 500, 585), // decisão #100: quem cai no Blood Castle volta pra Devias
        >= 120 and <= 125 => (2, 500, 585), // decisão #101: do Devil Square volta pra Noria
        2 => (2, 500, 585),
        3 => (3, 500, 585),
        _ => (1, LorenciaSpawn.X, LorenciaSpawn.Y),
    };

    /// <summary>Mapas que já têm cenário (o cliente carrega o de cada um).</summary>
    public static bool HasScenery(int mapId) => mapId is 1 or 2 or 3;
}
