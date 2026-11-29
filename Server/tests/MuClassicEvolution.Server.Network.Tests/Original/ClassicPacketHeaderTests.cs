using MuClassicEvolution.Server.Network.Original;

namespace MuClassicEvolution.Server.Network.Tests.Original;

public class ClassicPacketHeaderTests
{
    [Theory]
    [InlineData(ClassicPacketType.C1, 2)]
    [InlineData(ClassicPacketType.C2, 3)]
    [InlineData(ClassicPacketType.C3, 2)]
    [InlineData(ClassicPacketType.C4, 3)]
    public void HeaderSize_MatchesProtocol(ClassicPacketType type, int expectedHeaderSize)
    {
        var header = new ClassicPacketHeader(type, TotalLength: 20, Code: 0xF1, SubCode: null);
        Assert.Equal(expectedHeaderSize, header.HeaderSize);
    }

    [Theory]
    [InlineData(ClassicPacketType.C1, false)]
    [InlineData(ClassicPacketType.C2, false)]
    [InlineData(ClassicPacketType.C3, true)]
    [InlineData(ClassicPacketType.C4, true)]
    public void IsEncrypted_MatchesProtocol(ClassicPacketType type, bool expectedEncrypted)
    {
        Assert.Equal(expectedEncrypted, ClassicPacketHeader.IsEncrypted((byte)type));
    }

    [Fact]
    public void WriteThenRead_C1WithSubCode_RoundTrips()
    {
        var header = new ClassicPacketHeader(ClassicPacketType.C1, TotalLength: 0, Code: 0xF1, SubCode: 0x01);
        var buffer = new byte[48];
        header.WriteTo(buffer);

        Assert.Equal(0xC1, buffer[0]);
        Assert.Equal(48, buffer[1]);
        Assert.Equal(0xF1, buffer[2]);
        Assert.Equal(0x01, buffer[3]);

        var readBack = ClassicPacketHeader.Read(buffer, hasSubCode: true);
        Assert.Equal(ClassicPacketType.C1, readBack.Type);
        Assert.Equal(48, readBack.TotalLength);
        Assert.Equal(0xF1, readBack.Code);
        Assert.Equal((byte)0x01, readBack.SubCode);
        Assert.Equal(4, header.PayloadOffset);
    }

    [Fact]
    public void WriteThenRead_C4WithoutSubCode_UsesBigEndianTwoByteLength()
    {
        var totalLength = 300; // > 255, exige 2 bytes de tamanho (C2/C4)
        var header = new ClassicPacketHeader(ClassicPacketType.C4, TotalLength: 0, Code: 0x1C, SubCode: null);
        var buffer = new byte[totalLength];
        header.WriteTo(buffer);

        Assert.Equal(0xC4, buffer[0]);
        Assert.Equal((byte)((totalLength >> 8) & 0xFF), buffer[1]);
        Assert.Equal((byte)(totalLength & 0xFF), buffer[2]);
        Assert.Equal(0x1C, buffer[3]);

        var readBack = ClassicPacketHeader.Read(buffer, hasSubCode: false);
        Assert.Equal(totalLength, readBack.TotalLength);
        Assert.Equal(4, header.PayloadOffset); // 3 de cabeçalho (C4) + 1 do byte de código, sem subcódigo
    }

    [Fact]
    public void ReadTotalLength_MatchesWrittenLength_ForAllTypes()
    {
        foreach (var type in new[] { ClassicPacketType.C1, ClassicPacketType.C2, ClassicPacketType.C3, ClassicPacketType.C4 })
        {
            var header = new ClassicPacketHeader(type, TotalLength: 0, Code: 0x00, SubCode: null);
            var buffer = new byte[10];
            header.WriteTo(buffer);

            Assert.Equal(10, ClassicPacketHeader.ReadTotalLength(buffer));
        }
    }
}
