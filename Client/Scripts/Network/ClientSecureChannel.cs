using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Agreement;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace MUClassicEvolution.Client.Network;

/// <summary>
/// Lado do cliente do canal seguro descrito em Documentation/PROTOCOL.md: ECDH (X25519) +
/// verificação da assinatura do servidor (Ed25519) + AEAD (AES-256-GCM nativo) com nonce
/// implícito. Espelha deliberadamente a lógica de
/// Server/src/MuClassicEvolution.Server.Network/SecureChannel.cs — Client e Server são
/// independentes (ver Documentation/ARCHITECTURE.md), então o código não é compartilhado,
/// apenas o protocolo.
/// </summary>
public sealed class ClientSecureChannel
{
    public const int X25519PublicKeySize = 32;
    public const int Ed25519SignatureSize = 64;
    public const int SessionSaltSize = 8;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private byte[]? _sendKey;
    private byte[]? _receiveKey;
    private byte[] _sessionSalt = new byte[SessionSaltSize];

    public bool IsEstablished => _sendKey is not null && _receiveKey is not null;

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
    /// Verifica a assinatura do ServerHello com a chave de identidade pública do servidor e,
    /// se válida, deriva as chaves de sessão.
    /// </summary>
    public bool CompleteHandshake(
        X25519PrivateKeyParameters clientEphemeralPrivateKey,
        byte[] clientEphemeralPublicKey,
        byte[] serverEphemeralPublicKey,
        byte[] signature,
        byte[] sessionSalt,
        Ed25519PublicKeyParameters serverIdentityPublicKey)
    {
        var transcript = new byte[clientEphemeralPublicKey.Length + serverEphemeralPublicKey.Length];
        clientEphemeralPublicKey.CopyTo(transcript, 0);
        serverEphemeralPublicKey.CopyTo(transcript, clientEphemeralPublicKey.Length);

        var verifier = new Ed25519Signer();
        verifier.Init(forSigning: false, serverIdentityPublicKey);
        verifier.BlockUpdate(transcript, 0, transcript.Length);
        if (!verifier.VerifySignature(signature))
        {
            return false;
        }

        var serverPublic = new X25519PublicKeyParameters(serverEphemeralPublicKey, 0);
        var agreement = new X25519Agreement();
        agreement.Init(clientEphemeralPrivateKey);
        var sharedSecret = new byte[agreement.AgreementSize];
        agreement.CalculateAgreement(serverPublic, sharedSecret, 0);

        _sessionSalt = sessionSalt;

        var clientToServerKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, outputLength: 32,
            salt: _sessionSalt, info: "MuClassicEvolution:client->server"u8.ToArray());
        var serverToClientKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, outputLength: 32,
            salt: _sessionSalt, info: "MuClassicEvolution:server->client"u8.ToArray());

        _sendKey = clientToServerKey;
        _receiveKey = serverToClientKey;
        return true;
    }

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
