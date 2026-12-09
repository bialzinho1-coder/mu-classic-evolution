using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #186: cada habilidade do Dark Knight com o seu movimento, e os golpes de arma soltos de perto.</summary>
public class AnimationTests186
{
    private static readonly int[] DarkKnightSkills = { 901, 902, 903, 904, 905, 906, 907, 908, 909, 910, 911 };

    [Fact]
    public void EachDarkKnightSkill_HasAClipOfItsOwn()
    {
        var clips = new HashSet<string>();
        foreach (var id in DarkKnightSkills)
            Assert.True(clips.Add(AnimationRules.SkillClip(SkillCatalog.Templates[id])), $"a habilidade {id} repete o clipe de outra");
    }

    [Theory]
    [InlineData(907, "SkillRage")]      // Golpe Furioso
    [InlineData(908, "SkillDeathStab")] // Golpe Mortal
    [InlineData(910, "SkillImpale")]    // Empalar
    [InlineData(904, "SkillCyclone")]   // Ciclone
    [InlineData(911, "SkillDefense")]   // Defesa
    [InlineData(909, "Buff")]           // Fortaleza Maior
    public void TheNewClips_AreTheOnesTheModelHas(int skillId, string clip) =>
        Assert.Equal(clip, AnimationRules.SkillClip(SkillCatalog.Templates[skillId]));

    [Theory]
    [InlineData("SkillRage", "SkillDown")]
    [InlineData("SkillDeathStab", "SkillThrust")]
    [InlineData("SkillImpale", "SkillThrust")]
    [InlineData("SkillCyclone", "SkillSpin")]
    [InlineData("SkillDefense", "Buff")]
    public void AModelWithoutTheNewClip_PlaysTheOldOne(string clip, string old) =>
        Assert.Equal(old, AnimationRules.Fallback(clip));

    [Fact]
    public void TheOtherClassesKeepTheirClips()
    {
        Assert.Equal("SkillDown", AnimationRules.SkillClip(SkillCatalog.Templates[1202]));
        Assert.Equal("SkillThrust", AnimationRules.SkillClip(SkillCatalog.Templates[1301]));
        Assert.Equal("SkillSlash", AnimationRules.SkillClip(SkillCatalog.Templates[1201]));
    }

    [Fact]
    public void TheRagefulBlow_HitsLater_TheOthersAtTheUsualPoint()
    {
        Assert.Equal(0.50, 1.2 * AnimationRules.ImpactFractionOf("SkillRage"), 6);
        foreach (var clip in new[] { "Attack", "Attack2", "SkillDown", "SkillThrust", "SkillDeathStab", "SkillImpale", "SkillCyclone", "SkillSlash", "SkillDefense" })
            Assert.Equal(AnimationRules.ImpactFraction, AnimationRules.ImpactFractionOf(clip));
        Assert.Equal(0.50, AnimationRules.ImpactDelay(1.2, 1f, "SkillRage"), 6);
        Assert.Equal(0.25, AnimationRules.ImpactDelay(1.2, 2f, "SkillRage"), 6);
        Assert.Equal(AnimationRules.ImpactDelay(0.8, 1f), AnimationRules.ImpactDelay(0.8, 1f, "SkillThrust"), 6);
        Assert.Equal(0, AnimationRules.ImpactDelay(1.2, 0f, "SkillRage"));
    }

    [Theory]
    [InlineData(ClassicSkills.FallingSlash, 3)]
    [InlineData(ClassicSkills.Impale, 3)]
    [InlineData(ClassicSkills.Lunge, 2)]
    [InlineData(ClassicSkills.Uppercut, 2)]
    [InlineData(ClassicSkills.Cyclone, 2)]
    [InlineData(ClassicSkills.Slash, 2)]
    [InlineData(ClassicSkills.DeathStab, 2)]
    public void WeaponStrikes_AreCastFromClose_AsInTheOriginal(int skillId, int tiles) =>
        Assert.Equal(tiles, ClassicSkills.WeaponStrikeTiles(skillId));

    [Fact]
    public void TheOtherSkills_KeepTheLongReach()
    {
        foreach (var id in new[] { ClassicSkills.TwistingSlash, ClassicSkills.RagefulBlow, ClassicSkills.GreaterFortitude, ClassicSkills.Defense, 1001, 1104 })
            Assert.Null(ClassicSkills.WeaponStrikeTiles(id));
        Assert.Equal(1.2f, ClassicSkills.TileMeters);
        Assert.True(3 * ClassicSkills.TileUnits < 70f); // o servidor aceita habilidade a até 70 unidades: de perto sempre passa
    }
}
