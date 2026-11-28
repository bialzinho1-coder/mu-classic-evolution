using System.Buffers.Binary;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Cabeçalho de pacote do protocolo próprio (ver Documentation/PROTOCOL.md).
/// Layout: 2 bytes tamanho total, 2 bytes opcode, 4 bytes número de sequência, N bytes payload cifrado.
/// </summary>
public readonly record struct PacketHeader(ushort TotalLength, ushort Opcode, uint SequenceNumber)
{
    public const int Size = 8;

    public void WriteTo(Span<byte> destination)
    {
        if (destination.Length < Size)
            throw new ArgumentException("Buffer menor que o cabeçalho do pacote.", nameof(destination));

        BinaryPrimitives.WriteUInt16LittleEndian(destination[..2], TotalLength);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[2..4], Opcode);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[4..8], SequenceNumber);
    }

    public static PacketHeader ReadFrom(ReadOnlySpan<byte> source)
    {
        if (source.Length < Size)
            throw new ArgumentException("Buffer menor que o cabeçalho do pacote.", nameof(source));

        var totalLength = BinaryPrimitives.ReadUInt16LittleEndian(source[..2]);
        var opcode = BinaryPrimitives.ReadUInt16LittleEndian(source[2..4]);
        var sequence = BinaryPrimitives.ReadUInt32LittleEndian(source[4..8]);
        return new PacketHeader(totalLength, opcode, sequence);
    }
}
