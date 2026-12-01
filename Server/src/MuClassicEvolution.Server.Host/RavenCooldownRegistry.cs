using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>Intervalo entre os ataques do Corvo Sombrio (decisão #82), separado do ataque do próprio Dark Lord.</summary>
public sealed class RavenCooldownRegistry
{
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _last = new();

    public bool TryConsume(Guid characterId, int intervalMs)
    {
        var now = DateTimeOffset.UtcNow;
        if (_last.TryGetValue(characterId, out var last) && (now - last).TotalMilliseconds < intervalMs) return false;
        _last[characterId] = now;
        return true;
    }
}
