using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Pets do Dark Lord (decisão #82), como no MU original: o <b>Corvo Sombrio</b> (mão esquerda) ataca
/// sozinho e fica mais forte com o Comando; o <b>Cavalo Sombrio</b> (espaço de pet) é a montaria —
/// defesa, absorve parte do dano, anda mais rápido e libera o Terremoto. Os dois só servem no Dark
/// Lord, têm nível (até 70, ganhando experiência com o que o DL mata), vida (255; perdem com o uso e,
/// zerada, param e perdem 10% da experiência do nível) e o Treinador, em Lorencia, cura e cria a
/// partir do espírito que cai dos monstros. Arquivo compartilhado com o cliente.
/// </summary>
public static class PetRules
{
    public const int SpiritRaven = 70;
    public const int SpiritHorse = 71;
    public const int Raven = 72;
    public const int Horse = 73;

    /// <summary>NPC do Treinador (Lorencia).</summary>
    public const int TrainerNpcId = 10;

    public const int MaxLevel = 70;
    public const int MaxLife = 255;

    /// <summary>O cavalo pede nível 220, como no original.</summary>
    public const int HorseLevelRequired = 220;

    public static bool IsPet(int templateId) => templateId is Raven or Horse;

    public static bool IsSpirit(int templateId) => templateId is SpiritRaven or SpiritHorse;

    /// <summary>Comando que o corvo pede em cada nível (195 no nível 1, +10 por nível).</summary>
    public static int RavenCommandRequired(int level) => 185 + 10 * Math.Max(1, level);

    /// <summary>Experiência pra o pet passar do nível.</summary>
    public static long ExpNeeded(int level) => 2000L * level * level;

    // --- corvo ---------------------------------------------------------------------------------

    /// <summary>Alcance do ataque do corvo (unidades lógicas): 8,4 m, o mesmo do arco.</summary>
    public const float RavenReach = 70f;

    /// <summary>Dano do corvo: cresce com o Comando e com o nível dele.</summary>
    public static (int Min, int Max) RavenDamage(int level, int command) =>
        (20 + command / 8 + level * 2, 30 + command / 4 + level * 3);

    /// <summary>Intervalo entre os ataques do corvo (velocidade 20, +1 a cada 50 de Comando).</summary>
    public static int RavenAttackIntervalMs(int command) => Math.Max(600, 1600 - (20 + command / 50) * 20);

    /// <summary>Golpe excelente: 3% + Comando/200 + nível/20 (em %).</summary>
    public static double RavenExcellentChance(int level, int command) => (3 + command / 200.0 + level / 20.0) / 100;

    /// <summary>Dano dobrado: 2% + Comando/300 + nível/30 (em %).</summary>
    public static double RavenDoubleChance(int level, int command) => (2 + command / 300.0 + level / 30.0) / 100;

    /// <summary>Ignora a defesa do monstro: 1% + Comando/400 + nível/40 (em %).</summary>
    public static double RavenIgnoreDefenseChance(int level, int command) => (1 + command / 400.0 + level / 40.0) / 100;

    /// <summary>Por que o corvo não ataca (nulo = pode).</summary>
    public static string? RavenProblem(CharacterClass owner, int command, int ravenLevel, int life)
    {
        if (owner != CharacterClass.DarkLord) return "Só o Dark Lord comanda o corvo.";
        if (life <= 0) return "O corvo está sem vida — leve-o ao Treinador, em Lorencia.";
        var need = RavenCommandRequired(ravenLevel);
        if (command < need) return $"O corvo nível {ravenLevel} pede {need} de Comando.";
        return null;
    }

    // --- cavalo --------------------------------------------------------------------------------

    /// <summary>Defesa que o cavalo dá: 7 + Agilidade/20.</summary>
    public static int HorseDefense(int agility) => 7 + agility / 20;

    /// <summary>Parte do dano que o cavalo absorve.</summary>
    public const double HorseAbsorb = 0.15;

    /// <summary>Montado, o Dark Lord anda 25% mais rápido.</summary>
    public const double HorseSpeedBonus = 0.25;

    // --- desgaste, experiência e cura ----------------------------------------------------------

    /// <summary>Chance de o pet perder 1 de vida a cada uso (ataque do corvo / golpe levado montado).</summary>
    public const double WearChance = 0.1;

    /// <summary>Perde 1 de vida; ao zerar, perde 10% da experiência do nível.</summary>
    public static (int Life, long Experience, bool Died) Wear(int life, int level, long experience)
    {
        if (life <= 0) return (0, experience, false);
        life--;
        if (life > 0) return (life, experience, false);
        return (0, Math.Max(0, experience - ExpNeeded(level) / 10), true);
    }

    /// <summary>
    /// Experiência pro pet (a mesma parte da XP que o Dark Lord ganhou). O corvo só passa de nível se
    /// o Comando já permitir o próximo; senão a experiência para no limite do nível.
    /// </summary>
    public static (int Level, long Experience, bool LeveledUp) GainExperience(int templateId, int level, long experience, long gained, int command)
    {
        if (level >= MaxLevel || gained <= 0) return (level, experience, false);
        experience += gained;
        var leveled = false;
        while (level < MaxLevel && experience >= ExpNeeded(level))
        {
            if (templateId == Raven && command < RavenCommandRequired(level + 1))
            {
                experience = ExpNeeded(level);
                break;
            }
            experience -= ExpNeeded(level);
            level++;
            leveled = true;
        }
        if (level >= MaxLevel) experience = 0;
        return (level, experience, leveled);
    }

    /// <summary>Quanto o Treinador cobra pra curar (vida que falta × (nível+1) × 50 Zen).</summary>
    public static long HealCost(int level, int life) => (long)Math.Max(0, MaxLife - life) * (level + 1) * 50;

    // --- criação no Treinador ------------------------------------------------------------------

    public readonly record struct PetRecipe(int Spirit, int Pet, int Bless, int Soul, int Chaos, long Zen, double Chance);

    /// <summary>Espírito do Corvo + 2 Bênção + 2 Alma + 1 Caos + 1.000.000 Zen, 70%.</summary>
    public static readonly PetRecipe RavenRecipe = new(SpiritRaven, Raven, 2, 2, 1, 1_000_000, 0.70);

    /// <summary>Espírito do Cavalo + 5 Bênção + 5 Alma + 1 Caos + 5.000.000 Zen, 60%.</summary>
    public static readonly PetRecipe HorseRecipe = new(SpiritHorse, Horse, 5, 5, 1, 5_000_000, 0.60);
}

/// <summary>Habilidades do Dark Lord no original (decisão #82) e o que o Comando faz nelas.</summary>
public static class DarkLordSkills
{
    public const int Force = 1301;
    public const int FireBurst = 1302;
    public const int Summon = 1303;
    public const int CriticalDamage = 1304;
    public const int Earthquake = 1305;
    public const int ElectricSpike = 1306;

    /// <summary>O Terremoto atinge em volta do Dark Lord (como as habilidades em área) e só sai montado.</summary>
    public static bool IsArea(int skillId, SkillType type) => type == SkillType.Aoe || skillId == Earthquake;

    /// <summary>Dano crítico a mais da party: 10% + Comando/2000 + Energia/4000 (até 60%).</summary>
    public static double CriticalDamageBonus(int command, int energy) => Math.Min(0.60, 0.10 + command / 2000.0 + energy / 4000.0);

    /// <summary>Duração do buff de crítico: 60 s + Comando/10 (até 5 min).</summary>
    public static int CriticalDamageSeconds(int command) => Math.Min(300, 60 + command / 10);

    /// <summary>Lança Elétrica: +15% por membro da party por perto, +Comando/1000.</summary>
    public static double ElectricSpikeMultiplier(int partyMembersNear, int command) => 1 + 0.15 * partyMembersNear + command / 1000.0;
}

/// <summary>Tamanho da guilda (decisão #82), como no original: nível do mestre/10 e, se o mestre for Dark Lord, + Comando/10.</summary>
public static class GuildRules
{
    public const int MinMembers = 10;
    public const int MaxMembersCap = 80;

    public static int MaxMembers(int masterLevel, CharacterClass masterClass, int masterCommand) =>
        Math.Clamp(masterLevel / 10 + (masterClass == CharacterClass.DarkLord ? masterCommand / 10 : 0), MinMembers, MaxMembersCap);
}
