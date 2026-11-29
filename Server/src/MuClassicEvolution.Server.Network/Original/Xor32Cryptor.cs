namespace MuClassicEvolution.Server.Network.Original;

/// <summary>
/// Reimplementação própria (decisão #54) do XOR encadeado de 32 bytes do protocolo histórico do
/// MU Online — aplicado por cima do <see cref="SimpleModulusCryptor"/> ao cifrar, e desfeito
/// antes dele ao decifrar. As chaves abaixo são as chaves padrão públicas do protocolo (parte do
/// formato histórico da Webzen, documentadas pela comunidade há mais de 10 anos), não segredo
/// nosso nem da Webzen.
/// </summary>
public static class Xor32Cryptor
{
    /// <summary>Chave de 32 bytes usada no XOR encadeado do payload de pacotes C3/C4.</summary>
    public static readonly byte[] DefaultKey32 =
    [
        0xAB, 0x11, 0xCD, 0xFE, 0x18, 0x23, 0xC5, 0xA3,
        0xCA, 0x33, 0xC1, 0xCC, 0x66, 0x67, 0x21, 0xF3,
        0x32, 0x12, 0x15, 0x35, 0x29, 0xFF, 0xFE, 0x1D,
        0x44, 0xEF, 0xCD, 0x41, 0x26, 0x3C, 0x4E, 0x4D,
    ];

    /// <summary>Chave de 3 bytes usada na ofuscação leve de usuário/senha do pacote de login.</summary>
    public static readonly byte[] DefaultKey3 = [0xFC, 0xCF, 0xAB];

    /// <summary>
    /// Cifra <paramref name="payload"/> em memória, pulando o byte 0 (o contador anti-replay do
    /// <see cref="SimpleModulusCryptor"/>, que nunca é tocado por este XOR). Processa do início
    /// para o fim — cada byte encadeia no valor **já cifrado** do byte anterior.
    /// </summary>
    public static void Encrypt(Span<byte> payload, byte[]? key = null)
    {
        key ??= DefaultKey32;
        for (var i = 1; i < payload.Length; i++)
        {
            payload[i] = (byte)(payload[i] ^ payload[i - 1] ^ key[i % key.Length]);
        }
    }

    /// <summary>
    /// Decifra <paramref name="payload"/> em memória (inverso de <see cref="Encrypt"/>). Mesma
    /// fórmula por posição, mas processada do **fim para o início** — é essa troca de direção
    /// (não "a mesma operação duas vezes") que desfaz o encadeamento em memória, já que cada byte
    /// precisa do valor ainda-cifrado do byte anterior, que só existe intacto antes de ser
    /// processado nesta passada.
    /// </summary>
    public static void Decrypt(Span<byte> payload, byte[]? key = null)
    {
        key ??= DefaultKey32;
        for (var i = payload.Length - 1; i >= 1; i--)
        {
            payload[i] = (byte)(payload[i] ^ payload[i - 1] ^ key[i % key.Length]);
        }
    }

    /// <summary>
    /// XOR simples (não encadeado) de 3 bytes, usado para ofuscar os campos de usuário/senha do
    /// pacote de login — cada byte do campo é cifrado contra a chave de 3 bytes, girando pelo
    /// índice dentro do campo.
    /// </summary>
    public static void ApplyThreeByteKey(Span<byte> field, byte[]? key = null)
    {
        key ??= DefaultKey3;
        for (var i = 0; i < field.Length; i++)
        {
            field[i] = (byte)(field[i] ^ key[i % key.Length]);
        }
    }
}
