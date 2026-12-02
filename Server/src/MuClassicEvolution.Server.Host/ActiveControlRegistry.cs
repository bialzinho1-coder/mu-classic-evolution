using System.Collections.Concurrent;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Estado em memória de controle (CC) ativo por personagem (decisão #48) — mesmo padrão do
/// <see cref="ActiveBuffRegistry"/> (sem tick loop, expiração checada só na leitura), mas para
/// efeitos que RESTRINGEM o alvo em vez de beneficiá-lo. Embute a regra anti-stunlock
/// (SKILLS_CLASSES_MODERNAS_LVL400.md §2): duração máxima de controle de 1,5s, e 3s de imunidade
/// a um novo controle do MESMO TIPO depois — contado a partir da aplicação, não da expiração, o
/// que faz a janela de imunidade cobrir também o próprio tempo em que o controle está ativo.
/// </summary>
public sealed class ActiveControlRegistry
{
    public const double MaxControlDurationSeconds = 1.5;
    public const double ImmunityDurationSeconds = 3.0;

    private readonly record struct ActiveControl(ControlType Type, double Magnitude, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<Guid, List<ActiveControl>> _controlsByCharacter = new();
    private readonly ConcurrentDictionary<(Guid CharacterId, ControlType Type), DateTimeOffset> _immuneUntil = new();

    /// <summary>
    /// Tenta aplicar um controle ao personagem. Recusa (sem aplicar nada) se o personagem ainda
    /// estiver na janela de imunidade ao mesmo tipo — é essa recusa que impede o stunlock.
    /// </summary>
    public bool TryApplyControl(Guid characterId, ControlType type, double magnitude)
    {
        var now = DateTimeOffset.UtcNow;
        if (_immuneUntil.TryGetValue((characterId, type), out var immuneUntil) && immuneUntil > now)
        {
            return false;
        }

        var list = _controlsByCharacter.GetOrAdd(characterId, _ => new List<ActiveControl>());
        lock (list)
        {
            list.RemoveAll(c => c.Type == type);
            list.Add(new ActiveControl(type, magnitude, now + TimeSpan.FromSeconds(MaxControlDurationSeconds)));
        }

        _immuneUntil[(characterId, type)] = now + TimeSpan.FromSeconds(MaxControlDurationSeconds + ImmunityDurationSeconds);
        return true;
    }

    /// <summary>Atordoamento/confusão ativo agora? Bloqueia qualquer ação (ataque normal, habilidade, Buff).</summary>
    public bool IsStunned(Guid characterId) => GetMagnitude(characterId, ControlType.Stun) is not null;

    /// <summary>Decisão #114: o Antídoto tira o gelo (lentidão e congelamento). Devolve se tinha.</summary>
    public bool ClearIce(Guid characterId)
    {
        var had = GetMagnitude(characterId, ControlType.Slow) is not null || GetMagnitude(characterId, ControlType.Stun) is not null;
        if (had && _controlsByCharacter.TryGetValue(characterId, out var list))
            lock (list) list.RemoveAll(c => c.Type is ControlType.Slow or ControlType.Stun);
        return had;
    }

    /// <summary>Magnitude do controle do tipo informado ainda ativo (ex.: fração de lentidão), ou null se não houver.</summary>
    public double? GetMagnitude(Guid characterId, ControlType type)
    {
        if (!_controlsByCharacter.TryGetValue(characterId, out var list))
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        lock (list)
        {
            list.RemoveAll(c => c.ExpiresAt <= now);
            foreach (var control in list)
            {
                if (control.Type == type)
                {
                    return control.Magnitude;
                }
            }

            return null;
        }
    }
}
