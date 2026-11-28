using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// MP atual por personagem conectado (decisão #42) — efêmero em memória, mesmo padrão de
/// <see cref="AttackCooldownRegistry"/>/<c>EventSession.ArenaShieldDefense</c>. O MP máximo
/// sempre vem de <c>CombatFormulas.MP</c> (decisão #23); este registro só guarda o valor atual.
/// Funciona igual em PvE e PvP (diferente do SD, que só existe dentro de um evento) — reseta ao
/// reconectar, sem regeneração por tempo ainda (pendência, junto da regeneração de SD).
/// </summary>
public sealed class ManaRegistry
{
    private readonly ConcurrentDictionary<Guid, int> _currentMana = new();

    public int GetCurrentMana(Guid characterId, int maxMana) =>
        _currentMana.GetOrAdd(characterId, maxMana);

    public bool TryConsume(Guid characterId, int maxMana, int cost)
    {
        var current = GetCurrentMana(characterId, maxMana);
        if (current < cost)
        {
            return false;
        }

        _currentMana[characterId] = current - cost;
        return true;
    }

    public void Restore(Guid characterId, int maxMana, int amount)
    {
        var current = GetCurrentMana(characterId, maxMana);
        _currentMana[characterId] = Math.Min(maxMana, current + amount);
    }
}
