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
    /// <summary>Pergaminhos do mago: item 51..56 ensina a habilidade 1001..1006.</summary>
    public const int FirstScroll = 51;

    /// <summary>Orbes da elfa: item 61..66 ensina a habilidade 1101..1106.</summary>
    public const int FirstOrb = 61;

    public static bool LearnsByItem(CharacterClass characterClass) =>
        characterClass is CharacterClass.DarkWizard or CharacterClass.FairyElf;

    /// <summary>Habilidades que a classe já sabe ao nascer.</summary>
    public static int[] StarterSkills(CharacterClass characterClass) =>
        characterClass == CharacterClass.DarkWizard ? [1001] : [];

    /// <summary>Habilidade que o item ensina (nulo = não é pergaminho nem orbe).</summary>
    public static int? SkillTaughtBy(int templateId) => templateId switch
    {
        >= FirstScroll and < FirstScroll + 6 => 1001 + (templateId - FirstScroll),
        >= FirstOrb and < FirstOrb + 6 => 1101 + (templateId - FirstOrb),
        _ => null,
    };

    /// <summary>Item que ensina a habilidade (nulo = a habilidade não se aprende com item).</summary>
    public static int? ItemTeaching(int skillId) => skillId switch
    {
        >= 1001 and <= 1006 => FirstScroll + (skillId - 1001),
        >= 1101 and <= 1106 => FirstOrb + (skillId - 1101),
        _ => null,
    };

    /// <summary>A classe pode usar a habilidade? Pra mago e elfa, só se já aprendeu.</summary>
    public static bool Knows(CharacterClass characterClass, IEnumerable<int> learned, int skillId) =>
        !LearnsByItem(characterClass) || learned.Contains(skillId);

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
            return $"{skill.Name} exige {skill.RequiredAttributeAmount} de {(skill.RequiredAttribute == AttributeType.Energy ? "Energia" : "Força")}.";
        return null;
    }

    /// <summary>Onde aprender, pra mostrar no atalho bloqueado.</summary>
    public static string WhereToLearn(int skillId) =>
        skillId is >= 1001 and <= 1006 ? "Compre o pergaminho com a Pasi, em Lorencia." : "Compre o orbe com a Elf Lala, em Noria.";

    /// <summary>Preço do pergaminho/orbe: cresce com o tipo da habilidade.</summary>
    public static long Price(int skillId) => SkillCatalog.Templates.TryGetValue(skillId, out var s)
        ? s.Type switch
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
        _ => c.ToString(),
    };
}
