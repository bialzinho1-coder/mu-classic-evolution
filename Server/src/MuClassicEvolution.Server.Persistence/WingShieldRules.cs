using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Efeito de umas asas: dano a mais e dano absorvido, com o que sobe por nível do item (em pontos percentuais).</summary>
public readonly record struct WingStats(int DamagePercent, int DamagePerLevel, int AbsorbPercent, int AbsorbPerLevel);

/// <summary>
/// Asas e capas (decisão #92, Era 10d), como no original (referência: OpenMU, licença MIT): as de 1º nível
/// dão +12% de dano e absorvem 12% (+2% cada por nível do item); as de 2º nível +32% de dano (+1%/nível) e
/// 25% de absorção (+2%/nível); a Capa do Lorde +20% e 10% (+2%/nível). As Asas Iniciais (item próprio do
/// projeto) dão metade das de 1º nível. As de 2º nível e a capa saem da máquina do Caos com a Pena de Loch
/// ou o Brasão do Monarca. Arquivo compartilhado com o cliente.
/// </summary>
/// <summary>Decisão #107: o que a Joia da Vida dá na asa (como no original, depende da asa).</summary>
public enum WingLife
{
    Damage,
    Wizardry,
    HpRecovery,
}

public static class WingRules
{
    /// <summary>Opção da Joia da Vida por asa (OpenMU): Satã dano, Céu magia, Elfo recuperação de HP; as de 2º nível têm dois
    /// tipos (sorteado ao criar) e a Capa do Lorde, dano.</summary>
    public static WingLife LifeType(int templateId, bool alt) => templateId switch
    {
        Heaven => WingLife.Wizardry,
        Elf => WingLife.HpRecovery,
        Spirits or Dragon => alt ? WingLife.Damage : WingLife.HpRecovery,
        Soul => alt ? WingLife.Wizardry : WingLife.HpRecovery,
        Darkness => alt ? WingLife.Damage : WingLife.Wizardry,
        _ => WingLife.Damage,
    };

    /// <summary>Opção extra das asas de 2º nível (OpenMU): 10% ao criar — +HP ou +MP (50 + 5 × nível) ou ignora 3% da defesa;
    /// a Capa do Lorde: +Comando (10 + 5 × nível).</summary>
    public const double SecondWingExtraChance = 0.10;
    public const double ExtraIgnoreDefense = 0.03;
    public static int ExtraHpMp(int level) => 50 + 5 * level;
    public static int ExtraCommand(int level) => 10 + 5 * level;

    /// <summary>Opções de uma asa recém-criada na máquina do Caos.</summary>
    public static int RollCraftOptions(int resultId, Random random)
    {
        if (resultId != CapeOfLord && Array.IndexOf(SecondLevel, resultId) < 0) return 0;
        var options = ItemOptions.WithWingAlt(0, random.NextDouble() < 0.5);
        if (random.NextDouble() < SecondWingExtraChance) options = ItemOptions.WithWingExtra(options, resultId == CapeOfLord ? 1 : random.Next(1, 4));
        return options;
    }

    public const int Starter = 14;
    public const int Satan = 48, Heaven = 49, Elf = 50;
    public const int Spirits = 3101, Soul = 3102, Dragon = 3103, Darkness = 3104, CapeOfLord = 3105;

    /// <summary>Ingredientes das asas de 2º nível (Pena de Loch) e da Capa do Lorde (Brasão do Monarca).</summary>
    public const int LochFeather = 91;
    public const int MonarchCrest = 92;

    public static readonly int[] FirstLevel = [Satan, Heaven, Elf];
    public static readonly int[] SecondLevel = [Spirits, Soul, Dragon, Darkness];

