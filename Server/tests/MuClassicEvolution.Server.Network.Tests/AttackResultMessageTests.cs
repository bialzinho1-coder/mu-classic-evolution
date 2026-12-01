namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Decisão #64 — resposta de ataque com o revide do monstro.</summary>
public class AttackResultMessageTests
{
    [Fact]
    public void AttackWithCounterAndDrop_RoundTrip()
    {
        var result = new AttackResult(true, "OK", 61, false, true, false, 64, 125, 0, 0, false, 1,
            "Elmo de Couro", true, new MonsterCounter(19, false, 158, 177, false, 1, 450, 860));

        Assert.Equal(result, AttackMonsterResponseMessage.Read(AttackMonsterResponseMessage.Write(result)));
    }

    [Fact]
    public void AttackWithoutCounterOrDrop_RoundTrip()
    {
        var result = new AttackResult(true, "Bull Fighter derrotado!", 70, true, false, true, 0, 125, 437, 250, false, 1);

        Assert.Equal(result, AttackMonsterResponseMessage.Read(AttackMonsterResponseMessage.Write(result)));
    }
}
