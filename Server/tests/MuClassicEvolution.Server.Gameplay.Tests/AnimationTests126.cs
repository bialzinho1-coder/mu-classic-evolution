using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #126: os golpes dos heróis no ritmo do MU.</summary>
public class AnimationTests126
{
    [Fact]
    public void NormalAttack_AlternatesTwoSlashes()
    {
        Assert.Equal("Attack", AnimationRules.AttackClip(0));
        Assert.Equal("Attack2", AnimationRules.AttackClip(1));
        Assert.Equal("Attack", AnimationRules.AttackClip(2));
    }

    [Fact]
    public void ActionSpeed_FitsTheClipInTheAttackInterval()
    {
        Assert.Equal(1f, AnimationRules.ActionSpeed(0.8, 0.8), 3);
        Assert.Equal(1.6f, AnimationRules.ActionSpeed(0.8, 0.5), 3);                             // mais agilidade = golpe mais rápido
        Assert.Equal(AnimationRules.MaxActionSpeed, AnimationRules.ActionSpeed(0.8, 0.1));       // com teto
        Assert.Equal(AnimationRules.MinActionSpeed, AnimationRules.ActionSpeed(0.8, 6.0));       // recarga longa não deixa em câmera lenta
        Assert.Equal(1f, AnimationRules.ActionSpeed(0, 1));
    }

    [Fact]
    public void Impact_ComesEarlierWhenTheClipPlaysFaster()
    {
        var normal = AnimationRules.ImpactDelay(0.8, 1f);
        Assert.Equal(0.8 * AnimationRules.ImpactFraction, normal, 6);
        Assert.Equal(normal / 2, AnimationRules.ImpactDelay(0.8, 2f), 6);
    }

    [Theory]
    [InlineData(901, "SkillDown")]   // Golpe Descendente
    [InlineData(902, "SkillThrust")] // Estocada
    [InlineData(903, "SkillUp")]     // Golpe Ascendente
    [InlineData(904, "SkillCyclone")] // Ciclone (#186: movimento próprio)
    [InlineData(905, "SkillSlash")]  // Corte
    [InlineData(906, "SkillSpin")]   // Golpe Giratório
    [InlineData(908, "SkillDeathStab")] // Golpe Mortal (#186)
    [InlineData(911, "SkillDefense")] // Defesa (#186)
    [InlineData(1001, "Cast")]       // Bola de Energia
    [InlineData(1008, "Cast2")]      // Espírito Maligno (em volta)
    [InlineData(1010, "Buff")]       // Barreira de Alma
    [InlineData(1101, "Cast")]       // Cura
    [InlineData(1104, "Attack")]     // Tiro Triplo
    [InlineData(1201, "SkillSlash")] // Golpe de Poder
    [InlineData(1301, "SkillThrust")] // Força
    public void EachSkill_HasItsOwnClip(int skillId, string clip) =>
        Assert.Equal(clip, AnimationRules.SkillClip(SkillCatalog.Templates[skillId]));

    [Fact]
    public void EverySkill_MapsToAnActionClip_AndFallbacksEndInTheAttack()
    {
        foreach (var s in SkillCatalog.Templates.Values)
        {
            var clip = AnimationRules.SkillClip(s);
            Assert.True(AnimationRules.IsAction(clip), $"{s.Name}: {clip}");
            for (var steps = 0; clip != "Attack"; steps++)
            {
                Assert.True(steps < 3, s.Name);
                clip = AnimationRules.Fallback(clip)!;
            }
        }
        Assert.Null(AnimationRules.Fallback("Attack"));
        Assert.False(AnimationRules.IsAction("Idle"));
        Assert.False(AnimationRules.IsAction("Run"));
    }
}
