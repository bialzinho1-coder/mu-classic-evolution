using System.Collections.Concurrent;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Buffs ativos por personagem (decisão #47) — efêmero em memória, mesmo padrão de
/// <see cref="ManaRegistry"/>/<see cref="AbilityGaugeRegistry"/>. Expiração é checada sob
/// demanda a cada consulta (<see cref="GetMagnitude"/>), sem loop de tick em background.
/// Reaplicar o mesmo buff (mesmo <c>skillId</c>) renova a duração em vez de empilhar.
/// </summary>
public sealed class ActiveBuffRegistry
{
    private readonly record struct ActiveBuff(int SkillId, BuffEffectType EffectType, double Magnitude, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<Guid, List<ActiveBuff>> _buffsByCharacter = new();

    public void Apply(Guid characterId, int skillId, BuffEffectType effectType, double magnitude, int durationSeconds)
    {
        var list = _buffsByCharacter.GetOrAdd(characterId, _ => new List<ActiveBuff>());
        lock (list)
        {
            list.RemoveAll(b => b.SkillId == skillId);
            list.Add(new ActiveBuff(skillId, effectType, magnitude, DateTimeOffset.UtcNow + TimeSpan.FromSeconds(durationSeconds)));
        }
    }

    /// <summary>Soma a magnitude de todos os buffs ativos (não expirados) do tipo pedido — remove os expirados no processo.</summary>
    public double GetMagnitude(Guid characterId, BuffEffectType effectType)
    {
        if (!_buffsByCharacter.TryGetValue(characterId, out var list))
        {
            return 0;
        }

        var now = DateTimeOffset.UtcNow;
        lock (list)
        {
            list.RemoveAll(b => b.ExpiresAt <= now);
            var total = 0.0;
            foreach (var buff in list)
            {
                if (buff.EffectType == effectType)
                {
                    total += buff.Magnitude;
                }
            }

            return total;
        }
    }
}
