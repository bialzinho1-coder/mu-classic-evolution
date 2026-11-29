using MuClassicEvolution.Server.Network.Original;

namespace MuClassicEvolution.Server.Network.Tests.Original;

public class Xor32CryptorTests
{
    [Fact]
    public void EncryptThenDecrypt_RoundTrips_WithDefaultKey()
    {
        byte[] original = [0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 130, 140, 150];
        var working = (byte[])original.Clone();

        Xor32Cryptor.Encrypt(working);
        Assert.NotEqual(original, working); // confirma que algo de fato mudou

        Xor32Cryptor.Decrypt(working);
        Assert.Equal(original, working);
    }

    [Fact]
    public void Encrypt_NeverTouchesFirstByte()
    {
        byte[] original = [77, 1, 2, 3, 4, 5];
        var working = (byte[])original.Clone();

        Xor32Cryptor.Encrypt(working);

        Assert.Equal(original[0], working[0]);
    }

    [Fact]
    public void ApplyThreeByteKey_IsSelfInverse()
    {
        byte[] original = "testuser  "u8.ToArray();
        var working = (byte[])original.Clone();

        Xor32Cryptor.ApplyThreeByteKey(working);
        Assert.NotEqual(original, working);

        Xor32Cryptor.ApplyThreeByteKey(working);
        Assert.Equal(original, working);
    }
}
