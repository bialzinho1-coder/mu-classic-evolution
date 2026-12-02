using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// AG atual de cada personagem (decisão #105, como no original): em memória, começa cheia e recarrega a cada 3 s pelo
/// <see cref="VitalsRegenTicker"/> (5% do máximo no DK, 3% nas outras classes, +2, +3 na cidade). As habilidades gastam.
/// O máximo vem de quem consulta (os atributos mudam com itens e pontos) e fica guardado pra recarga.
/// </summary>
public sealed class AbilityGaugeRegistry
{
    private readonly Dictionary<Guid, (double Ag, int Max, CharacterClass Class, int Bonus)> _ag = new();
    private readonly Lock _lock = new();

    /// <summary>AG atual (cheia na primeira vez). Guarda o máximo e a classe pra recarga.</summary>
    public int GetCurrentAg(Guid characterId, int maxAg, CharacterClass characterClass, int recoveryBonus = 0)
    {
        lock (_lock)
        {
            var ag = _ag.TryGetValue(characterId, out var s) ? Math.Min(s.Ag, maxAg) : maxAg;
            _ag[characterId] = (ag, maxAg, characterClass, recoveryBonus); // #107: "recuperação de AG +N" do Ancient
            return (int)ag;
        }
    }

    public bool TryConsume(Guid characterId, int cost)
    {
        lock (_lock)
        {
            if (!_ag.TryGetValue(characterId, out var s) || s.Ag < cost) return false;
            _ag[characterId] = (s.Ag - cost, s.Max, s.Class, s.Bonus);
            return true;
        }
    }

    /// <summary>Recarga de um tique (3 s) pra quem está conectado.</summary>
    public void Tick(Func<Guid, bool?> inSafeZone)
    {
        lock (_lock)
            foreach (var id in _ag.Keys.ToList())
            {
                if (inSafeZone(id) is not { } safe) continue; // desconectado: fica como está
                var s = _ag[id];
                if (s.Ag < s.Max) _ag[id] = (Math.Min(s.Max, s.Ag + VitalsRules.AgPerTick(s.Class, s.Max, safe) + s.Bonus), s.Max, s.Class, s.Bonus);
            }
    }
}

/// <summary>
/// SD atual de cada personagem (decisão #105, como no original): começa cheio, segura 90% do dano de outro jogador e recarrega
/// na cidade depois de 10 s sem apanhar (cada vez mais rápido, até 3× aos 25 s). Fora da cidade, só com a poção de SD.
/// </summary>
public sealed class ShieldRegistry(Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<Guid, (double Sd, int Max, DateTimeOffset LastHit)> _sd = new();
    private readonly Lock _lock = new();

    public int GetCurrentSd(Guid characterId, int maxSd)
    {
        lock (_lock)
        {
            var (sd, lastHit) = _sd.TryGetValue(characterId, out var s) ? (Math.Min(s.Sd, maxSd), s.LastHit) : (maxSd, DateTimeOffset.MinValue);
            _sd[characterId] = (sd, maxSd, lastHit);
            return (int)sd;
        }
    }

    /// <summary>Golpe de outro jogador: o SD segura a parte dele e o resto vai pro HP. Devolve (dano no SD, dano no HP, SD que sobrou).</summary>
    public (int ToSd, int ToHp, int Sd) Absorb(Guid characterId, int maxSd, int damage)
    {
        lock (_lock)
        {
            var current = _sd.TryGetValue(characterId, out var s) ? Math.Min(s.Sd, maxSd) : maxSd;
            var (toSd, toHp) = VitalsRules.Split(damage, (int)current);
            _sd[characterId] = (current - toSd, maxSd, _clock());
            return (toSd, toHp, (int)(current - toSd));
        }
    }

    /// <summary>Poção de SD: soma uma parte do máximo.</summary>
    public int Restore(Guid characterId, int maxSd, int amount)
    {
        lock (_lock)
        {
            var (current, lastHit) = _sd.TryGetValue(characterId, out var s) ? (Math.Min(s.Sd, maxSd), s.LastHit) : (maxSd, DateTimeOffset.MinValue);
            var sd = Math.Min(maxSd, current + Math.Max(0, amount));
            _sd[characterId] = (sd, maxSd, lastHit);
            return (int)sd;
        }
    }

    /// <summary>Caiu e renasceu: SD cheio de novo.</summary>
    public void Refill(Guid characterId)
    {
        lock (_lock) _sd.Remove(characterId);
    }

    /// <summary>Recarga de um segundo: só na cidade e depois de 10 s sem apanhar.</summary>
    public void Tick(Func<Guid, bool?> inSafeZone)
    {
        lock (_lock)
        {
            var now = _clock();
            foreach (var id in _sd.Keys.ToList())
            {
                var s = _sd[id];
                if (s.Sd >= s.Max || inSafeZone(id) != true) continue;
                var regen = VitalsRules.SdRegenPerSecond(s.Max, (now - s.LastHit).TotalSeconds);
                if (regen > 0) _sd[id] = (Math.Min(s.Max, s.Sd + regen), s.Max, s.LastHit);
            }
        }
    }
}

/// <summary>Relógio da recarga (decisão #105): SD a cada segundo, AG a cada 3 s; a cidade é a zona segura do mapa.</summary>
public sealed class VitalsRegenTicker(AbilityGaugeRegistry ability, ShieldRegistry shield, MonsterWorld world, ILogger<VitalsRegenTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var tick = 0;
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                bool? InSafeZone(Guid id) => world.Info(id) is { Dead: false } p ? PkRules.IsSafe(p.MapId, p.X, p.Y) : null;
                shield.Tick(InSafeZone);
                if (++tick % VitalsRules.AgTickSeconds == 0) ability.Tick(InSafeZone);
            }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogWarning(e, "Falha na recarga de SD/AG."); }
        }
    }
}
