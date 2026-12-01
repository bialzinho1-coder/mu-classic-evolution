using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// MP atual por personagem conectado (decisão #42) — efêmero em memória. O MP máximo sempre vem
/// de <c>CombatFormulas.MP</c> (decisão #23); este registro só guarda o valor atual. Desde a
/// decisão #64 regenera com o tempo (<see cref="CombatFormulas.MpRegenFractionPerSecond"/>),
/// calculado na hora da leitura — sem laço de atualização.
/// </summary>
public sealed class ManaRegistry(Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<Guid, (double Value, DateTimeOffset At)> _mana = new();
    private readonly Lock _lock = new();

    public int GetCurrentMana(Guid characterId, int maxMana)
    {
        lock (_lock) return (int)Current(characterId, maxMana);
    }

    public bool TryConsume(Guid characterId, int maxMana, int cost)
    {
        lock (_lock)
        {
            var current = Current(characterId, maxMana);
            if (current < cost) return false;
            _mana[characterId] = (current - cost, _clock());
            return true;
        }
    }

    public void Restore(Guid characterId, int maxMana, int amount)
    {
        lock (_lock) _mana[characterId] = (Math.Min(maxMana, Current(characterId, maxMana) + amount), _clock());
    }

    /// <summary>Enche o MP (ao renascer).</summary>
    public void Refill(Guid characterId)
    {
        lock (_lock) _mana.Remove(characterId);
    }

    private double Current(Guid characterId, int maxMana)
    {
        if (!_mana.TryGetValue(characterId, out var state)) return maxMana;
        var seconds = Math.Max(0, (_clock() - state.At).TotalSeconds);
        return Math.Min(maxMana, state.Value + seconds * maxMana * CombatFormulas.MpRegenFractionPerSecond);
    }
}
