using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #101 (Era 14b): Devil Square.</summary>
public class DevilSquareTests
{
    [Fact]
    public void Squares_FollowTheOriginalLevelRanges()
    {
        Assert.Equal(0, DevilSquareRules.SquareFor(CharacterClass.DarkKnight, 14));
        Assert.Equal(1, DevilSquareRules.SquareFor(CharacterClass.DarkKnight, 130));
        Assert.Equal(2, DevilSquareRules.SquareFor(CharacterClass.DarkKnight, 131));
        Assert.Equal(2, DevilSquareRules.SquareFor(CharacterClass.DarkLord, 111));
        Assert.Equal(6, DevilSquareRules.SquareFor(CharacterClass.FairyElf, 400));
        Assert.Equal((2, 500, 585), MapCatalog.RespawnPoint(DevilSquareRules.MapId(3))); // volta pra Noria
    }

    [Fact]
    public void Opens_OnOddHours_AndRanksLikeTheOriginal()
    {
        var at = new DateTimeOffset(2026, 12, 1, 13, 30, 0, TimeSpan.Zero);
        Assert.Equal(15, DevilSquareRules.NextStart(at).Hour);
        Assert.Equal(15, DevilSquareRules.NextStart(at.AddHours(1)).Hour);
        Assert.Equal(17, DevilSquareRules.NextStart(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero)).Hour);

        Assert.Equal((1, 2, 3, 4, 4), (DevilSquareRules.RewardTier(1, 6), DevilSquareRules.RewardTier(2, 6), DevilSquareRules.RewardTier(3, 6),
            DevilSquareRules.RewardTier(4, 6), DevilSquareRules.RewardTier(6, 6)));
        Assert.Equal((1, 2, 3, 4), (DevilSquareRules.RewardTier(1, 10), DevilSquareRules.RewardTier(3, 10), DevilSquareRules.RewardTier(5, 10), DevilSquareRules.RewardTier(6, 10)));
        Assert.Equal((6000L, 30000L), DevilSquareRules.Rewards[1][0]);
    }

    [Fact]
    public void Invitation_ComesFromSameLevelEyeAndKey()
    {
        var plan = ChaosMixRules.Evaluate([new(DevilSquareRules.DevilEye, 3), new(DevilSquareRules.DevilKey, 3), new(ChaosMixRules.Chaos)]);
        Assert.True(plan.Valid, plan.Error);
        Assert.Equal((ChaosRecipe.DevilInvitation, 3, 400_000L), (plan.Recipe, plan.ResultLevel, plan.Zen));
        Assert.False(ChaosMixRules.Evaluate([new(DevilSquareRules.DevilEye, 3), new(DevilSquareRules.DevilKey, 2), new(ChaosMixRules.Chaos)]).Valid);
        Assert.Equal(1, ChaosMixRules.Evaluate([new(DevilSquareRules.DevilEye), new(DevilSquareRules.DevilKey), new(ChaosMixRules.Chaos)]).ResultLevel); // antigos = +1
        Assert.Equal(3, DevilSquareRules.IngredientSquare(100));
    }

    [Fact]
    public void Waves_AndPoints()
    {
        var spawns = DevilSquareRules.Spawns(2);
        Assert.Equal(3 * DevilSquareRules.WaveSize + 2, spawns.Count);
        Assert.All(spawns, s => Assert.True(s.StartsDormant));
        Assert.Equal((0, 1, 2, 3), (DevilSquareRules.WaveOf(0), DevilSquareRules.WaveOf(12), DevilSquareRules.WaveOf(30), DevilSquareRules.WaveOf(41)));
        Assert.Equal((1, 3, 20), (DevilSquareRules.Points(5), DevilSquareRules.Points(30), DevilSquareRules.Points(40)));
        Assert.True(MonsterCatalog.SpawnsByMap.ContainsKey(DevilSquareRules.MapId(6)));
    }
}
