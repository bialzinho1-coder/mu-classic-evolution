using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Impõe o cooldown de ataque por personagem (decisão #34, CLASSES_MODERNAS_LVL400.md §4) —
/// evita que um cliente modificado dispare ataques mais rápido que a Velocidade de Ataque
/// permite. Estado em memória, não persistido (reinício do servidor zera o cooldown de todos).
/// </summary>
public sealed class AttackCooldownRegistry
{
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _lastAttackAt = new();

    public bool TryConsumeAttack(Guid characterId, int cooldownMs)
    {
        var now = DateTimeOffset.UtcNow;
        if (_lastAttackAt.TryGetValue(characterId, out var last) && (now - last).TotalMilliseconds < cooldownMs)
        {
            return false;
        }

        _lastAttackAt[characterId] = now;
        return true;
    }
}
