using MuClassicEvolution.Server.Network;
using Xunit;

namespace MuClassicEvolution.Server.Network.Tests;

public class PacketHeaderTests
{
    [Fact]
    public void WriteTo_ThenReadFrom_RoundTripsAllFields()
    {
        var original = new PacketHeader(TotalLength: 1234, Opcode: 42, SequenceNumber: 999_999);
        var buffer = new byte[PacketHeader.Size];

        original.WriteTo(buffer);
        var parsed = PacketHeader.ReadFrom(buffer);

        Assert.Equal(original.TotalLength, parsed.TotalLength);
        Assert.Equal(original.Opcode, parsed.Opcode);
        Assert.Equal(original.SequenceNumber, parsed.SequenceNumber);
    }

    [Fact]
    public void WriteTo_WithBufferTooSmall_Throws()
    {
        var header = new PacketHeader(10, 1, 1);
        var tooSmall = new byte[PacketHeader.Size - 1];

        Assert.Throws<ArgumentException>(() => header.WriteTo(tooSmall));
    }

    [Fact]
    public void ReadFrom_WithBufferTooSmall_Throws()
    {
        var tooSmall = new byte[PacketHeader.Size - 1];

        Assert.Throws<ArgumentException>(() => PacketHeader.ReadFrom(tooSmall));
    }
}
