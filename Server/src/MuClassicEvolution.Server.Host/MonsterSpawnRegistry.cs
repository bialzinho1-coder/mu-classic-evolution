using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Estado em memória do HP atual de cada spawn de monstro. Esqueleto simples: sem
/// persistência, sem tempo de respawn (morre e já pode ser atacado de novo, "respawn
/// instantâneo" — pendência de design) e sem sincronização entre jogadores (cada ataque só
/// é visível para quem o desferiu — ver Documentation/DECISIONS.md).
/// </summary>
public sealed class MonsterSpawnRegistry
{
    private readonly ConcurrentDictionary<(int MapId, int SpawnId), int> _currentHp = new();

    public int GetCurrentHp(int mapId, int spawnId, int maxHp)
    {
        return _currentHp.GetOrAdd((mapId, spawnId), _ => maxHp);
    }

    public void SetCurrentHp(int mapId, int spawnId, int hp)
    {
        _currentHp[(mapId, spawnId)] = hp;
    }
}
