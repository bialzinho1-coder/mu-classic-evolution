using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// PvP no mundo aberto, PK e a penalidade de morte (decisão #94, Era 11), como no original (referência: OpenMU, licença MIT):
/// fora da cidade qualquer um ataca outro jogador (Ctrl+clique). Quem mata um jogador comum sobe um degrau — <b>aviso</b>,
/// <b>PK 1</b>, <b>PK 2</b> — e cada degrau dura 3 horas jogando (matar monstros encurta). Matar um PK não pune, e quem foi
/// atacado primeiro tem <b>legítima defesa</b> contra o agressor. O PK (a partir do PK 1) não compra nem vende nos NPCs e
/// não usa o teletransporte pago. Ao morrer perde parte da XP do nível e do Zen (mais quanto mais PK), e o PK pode deixar
/// cair um item equipado. Arquivo compartilhado com o cliente.
/// </summary>
public static class PkRules
{
    public const int Normal = 0, Warning = 1, Outlaw1 = 2, Outlaw2 = 3;

    /// <summary>Quanto dura cada degrau (OpenMU: 3 h), em segundos jogando.</summary>
    public const int StageSeconds = 3 * 3600;

    /// <summary>Cada monstro morto tira 1 minuto do tempo de PK (próprio — no original matar monstros encurta).</summary>
    public const int MonsterKillSeconds = 60;

    /// <summary>Legítima defesa: quem foi atacado pode revidar sem virar PK por 60 s depois do último golpe (próprio).</summary>
    public const int SelfDefenseSeconds = 60;

    /// <summary>Cidade: até essa distância do ponto de renascer não tem PvP (próprio — no original, a área segura da cidade).</summary>
    public const int SafeRadius = 160;

    /// <summary>Abaixo desse nível não se perde XP nem Zen ao morrer (próprio, pra quem está começando).</summary>
    public const int PenaltyMinLevel = 10;

    public static bool HasTown(int mapId) => MapCatalog.RespawnPoint(mapId).MapId == mapId;

    public static bool IsSafe(int mapId, float x, float y)
    {
        if (!HasTown(mapId)) return false;
        if (MapCatalog.TownAreas(mapId).Count > 0) // DEC-139, etapa 4: a cidade nova (interior da muralha e as quatro pontes)
            return MapCatalog.IsInTown(mapId, x, y);
        var (_, tx, ty) = MapCatalog.RespawnPoint(mapId);
        return (x - tx) * (x - tx) + (y - ty) * (y - ty) <= SafeRadius * SafeRadius;
    }

    public static bool IsOutlaw(int pkLevel) => pkLevel >= Outlaw1;

    public static string Label(int pkLevel) => pkLevel switch
    {
        Warning => "Aviso de PK",
        Outlaw1 => "PK 1",
        Outlaw2 => "PK 2",
        _ => "",
    };

    /// <summary>Matar outro jogador conta pra quem matou? Não se a vítima é PK ou se quem matou estava em legítima defesa.</summary>
    public static bool KillCounts(int victimPkLevel, bool selfDefense) => !IsOutlaw(victimPkLevel) && !selfDefense;

    /// <summary>Quem matou um jogador sobe um degrau (no PK 2, soma mais 3 h).</summary>
    public static (int Level, int Seconds, int Kills) AfterKill(int level, int seconds, int kills) =>
        level < Outlaw2 ? (level + 1, Math.Max(seconds, StageSeconds), kills + 1) : (level, seconds + StageSeconds, kills + 1);

    /// <summary>O tempo passa (jogando ou matando monstros): ao zerar, desce um degrau; no normal zera tudo.</summary>
    public static (int Level, int Seconds, int Kills) Elapse(int level, int seconds, int kills, int elapsed)
    {
        if (level == Normal) return (Normal, 0, kills);
        seconds -= Math.Max(0, elapsed);
        while (seconds <= 0 && level > Normal)
        {
            level--;
            seconds = level == Normal ? 0 : seconds + StageSeconds;
        }
        return level == Normal ? (Normal, 0, 0) : (level, seconds, kills);
    }

    /// <summary>Parte perdida ao morrer (próprio, no espírito do original: o PK perde mais).</summary>
    public static double LossFraction(int pkLevel) => pkLevel switch { Warning => 0.03, Outlaw1 => 0.06, Outlaw2 => 0.10, _ => 0.02 };

#if !GODOT
    /// <summary>XP perdida: parte da XP do nível, sem nunca descer de nível (só no servidor).</summary>
    public static long ExperienceLoss(int level, long experience, int pkLevel) =>
        level < PenaltyMinLevel ? 0 : Math.Min(experience, (long)(CombatFormulas.ExpNeeded(level) * LossFraction(pkLevel)));
#endif

    public static long ZenLoss(int level, long zen, int pkLevel) => level < PenaltyMinLevel ? 0 : (long)(zen * LossFraction(pkLevel));

    /// <summary>Chance do PK deixar cair um item equipado ao morrer (próprio): PK 1 20%, PK 2 40%.</summary>
    public static double ItemDropChance(int pkLevel) => pkLevel switch { Outlaw1 => 0.2, Outlaw2 => 0.4, _ => 0 };
}
