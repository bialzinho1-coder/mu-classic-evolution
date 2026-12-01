namespace MuClassicEvolution.Server.Network.Tests;

public class CharacterStatsMessageTests
{
    [Fact]
    public void StatsWithVitals_RoundTrip()
    {
        var stats = new CharacterStats(380, 143_687, 72_580_000, 951, 20, 28, 10, 0, 1891,
            CurrentHp: 944, MaxHp: 944, CurrentMp: 300, MaxMp: 460, CurrentAg: 12, MaxAg: 760);

        var (success, message, read) = CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(true, "OK", stats));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal(stats, read);
    }

    [Fact]
    public void FailureWithoutStats_RoundTrip()
    {
        var (success, message, read) = CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(false, "Nenhum personagem ativo", null));

        Assert.False(success);
        Assert.Equal("Nenhum personagem ativo", message);
        Assert.Null(read);
    }
}
