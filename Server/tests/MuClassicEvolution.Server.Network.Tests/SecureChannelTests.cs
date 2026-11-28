using System.Text;
using MuClassicEvolution.Server.Network;
using Xunit;

namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>
/// Testa o handshake e a cifra descritos em Documentation/PROTOCOL.md end-to-end dentro do
/// processo (sem sockets reais) — complementa o teste manual já feito contra o servidor real
/// rodando (ver Documentation/ROADMAP.md, Etapa 5).
/// </summary>
public class SecureChannelTests
{
    private static (SecureChannel ServerChannel, SecureChannel ClientChannel, ServerIdentity Identity) CompleteHandshake()
    {
        var identity = ServerIdentity.CreateEphemeralForDevelopment();
        var (clientPrivate, clientPublic) = SecureChannel.GenerateEphemeralKeyPair();

        var serverChannel = new SecureChannel();
        var (serverPublic, signature, salt) = serverChannel.PerformServerHandshake(clientPublic, identity);

        var clientChannel = new SecureChannel();
        var handshakeOk = clientChannel.PerformClientHandshake(
            clientPrivate, clientPublic, serverPublic, signature, salt, identity.PublicKey);

        Assert.True(handshakeOk);
        return (serverChannel, clientChannel, identity);
    }

    [Fact]
    public void Handshake_WithValidSignature_EstablishesBothChannels()
    {
        var (serverChannel, clientChannel, _) = CompleteHandshake();

        Assert.True(serverChannel.IsEstablished);
        Assert.True(clientChannel.IsEstablished);
    }

    [Fact]
    public void Handshake_WithWrongServerIdentity_Fails()
    {
        var realIdentity = ServerIdentity.CreateEphemeralForDevelopment();
        var impostorIdentity = ServerIdentity.CreateEphemeralForDevelopment();
        var (clientPrivate, clientPublic) = SecureChannel.GenerateEphemeralKeyPair();

        var serverChannel = new SecureChannel();
        var (serverPublic, signature, salt) = serverChannel.PerformServerHandshake(clientPublic, realIdentity);

        var clientChannel = new SecureChannel();

        // Cliente espera a chave do impostor, não a do servidor real — a verificação deve falhar.
        var handshakeOk = clientChannel.PerformClientHandshake(
            clientPrivate, clientPublic, serverPublic, signature, salt, impostorIdentity.PublicKey);

        Assert.False(handshakeOk);
        Assert.False(clientChannel.IsEstablished);
    }

    [Fact]
    public void ClientToServer_EncryptThenDecrypt_RoundTrips()
    {
        var (serverChannel, clientChannel, _) = CompleteHandshake();
        var plaintext = Encoding.UTF8.GetBytes("ola servidor, aqui e o cliente");

        var encrypted = clientChannel.Encrypt(sequenceNumber: 5, plaintext);
        var decrypted = serverChannel.Decrypt(sequenceNumber: 5, encrypted);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void ServerToClient_EncryptThenDecrypt_RoundTrips()
    {
        var (serverChannel, clientChannel, _) = CompleteHandshake();
        var plaintext = Encoding.UTF8.GetBytes("ola cliente, aqui e o servidor");

        var encrypted = serverChannel.Encrypt(sequenceNumber: 7, plaintext);
        var decrypted = clientChannel.Decrypt(sequenceNumber: 7, encrypted);

        Assert.Equal(plaintext, decrypted);
    }

    [Fact]
    public void Decrypt_WithWrongSequenceNumber_ThrowsDueToNonceMismatch()
    {
        var (serverChannel, clientChannel, _) = CompleteHandshake();
        var plaintext = Encoding.UTF8.GetBytes("mensagem qualquer");

        var encrypted = clientChannel.Encrypt(sequenceNumber: 1, plaintext);

        Assert.ThrowsAny<Exception>(() => serverChannel.Decrypt(sequenceNumber: 2, encrypted));
    }

    [Fact]
    public void Decrypt_WithTamperedCiphertext_ThrowsDueToAuthenticationFailure()
    {
        var (serverChannel, clientChannel, _) = CompleteHandshake();
        var plaintext = Encoding.UTF8.GetBytes("mensagem qualquer");

        var encrypted = clientChannel.Encrypt(sequenceNumber: 3, plaintext);
        encrypted[0] ^= 0xFF; // corrompe um byte do ciphertext

        Assert.ThrowsAny<Exception>(() => serverChannel.Decrypt(sequenceNumber: 3, encrypted));
    }
}
