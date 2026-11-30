namespace MuClassicEvolution.Server.Gameplay.Tests;

public class LevelProgressionTests
{
    private static Character NewCharacter(CharacterClass cls, int level = 1) => new()
    {
        Name = "Teste",
        Class = cls,
        Level = level,
        Strength = 20,
        Agility = 20,
        Vitality = 20,
        Energy = 20,
    };

    [Fact]
    public void NotEnoughXp_DoesNotLevelUpOrGrantPoints()
    {
        var c = NewCharacter(CharacterClass.DarkKnight);
        Assert.Equal(0, LevelProgression.ApplyExperience(c, CombatFormulas.ExpNeeded(1) - 1));
        Assert.Equal(1, c.Level);
        Assert.Equal(0, c.FreePoints);
    }

    [Fact]
    public void OneLevel_Grants5PointsAndKeepsLeftoverXp()
    {
        var c = NewCharacter(CharacterClass.DarkKnight);
        Assert.Equal(1, LevelProgression.ApplyExperience(c, CombatFormulas.ExpNeeded(1) + 10));
        Assert.Equal(2, c.Level);
        Assert.Equal(5, c.FreePoints);
        Assert.Equal(10, c.Experience);
    }

    [Fact]
    public void BigXpGain_LevelsUpSeveralTimesAtOnce()
    {
        var c = NewCharacter(CharacterClass.FairyElf);
        var xp = CombatFormulas.ExpNeeded(1) + CombatFormulas.ExpNeeded(2) + CombatFormulas.ExpNeeded(3);
        Assert.Equal(3, LevelProgression.ApplyExperience(c, xp));
        Assert.Equal(4, c.Level);
        Assert.Equal(15, c.FreePoints);
    }

    [Theory]
    [InlineData(CharacterClass.MagicGladiator)]
    [InlineData(CharacterClass.DarkLord)]
    public void MagicGladiatorAndDarkLord_Get7PointsPerLevel(CharacterClass cls)
    {
        var c = NewCharacter(cls);
        LevelProgression.ApplyExperience(c, CombatFormulas.ExpNeeded(1));
        Assert.Equal(7, c.FreePoints);
    }

    [Fact]
    public void Level400_IsTheCap_AndGrantsNoMorePoints()
    {
        var c = NewCharacter(CharacterClass.DarkKnight, level: 400);
        Assert.Equal(0, LevelProgression.ApplyExperience(c, long.MaxValue / 2));
        Assert.Equal(400, c.Level);
        Assert.Equal(0, c.FreePoints);
    }

    [Fact]
    public void Allocate_MovesPointsIntoTheChosenAttribute()
    {
        var c = NewCharacter(CharacterClass.DarkKnight);
        c.FreePoints = 10;

        Assert.True(LevelProgression.AllocatePoints(c, AttributeType.Strength, 3).Success);
        Assert.True(LevelProgression.AllocatePoints(c, AttributeType.Agility, 2).Success);
        Assert.True(LevelProgression.AllocatePoints(c, AttributeType.Vitality, 4).Success);
        Assert.True(LevelProgression.AllocatePoints(c, AttributeType.Energy, 1).Success);

        Assert.Equal((23, 22, 24, 21, 0), (c.Strength, c.Agility, c.Vitality, c.Energy, c.FreePoints));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(11)]
    public void Allocate_RejectsInvalidAmounts_WithoutChangingAnything(int amount)
    {
        var c = NewCharacter(CharacterClass.DarkKnight);
        c.FreePoints = 10;

        Assert.False(LevelProgression.AllocatePoints(c, AttributeType.Strength, amount).Success);
        Assert.Equal((20, 10), (c.Strength, c.FreePoints));
    }

    [Fact]
    public void Allocate_CommandOnlyForDarkLord()
    {
        var knight = NewCharacter(CharacterClass.DarkKnight);
        knight.FreePoints = 5;
        Assert.False(LevelProgression.AllocatePoints(knight, AttributeType.Command, 1).Success);
        Assert.Equal(5, knight.FreePoints);

        var lord = NewCharacter(CharacterClass.DarkLord);
        lord.FreePoints = 5;
        Assert.True(LevelProgression.AllocatePoints(lord, AttributeType.Command, 5).Success);
        Assert.Equal((5, 0), (lord.Command, lord.FreePoints));
    }

    [Fact]
    public void Allocate_RejectsNoneAttribute()
    {
        var c = NewCharacter(CharacterClass.DarkKnight);
        c.FreePoints = 5;
        Assert.False(LevelProgression.AllocatePoints(c, AttributeType.None, 1).Success);
        Assert.Equal(5, c.FreePoints);
    }
}
