namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>Drop de Zen (Diretor, 2026-12-09): a pilha vai na lista do chão (1131) sem mudar o formato da mensagem.</summary>
public class ZenGroundMessageTests
{
    [Fact]
    public void ZenPile_RoundTrip_WithModelMinusOne_AndTheAmountInQuantity()
    {
        var items = new List<GroundItemInfo>
        {
            new(Guid.NewGuid(), -1, "1.234 Zen", 0, false, 1100, 1012, 0, 1234),
            new(Guid.NewGuid(), 3, "Elmo de Couro", 2, true, 1101, 1013, 1),
        };

        var (success, message, read) = GroundItemsResponseMessage.Read(GroundItemsResponseMessage.Write(true, "OK", items));

        Assert.True(success);
        Assert.Equal("OK", message);
        Assert.Equal(items, read);
        Assert.Equal((-1, "1.234 Zen", 1234), (read[0].TemplateId, read[0].Name, read[0].Quantity));
    }

    [Fact]
    public void ThreeHundredEntries_FitInOnePacket()
    {
        // O servidor manda no máximo 300 entradas (GroundItemRegistry.MaxListed); com nomes longos e acentuados o pacote
        // fica bem abaixo do teto de 65.535 bytes (tamanho em 2 bytes no cabeçalho).
        var name = new string('É', 60);
        var items = Enumerable.Range(0, 300).Select(i => new GroundItemInfo(Guid.NewGuid(), i % 2 == 0 ? -1 : 500, name, 15, true, i, i, 7, int.MaxValue)).ToList();
        var payload = GroundItemsResponseMessage.Write(true, "OK", items);
        Assert.True(payload.Length < 65_535 - 1024, $"pacote com {payload.Length} bytes");
        Assert.Equal(items, GroundItemsResponseMessage.Read(payload).Items);
    }
}
