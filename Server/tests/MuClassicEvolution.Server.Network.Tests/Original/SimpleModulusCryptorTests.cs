using MuClassicEvolution.Server.Network.Original;

namespace MuClassicEvolution.Server.Network.Tests.Original;

public class SimpleModulusCryptorTests
{
    [Fact]
    public void ServerToClient_RoundTrip_RecoversOriginalContent_WithCounter()
    {
        byte[] original = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ServerEncrypt, counter: 0);
        var decrypted = SimpleModulusCryptor.Decrypt(cipher, SimpleModulusKeys.ClientDecrypt, hadCounter: true);

        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void ClientToServer_RoundTrip_RecoversOriginalContent_WithCounter()
    {
        byte[] original = "LoginRequestPayload"u8.ToArray();

        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ClientEncrypt, counter: 42);
        var decrypted = SimpleModulusCryptor.Decrypt(cipher, SimpleModulusKeys.ServerDecrypt, hadCounter: true);

        Assert.Equal(original, decrypted);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(16)]
    [InlineData(48)]
    [InlineData(63)]
    public void RoundTrip_HandlesVariousLengths_WithCounter(int contentLength)
    {
        var original = new byte[contentLength];
        for (var i = 0; i < contentLength; i++)
        {
            original[i] = (byte)(i * 7 + 3);
        }

        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ServerEncrypt, counter: 200);
        var decrypted = SimpleModulusCryptor.Decrypt(cipher, SimpleModulusKeys.ClientDecrypt, hadCounter: true);

        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void RoundTrip_WithoutCounter_RecoversOriginalContent()
    {
        byte[] original = [10, 20, 30, 40, 50, 60, 70, 80, 90, 100];

        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ServerEncrypt);
        var decrypted = SimpleModulusCryptor.Decrypt(cipher, SimpleModulusKeys.ClientDecrypt);

        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void Encrypt_ProducesBlockAlignedOutput()
    {
        byte[] original = new byte[20];

        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ServerEncrypt, counter: 0);

        // 20 bytes de conteúdo + 1 de contador = 21 -> 3 blocos de 8 (ceil(21/8)=3) -> 3*11 = 33 bytes.
        Assert.Equal(33, cipher.Length);
    }

    [Fact]
    public void Decrypt_WithWrongKeys_ThrowsOnChecksumMismatch()
    {
        byte[] original = [1, 2, 3, 4, 5, 6, 7, 8];
        var cipher = SimpleModulusCryptor.Encrypt(original, SimpleModulusKeys.ServerEncrypt, counter: 0);

        Assert.Throws<InvalidDataException>(() =>
            SimpleModulusCryptor.Decrypt(cipher, SimpleModulusKeys.ServerEncrypt, hadCounter: true));
    }
}
