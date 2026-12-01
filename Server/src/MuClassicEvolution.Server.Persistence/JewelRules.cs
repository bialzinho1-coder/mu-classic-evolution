using System;

namespace MuClassicEvolution.Server.Persistence;

public enum JewelOutcome
{
    Upgraded = 1,
    Failed = 2,
}

/// <summary>
/// Joias de upgrade (decisão #70, Era 5c), com as regras do MU original escolhidas pelo jogador:
/// a Joia da Bênção leva o equipamento de +0 a +6 sem errar; a Joia da Alma leva de +6 a +9 com
/// 50% e, de +9 a +15, com a chance caindo de 45% pra 20%. Errar com a Alma zera o item pra +0
/// (a joia some do mesmo jeito). Arquivo puro, compartilhado com o cliente (simulação offline e dica).
/// </summary>
public static class JewelRules
{
    public const int Bless = 40;
    public const int Soul = 41;

    /// <summary>Nível máximo de upgrade (decisão #25).</summary>
    public const int MaxUpgrade = 15;

    /// <summary>Até onde a Bênção leva; daqui pra cima é com a Alma.</summary>
    public const int BlessCap = 6;

    /// <summary>Último nível em que a Alma ainda tem 50% (o próximo, +10, já cai pra 45%).</summary>
    public const int SoulHalfChanceCap = 9;

    /// <summary>Chance de cada monstro abatido derrubar uma joia (separada do drop normal de 3%).</summary>
    public const double BlessDropChance = 0.005;
    public const double SoulDropChance = 0.0025;

    public static bool IsJewel(int templateId) => templateId is Bless or Soul;

    /// <summary>Chance de subir do nível atual pro próximo (0 = essa joia não serve nesse nível).</summary>
    public static double SuccessChance(int jewelTemplateId, int currentLevel) => jewelTemplateId switch
    {
        Bless when currentLevel is >= 0 and < BlessCap => 1.0,
        Soul when currentLevel is >= BlessCap and < SoulHalfChanceCap => 0.5,
        Soul when currentLevel is >= SoulHalfChanceCap and < MaxUpgrade => 0.45 - (currentLevel - SoulHalfChanceCap) * 0.05,
        _ => 0,
    };

    /// <summary>Por que essa joia não pode ir nesse item (nulo = pode).</summary>
    public static string? Problem(int jewelTemplateId, ItemTemplate target, int currentLevel)
    {
        if (!IsJewel(jewelTemplateId)) return "Isso não é uma joia.";
        if (target.Slot == EquipmentSlot.Consumable) return "Joias só funcionam em equipamento.";
        if (currentLevel >= MaxUpgrade) return $"{target.Name} já está no máximo (+{MaxUpgrade}).";
        if (jewelTemplateId == Bless && currentLevel >= BlessCap) return $"A Joia da Bênção só leva até +{BlessCap} — daqui pra cima é com a Joia da Alma.";
        if (jewelTemplateId == Soul && currentLevel < BlessCap) return $"A Joia da Alma só funciona a partir de +{BlessCap} — antes use a Joia da Bênção.";
        return null;
    }

    /// <summary>Sorteia o resultado (quem chama já conferiu <see cref="Problem"/>). Errar zera o item.</summary>
    public static (JewelOutcome Outcome, int NewLevel) Roll(int jewelTemplateId, int currentLevel, Random random) =>
        random.NextDouble() < SuccessChance(jewelTemplateId, currentLevel)
            ? (JewelOutcome.Upgraded, currentLevel + 1)
            : (JewelOutcome.Failed, 0);

    /// <summary>Joia derrubada por um monstro abatido; nulo = nenhuma.</summary>
    public static int? RollDrop(Random random)
    {
        var roll = random.NextDouble();
        if (roll < BlessDropChance) return Bless;
        if (roll < BlessDropChance + SoulDropChance) return Soul;
        return null;
    }

    /// <summary>Texto da dica da joia (cliente).</summary>
    public static string Description(int jewelTemplateId) => jewelTemplateId switch
    {
        Bless => $"Sobe um equipamento de +0 até +{BlessCap} (100%).",
        Soul => $"Sobe de +{BlessCap} a +{SoulHalfChanceCap} (50%) e até +{MaxUpgrade} (45% → 20%). Se falhar, o item volta pra +0.",
        _ => "",
    };
}
