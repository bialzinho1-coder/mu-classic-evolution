using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Aprender habilidades com item (decisão #79, Era 7b), como no MU original: o Dark Wizard aprende
/// magias com pergaminhos (vendidos pela maga Pasi) e a Fairy Elf aprende com orbes (Elf Lala).
/// O mago já nasce sabendo a Bola de Energia; a elfa nasce sem nenhuma. As outras classes seguem
/// liberando as habilidades por nível (decisão #50). Arquivo compartilhado com o cliente.
/// </summary>
public static class SkillLearningRules
{
    /// <summary>Pergaminhos do mago: item 51..60 ensina a habilidade 1001..1010 (as 10 magias do original, decisão #84).</summary>
    public const int FirstScroll = 51;

    /// <summary>Orbes da elfa: item 61..66 ensina a habilidade 1101..1106.</summary>
    public const int FirstOrb = 61;

    /// <summary>Quantas magias o mago aprende com pergaminho (1001..1010).</summary>
    public const int WizardSpells = 10;

    /// <summary>Pergaminhos do Dark Lord (decisão #82): 81 Explosão de Fogo, 82 Convocar, 83 Aumentar Dano Crítico, 84 Lança Elétrica.</summary>
    public const int FirstLordScroll = 81;

    private static readonly int[] LordScrollSkills = [1302, 1303, 1304, 1306];

    public static bool LearnsByItem(CharacterClass characterClass) =>
        characterClass is CharacterClass.DarkWizard or CharacterClass.FairyElf or CharacterClass.DarkLord;

    /// <summary>Habilidades que a classe já sabe ao nascer.</summary>
    public static int[] StarterSkills(CharacterClass characterClass) =>
        characterClass switch
        {
            CharacterClass.DarkWizard => [1001],
            CharacterClass.DarkLord => [1301], // Força
            _ => [],
        };

    /// <summary>Habilidades que não se aprendem com item: o Terremoto vem com o Cavalo Sombrio (decisão #82).</summary>
    public static bool IsInnate(int skillId) => skillId == 1305;

    /// <summary>Habilidade que o item ensina (nulo = não é pergaminho nem orbe).</summary>
    public static int? SkillTaughtBy(int templateId) => templateId switch
    {
        >= FirstScroll and < FirstScroll + WizardSpells => 1001 + (templateId - FirstScroll),
        >= FirstOrb and < FirstOrb + 6 => 1101 + (templateId - FirstOrb),
        >= FirstLordScroll and < FirstLordScroll + 4 => LordScrollSkills[templateId - FirstLordScroll],
        _ => null,
    };

    /// <summary>Item que ensina a habilidade (nulo = a habilidade não se aprende com item).</summary>
    public static int? ItemTeaching(int skillId) => skillId switch
    {
        >= 1001 and < 1001 + WizardSpells => FirstScroll + (skillId - 1001),
        >= 1101 and <= 1106 => FirstOrb + (skillId - 1101),
        1302 or 1303 or 1304 or 1306 => FirstLordScroll + Array.IndexOf(LordScrollSkills, skillId),
        _ => null,
    };

    /// <summary>A classe pode usar a habilidade? Pra mago e elfa, só se já aprendeu.</summary>
    public static bool Knows(CharacterClass characterClass, IEnumerable<int> learned, int skillId) =>
        !LearnsByItem(characterClass) || IsInnate(skillId) || learned.Contains(skillId);

    /// <summary>Por que não pode aprender (nulo = pode). Os requisitos são os da habilidade (nível e atributo).</summary>
    public static string? LearnProblem(CharacterClass characterClass, int level, int strength, int agility, int vitality, int energy,
        IEnumerable<int> learned, int skillId)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return "Habilidade não encontrada.";
        if (skill.Class != characterClass) return $"Só {ClassName(skill.Class)} aprende {skill.Name}.";
        if (learned.Contains(skillId)) return $"Você já sabe {skill.Name}.";
        if (level < skill.UnlockLevel) return $"{skill.Name} exige nível {skill.UnlockLevel}.";
        var attribute = skill.RequiredAttribute switch
        {
            AttributeType.Strength => strength,
            AttributeType.Agility => agility,
            AttributeType.Vitality => vitality,
            AttributeType.Energy => energy,
            _ => int.MaxValue,
        };
        if (attribute < skill.RequiredAttributeAmount)
            return $"{skill.Name} exige {skill.RequiredAttributeAmount} de {skill.RequiredAttribute switch { AttributeType.Energy => "Energia", AttributeType.Agility => "Agilidade", AttributeType.Vitality => "Vitalidade", _ => "Força" }}.";
        return null;
    }

    /// <summary>Onde aprender, pra mostrar no atalho bloqueado.</summary>
    public static string WhereToLearn(int skillId) => skillId switch
    {
        >= 1001 and <= 1010 => "Compre o pergaminho com a Pasi, em Lorencia.",
        1305 => "Vem com o Cavalo Sombrio — monte nele.",
        >= 1301 and <= 1306 => "Compre o pergaminho com o Treinador, em Lorencia.",
        _ => "Compre o orbe com a Elf Lala, em Noria.",
    };

    /// <summary>Preço do pergaminho/orbe: cresce com o tipo da habilidade.</summary>
    public static long Price(int skillId) => SkillCatalog.Templates.TryGetValue(skillId, out var s)
        ? s.ManaCost > 0 ? ClassicSkills.Price(s) : s.Type switch
        {
            SkillType.Basic => 3_000,
            SkillType.Aoe => 30_000,
            SkillType.Mobility => 60_000,
            SkillType.Buff => 90_000,
            SkillType.Advanced => 150_000,
            _ => 300_000,
        }
        : 0;

    /// <summary>Lista de habilidades aprendidas no texto que vai na ficha ("1001,1002").</summary>
    public static string Format(IEnumerable<int> learned) => string.Join(",", learned.OrderBy(id => id));

    public static List<int> Parse(string text) =>
        string.IsNullOrWhiteSpace(text) ? new List<int>() : text.Split(',').Select(int.Parse).ToList();

    private static string ClassName(CharacterClass c) => c switch
    {
        CharacterClass.DarkWizard => "o Dark Wizard",
        CharacterClass.FairyElf => "a Fairy Elf",
        CharacterClass.DarkLord => "o Dark Lord",
        _ => c.ToString(),
    };
}
