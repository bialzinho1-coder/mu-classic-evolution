using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Cooldown por habilidade (Etapa 4c, decisão #44) — cada uma das 6 habilidades de uma classe
/// tem seu próprio cooldown independente das outras (diferente de <see cref="AttackCooldownRegistry"/>,
/// que é 1 cooldown por personagem para o ataque normal). Efêmero em memória, mesmo padrão dos
/// demais registros de combate — reinício do servidor zera o cooldown de todos.
/// </summary>
public sealed class SkillCooldownRegistry
{
    private readonly ConcurrentDictionary<(Guid CharacterId, int SkillId), DateTimeOffset> _lastUsedAt = new();

    public bool TryConsumeSkill(Guid characterId, int skillId, int cooldownMs)
    {
        var key = (characterId, skillId);
        var now = DateTimeOffset.UtcNow;
        if (_lastUsedAt.TryGetValue(key, out var last) && (now - last).TotalMilliseconds < cooldownMs)
        {
            return false;
        }

        _lastUsedAt[key] = now;
        return true;
    }
}
