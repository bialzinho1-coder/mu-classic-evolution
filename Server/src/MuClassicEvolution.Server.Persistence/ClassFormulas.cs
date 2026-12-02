using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Como cada atributo vira HP, MP, dano, defesa, esquiva e velocidade numa classe (decisão #83).
/// <para>
/// As proporções entre as classes são as do MU original (referência de leitura: as fórmulas de
/// classe do OpenMU, licença MIT): o mago tira o dano mágico da Energia, a elfa com arco tira da
/// Agilidade, o MG soma Força e Energia, o DK ganha mais HP por nível e assim por diante. A escala
/// é a do jogo: o Dark Knight continua exatamente como era (dano = Força × 2, defesa = Agilidade,
/// HP = 100 + 3 × Vitalidade + 2 × nível), e as outras classes ficam na mesma proporção que têm
/// com o DK no original — por isso os monstros e as armas não precisaram mudar.
/// </para>
/// <para>
/// As classes que não existem no MU clássico (as modernas) seguem com as fórmulas de antes.
/// Arquivo compartilhado com o cliente (a ficha e o modo offline usam as mesmas contas).
/// </para>
/// </summary>
public static class ClassFormulas
{
    /// <summary>
    /// Multiplica as fórmulas de dano do original pra cair na escala do jogo: o DK do original dá
    /// em média Força × 5/24 de dano; aqui dá Força × 2 — o fator é 2 ÷ 5/24 = 9,6.
    /// </summary>
    public const double DamageScale = 9.6;

    /// <summary>Média entre o mínimo e o máximo de uma fórmula do original (ex.: Força/6 a Força/4).</summary>
    private static double Avg(double minDivisor, double maxDivisor) => (1 / minDivisor + 1 / maxDivisor) / 2 * DamageScale;

    /// <param name="HpPerLevel">HP ganho por nível.</param>
    /// <param name="HpPerVitality">HP por ponto de Vitalidade.</param>
    /// <param name="HpBase">HP fixo (o do original + 65, pra o DK continuar com 100).</param>
    /// <param name="MpPerLevel">MP ganho por nível.</param>
    /// <param name="MpPerEnergy">MP por ponto de Energia (acima de <paramref name="MpEnergyOffset"/>).</param>
    /// <param name="MpBase">MP fixo.</param>
    /// <param name="MpEnergyOffset">Energia que não conta pro MP (só o Dark Lord tem: 15).</param>
    /// <param name="AttackPerStrength">Dano físico por ponto de Força.</param>
    /// <param name="AttackPerAgility">Dano físico por ponto de Agilidade (a elfa sem arco).</param>
    /// <param name="AttackPerEnergy">Dano físico por ponto de Energia (MG e DL).</param>
    /// <param name="BowPerStrength">Elfa com arco: dano por Força.</param>
    /// <param name="BowPerAgility">Elfa com arco: dano por Agilidade.</param>
    /// <param name="MagicPerEnergy">Dano mágico por ponto de Energia (mago e MG; nas outras, o das habilidades de Energia).</param>
    /// <param name="DefensePerAgility">Defesa por ponto de Agilidade.</param>
    /// <param name="EvasionPerAgility">Quanto a Agilidade conta pra esquiva (1 = o DK).</param>
    /// <param name="SpeedPerAgility">Quanto a Agilidade conta pra velocidade de ataque (1 = o DK).</param>
    public readonly record struct Profile(
        double HpPerLevel, double HpPerVitality, double HpBase,
        double MpPerLevel, double MpPerEnergy, double MpBase, int MpEnergyOffset,
        double AttackPerStrength, double AttackPerAgility, double AttackPerEnergy,
        double BowPerStrength, double BowPerAgility, double MagicPerEnergy,
        double DefensePerAgility, double EvasionPerAgility, double SpeedPerAgility);

    /// <summary>Fórmulas de antes (decisão #23/#25) — as classes modernas continuam com elas.</summary>
    public static readonly Profile Default = new(
        HpPerLevel: 2, HpPerVitality: 3, HpBase: 100,
        MpPerLevel: 1, MpPerEnergy: 3, MpBase: 50, MpEnergyOffset: 0,
        AttackPerStrength: 2, AttackPerAgility: 0, AttackPerEnergy: 0,
        BowPerStrength: 0, BowPerAgility: 0, MagicPerEnergy: 3,
        DefensePerAgility: 1, EvasionPerAgility: 1, SpeedPerAgility: 1);

    // Original: HP 2/nível + 3/Vit + 35; MP Ene + 0,5/nível + 10; dano Força/6 a /4; defesa Agi/3; esquiva Agi/3; velocidade Agi/15.
    private static readonly Profile DarkKnight = new(
        HpPerLevel: 2, HpPerVitality: 3, HpBase: 35 + 65,
        MpPerLevel: 0.5, MpPerEnergy: 1, MpBase: 10, MpEnergyOffset: 0,
        AttackPerStrength: Avg(6, 4), AttackPerAgility: 0, AttackPerEnergy: 0,
        BowPerStrength: 0, BowPerAgility: 0, MagicPerEnergy: Avg(9, 4),
        DefensePerAgility: 1, EvasionPerAgility: 1, SpeedPerAgility: 1);

    // Original: HP 1/nível + 2/Vit + 30; MP 2 × Ene + 2/nível; dano Força/8 a /4; magia Ene/9 a /4; defesa Agi/4; esquiva Agi/3; velocidade Agi/20.
    private static readonly Profile DarkWizard = new(
        HpPerLevel: 1, HpPerVitality: 2, HpBase: 30 + 65,
        MpPerLevel: 2, MpPerEnergy: 2, MpBase: 0, MpEnergyOffset: 0,
        AttackPerStrength: Avg(8, 4), AttackPerAgility: 0, AttackPerEnergy: 0,
        BowPerStrength: 0, BowPerAgility: 0, MagicPerEnergy: Avg(9, 4),
        DefensePerAgility: 3.0 / 4, EvasionPerAgility: 1, SpeedPerAgility: 15.0 / 20);

    // Original: HP 1/nível + 2/Vit + 39; MP 1,5 × Ene + 1,5/nível + 6; com arco Agi/7 + Força/14 a Agi/4 + Força/8;
    // sem arco (Força + Agi)/7 a /4; defesa Agi/10; esquiva Agi/4; velocidade Agi/50.
    private static readonly Profile FairyElf = new(
        HpPerLevel: 1, HpPerVitality: 2, HpBase: 39 + 65,
        MpPerLevel: 1.5, MpPerEnergy: 1.5, MpBase: 6, MpEnergyOffset: 0,
        AttackPerStrength: Avg(7, 4), AttackPerAgility: Avg(7, 4), AttackPerEnergy: 0,
        BowPerStrength: Avg(14, 8), BowPerAgility: Avg(7, 4), MagicPerEnergy: Avg(9, 4),
        DefensePerAgility: 3.0 / 10, EvasionPerAgility: 3.0 / 4, SpeedPerAgility: 15.0 / 50);

    // Original: HP 1/nível + 2/Vit + 57; MP 2 × Ene + 1/nível + 7; dano Força/6 + Ene/12 a Força/4 + Ene/8; magia Ene/9 a /4;
    // defesa Agi/5; esquiva Agi/3; velocidade Agi/15.
    private static readonly Profile MagicGladiator = new(
        HpPerLevel: 1, HpPerVitality: 2, HpBase: 57 + 65,
        MpPerLevel: 1, MpPerEnergy: 2, MpBase: 7, MpEnergyOffset: 0,
        AttackPerStrength: Avg(6, 4), AttackPerAgility: 0, AttackPerEnergy: Avg(12, 8),
        BowPerStrength: 0, BowPerAgility: 0, MagicPerEnergy: Avg(9, 4),
        DefensePerAgility: 3.0 / 5, EvasionPerAgility: 1, SpeedPerAgility: 1);

    // Original: HP 1,5/nível + 2/Vit + 48,5; MP 1,5 × (Ene − 15) + 1/nível + 38; dano Força/7 + Ene/14 a Força/5 + Ene/10;
    // defesa Agi/7; esquiva Agi/7; velocidade Agi/10.
    private static readonly Profile DarkLord = new(
        HpPerLevel: 1.5, HpPerVitality: 2, HpBase: 48.5 + 65,
        MpPerLevel: 1, MpPerEnergy: 1.5, MpBase: 38, MpEnergyOffset: 15,
        AttackPerStrength: Avg(7, 5), AttackPerAgility: 0, AttackPerEnergy: Avg(14, 10),
        BowPerStrength: 0, BowPerAgility: 0, MagicPerEnergy: Avg(9, 4),
        DefensePerAgility: 3.0 / 7, EvasionPerAgility: 3.0 / 7, SpeedPerAgility: 15.0 / 10);

    public static Profile For(CharacterClass characterClass) => characterClass switch
    {
        CharacterClass.DarkKnight => DarkKnight,
        CharacterClass.DarkWizard => DarkWizard,
        CharacterClass.FairyElf => FairyElf,
        CharacterClass.MagicGladiator => MagicGladiator,
        CharacterClass.DarkLord => DarkLord,
        _ => Default,
    };

    public static int MaxHp(CharacterClass c, int level, int vitality)
    {
        var p = For(c);
        return (int)(p.HpBase + p.HpPerLevel * level + p.HpPerVitality * vitality);
    }

    public static int MaxMp(CharacterClass c, int level, int energy)
    {
        var p = For(c);
        return Math.Max(1, (int)(p.MpBase + p.MpPerLevel * level + p.MpPerEnergy * (energy - p.MpEnergyOffset)));
    }

    /// <summary>Parte do dano físico que vem dos atributos (sem a arma). A elfa com arco usa a fórmula do arco.</summary>
    public static int AttributeAttack(CharacterClass c, int strength, int agility, int energy, bool withBow = false)
    {
        var p = For(c);
        var fromStats = withBow && (p.BowPerStrength > 0 || p.BowPerAgility > 0)
            ? p.BowPerStrength * strength + p.BowPerAgility * agility
            : p.AttackPerStrength * strength + p.AttackPerAgility * agility + p.AttackPerEnergy * energy;
        return (int)Math.Round(fromStats);
    }

    /// <summary>Parte do dano mágico que vem da Energia (sem o cajado).</summary>
    public static int AttributeMagic(CharacterClass c, int energy) => (int)Math.Round(For(c).MagicPerEnergy * energy);

    /// <summary>Defesa que vem da Agilidade (sem os itens).</summary>
    public static int AgilityDefense(CharacterClass c, int agility) => (int)(For(c).DefensePerAgility * agility);

    /// <summary>Agilidade "equivalente à do DK" pra esquiva e velocidade (as fórmulas de antes usavam a Agilidade pura).</summary>
    public static int EvasionAgility(CharacterClass c, int agility) => (int)(For(c).EvasionPerAgility * agility);

    public static int SpeedAgility(CharacterClass c, int agility) => (int)(For(c).SpeedPerAgility * agility);

    // --- Decisão #109: taxa de ataque e taxa de defesa, como no original (fórmulas do OpenMU, licença MIT) -------------
    // As classes modernas usam as do Dark Knight.

    /// <summary>Taxa de ataque contra monstro: 5 × nível + 1,5 × Agi + Força/4 (DL: 2,5 × Agi + Força/6 + Comando/10).</summary>
    public static int AttackRatePvm(CharacterClass c, int level, int strength, int agility, int command) => c == CharacterClass.DarkLord
        ? (int)(5 * level + 2.5 * agility + strength / 6.0 + command / 10.0)
        : (int)(5 * level + 1.5 * agility + strength / 4.0);

    /// <summary>Taxa de defesa contra monstro: Agi/3 (elfa Agi/4, DL Agi/7).</summary>
    public static int DefenseRatePvm(CharacterClass c, int agility) => (int)(agility * c switch
    {
        CharacterClass.FairyElf => 0.25,
        CharacterClass.DarkLord => 1.0 / 7,
        _ => 1.0 / 3,
    });

    /// <summary>Taxa de ataque no PvP: 3 × nível + Agi × (DW 4, DK 4,5, elfa 0,6, MG 3,5, DL 4).</summary>
    public static int AttackRatePvp(CharacterClass c, int level, int agility) => (int)(3 * level + agility * c switch
    {
        CharacterClass.DarkWizard or CharacterClass.DarkLord => 4,
        CharacterClass.FairyElf => 0.6,
        CharacterClass.MagicGladiator => 3.5,
        _ => 4.5,
    });

    /// <summary>Taxa de defesa no PvP: 2 × nível + Agi × (DW 1/4, DK 1/2, elfa 1/10, MG 1/4, DL 1/2).</summary>
    public static int DefenseRatePvp(CharacterClass c, int level, int agility) => (int)(2 * level + agility * c switch
    {
        CharacterClass.DarkWizard or CharacterClass.MagicGladiator => 0.25,
        CharacterClass.FairyElf => 0.1,
        _ => 0.5,
    });

    /// <summary>Monstros: taxa de ataque ≈ 5 × nível e de defesa ≈ 1,2 × nível (a escala da tabela do original; o valor exato é próprio).</summary>
    public static int MonsterAttackRate(int level) => level * 5;
    public static int MonsterDefenseRate(int level) => level * 6 / 5;

    /// <summary>Chance de acertar (OpenMU): 1 − defesa/ataque; se a defesa passa do ataque, só 3%.</summary>
    public const double MinHitChance = 0.03;
    public static double HitChance(double attackRate, double defenseRate) =>
        attackRate > 0 && defenseRate < attackRate ? 1 - defenseRate / attackRate : MinHitChance;

    /// <summary>Contra monstro, quem tem a taxa de defesa acima da de ataque de quem bate leva só 30% do dano (OpenMU).</summary>
    public const double OverratedDamageFactor = 0.3;
}
