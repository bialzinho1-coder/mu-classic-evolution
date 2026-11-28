using System.Collections.Concurrent;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Ability Gauge (AG) atual por personagem conectado (Etapa 4d, decisão #37/#44) — efêmero em
/// memória, mesmo padrão de <see cref="ManaRegistry"/>. Diferente do MP, começa em 0 (só se
/// ganha lutando, não regenera parado). AG máximo vem de <see cref="CombatFormulas.AbilityGaugeMax"/>.
/// </summary>
public sealed class AbilityGaugeRegistry
{
    private readonly ConcurrentDictionary<Guid, int> _currentAg = new();

    public int GetCurrentAg(Guid characterId) => _currentAg.GetOrAdd(characterId, 0);

    public void GainOnAttackDealt(Guid characterId, int maxAg)
    {
        var current = GetCurrentAg(characterId);
        _currentAg[characterId] = Math.Min(maxAg, current + CombatFormulas.AbilityGaugeGainOnAttackDealt);
    }

    public void GainOnAttackTaken(Guid characterId, int maxAg)
    {
        var current = GetCurrentAg(characterId);
        _currentAg[characterId] = Math.Min(maxAg, current + CombatFormulas.AbilityGaugeGainOnAttackTaken);
    }

    public bool TryConsume(Guid characterId, int cost)
    {
        var current = GetCurrentAg(characterId);
        if (current < cost)
        {
            return false;
        }

        _currentAg[characterId] = current - cost;
        return true;
    }
}
