using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #66 (Era 4b): o que a barra de habilidades do cliente assume sobre o catálogo do servidor.</summary>
public class SkillBarTests
{
    [Fact]
    public void DarkKnight_HasSixSkills_OnePerType_UnlockingInOrder()
    {
        var skills = SkillCatalog.Templates.Values.Where(s => s.Class == CharacterClass.DarkKnight).OrderBy(s => s.SkillId).ToList();

        Assert.Equal(6, skills.Count);
        Assert.Equal(6, skills.Select(s => s.Type).Distinct().Count());
        Assert.Equal(new[] { 1, 60, 120, 180, 250, 350 }, skills.Select(s => s.UnlockLevel).ToArray());
        Assert.True(BuffEffectCatalog.Definitions.ContainsKey(skills.Single(s => s.Type == SkillType.Buff).SkillId));
    }

    [Fact]
    public void EveryClass_HasItsSkills_ForTheBar()
    {
        // Decisão #84: o mago tem as 10 magias do original (a barra tem 10 atalhos); as outras classes, 6.
        foreach (var cls in Enum.GetValues<CharacterClass>())
            Assert.Equal(cls == CharacterClass.DarkWizard ? 10 : 6, SkillCatalog.Templates.Values.Count(s => s.Class == cls));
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
