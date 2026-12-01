namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #65 — consulta de monstros.</summary>
public class MonsterMessageTests
{
    [Fact]
    public void MonstersSnapshot_RoundTrip()
    {
        var monsters = new List<MonsterView>
        {
            new(0, "Bull Fighter", 5, 433.5f, 883.25f, 65, 125, true, true, true),
            new(2, "Spider", 10, 500f, 967f, 0, 200, false, false, false),
        };
        var hits = new List<MonsterHitInfo> { new(0, 19, false), new(0, 0, true) };
        var snapshot = new MonstersSnapshot(monsters, hits, new RespawnInfo(1, 500, 575));

        var (success, message, read, hp, maxHp) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "OK", snapshot, 158, 177));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal((158, 177), (hp, maxHp));
        Assert.Equal(monsters, read.Monsters);
        Assert.Equal(hits, read.Hits);
        Assert.Equal(snapshot.Died, read.Died);
    }
}
