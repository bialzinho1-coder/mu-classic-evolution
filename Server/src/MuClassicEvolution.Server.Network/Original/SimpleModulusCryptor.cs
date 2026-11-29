namespace MuClassicEvolution.Server.Network.Original;

/// <summary>
/// Reimplementação própria (decisão #54) da cifra "SimpleModulus" variante "nova" da era 0.75-0.97
/// (97d/99i) do protocolo histórico do MU Online — blocos de 8 bytes decifrados → 11 bytes
/// cifrados, com um contador anti-replay embutido no primeiro bloco do conteúdo. Design e
/// algoritmo são do protocolo original da Webzen (documentado publicamente há mais de 10 anos,
/// inclusive pelo próprio OpenMU); este código foi escrito do zero a partir dessa documentação
/// de leitura, sem copiar nenhuma linha do OpenMU — ver
/// Documentation/ReverseEngineering/ORIGINAL_PROTOCOL_075.md para a descrição completa.
///
/// <para>
/// <b>Risco residual documentado</b>: o empacotamento de bits (4 valores de 18 bits → 9 bytes)
/// foi reimplementado como um empacotador MSB-first genérico (mais simples de auditar que a
/// manipulação de bytes do original), derivado algebricamente das fórmulas de offset de
/// byte/bit do protocolo — não foi validado ainda contra um cliente real ou uma captura de
/// pacote real, só contra si mesmo (round-trip) e contra os pares de chave documentados.
/// </para>
/// </summary>
public static class SimpleModulusCryptor
{
    private const int PlainBlockSize = 8;
    private const int CipherBlockSize = 11;
    private const int ValueCount = 4;
    private const int BitsPerValue = 18;
    private const int PackedBits = ValueCount * BitsPerValue; // 72 bits = 9 bytes
    private const int PackedBytes = PackedBits / 8;
    private const byte BlockSizeXorConstant = 0x3D;
    private const byte BlockChecksumXorConstant = 0xF8;

    /// <summary>
    /// Cifra <paramref name="content"/> (o conteúdo decifrado completo do pacote, sem cabeçalho).
    /// Se <paramref name="counter"/> não for nulo, ele é inserido como o primeiro byte lógico do
    /// conteúdo antes de dividir em blocos de 8 — igual ao protocolo original, onde o contador
    /// anti-replay só existe uma vez por pacote, não uma vez por bloco.
    /// </summary>
    public static byte[] Encrypt(ReadOnlySpan<byte> content, SimpleModulusKeySet keys, byte? counter = null)
    {
        var totalLength = content.Length + (counter.HasValue ? 1 : 0);
        var blockCount = Math.Max(1, (totalLength + PlainBlockSize - 1) / PlainBlockSize);
        var output = new byte[blockCount * CipherBlockSize];

        Span<byte> logical = totalLength == 0 ? [] : new byte[totalLength];
        if (counter.HasValue)
        {
            logical[0] = counter.Value;
            content.CopyTo(logical[1..]);
        }
        else
        {
            content.CopyTo(logical);
        }

        Span<byte> block = stackalloc byte[PlainBlockSize];
        for (var b = 0; b < blockCount; b++)
        {
            var offset = b * PlainBlockSize;
            var remaining = Math.Min(PlainBlockSize, totalLength - offset);
            block.Clear();
            if (remaining > 0)
            {
                logical.Slice(offset, remaining).CopyTo(block);
            }

            EncryptBlock(block, remaining, keys, output.AsSpan(b * CipherBlockSize, CipherBlockSize));
        }

        return output;
    }

    /// <summary>
    /// Decifra <paramref name="cipher"/> (múltiplos blocos de 11 bytes) de volta ao conteúdo
    /// original. Se <paramref name="hadCounter"/> for verdadeiro, o primeiro byte lógico
    /// recuperado (o contador) é descartado do resultado — quem chama só recebe o conteúdo real.
    /// </summary>
    public static byte[] Decrypt(ReadOnlySpan<byte> cipher, SimpleModulusKeySet keys, bool hadCounter = false)
    {
        if (cipher.Length % CipherBlockSize != 0)
        {
            throw new ArgumentException($"O tamanho do conteúdo cifrado ({cipher.Length}) não é múltiplo do tamanho de bloco ({CipherBlockSize}).", nameof(cipher));
        }

        var blockCount = cipher.Length / CipherBlockSize;
        var logical = new List<byte>(blockCount * PlainBlockSize);

        Span<byte> block = stackalloc byte[PlainBlockSize];
        for (var b = 0; b < blockCount; b++)
        {
            var realCount = DecryptBlock(cipher.Slice(b * CipherBlockSize, CipherBlockSize), keys, block);
            for (var i = 0; i < realCount; i++)
            {
                logical.Add(block[i]);
            }
        }

        if (hadCounter)
        {
            if (logical.Count == 0)
            {
                throw new InvalidDataException("Conteúdo decifrado vazio, mas esperava-se um byte de contador.");
            }

            logical.RemoveAt(0);
        }

        return logical.ToArray();
    }

