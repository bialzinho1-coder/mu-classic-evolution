using System.Buffers.Binary;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Agreement;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Implementa o handshake e a cifra de pacotes descritos em Documentation/PROTOCOL.md:
/// ECDH (X25519, via BouncyCastle) + assinatura do servidor (Ed25519) para o handshake,
/// e AEAD (AES-256-GCM nativo do .NET) com nonce implícito para o tráfego contínuo.
///
/// Esqueleto da Etapa 4 — não processa nenhum pacote de gameplay, só a camada de transporte
/// seguro. O lado "cliente" aqui existe apenas para permitir testar o handshake de ponta a
/// ponta antes de haver um cliente Godot real (Etapa 5).
/// </summary>
public sealed class SecureChannel
{
    public const int X25519PublicKeySize = 32;
    public const int Ed25519SignatureSize = 64;
    public const int SessionSaltSize = 8;
    private const int NonceSize = 12; // exigido pelo AesGcm
    private const int TagSize = 16;

    private byte[]? _sendKey;
    private byte[]? _receiveKey;
    private byte[] _sessionSalt = new byte[SessionSaltSize];

    public bool IsEstablished => _sendKey is not null && _receiveKey is not null;

    /// <summary>Gera um par de chaves X25519 efêmero (usado por ambos os lados do handshake).</summary>
    public static (X25519PrivateKeyParameters privateKey, byte[] publicKeyBytes) GenerateEphemeralKeyPair()
    {
        var random = new SecureRandom();
        var generator = new X25519KeyPairGenerator();
        generator.Init(new X25519KeyGenerationParameters(random));
        var keyPair = generator.GenerateKeyPair();
        var privateKey = (X25519PrivateKeyParameters)keyPair.Private;
        var publicKey = (X25519PublicKeyParameters)keyPair.Public;
        return (privateKey, publicKey.GetEncoded());
    }

    /// <summary>
    /// Lado do servidor do handshake: recebe a chave pública efêmera do cliente (ClientHello),
    /// gera a própria chave efêmera, assina o par (ServerHello) e deriva as chaves de sessão.
    /// </summary>
    public (byte[] serverEphemeralPublicKey, byte[] signature, byte[] sessionSalt) PerformServerHandshake(
        byte[] clientEphemeralPublicKey, ServerIdentity identity)
    {
        var (serverPrivate, serverPublicBytes) = GenerateEphemeralKeyPair();
        var clientPublic = new X25519PublicKeyParameters(clientEphemeralPublicKey, 0);

        var agreement = new X25519Agreement();
        agreement.Init(serverPrivate);
        var sharedSecret = new byte[agreement.AgreementSize];
        agreement.CalculateAgreement(clientPublic, sharedSecret, 0);

        new SecureRandom().NextBytes(_sessionSalt);

        var signature = identity.SignHandshake(BuildTranscript(clientEphemeralPublicKey, serverPublicBytes));

        DeriveSessionKeys(sharedSecret, isServer: true);

        return (serverPublicBytes, signature, _sessionSalt);
    }

    /// <summary>
    /// Lado do cliente do handshake: com a própria chave efêmera já gerada e enviada como
    /// ClientHello, processa o ServerHello (chave pública efêmera do servidor + assinatura +
    /// salt da sessão), verifica a assinatura com a chave de identidade conhecida do servidor
    /// (fixada no build do cliente) e deriva as chaves de sessão.
    /// </summary>
    public bool PerformClientHandshake(
        X25519PrivateKeyParameters clientEphemeralPrivateKey,
        byte[] clientEphemeralPublicKey,
        byte[] serverEphemeralPublicKey,
        byte[] signature,
        byte[] sessionSalt,
        Ed25519PublicKeyParameters serverIdentityPublicKey)
    {
        if (!ServerIdentity.VerifyHandshake(serverIdentityPublicKey, BuildTranscript(clientEphemeralPublicKey, serverEphemeralPublicKey), signature))
        {
            return false;
        }

        var serverPublic = new X25519PublicKeyParameters(serverEphemeralPublicKey, 0);
        var agreement = new X25519Agreement();
        agreement.Init(clientEphemeralPrivateKey);
        var sharedSecret = new byte[agreement.AgreementSize];
        agreement.CalculateAgreement(serverPublic, sharedSecret, 0);

        _sessionSalt = sessionSalt;
        DeriveSessionKeys(sharedSecret, isServer: false);
        return true;
    }

    private static byte[] BuildTranscript(byte[] clientEphemeralPublicKey, byte[] serverEphemeralPublicKey)
    {
        var transcript = new byte[clientEphemeralPublicKey.Length + serverEphemeralPublicKey.Length];
        clientEphemeralPublicKey.CopyTo(transcript, 0);
        serverEphemeralPublicKey.CopyTo(transcript, clientEphemeralPublicKey.Length);
        return transcript;
    }

    private void DeriveSessionKeys(byte[] sharedSecret, bool isServer)
    {
        // Duas chaves de 32 bytes (AES-256), uma por direção, derivadas via HKDF (nativo do .NET).
        var clientToServerKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, outputLength: 32,
            salt: _sessionSalt, info: "MuClassicEvolution:client->server"u8.ToArray());
        var serverToClientKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, outputLength: 32,
            salt: _sessionSalt, info: "MuClassicEvolution:server->client"u8.ToArray());

        _sendKey = isServer ? serverToClientKey : clientToServerKey;
        _receiveKey = isServer ? clientToServerKey : serverToClientKey;
    }

    /// <summary>Cifra o payload de um pacote de saída (AES-256-GCM; retorna ciphertext + tag).</summary>
    public byte[] Encrypt(uint sequenceNumber, ReadOnlySpan<byte> plaintext)
    {
        if (_sendKey is null)
            throw new InvalidOperationException("Handshake ainda não concluído.");

        var nonce = BuildNonce(sequenceNumber);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];

        using var aesGcm = new AesGcm(_sendKey, TagSize);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag);

        var result = new byte[ciphertext.Length + TagSize];
        ciphertext.CopyTo(result, 0);
        tag.CopyTo(result.AsSpan(ciphertext.Length));
        return result;
    }

    /// <summary>Decifra e autentica o payload de um pacote recebido (ciphertext + tag).</summary>
    public byte[] Decrypt(uint sequenceNumber, ReadOnlySpan<byte> ciphertextWithTag)
    {
        if (_receiveKey is null)
            throw new InvalidOperationException("Handshake ainda não concluído.");

        var nonce = BuildNonce(sequenceNumber);
        var ciphertext = ciphertextWithTag[..^TagSize];
        var tag = ciphertextWithTag[^TagSize..];
        var plaintext = new byte[ciphertext.Length];

        using var aesGcm = new AesGcm(_receiveKey, TagSize);
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }

    private byte[] BuildNonce(uint sequenceNumber)
    {
        var nonce = new byte[NonceSize];
        _sessionSalt.CopyTo(nonce, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(nonce.AsSpan(SessionSaltSize), sequenceNumber);
        return nonce;
    }
}
