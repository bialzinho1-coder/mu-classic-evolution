using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Grupo de opções de um item: arma (inclui cajado, arco e cetro) ou defesa (peças de armadura e escudo).</summary>
public enum OptionGroup
{
    None,
    Weapon,
    Defense,
}

/// <summary>
/// Opções dos itens (decisão #90, Era 10b), como no original: <b>Sorte</b> (+5% de crítico por item com sorte;
/// +25% na chance da Joia da Alma naquele item), <b>opção adicional</b> da Joia da Vida (+4 de dano na arma ou +4
/// de defesa na peça por nível, até +16 como no 0.97) e as <b>opções Excelentes</b> (6 de arma e 6 de defesa; o
/// efeito de cada uma entra na etapa 10c). Tudo num número só no item (<see cref="Item.Options"/>): bits 0–5 =
/// opções Excelentes, bit 6 = Sorte, bits 8–10 = nível da Joia da Vida. Arquivo compartilhado com o cliente.
/// </summary>
public static class ItemOptions
{
    private const int ExcellentMask = 0x3F;
    private const int LuckBit = 1 << 6;
    private const int LifeShift = 8;
    private const int LifeMask = 0x7 << LifeShift;

    /// <summary>Joia da Vida: +4 por nível, até 4 níveis (+16, como no 0.97); 50% de chance; errar tira a opção.</summary>
    public const int LifeStep = 4;
    public const int LifeMaxLevel = 4;
    public const double LifeChance = 0.5;

    /// <summary>Sorte: +5% de crítico por item; +25% na Joia da Alma.</summary>
    public const double LuckCritical = 0.05;
    public const double LuckSoulBonus = 0.25;

    /// <summary>Drop: chance de vir com Sorte (próprio); Excelente vem com 1 opção (75%) ou 2 (25%).</summary>
    public const double LuckDropChance = 0.2;

    public static int Excellent(int options) => options & ExcellentMask;
    public static bool HasLuck(int options) => (options & LuckBit) != 0;
    public static int Life(int options) => (options & LifeMask) >> LifeShift;

    public static int WithLuck(int options, bool luck) => luck ? options | LuckBit : options & ~LuckBit;
    public static int WithLife(int options, int level) => (options & ~LifeMask) | (Math.Clamp(level, 0, 7) << LifeShift);
    public static int WithExcellent(int options, int mask) => (options & ~ExcellentMask) | (mask & ExcellentMask);

    public static OptionGroup GroupOf(ItemTemplate t) =>
        t.TemplateId == ArcheryRules.Arrows || PetRules.IsPet(t.TemplateId) ? OptionGroup.None
        : t.Slot == EquipmentSlot.WeaponRight ? OptionGroup.Weapon
        : t.Slot is EquipmentSlot.WeaponLeft or EquipmentSlot.Helm or EquipmentSlot.Armor or EquipmentSlot.Pants or EquipmentSlot.Gloves or EquipmentSlot.Boots
            ? OptionGroup.Defense
            : OptionGroup.None;

    public static OptionGroup GroupOf(int templateId) => ItemCatalog.Templates.TryGetValue(templateId, out var t) ? GroupOf(t) : OptionGroup.None;

    /// <summary>As 6 opções Excelentes de arma e de defesa do original (bit 0 a 5).</summary>
    public static readonly string[] WeaponExcellent =
    [
        "Chance de dano Excelente +10%", "Dano +nível/20", "Dano +2%", "Velocidade de ataque +7", "Recupera HP ao matar (+1/8)", "Recupera MP ao matar (+1/8)",
    ];

    public static readonly string[] DefenseExcellent =
    [
        "HP máximo +4%", "MP máximo +4%", "Dano recebido −4%", "Reflete 5% do dano", "Esquiva +10%", "Zen dos monstros +40%",
    ];

    /// <summary>Nomes das opções Excelentes do item.</summary>
    public static IEnumerable<string> ExcellentNames(int templateId, int options)
    {
        var names = GroupOf(templateId) == OptionGroup.Weapon ? WeaponExcellent : DefenseExcellent;
        for (var bit = 0; bit < 6; bit++)
            if ((Excellent(options) & (1 << bit)) != 0) yield return names[bit];
    }

    /// <summary>Opções de um item que caiu de monstro: Sorte às vezes; Excelente com 1 ou 2 opções do grupo dele.</summary>
    public static int RollDrop(int templateId, bool excellent, Random random)
    {
        if (GroupOf(templateId) == OptionGroup.None) return 0;
        var options = WithLuck(0, random.NextDouble() < LuckDropChance);
        if (!excellent) return options;
        var count = random.NextDouble() < 0.75 ? 1 : 2;
        var mask = 0;
        while (BitCount(mask) < count) mask |= 1 << random.Next(0, 6);
        return WithExcellent(options, mask);
    }

    /// <summary>Item Excelente antigo (de antes da decisão #90, sem opção guardada) passa a ter a 1ª opção do grupo.</summary>
    public static int Effective(int options, bool isExcellent) => isExcellent && Excellent(options) == 0 ? options | 1 : options;

    /// <summary>Dano (na arma) ou defesa (na peça) a mais da Joia da Vida.</summary>
    public static int LifeBonus(int options) => Life(options) * LifeStep;

    /// <summary>Quantos itens equipados têm Sorte → +5% de crítico cada.</summary>
    public static double CriticalBonus(IEnumerable<int> equippedOptions) => equippedOptions.Count(HasLuck) * LuckCritical;

    private static int BitCount(int v) { var c = 0; while (v != 0) { c += v & 1; v >>= 1; } return c; }
}