    public static readonly Dictionary<int, WingStats> Stats = new()
    {
        [Starter] = new(6, 1, 6, 1),
        [Satan] = new(12, 2, 12, 2), [Heaven] = new(12, 2, 12, 2), [Elf] = new(12, 2, 12, 2),
        [Spirits] = new(32, 1, 25, 2), [Soul] = new(32, 1, 25, 2), [Dragon] = new(32, 1, 25, 2), [Darkness] = new(32, 1, 25, 2),
        [CapeOfLord] = new(20, 2, 10, 2),
    };

    public static bool IsWing(int templateId) => Stats.ContainsKey(templateId);

    /// <summary>Dano a mais (fração) das asas no nível do item.</summary>
    public static double Damage(int templateId, int level) =>
        Stats.TryGetValue(templateId, out var s) ? (s.DamagePercent + s.DamagePerLevel * level) / 100.0 : 0;

    /// <summary>Dano absorvido (fração) das asas no nível do item.</summary>
    public static double Absorb(int templateId, int level) =>
        Stats.TryGetValue(templateId, out var s) ? (s.AbsorbPercent + s.AbsorbPerLevel * level) / 100.0 : 0;
}

/// <summary>Um escudo: taxa de defesa do original (vira chance de bloquear o golpe aqui).</summary>
public readonly record struct ShieldStats(int DefenseRate);

/// <summary>
/// Escudos (decisão #92, Era 10d): a linha do original (0.97) com a defesa e a <b>taxa de defesa</b> de cada um
/// (referência: OpenMU, licença MIT). A defesa entra na defesa normal (+1 por nível do item, como no original) e a
/// taxa de defesa vira chance de bloquear o golpe do monstro — taxa ÷ 1000 (próprio), por fora do teto de 30% da
/// esquiva pela Agilidade; sobe por nível como a do original (+3 até o +9, depois 4, 5, 6, 6, 8, 9).
/// Arquivo compartilhado com o cliente.
/// </summary>
public static class ShieldRules
{
    public const int DefensePerLevel = 1;
    public const double BlockPerRate = 0.001;
    public const double MaxEvasion = 0.75;

    private static readonly int[] RateByLevel = [0, 3, 6, 9, 12, 15, 18, 21, 24, 27, 31, 36, 42, 49, 57, 66];

    public static readonly Dictionary<int, ShieldStats> Stats = new()
    {
        [15] = new(10), // Escudo de Ferro (item próprio, decisão #34)
        [3000] = new(3), [3001] = new(9), [3002] = new(12), [3003] = new(21), [3004] = new(6),
        [3005] = new(36), [3006] = new(15), [3007] = new(30), [3008] = new(40), [3009] = new(25),
        [3010] = new(18), [3011] = new(45), [3012] = new(54), [3013] = new(60), [3014] = new(48),
    };

    public static bool IsShield(int templateId) => Stats.ContainsKey(templateId);

    /// <summary>Decisão #107: os escudos que dão a habilidade Defesa no original (do Broquel ao Escudo do Dragão; o Pequeno, o de Chifre,
    /// o Pipa, o Élfico e o Lendário não dão).</summary>
    public static bool GivesDefense(int templateId) => templateId is >= 3004 and <= 3013;

    public static int DefenseRate(int templateId, int level) =>
        Stats.TryGetValue(templateId, out var s) ? s.DefenseRate + RateByLevel[Math.Clamp(level, 0, RateByLevel.Length - 1)] : 0;

    /// <summary>Chance de bloquear (fração) com o escudo no nível do item.</summary>
    public static double Block(int templateId, int level) => DefenseRate(templateId, level) * BlockPerRate;

