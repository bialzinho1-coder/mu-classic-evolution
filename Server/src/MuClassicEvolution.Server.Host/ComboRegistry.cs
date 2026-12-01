using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Andamento do Combo de cada Blade Knight (decisão #87, <see cref="QuestRules.RegisterCombo"/>), em memória.</summary>
public sealed class ComboRegistry(Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<Guid, QuestRules.ComboState> _states = new();
    private readonly Lock _lock = new();

    /// <summary>Registra o golpe; devolve true se ele fechou o Combo.</summary>
    public bool Register(Guid characterId, int skillId)
    {
        lock (_lock)
        {
            if (!_states.TryGetValue(characterId, out var state)) _states[characterId] = state = new QuestRules.ComboState();
            return QuestRules.RegisterCombo(state, skillId, _clock());
        }
    }
}
