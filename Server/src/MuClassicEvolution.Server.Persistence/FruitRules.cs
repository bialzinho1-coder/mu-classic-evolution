using System;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Frutas de atributo (decisão #110), como no original (regras do OpenMU, licença MIT): saem da máquina do Caos
/// (Joia da Criação + Joia do Caos + 3.000.000 Zen, 90%, a fruta é sorteada); comer dá +1 (70%), +2 (25%) ou +3 (5%)
/// pontos no atributo, até o máximo de pontos de fruta do personagem. Pede nível 10 e nada equipado. A chance cai
/// conforme já comeu: 100% até 10 pontos; depois 90/80/70/60/50% por faixa do máximo. Errou, a fruta some mesmo assim.
/// Arquivo puro, compartilhado com o cliente.
/// </summary>
public static class FruitRules
{
    public const int Creation = 38;
    public const int Strength = 110, Agility = 111, Vitality = 112, Energy = 113, Command = 114;
    public static readonly int[] All = [Strength, Agility, Vitality, Energy, Command];

    public const int MinLevel = 10;
    public const long MixZen = 3_000_000;
    public const int MixChance = 90;
    public const double CreationDropChance = 0.001;

    public static bool IsFruit(int templateId) => templateId is >= Strength and <= Command;

    /// <summary>
    /// Máximo de pontos de fruta: cresce com o nível até 127 no nível 400 (MG e DL: 115) — os tetos do original;
    /// a curva linear é própria.
    /// </summary>
    public static int MaxPoints(CharacterClass c, int level)
    {
        var top = c is CharacterClass.MagicGladiator or CharacterClass.DarkLord ? 115 : 127;
        return (int)Math.Round(top * Math.Clamp(level, 0, 400) / 400.0);
    }

    /// <summary>Chance de dar certo (0-1) pelo que já comeu (OpenMU).</summary>
    public static double SuccessChance(int usedPoints, int maxPoints)
    {
        if (usedPoints <= 10) return 1;
        var x = usedPoints - 10;
        return x < 0.1 * maxPoints ? 0.9 : x < 0.3 * maxPoints ? 0.8 : x < 0.5 * maxPoints ? 0.7 : x < 0.8 * maxPoints ? 0.6 : 0.5;
    }

    /// <summary>Quantos pontos uma fruta dá (antes do teto): 1 (70%), 2 (25%), 3 (5%).</summary>
    public static int RollPoints(double roll) => roll < 0.70 ? 1 : roll < 0.95 ? 2 : 3;

    public static string StatName(int fruit) => fruit switch
    {
        Strength => "Força", Agility => "Agilidade", Vitality => "Vitalidade", Energy => "Energia", _ => "Comando",
    };

    /// <summary>Por que não pode comer (nulo = pode).</summary>
    public static string? Problem(CharacterClass c, int level, int usedPoints, int fruit, bool anythingEquipped)
    {
        if (level < MinLevel) return $"As frutas pedem nível {MinLevel}.";
        if (fruit == Command && c != CharacterClass.DarkLord) return "A Fruta de Comando só serve pro Dark Lord.";
        if (anythingEquipped) return "Tire todos os itens equipados antes de comer a fruta.";
        if (usedPoints >= MaxPoints(c, level)) return $"Você já comeu o máximo de frutas pro seu nível ({MaxPoints(c, level)} pontos).";
        return null;
    }

#if !GODOT
    /// <summary>Come a fruta (já conferida por <see cref="Problem"/>): devolve os pontos ganhos (0 = não deu certo).</summary>
    public static int Eat(Character character, int fruit, Random random)
    {
        var max = MaxPoints(character.Class, character.Level);
        if (random.NextDouble() >= SuccessChance(character.UsedFruitPoints, max)) return 0;
        var points = Math.Min(max - character.UsedFruitPoints, RollPoints(random.NextDouble()));
        switch (fruit)
        {
            case Strength: character.Strength += points; break;
            case Agility: character.Agility += points; break;
            case Vitality: character.Vitality += points; break;
            case Energy: character.Energy += points; break;
            default: character.Command += points; break;
        }
        character.UsedFruitPoints += points;
        return points;
    }
#endif
}
