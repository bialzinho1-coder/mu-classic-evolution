using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Org.BouncyCastle.Crypto.Parameters;

namespace MUClassicEvolution.Client.Network;

/// <summary>
/// Conexão com o GameServer: executa o handshake do protocolo próprio
/// (Documentation/PROTOCOL.md) sobre TCP. Esqueleto da Etapa 5 — ainda não há opcodes de
/// login/gameplay definidos (ver pendências em PROTOCOL.md), então esta classe só estabelece
/// o canal seguro e permite testar o protocolo de ponta a ponta contra o servidor da Etapa 4.
/// </summary>
public sealed class ServerConnection : IDisposable
{
    // ClientHello: [2 bytes versão do protocolo][32 bytes chave pública efêmera X25519]
    private const int ClientHelloSize = 2 + ClientSecureChannel.X25519PublicKeySize;

    // ServerHello: [32 bytes chave pública efêmera][64 bytes assinatura Ed25519][8 bytes salt]
    private const int ServerHelloSize = ClientSecureChannel.X25519PublicKeySize
        + ClientSecureChannel.Ed25519SignatureSize
        + ClientSecureChannel.SessionSaltSize;

    private TcpClient? _tcpClient;
    private NetworkStream? _stream;

    public ClientSecureChannel Channel { get; } = new();

    /// <summary>
    /// Chave pública de identidade do servidor já conhecida/fixada (TOFU se nula — ver nota
    /// abaixo). Em produção isso deve vir fixado no build do cliente, não aceito na primeira
    /// conexão; a persistência da identidade do servidor ainda é uma pendência de infraestrutura
    /// (ver DECISIONS.md / PROTOCOL.md), então por ora aceitamos "trust on first use" e avisamos.
    /// </summary>
    public byte[]? KnownServerPublicKey { get; set; }

    public byte[]? LastServerPublicKeySeen { get; private set; }

    /// <summary>
    /// Envia um pacote cifrado genérico (header + payload AEAD) pelo canal já estabelecido.
    /// Não representa nenhum opcode de gameplay real — serve só para validar, de ponta a
    /// ponta, que o transporte do protocolo (Documentation/PROTOCOL.md) funciona contra o
    /// servidor de verdade. Opcodes reais serão definidos conforme cada sistema avançar.
    /// </summary>
    public async Task SendTestPacketAsync(ushort opcode, uint sequenceNumber, byte[] plaintext, CancellationToken cancellationToken = default)
    {
        if (_stream is null)
            throw new InvalidOperationException("Não conectado.");

        var encryptedPayload = Channel.Encrypt(sequenceNumber, plaintext);
        var totalLength = (ushort)(8 + encryptedPayload.Length); // 8 = tamanho do PacketHeader
        var packet = new byte[totalLength];
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(0, 2), totalLength);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), opcode);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), sequenceNumber);
        encryptedPayload.CopyTo(packet, 8);

        await _stream.WriteAsync(packet, cancellationToken);
    }

    public async Task<(bool Success, string Message)> ConnectAsync(string host, int port, ushort protocolVersion, CancellationToken cancellationToken = default)
    {
        try
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync(host, port, cancellationToken);
            _stream = _tcpClient.GetStream();

            var (clientPrivate, clientPublic) = ClientSecureChannel.GenerateEphemeralKeyPair();

            var clientHello = new byte[ClientHelloSize];
            BinaryPrimitives.WriteUInt16LittleEndian(clientHello.AsSpan(0, 2), protocolVersion);
            clientPublic.CopyTo(clientHello, 2);
            await _stream.WriteAsync(clientHello, cancellationToken);

            var serverHello = await ReadExactAsync(_stream, ServerHelloSize, cancellationToken);
            var serverEphemeralPublicKey = serverHello[..ClientSecureChannel.X25519PublicKeySize];
            var signature = serverHello.AsSpan(ClientSecureChannel.X25519PublicKeySize, ClientSecureChannel.Ed25519SignatureSize).ToArray();
            var sessionSalt = serverHello.AsSpan(
                ClientSecureChannel.X25519PublicKeySize + ClientSecureChannel.Ed25519SignatureSize,
                ClientSecureChannel.SessionSaltSize).ToArray();

            LastServerPublicKeySeen = serverEphemeralPublicKey;

            // TOFU: sem chave conhecida ainda, aceitamos a primeira e avisamos. Isso é uma
            // limitação temporária — pinning real requer um mecanismo de configuração/segredos
            // que ainda não existe (ver pendências em PROTOCOL.md).
            var serverIdentityPublicKey = KnownServerPublicKey is null
                ? null
                : new Ed25519PublicKeyParameters(KnownServerPublicKey, 0);

            if (serverIdentityPublicKey is not null)
            {
                var verified = Channel.CompleteHandshake(
                    clientPrivate, clientPublic, serverEphemeralPublicKey, signature, sessionSalt, serverIdentityPublicKey);

                if (!verified)
                {
                    return (false, "Assinatura do servidor inválida — possível impersonação. Conexão recusada.");
                }

                return (true, "Conectado com canal seguro verificado.");
            }

            // Sem chave fixada: não há como verificar a assinatura ainda, então avisamos
            // explicitamente em vez de fingir segurança que não temos.
            return (false,
                "AVISO: nenhuma chave de identidade do servidor foi fixada neste cliente ainda " +
                "(pendência de infraestrutura). Conexão TCP e troca de chaves efêmeras ocorreram, " +
                "mas a assinatura do servidor NÃO foi verificada — não use isso como prova de " +
                "segurança, só de que o transporte funciona.");
        }
        catch (Exception ex)
        {
            return (false, $"Falha ao conectar: {ex.Message}");
        }
    }

    private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int count, CancellationToken cancellationToken)
    {
        var buffer = new byte[count];
        var offset = 0;
        while (offset < count)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken);
            if (read == 0)
                throw new System.IO.EndOfStreamException();
            offset += read;
        }
        return buffer;
    }

    /// <summary>
    /// Envia um LoginRequest (opcode 1000) e lê o LoginResponse (opcode 1001) — formato de
    /// payload espelha Server/src/MuClassicEvolution.Server.Network/LoginMessages.cs.
    /// </summary>
    public async Task<(bool Success, string Message, List<(string Name, byte ClassId, int Level)> Characters)> SendLoginAsync(
        string username, string password, CancellationToken cancellationToken = default)
    {
        if (_stream is null)
            throw new InvalidOperationException("Não conectado.");

        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(username);
            writer.Write(password);
        }

        await SendTestPacketAsync(opcode: 1000, sequenceNumber: 0, requestStream.ToArray(), cancellationToken);

        var headerBytes = await ReadExactAsync(_stream, 8, cancellationToken);
        var totalLength = BinaryPrimitives.ReadUInt16LittleEndian(headerBytes.AsSpan(0, 2));
        var payloadSize = totalLength - 8;
        var encryptedPayload = await ReadExactAsync(_stream, payloadSize, cancellationToken);
        var plaintext = Channel.Decrypt(sequenceNumber: 0, encryptedPayload);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var count = reader.ReadInt32();
        var characters = new List<(string, byte, int)>(count);
        for (var i = 0; i < count; i++)
        {
            var name = reader.ReadString();
            var classId = reader.ReadByte();
            var level = reader.ReadInt32();
            characters.Add((name, classId, level));
        }

        return (success, message, characters);
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _tcpClient?.Dispose();
    }
}