    /// <summary>Os escudos do original: id, nome, defesa, nível (o de drop do original), atributo exigido e quanto.</summary>
    internal static IEnumerable<ItemTemplate> Templates()
    {
        ItemTemplate S(int id, string name, int defense, int level, AttributeType attr, int amount) =>
            new(id, name, EquipmentSlot.WeaponLeft, 0, 0, defense, level, attr, amount);
        yield return S(3000, "Escudo Pequeno", 1, 3, AttributeType.Strength, 70);
        yield return S(3001, "Escudo de Chifre", 3, 9, AttributeType.Strength, 100);
        yield return S(3002, "Escudo Pipa", 4, 12, AttributeType.Strength, 110);
        yield return S(3003, "Escudo Élfico", 8, 21, AttributeType.Agility, 100);
        yield return S(3004, "Broquel", 2, 6, AttributeType.Strength, 80);
        yield return S(3005, "Escudo do Matador de Dragões", 10, 35, AttributeType.Strength, 100);
        yield return S(3006, "Escudo de Caveira", 5, 15, AttributeType.Strength, 110);
        yield return S(3007, "Escudo Espinhoso", 9, 30, AttributeType.Strength, 130);
        yield return S(3008, "Escudo Torre", 11, 40, AttributeType.Strength, 130);
        yield return S(3009, "Escudo de Placas", 8, 25, AttributeType.Strength, 120);
        yield return S(3010, "Escudo Redondo Grande", 6, 18, AttributeType.Strength, 120);
        yield return S(3011, "Escudo da Serpente", 12, 45, AttributeType.Strength, 130);
        yield return S(3012, "Escudo de Bronze", 13, 54, AttributeType.Strength, 140);
        yield return S(3013, "Escudo do Dragão", 14, 60, AttributeType.Strength, 120);
        yield return S(3014, "Escudo Lendário", 7, 48, AttributeType.Strength, 90);
    }
}

/// <summary>
/// Itens que mais de uma classe usa (decisão #92): as asas de 1º nível do DK e do DW servem também pro MG, e cada
/// escudo do original tem as suas classes. Item fora daqui segue o <see cref="ItemTemplate.RequiredClass"/>.
/// </summary>
public static class ItemClassRules
{
    private const CharacterClass DK = CharacterClass.DarkKnight, DW = CharacterClass.DarkWizard, FE = CharacterClass.FairyElf,
        MG = CharacterClass.MagicGladiator, DL = CharacterClass.DarkLord;

    public static readonly Dictionary<int, CharacterClass[]> Allowed = new()
    {
        [WingRules.Satan] = [DK, MG], [WingRules.Heaven] = [DW, MG], [WingRules.Elf] = [FE],
        [WingRules.Spirits] = [FE], [WingRules.Soul] = [DW], [WingRules.Dragon] = [DK], [WingRules.Darkness] = [MG], [WingRules.CapeOfLord] = [DL],
        [3000] = [DW, DK, FE], [3001] = [DK], [3002] = [DK], [3003] = [FE], [3004] = [DW, DK, FE], [3005] = [DK], [3006] = [DW, DK, FE],
        [3007] = [DK], [3008] = [DK, FE], [3009] = [DK], [3010] = [DK], [3011] = [DK, FE], [3012] = [DK], [3013] = [DK], [3014] = [DW, FE],
        [25] = [DK, MG], [26] = [DK, MG], [27] = [DK, MG], // decisão #107: lanças
    };

    private static string Name(CharacterClass c) => c switch
    {
        DK => "Dark Knight", DW => "Dark Wizard", FE => "Fairy Elf", MG => "Magic Gladiator", DL => "Dark Lord", _ => c.ToString(),
    };

    /// <summary>Por que essa classe não usa o item (nulo = usa).</summary>
    public static string? Problem(ItemTemplate template, CharacterClass c)
    {
        if (Allowed.TryGetValue(template.TemplateId, out var classes))
            return classes.Contains(c) ? null : $"Esse item é só de {string.Join(", ", classes.Select(Name))}.";
        return template.RequiredClass is { } only && only != c ? $"Esse item é exclusivo da classe {only}." : null;
    }

    /// <summary>Quem usa o item, pra dica (nulo = qualquer classe).</summary>
    public static string? Who(ItemTemplate template) =>
        Allowed.TryGetValue(template.TemplateId, out var classes) ? string.Join(", ", classes.Select(Name))
        : template.RequiredClass is { } only ? Name(only) : null;
}
