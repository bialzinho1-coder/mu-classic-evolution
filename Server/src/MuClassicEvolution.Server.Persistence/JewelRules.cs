using System;

namespace MuClassicEvolution.Server.Persistence;

public enum JewelOutcome
{
    Upgraded = 1,
    Failed = 2,
}

/// <summary>
/// Joias de upgrade (decisão #70, Era 5c, revisada na #71), com as regras do MU original escolhidas
/// pelo jogador: a Joia da Bênção leva o equipamento de +0 a +6 sem errar; a Joia da Alma leva de
/// +6 a +9 com 50%, e errar zera o item pra +0 (a joia some do mesmo jeito). De +9 a +15 é só na
/// máquina do Caos (<see cref="ChaosMixRules"/>), como no original. Arquivo puro, compartilhado com o
/// cliente (simulação offline e dica). A chance de cada joia cair está em <see cref="ItemCatalog.SpecialDrops"/>.
/// </summary>
public static class JewelRules
{
    public const int Bless = 40;
    public const int Soul = 41;

    /// <summary>Joia da Vida (decisão #90): opção adicional na arma ou na peça (<see cref="ItemOptions"/>).</summary>
    public const int Life = 90;

    /// <summary>Nível máximo de upgrade (decisão #25).</summary>
    public const int MaxUpgrade = 15;

    /// <summary>Até onde a Bênção leva; daqui pra cima é com a Alma.</summary>
    public const int BlessCap = 6;

    /// <summary>Até onde a Alma leva (50%); de +9 a +15 é na máquina do Caos (decisão #71).</summary>
    public const int SoulCap = 9;

    public static bool IsJewel(int templateId) => templateId is Bless or Soul or Life or ChaosMixRules.Chaos;

    /// <summary>Chance de subir do nível atual pro próximo (0 = essa joia não serve nesse nível).</summary>
    public static double SuccessChance(int jewelTemplateId, int currentLevel, bool luck = false) => jewelTemplateId switch
    {
        Bless when currentLevel is >= 0 and < BlessCap => 1.0,
        Soul when currentLevel is >= BlessCap and < SoulCap => 0.5 + (luck ? ItemOptions.LuckSoulBonus : 0), // decisão #90: Sorte +25%
        Life => ItemOptions.LifeChance,
        _ => 0,
    };

    /// <summary>Por que essa joia não pode ir nesse item (nulo = pode).</summary>
    public static string? Problem(int jewelTemplateId, ItemTemplate target, int currentLevel, int lifeLevel = 0)
    {
        if (jewelTemplateId == ChaosMixRules.Chaos) return "A Joia do Caos só é usada na máquina do Caos (Chaos Goblin, em Noria).";
        if (!IsJewel(jewelTemplateId)) return "Isso não é uma joia.";
        if (target.Slot == EquipmentSlot.Consumable) return "Joias só funcionam em equipamento.";
        if (jewelTemplateId == Life) // decisão #90
        {
            if (ItemOptions.GroupOf(target) == OptionGroup.None) return "A Joia da Vida vai em armas, escudos e peças de armadura.";
            if (JewelryRules.IsJewelry(target.TemplateId)) // decisão #114
                return lifeLevel >= JewelryRules.LifeMaxLevel ? $"{target.Name} já tem a recuperação de HP no máximo (+{JewelryRules.LifeMaxLevel}%)." : null;
            return lifeLevel >= ItemOptions.LifeMaxLevel ? $"{target.Name} já tem a opção adicional no máximo (+{ItemOptions.LifeMaxLevel * ItemOptions.LifeStep})." : null;
        }
        if (currentLevel >= MaxUpgrade) return $"{target.Name} já está no máximo (+{MaxUpgrade}).";
        if (JewelryRules.IsJewelry(target.TemplateId) && currentLevel >= JewelryRules.MaxLevel) return $"{target.Name} já está no máximo (+{JewelryRules.MaxLevel}), como no original."; // #114
        if (jewelTemplateId == Bless && currentLevel >= BlessCap) return $"A Joia da Bênção só leva até +{BlessCap} — daqui pra cima é com a Joia da Alma.";
        if (jewelTemplateId == Soul && currentLevel < BlessCap) return $"A Joia da Alma só funciona a partir de +{BlessCap} — antes use a Joia da Bênção.";
        if (jewelTemplateId == Soul && currentLevel >= SoulCap) return $"De +{SoulCap} pra cima é só na máquina do Caos (Chaos Goblin, em Noria).";
        return null;
    }

    /// <summary>Sorteia o resultado (quem chama já conferiu <see cref="Problem"/>). Errar zera o item.</summary>
    public static (JewelOutcome Outcome, int NewLevel) Roll(int jewelTemplateId, int currentLevel, Random random, bool luck = false) =>
        random.NextDouble() < SuccessChance(jewelTemplateId, currentLevel, luck)
            ? (JewelOutcome.Upgraded, currentLevel + 1)
            : (JewelOutcome.Failed, 0);

    /// <summary>Texto da dica da joia (cliente).</summary>
    public static string Description(int jewelTemplateId) => jewelTemplateId switch
    {
        Bless => $"Sobe um equipamento de +0 até +{BlessCap} (100%). Também vai na máquina do Caos.",
        Soul => $"Sobe de +{BlessCap} a +{SoulCap} (50%, 75% se o item tem Sorte); se falhar, o item volta pra +0. Também vai na máquina do Caos.",
        Life => $"Opção adicional: +{ItemOptions.LifeStep} de dano na arma ou de defesa na peça, até +{ItemOptions.LifeMaxLevel * ItemOptions.LifeStep} (50%; se falhar, a opção some).",
        ChaosMixRules.Chaos => "Ingrediente da máquina do Caos (Chaos Goblin, em Noria): +10 a +15, Armas do Caos, Asas e Convite.",
        _ => "",
    };
}
