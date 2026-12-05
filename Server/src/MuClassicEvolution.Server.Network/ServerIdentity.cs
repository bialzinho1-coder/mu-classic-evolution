using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Identidade estática do servidor (par de chaves Ed25519), usada para assinar o ServerHello
/// e permitir que o cliente verifique que está falando com o servidor real — a chave pública
/// fica fixada ("pinned") no build do cliente (ver Documentation/PROTOCOL.md).
///
/// Em produção, a chave privada deve vir de um segredo configurado, não ser gerada a cada boot.
/// <see cref="CreateEphemeralForDevelopment"/> existe só para a Etapa 4 (esqueleto), enquanto
/// não há um mecanismo de configuração/segredos definido.
/// </summary>
public sealed class ServerIdentity
{
    public Ed25519PrivateKeyParameters PrivateKey { get; }
    public Ed25519PublicKeyParameters PublicKey { get; }

    public ServerIdentity(Ed25519PrivateKeyParameters privateKey)
    {
        PrivateKey = privateKey;
        PublicKey = privateKey.GeneratePublicKey();
    }

    /// <summary>
    /// Decisão #134: onde o servidor local guarda a identidade — na pasta do usuário, fora do repositório.
    /// Ao lado fica o <c>.pub</c> (só a chave pública), que o cliente da mesma máquina lê pra conferir o servidor.
    /// </summary>
    public static string DefaultKeyFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MUClassicEvolution", "server_identity.key");

    /// <summary>
    /// Decisão #134: identidade que não muda a cada vez que o servidor liga — lê a chave do arquivo ou, se não
    /// houver (ou estiver estragado), cria uma e grava. Sempre regrava o <c>.pub</c> com a chave pública.
    /// </summary>
    public static ServerIdentity LoadOrCreate(string keyFile)
    {
        ServerIdentity? identity = null;
        if (File.Exists(keyFile))
        {
            try
            {
                var seed = Convert.FromHexString(File.ReadAllText(keyFile).Trim());
                if (seed.Length == Ed25519PrivateKeyParameters.KeySize) identity = new ServerIdentity(new Ed25519PrivateKeyParameters(seed, 0));
            }
            catch (FormatException) { }
        }

        if (identity is null)
        {
            identity = CreateEphemeralForDevelopment();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(keyFile))!);
            File.WriteAllText(keyFile, Convert.ToHexString(identity.PrivateKey.GetEncoded()));
        }

        File.WriteAllText(Path.ChangeExtension(keyFile, ".pub"), Convert.ToHexString(identity.PublicKey.GetEncoded()));
        return identity;
    }

    public static ServerIdentity CreateEphemeralForDevelopment()
    {
        var random = new SecureRandom();
        var generator = new Ed25519KeyPairGenerator();
        generator.Init(new Ed25519KeyGenerationParameters(random));
        var keyPair = generator.GenerateKeyPair();
        return new ServerIdentity((Ed25519PrivateKeyParameters)keyPair.Private);
    }

    public byte[] SignHandshake(ReadOnlySpan<byte> transcript)
    {
        var signer = new Ed25519Signer();
        signer.Init(forSigning: true, PrivateKey);
        var transcriptArray = transcript.ToArray();
        signer.BlockUpdate(transcriptArray, 0, transcriptArray.Length);
        return signer.GenerateSignature();
    }

    public static bool VerifyHandshake(Ed25519PublicKeyParameters serverPublicKey, ReadOnlySpan<byte> transcript, byte[] signature)
    {
        var verifier = new Ed25519Signer();
        verifier.Init(forSigning: false, serverPublicKey);
        var transcriptArray = transcript.ToArray();
        verifier.BlockUpdate(transcriptArray, 0, transcriptArray.Length);
        return verifier.VerifySignature(signature);
    }
}
