using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Saída de um mapa: chegar na área (unidades lógicas) leva pro ponto de chegada do outro mapa.</summary>
public readonly record struct MapGate(int FromMap, int MinX, int MinY, int MaxX, int MaxY, int ToMap, int ToX, int ToY)
{
    public bool Contains(int x, int y, int tolerance = 0) =>
        x >= MinX - tolerance && x <= MaxX + tolerance && y >= MinY - tolerance && y <= MaxY + tolerance;
}

/// <summary>Destino do comando /move: o nome que se digita, o mapa, o custo e (opcional) o ponto de chegada — sem ele, a cidade do mapa.</summary>
public readonly record struct MoveTarget(string Command, int MapId, long Zen, int X = -1, int Y = -1);

public enum TravelKind : byte
{
    Gate = 1,
    Move = 2,
}

/// <summary>
/// Viagem entre mapas (decisão #77, Era 6f), como no MU: as estradas que saem da cidade levam ao
/// mapa vizinho (Lorencia norte → Devias, Lorencia leste → Noria, e a volta), e o comando
/// "/move Nome" teleporta pra cidade do mapa pagando Zen. Noria e Devias pedem nível 10, como no
/// original. Arquivo puro, compartilhado com o cliente (que detecta o portão e mostra os erros).
/// </summary>
public static class MapTravelRules
{
    public static readonly MapGate[] Gates =
    [
        // Decisão #118: as saídas de Lorencia nos tiles do original (OpenMU, licença MIT); a chegada fica um pouco pra dentro.
        new(1, Tile(5), Tile(38), TileEnd(6), TileEnd(41), 3, 500, 950),      // Lorencia → Devias (tiles 5–6 × 38–41)
        new(1, Tile(213), Tile(246), TileEnd(217), TileEnd(247), 2, 50, 500), // Lorencia → Noria (tiles 213–217 × 246–247)
        new(1, Tile(121), Tile(232), TileEnd(123), TileEnd(233), 4, 500, 500), // Lorencia → Dungeon (tiles 121–123 × 232–233; ainda fechado)
        new(2, 0, 470, 22, 530, 1, MapCatalog.FromTile(215), MapCatalog.FromTile(239)), // Noria, estrada oeste → Lorencia (perto da saída pra Noria)
        new(3, 470, 977, 530, 999, 1, MapCatalog.FromTile(14), MapCatalog.FromTile(39)), // Devias, estrada sul → Lorencia (perto da saída pra Devias)
        // Decisão #103 + #118: o Vale de Loren não tem estrada em Lorencia no original — vai-se por "/move vale"; a saída sul volta pra cidade.
        new(CastleSiegeRules.MapId, 470, 977, 530, 999, 1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y),
    ];

    public static readonly MoveTarget[] MoveTargets =
    [
        new("lorencia", 1, 2_000),
        new("noria", 2, 2_000),
        new("devias", 3, 2_000),
        new("vale", CastleSiegeRules.MapId, 2_000, 500, 950), // decisão #118: o Vale de Loren (a entrada sul)
    ];

    private static int Tile(int tile) => tile * MapCatalog.UnitsPerTile;
    private static int TileEnd(int tile) => tile * MapCatalog.UnitsPerTile + MapCatalog.UnitsPerTile - 1;

    /// <summary>Mapas que ainda não foram feitos (os portões existem, mas não deixam passar).</summary>
    public static bool IsClosed(int mapId) => mapId is >= 4 and <= 12;

    /// <summary>Nível mínimo pra entrar no mapa (portão ou /move). Noria é a cidade natal da elfa (decisão #78): pra ela, nível 1.</summary>
    public static int MinLevel(int mapId, CharacterClass characterClass = CharacterClass.DarkKnight) => mapId switch
    {
        2 when characterClass == CharacterClass.FairyElf => 1,
        2 or 3 => 10,
        _ => 1,
    };

    /// <summary>Portão em que a posição está (o servidor aceita uma folga, porque a posição chega em passos).</summary>
    public static MapGate? GateAt(int mapId, int x, int y, int tolerance = 0) =>
        Gates.Cast<MapGate?>().FirstOrDefault(g => g!.Value.FromMap == mapId && g.Value.Contains(x, y, tolerance));

    public static MoveTarget? FindMove(string name) =>
        MoveTargets.Cast<MoveTarget?>().FirstOrDefault(t => t!.Value.Command.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string MoveList => string.Join(", ", MoveTargets.Select(t => $"{MapCatalog.Names[t.MapId]} ({t.Zen:N0} Zen)"));

    /// <summary>Por que não pode ir (nulo = pode).</summary>
    public static string? Problem(int level, int toMap, long zen = 0, long cost = 0, CharacterClass characterClass = CharacterClass.DarkKnight)
    {
        if (IsClosed(toMap)) return $"{MapCatalog.Names[toMap]} ainda não está aberto.";
        var min = MinLevel(toMap, characterClass);
        if (level < min) return $"{MapCatalog.Names[toMap]} exige nível {min}.";
        if (zen < cost) return $"O teleporte custa {cost:N0} Zen.";
        return null;
    }
}
