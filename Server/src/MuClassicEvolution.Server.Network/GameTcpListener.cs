using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Serviço de rede do servidor: aceita conexões TCP, executa o handshake do protocolo
/// (ClientHello/ServerHello, ver Documentation/PROTOCOL.md) e, após estabelecido o canal
/// seguro, apenas lê e decifra pacotes genericamente (sem agir sobre o conteúdo).
///
/// Esqueleto da Etapa 4 — nenhuma regra de gameplay é processada aqui. Os opcodes reais
/// (login, movimento, chat, etc.) serão adicionados conforme cada sistema for especificado.
/// </summary>
public sealed class GameTcpListener(ILogger<GameTcpListener> logger, IOptions<NetworkOptions> options, ILoginService loginService) : BackgroundService
{
    // ClientHello: [2 bytes versão do protocolo][32 bytes chave pública efêmera X25519]
    private const int ClientHelloSize = 2 + SecureChannel.X25519PublicKeySize;

    // ServerHello: [32 bytes chave pública efêmera][64 bytes assinatura Ed25519][8 bytes salt de sessão]
    private const int ServerHelloSize = SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize + SecureChannel.SessionSaltSize;

    private readonly ServerIdentity _identity = ServerIdentity.CreateEphemeralForDevelopment();

    public ServerIdentity Identity => _identity;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listener = new TcpListener(IPAddress.Any, options.Value.Port);
        listener.Start();
        logger.LogInformation(
            "Servidor ouvindo conexões na porta {Port} (identidade: {PublicKey}).",
            options.Value.Port,
            Convert.ToHexString(_identity.PublicKey.GetEncoded()));

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(stoppingToken);
                _ = HandleClientAsync(client, stoppingToken);
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        var endpoint = client.Client.RemoteEndPoint;
        logger.LogInformation("Conexão recebida de {Endpoint}.", endpoint);

        try
        {
            using (client)
            {
                await using var stream = client.GetStream();

                var clientHello = await ReadExactAsync(stream, ClientHelloSize, cancellationToken);
                var clientVersion = BinaryPrimitives.ReadUInt16LittleEndian(clientHello.AsSpan(0, 2));
                var clientEphemeralPublicKey = clientHello[2..];

                if (clientVersion != options.Value.ProtocolVersion)
                {
                    logger.LogWarning(
                        "Cliente {Endpoint} com versão de protocolo incompatível ({ClientVersion} != {ServerVersion}); conexão encerrada.",
                        endpoint, clientVersion, options.Value.ProtocolVersion);
                    return;
                }

                var channel = new SecureChannel();
                var (serverEphemeralPublicKey, signature, sessionSalt) =
                    channel.PerformServerHandshake(clientEphemeralPublicKey, _identity);

                var serverHello = new byte[ServerHelloSize];
                serverEphemeralPublicKey.CopyTo(serverHello, 0);
                signature.CopyTo(serverHello, SecureChannel.X25519PublicKeySize);
                sessionSalt.CopyTo(serverHello, SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize);
                await stream.WriteAsync(serverHello, cancellationToken);

                logger.LogInformation("Canal seguro estabelecido com {Endpoint}.", endpoint);

                // Esqueleto: só lê e decifra pacotes genericamente, sem processar nenhum opcode
                // de gameplay ainda — isso será adicionado conforme cada sistema for especificado.
                await ReadFramedPacketsAsync(stream, channel, endpoint, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Encerramento normal do servidor.
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Conexão com {Endpoint} encerrada com erro.", endpoint);
        }
    }

    private async Task ReadFramedPacketsAsync(NetworkStream stream, SecureChannel channel, System.Net.EndPoint? endpoint, CancellationToken cancellationToken)
    {
        // Sequência de envio do servidor nesta conexão — independente da sequência de recebimento
        // (cada direção tem sua própria chave AEAD, ver SecureChannel/PROTOCOL.md).
        uint sendSequence = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            byte[] headerBytes;
            try
            {
                headerBytes = await ReadExactAsync(stream, PacketHeader.Size, cancellationToken);
            }
            catch (EndOfStreamException)
            {
                logger.LogInformation("Conexão com {Endpoint} fechada pelo cliente.", endpoint);
                return;
            }

            var header = PacketHeader.ReadFrom(headerBytes);
            var payloadSize = header.TotalLength - PacketHeader.Size;
            var encryptedPayload = await ReadExactAsync(stream, payloadSize, cancellationToken);
            var plaintext = channel.Decrypt(header.SequenceNumber, encryptedPayload);

            logger.LogInformation(
                "Pacote recebido de {Endpoint}: opcode={Opcode}, seq={Sequence}, {Bytes} bytes decifrados.",
                endpoint, header.Opcode, header.SequenceNumber, plaintext.Length);

            if (header.Opcode == (ushort)GameOpcode.LoginRequest)
            {
                await HandleLoginRequestAsync(stream, channel, plaintext, endpoint, sendSequence, cancellationToken);
                sendSequence++;
            }
        }
    }

    private async Task HandleLoginRequestAsync(
        NetworkStream stream, SecureChannel channel, byte[] plaintext, System.Net.EndPoint? endpoint, uint sendSequence, CancellationToken cancellationToken)
    {
        var (username, password) = LoginRequestMessage.Read(plaintext);
        var (success, message, characters) = await loginService.AuthenticateAsync(username, password, cancellationToken);

        logger.LogInformation(
            "Tentativa de login de {Endpoint}: usuário={Username}, sucesso={Success}.", endpoint, username, success);

        var responsePayload = LoginResponseMessage.Write(success, message, characters);
        await SendPacketAsync(stream, channel, (ushort)GameOpcode.LoginResponse, sendSequence, responsePayload, cancellationToken);
    }

    private static async Task SendPacketAsync(
        NetworkStream stream, SecureChannel channel, ushort opcode, uint sequenceNumber, byte[] plaintext, CancellationToken cancellationToken)
    {
        var encryptedPayload = channel.Encrypt(sequenceNumber, plaintext);
        var totalLength = (ushort)(PacketHeader.Size + encryptedPayload.Length);
        var packet = new byte[totalLength];
        new PacketHeader(totalLength, opcode, sequenceNumber).WriteTo(packet);
        encryptedPayload.CopyTo(packet, PacketHeader.Size);
        await stream.WriteAsync(packet, cancellationToken);
    }

    private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken);
            if (read == 0)
                throw new EndOfStreamException();
            offset += read;
        }
        return buffer;
    }
}
