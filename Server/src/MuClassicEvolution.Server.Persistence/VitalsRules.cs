using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// SD (escudo) e AG (Ability Gauge) como no original (decisão #105; referência: OpenMU, licença MIT). Arquivo compartilhado com o cliente.
/// <para><b>SD</b>: máximo = 1,2 × (Força + Agilidade + Vitalidade + Energia, + Comando no Dark Lord) + defesa + nível²/30. Em todo PvP
/// (mundo aberto, guerra, Chaos Castle, cerco) o SD segura 90% do golpe e o HP leva o resto; sem SD, tudo vai pro HP. Contra monstros não
/// conta. Recarrega na cidade depois de 10 s sem apanhar, cada vez mais rápido (até 3× aos 25 s); fora da cidade, só com a poção de SD.</para>
/// <para><b>AG</b>: máximo pela fórmula de cada classe; começa cheia e recarrega a cada 3 s (5% do máximo no DK, 3% nas outras, +2, e +3 a
/// mais na cidade). As habilidades do original que gastam AG gastam o mesmo valor (<see cref="SkillTemplate.AgCost"/>).</para>
/// </summary>
public static class VitalsRules
{
    // --- SD ---------------------------------------------------------------------------------------------------------------
    /// <summary>Parte do golpe de outro jogador que vai pro SD.</summary>
    public const double ShieldRatio = 0.9;
    /// <summary>Segundos sem apanhar antes de o SD começar a voltar (na cidade).</summary>
    public const int ShieldHiatusSeconds = 10;

    public static int MaxSd(CharacterClass c, int level, int strength, int agility, int vitality, int energy, int command, int defense) =>
        (int)(1.2 * (strength + agility + vitality + energy + (c == CharacterClass.DarkLord ? command : 0)) + defense + level * (double)level / 30);

    /// <summary>Quanto do golpe vai pro SD e quanto pro HP.</summary>
    public static (int ToSd, int ToHp) Split(int damage, int currentSd)
    {
        if (damage <= 0) return (0, 0);
        if (currentSd < 1) return (0, damage);
        var toSd = Math.Min(currentSd, (int)(damage * ShieldRatio));
        return (toSd, damage - toSd);
    }

    /// <summary>SD que volta num segundo, com <paramref name="hiatus"/> segundos sem apanhar (0 antes dos 10 s).</summary>
    public static double SdRegenPerSecond(int maxSd, double hiatus) =>
        hiatus < ShieldHiatusSeconds ? 0 : maxSd * (100.0 / 75000) * Math.Min(3.0, 4.0 / 3 + hiatus / 15);

    // --- AG ---------------------------------------------------------------------------------------------------------------
    public const int AgTickSeconds = 3;
    public const int AgRegenAbsolute = 2, AgRegenSafeZoneBonus = 3;

    /// <summary>AG máxima por classe (OpenMU). As classes que não existiam no original usam uma média (próprio).</summary>
    public static int MaxAg(CharacterClass c, int strength, int agility, int vitality, int energy, int command) => (int)(c switch
    {
        CharacterClass.DarkKnight => energy * 1.0 + vitality * 0.3 + agility * 0.2 + strength * 0.15,
        CharacterClass.DarkWizard => energy * 0.2 + vitality * 0.3 + agility * 0.4 + strength * 0.2,
        CharacterClass.FairyElf => energy * 0.2 + vitality * 0.3 + agility * 0.2 + strength * 0.3,
        CharacterClass.MagicGladiator => energy * 0.15 + vitality * 0.3 + agility * 0.25 + strength * 0.2,
        CharacterClass.DarkLord => energy * 0.15 + vitality * 0.1 + agility * 0.2 + strength * 0.3 + command * 0.3,
        _ => energy * 0.2 + vitality * 0.3 + agility * 0.25 + strength * 0.2,
    });

    public static double AgRegenMultiplier(CharacterClass c) => c == CharacterClass.DarkKnight ? 0.05 : 0.03;

    /// <summary>AG que volta a cada <see cref="AgTickSeconds"/> segundos.</summary>
    public static int AgPerTick(CharacterClass c, int maxAg, bool inSafeZone) =>
        (int)(maxAg * AgRegenMultiplier(c)) + AgRegenAbsolute + (inSafeZone ? AgRegenSafeZoneBonus : 0);

    // --- poções de SD -------------------------------------------------------------------------------------------------------
    public const int SmallShieldPotion = 36, ShieldPotion = 37;
}
