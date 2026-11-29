namespace MuClassicEvolution.Server.Network.Original;

/// <summary>Os 4 tipos de cabeçalho de pacote do protocolo histórico do MU Online (decisão #54).</summary>
public enum ClassicPacketType : byte
{
    /// <summary>Sem criptografia adicional (ou fraca), tamanho em 1 byte (máx. 255).</summary>
    C1 = 0xC1,

    /// <summary>Sem criptografia adicional (ou fraca), tamanho em 2 bytes (máx. 65535).</summary>
    C2 = 0xC2,

    /// <summary>Cifrado com SimpleModulus+Xor32, tamanho em 1 byte (máx. 255).</summary>
    C3 = 0xC3,

    /// <summary>Cifrado com SimpleModulus+Xor32, tamanho em 2 bytes (máx. 65535).</summary>
    C4 = 0xC4,
}

/// <summary>
/// Leitura/escrita do cabeçalho clássico de pacote (decisão #54, reimplementação própria a
/// partir da documentação em Documentation/ReverseEngineering/ORIGINAL_PROTOCOL_075.md — formato
/// histórico público do protocolo da Webzen, não um design nosso). Layout:
/// <c>[tipo:1][tamanho:1 ou 2][código:1][subcódigo opcional:1][payload...]</c>. C1/C3 usam 1
/// byte de tamanho (cabeçalho de 2 bytes); C2/C4 usam 2 bytes de tamanho, big-endian (cabeçalho
/// de 3 bytes).
/// </summary>
public readonly record struct ClassicPacketHeader(ClassicPacketType Type, int TotalLength, byte Code, byte? SubCode)
{
    public int HeaderSize => Type is ClassicPacketType.C1 or ClassicPacketType.C3 ? 2 : 3;

    public int CodeOffset => HeaderSize;

    public int PayloadOffset => CodeOffset + 1 + (SubCode.HasValue ? 1 : 0);

    public static int GetHeaderSize(byte typeByte) => typeByte is (byte)ClassicPacketType.C1 or (byte)ClassicPacketType.C3 ? 2 : 3;

    public static bool IsEncrypted(byte typeByte) => typeByte is (byte)ClassicPacketType.C3 or (byte)ClassicPacketType.C4;

    /// <summary>Lê só o tamanho total declarado no cabeçalho, a partir dos primeiros 1-3 bytes de <paramref name="packet"/>.</summary>
    public static int ReadTotalLength(ReadOnlySpan<byte> packet)
    {
        return packet[0] switch
        {
            (byte)ClassicPacketType.C1 or (byte)ClassicPacketType.C3 => packet[1],
            (byte)ClassicPacketType.C2 or (byte)ClassicPacketType.C4 => (packet[1] << 8) | packet[2],
            _ => throw new InvalidDataException($"Tipo de pacote desconhecido: 0x{packet[0]:X2}."),
        };
    }

    /// <summary>Lê o cabeçalho completo (sem o payload) de um pacote já recebido por inteiro.</summary>
    public static ClassicPacketHeader Read(ReadOnlySpan<byte> packet, bool hasSubCode)
    {
        var type = (ClassicPacketType)packet[0];
        var totalLength = ReadTotalLength(packet);
        var headerSize = GetHeaderSize(packet[0]);
        var code = packet[headerSize];
        byte? subCode = hasSubCode ? packet[headerSize + 1] : null;
        return new ClassicPacketHeader(type, totalLength, code, subCode);
    }

    /// <summary>
    /// Escreve o cabeçalho no início de <paramref name="buffer"/> — o tamanho total é sempre
    /// <paramref name="buffer"/>.Length (o chamador aloca o buffer do tamanho final exato antes
    /// de chamar isto).
    /// </summary>
    public void WriteTo(Span<byte> buffer)
    {
        var totalLength = buffer.Length;
        buffer[0] = (byte)Type;
        switch (Type)
        {
            case ClassicPacketType.C1:
            case ClassicPacketType.C3:
                buffer[1] = (byte)totalLength;
                break;
            case ClassicPacketType.C2:
            case ClassicPacketType.C4:
                buffer[1] = (byte)((totalLength >> 8) & 0xFF);
                buffer[2] = (byte)(totalLength & 0xFF);
                break;
        }

        buffer[CodeOffset] = Code;
        if (SubCode.HasValue)
        {
            buffer[CodeOffset + 1] = SubCode.Value;
        }
    }
}
