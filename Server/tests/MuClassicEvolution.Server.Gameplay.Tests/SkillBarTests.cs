using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #66 (Era 4b): o que a barra de habilidades do cliente assume sobre o catálogo do servidor.</summary>
public class SkillBarTests
{
    [Fact]
    public void ModernClass_HasSixSkills_OnePerType_UnlockingInOrder()
    {
        // Decisão #85: o DK foi pros golpes do original; as classes modernas seguem com os 6 tiers por nível.
        var skills = SkillCatalog.Templates.Values.Where(s => s.Class == CharacterClass.GrowLancer).OrderBy(s => s.SkillId).ToList();

        Assert.Equal(6, skills.Count);
        Assert.Equal(6, skills.Select(s => s.Type).Distinct().Count());
        Assert.Equal(new[] { 1, 60, 120, 180, 250, 350 }, skills.Select(s => s.UnlockLevel).ToArray());
        Assert.True(BuffEffectCatalog.Definitions.ContainsKey(skills.Single(s => s.Type == SkillType.Buff).SkillId));
    }

    [Fact]
    public void EveryClass_HasItsSkills_ForTheBar()
    {
        // Decisão #84/#85: as clássicas com as listas do original (o MG pega o resto emprestado do DK e do mago); as outras, 6.
        foreach (var cls in Enum.GetValues<CharacterClass>())
        {
            var expected = cls switch { CharacterClass.DarkWizard => 16 /* #113: + 6 magias */, CharacterClass.DarkKnight => 11 /* #107: + Empalar e Defesa */, CharacterClass.MagicGladiator => 2, CharacterClass.FairyElf => 8, _ => 6 };
            Assert.Equal(expected, SkillCatalog.Templates.Values.Count(s => s.Class == cls));
            Assert.True(ClassicSkills.Bar(cls, null).Count <= 10);
        }
    }

    [Fact]
    public void SkillCooldown_ScalesWithAgility_WithHalfAsFloor()
    {
        Assert.Equal(6000, CombatFormulas.SkillCooldownMs(6000, agility: 0));
        Assert.Equal(3000, CombatFormulas.SkillCooldownMs(6000, agility: 380)); // piso de 50%
        var registry = new SkillCooldownRegistry();
        var id = Guid.NewGuid();
        Assert.True(registry.TryConsumeSkill(id, 901, 1000));
        Assert.False(registry.TryConsumeSkill(id, 901, 1000));
        Assert.True(registry.TryConsumeSkill(id, 902, 1000)); // cada habilidade tem a sua recarga
    }
}
