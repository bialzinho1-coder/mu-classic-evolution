using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Atributos base no nível 1 e pontos de atributo por nível (decisão #23, ver Documentation/CHARACTER_SYSTEMS.md).</summary>
public readonly record struct ClassBaseStats(int Strength, int Agility, int Vitality, int Energy, int Command, int PointsPerLevel);

public static class ClassBaseStatsTable
{
    public static readonly Dictionary<CharacterClass, ClassBaseStats> Values = new()
    {
        [CharacterClass.DarkKnight] = new ClassBaseStats(28, 20, 25, 10, 0, 5),
        [CharacterClass.DarkWizard] = new ClassBaseStats(18, 18, 15, 30, 0, 5),
        [CharacterClass.FairyElf] = new ClassBaseStats(22, 25, 20, 15, 0, 5),
        [CharacterClass.MagicGladiator] = new ClassBaseStats(26, 18, 20, 22, 0, 7),
        [CharacterClass.DarkLord] = new ClassBaseStats(24, 18, 20, 10, 15, 7),
        [CharacterClass.Summoner] = new ClassBaseStats(16, 18, 16, 32, 0, 5),
        [CharacterClass.RageFighter] = new ClassBaseStats(30, 22, 22, 8, 0, 5),
        [CharacterClass.GrowLancer] = new ClassBaseStats(24, 26, 20, 12, 0, 5),
        [CharacterClass.RuneMage] = new ClassBaseStats(16, 20, 16, 30, 0, 5),
        [CharacterClass.Slayer] = new ClassBaseStats(22, 30, 18, 12, 0, 5),
        [CharacterClass.GunCrusher] = new ClassBaseStats(20, 28, 18, 16, 0, 5),
        [CharacterClass.WhiteWizard] = new ClassBaseStats(16, 18, 18, 30, 0, 5),
        [CharacterClass.IllusionKnight] = new ClassBaseStats(20, 24, 18, 20, 0, 5),
        [CharacterClass.Alchemist] = new ClassBaseStats(16, 18, 22, 26, 0, 5),
        [CharacterClass.Crusader] = new ClassBaseStats(28, 16, 28, 10, 0, 5),
        [CharacterClass.Lemuria] = new ClassBaseStats(16, 22, 14, 30, 0, 5),
    };
}
