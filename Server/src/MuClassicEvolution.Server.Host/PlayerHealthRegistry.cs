using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// HP atual do personagem fora dos eventos (decisão #64, Era 3) — efêmero em memória, como Mana
/// e AG: começa cheio, cai quando um monstro revida, regenera 1%/s depois de 5 s sem levar dano,
/// e zera = morte (quem chama leva o personagem pra cidade). Também guarda o cooldown do revide
/// de cada monstro contra cada personagem.
/// </summary>
public sealed class PlayerHealthRegistry(Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<Guid, (double Hp, DateTimeOffset At, DateTimeOffset LastDamage)> _hp = new();
    private readonly Dictionary<(Guid Character, int MapId, int SpawnId), DateTimeOffset> _monsterNextAttack = new();
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, double> _regenBonus = new();

    /// <summary>Decisão #107: "recuperação de HP +N%" das asas (por segundo, somado à regeneração normal).</summary>
    public void SetRegenBonus(Guid characterId, double fractionPerSecond)
    {
        lock (_lock)
        {
            if (fractionPerSecond > 0) _regenBonus[characterId] = fractionPerSecond;
            else _regenBonus.Remove(characterId);
        }
    }

    public int GetCurrentHp(Guid characterId, int maxHp)
    {
        lock (_lock) return (int)Math.Ceiling(Current(characterId, maxHp));
    }

    /// <summary>Aplica dano. Devolve o HP que sobrou e se o personagem morreu (aí o HP volta a cheio no registro).</summary>
    public (int Hp, bool Died) ApplyDamage(Guid characterId, int maxHp, int damage)
    {
        lock (_lock)
        {
            var now = _clock();
            var hp = Current(characterId, maxHp) - Math.Max(0, damage);
            if (hp <= 0)
            {
                _hp.Remove(characterId);
                return (0, true);
            }

            _hp[characterId] = (hp, now, now);
            return ((int)Math.Ceiling(hp), false);
        }
    }

    /// <summary>Cura (poção, decisão #68): soma ao HP atual sem passar do máximo. Não mexe no atraso de regeneração.</summary>
    public int Heal(Guid characterId, int maxHp, int amount)
    {
        lock (_lock)
        {
            var now = _clock();
            var current = Current(characterId, maxHp);
            var hp = Math.Min(maxHp, current + Math.Max(0, amount));
            if (hp >= maxHp) _hp.Remove(characterId);
            else _hp[characterId] = (hp, now, _hp.TryGetValue(characterId, out var s) ? s.LastDamage : DateTimeOffset.MinValue);
            return (int)Math.Ceiling(hp);
        }
    }

    /// <summary>Renascer: HP cheio de novo.</summary>
    public void Revive(Guid characterId)
    {
        lock (_lock) _hp.Remove(characterId);
    }

    /// <summary>O monstro pode revidar agora? Se sim, já marca o próximo momento em que poderá.</summary>
    public bool TryMonsterAttack(Guid characterId, int mapId, int spawnId)
    {
        lock (_lock)
        {
            var now = _clock();
            var key = (characterId, mapId, spawnId);
            if (_monsterNextAttack.TryGetValue(key, out var next) && now < next) return false;
            _monsterNextAttack[key] = now + TimeSpan.FromMilliseconds(CombatFormulas.MonsterAttackCooldownMs);
            return true;
        }
    }

    private double Current(Guid characterId, int maxHp)
    {
        if (!_hp.TryGetValue(characterId, out var state)) return maxHp;
        var regenFrom = state.LastDamage + CombatFormulas.HpRegenDelayAfterDamage;
        if (regenFrom < state.At) regenFrom = state.At;
        var seconds = Math.Max(0, (_clock() - regenFrom).TotalSeconds);
        return Math.Min(maxHp, state.Hp + seconds * maxHp * (CombatFormulas.HpRegenFractionPerSecond + _regenBonus.GetValueOrDefault(characterId)));
    }
}