    private static void EncryptBlock(ReadOnlySpan<byte> plain8, int realByteCount, SimpleModulusKeySet keys, Span<byte> cipher11)
    {
        var input = new uint[ValueCount];
        for (var i = 0; i < ValueCount; i++)
        {
            input[i] = (uint)(plain8[i * 2] | (plain8[(i * 2) + 1] << 8));
        }

        var result = new uint[ValueCount];
        result[0] = ((keys.Xor[0] ^ input[0]) * keys.Crypt[0]) % keys.Modulus[0];
        for (var i = 1; i < ValueCount; i++)
        {
            var chained = input[i] ^ (result[i - 1] & 0xFFFF);
            result[i] = ((keys.Xor[i] ^ chained) * keys.Crypt[i]) % keys.Modulus[i];
        }

        for (var i = 0; i < ValueCount - 1; i++)
        {
            result[i] = result[i] ^ keys.Xor[i] ^ (result[i + 1] & 0xFFFF);
        }

        cipher11.Clear();
        for (var i = 0; i < ValueCount; i++)
        {
            WriteBitsMsbFirst(cipher11[..PackedBytes], i * BitsPerValue, result[i], BitsPerValue);
        }

        byte checksum = BlockChecksumXorConstant;
        for (var i = 0; i < realByteCount; i++)
        {
            checksum ^= plain8[i];
        }

        var size = (byte)((realByteCount ^ BlockSizeXorConstant) ^ checksum);
        cipher11[PackedBytes] = size;
        cipher11[PackedBytes + 1] = checksum;
    }

    private static int DecryptBlock(ReadOnlySpan<byte> cipher11, SimpleModulusKeySet keys, Span<byte> plain8)
    {
        var size = cipher11[PackedBytes];
        var checksum = cipher11[PackedBytes + 1];
        var realByteCount = (size ^ checksum) ^ BlockSizeXorConstant;

        var folded = new uint[ValueCount];
        for (var i = 0; i < ValueCount; i++)
        {
            folded[i] = ReadBitsMsbFirst(cipher11[..PackedBytes], i * BitsPerValue, BitsPerValue);
        }

        var result = new uint[ValueCount];
        result[ValueCount - 1] = folded[ValueCount - 1];
        for (var i = ValueCount - 2; i >= 0; i--)
        {
            result[i] = folded[i] ^ keys.Xor[i] ^ (result[i + 1] & 0xFFFF);
        }

        var input = new uint[ValueCount];
        for (var i = 0; i < ValueCount; i++)
        {
            var raw = keys.Xor[i] ^ ((result[i] * keys.Crypt[i]) % keys.Modulus[i]);
            input[i] = i == 0 ? raw : raw ^ (result[i - 1] & 0xFFFF);
        }

        for (var i = 0; i < ValueCount; i++)
        {
            plain8[i * 2] = (byte)(input[i] & 0xFF);
            plain8[(i * 2) + 1] = (byte)((input[i] >> 8) & 0xFF);
        }

        byte expectedChecksum = BlockChecksumXorConstant;
        for (var i = 0; i < realByteCount && i < PlainBlockSize; i++)
        {
            expectedChecksum ^= plain8[i];
        }

        if (expectedChecksum != checksum)
        {
            throw new InvalidDataException("Checksum do bloco SimpleModulus não confere — chave errada ou dado corrompido.");
        }

        return realByteCount;
    }

    /// <summary>Escreve os <paramref name="bitCount"/> bits mais baixos de <paramref name="value"/>, do mais significativo ao menos significativo, a partir do bit absoluto <paramref name="bitPosition"/> (bit 0 = MSB do byte 0).</summary>
    private static void WriteBitsMsbFirst(Span<byte> target, int bitPosition, uint value, int bitCount)
    {
        for (var b = 0; b < bitCount; b++)
        {
            var bit = (value >> (bitCount - 1 - b)) & 1;
            if (bit == 0)
            {
                continue;
            }

            var pos = bitPosition + b;
            var byteIndex = pos / 8;
            var bitFromTop = pos % 8;
            target[byteIndex] |= (byte)(1 << (7 - bitFromTop));
        }
    }

    private static uint ReadBitsMsbFirst(ReadOnlySpan<byte> source, int bitPosition, int bitCount)
    {
        uint value = 0;
        for (var b = 0; b < bitCount; b++)
        {
            var pos = bitPosition + b;
            var byteIndex = pos / 8;
            var bitFromTop = pos % 8;
            var bit = (source[byteIndex] >> (7 - bitFromTop)) & 1;
            value = (value << 1) | (uint)bit;
        }

        return value;
    }
}
