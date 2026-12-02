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

/// <summary>Destino do comando /move: o nome que se digita, o mapa e o custo.</summary>
public readonly record struct MoveTarget(string Command, int MapId, long Zen);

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
        new(1, 470, 0, 530, 22, 3, 500, 950),    // Lorencia, estrada norte → Devias (entrada sul)
        new(1, 977, 470, 999, 530, 2, 50, 500),  // Lorencia, estrada leste → Noria (entrada oeste)
        new(2, 0, 470, 22, 530, 1, 950, 500),    // Noria, estrada oeste → Lorencia (entrada leste)
        new(3, 470, 977, 530, 999, 1, 500, 50),  // Devias, estrada sul → Lorencia (entrada norte)
        new(1, 0, 470, 22, 530, CastleSiegeRules.MapId, 500, 950),   // decisão #103: Lorencia, estrada oeste → Vale de Loren
        new(CastleSiegeRules.MapId, 470, 977, 530, 999, 1, 50, 500), // Vale de Loren, saída sul → Lorencia (entrada oeste)
    ];

    public static readonly MoveTarget[] MoveTargets =
    [
        new("lorencia", 1, 2_000),
        new("noria", 2, 2_000),
        new("devias", 3, 2_000),
    ];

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
        var min = MinLevel(toMap, characterClass);
        if (level < min) return $"{MapCatalog.Names[toMap]} exige nível {min}.";
        if (zen < cost) return $"O teleporte custa {cost:N0} Zen.";
        return null;
    }
}
