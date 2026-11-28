using System.Collections.Concurrent;
using System.Linq;
using MuClassicEvolution.Server.Network;

namespace MuClassicEvolution.Server.Host;

public sealed class EventSession
{
    public required EventType EventType { get; init; }
    public DateTimeOffset Deadline { get; init; }
    public required int PreviousMapId { get; init; }
    public required int PreviousX { get; init; }
    public required int PreviousY { get; init; }

    /// <summary>Só usado no Chaos Castle (PvP) — HP restante na arena, separado do HP de combate PvE.</summary>
    public int ArenaHp { get; set; }

    /// <summary>
    /// Shield Defense (decisão #34, CLASSES_MODERNAS_LVL400.md §3) — usado no Chaos Castle e no
    /// Castle Siege, os dois contextos com HP de PvP de verdade. Absorvido antes do ArenaHp.
    /// </summary>
    public int ArenaShieldDefense { get; set; }
}

/// <summary>
/// Estado em memória de quem está em um evento (decisão #32, Documentation/EVENTS_IMPLEMENTATION.md).
/// Sem persistência — se o servidor reiniciar, todo mundo é considerado fora de evento
/// (pendência: isso deixaria o personagem "presos" no mapa de evento até sair manualmente).
/// </summary>
public sealed class EventSessionRegistry
{
    private readonly ConcurrentDictionary<Guid, EventSession> _sessions = new();

    public bool TryGet(Guid characterId, out EventSession session) => _sessions.TryGetValue(characterId, out session!);

    public void Set(Guid characterId, EventSession session) => _sessions[characterId] = session;

    public void Remove(Guid characterId) => _sessions.TryRemove(characterId, out _);

    /// <summary>IDs de personagem com sessão ativa de um tipo de evento (ex.: ver quem ainda está no Castle Siege).</summary>
    public IEnumerable<Guid> GetActiveCharacterIds(EventType eventType) =>
        _sessions.Where(kv => kv.Value.EventType == eventType).Select(kv => kv.Key).ToList();
}
