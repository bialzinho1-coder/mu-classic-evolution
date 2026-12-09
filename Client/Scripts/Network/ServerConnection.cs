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

    /// <summary>Contador de sequência de envio desta conexão — cada pacote enviado usa um
    /// número novo, nunca reaproveitado (reuso de sequência = reuso de nonce no AES-GCM).</summary>
    private uint _sendSequence;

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

    /// <summary>
    /// Envia uma requisição com o próximo número de sequência e lê a resposta, usando o
    /// número de sequência real do cabeçalho recebido para decifrar (nunca presumir qual
    /// será — cada envio do servidor nesta conexão incrementa a própria sequência dele).
    /// </summary>
    // Um pedido por vez: o jogo dispara pedidos em paralelo (andar enquanto ataca, abrir o
    // inventário, ver o chão…) e, sem essa fila, duas leituras simultâneas do mesmo stream
    // podiam pegar a resposta uma da outra (decisão #63).
    private readonly SemaphoreSlim _requestLock = new(1, 1);

    private async Task<(ushort Opcode, byte[] Plaintext)> SendRequestAsync(ushort requestOpcode, byte[] requestPayload, CancellationToken cancellationToken)
    {
        if (_stream is null)
            throw new InvalidOperationException("Não conectado.");

        await _requestLock.WaitAsync(cancellationToken);
        try
        {
            await SendTestPacketAsync(requestOpcode, _sendSequence++, requestPayload, cancellationToken);

            var headerBytes = await ReadExactAsync(_stream, 8, cancellationToken);
            var totalLength = BinaryPrimitives.ReadUInt16LittleEndian(headerBytes.AsSpan(0, 2));
            var responseOpcode = BinaryPrimitives.ReadUInt16LittleEndian(headerBytes.AsSpan(2, 2));
            var responseSequence = BinaryPrimitives.ReadUInt32LittleEndian(headerBytes.AsSpan(4, 4));
            var payloadSize = totalLength - 8;
            var encryptedPayload = await ReadExactAsync(_stream, payloadSize, cancellationToken);
            var plaintext = Channel.Decrypt(responseSequence, encryptedPayload);

            return (responseOpcode, plaintext);
        }
        finally
        {
            _requestLock.Release();
        }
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
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(username);
            writer.Write(password);
        }

        var (_, plaintext) = await SendRequestAsync(1000, requestStream.ToArray(), cancellationToken);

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

    /// <summary>
    /// Decisão #134: chave pública do servidor desta máquina — o servidor local grava ela num arquivo na pasta do
    /// usuário (ServerIdentity.DefaultKeyFile, com final .pub) e o cliente lê de lá pra conferir com quem está falando.
    /// Nulo se o servidor nunca foi ligado aqui.
    /// </summary>
    public static byte[]? LocalServerPublicKey()
    {
        try
        {
            var file = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MUClassicEvolution", "server_identity.pub");
            if (!File.Exists(file)) return null;
            var key = Convert.FromHexString(File.ReadAllText(file).Trim());
            return key.Length == 32 ? key : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Decisão #134: "Criar conta" (opcode 1192, resposta 1193). O pedido tem o formato do login; criar não
    /// autentica — mande <see cref="SendLoginAsync"/> em seguida na mesma conexão.
    /// </summary>
    public async Task<(bool Success, string Message)> SendRegisterAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(username);
            writer.Write(password);
        }

        var (_, plaintext) = await SendRequestAsync(1192, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>
    /// Envia um CharacterCreateRequest (opcode 1010) e lê o CharacterCreateResponse (1011) —
    /// só funciona depois de um <see cref="SendLoginAsync"/> bem-sucedido NA MESMA conexão
    /// (o servidor associa a sessão autenticada ao socket, não ao pacote).
    /// </summary>
    public async Task<(bool Success, string Message, (string Name, byte ClassId, int Level)? Character)> SendCharacterCreateAsync(
        string name, byte classId, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(name);
            writer.Write(classId);
        }

        var (_, plaintext) = await SendRequestAsync(1010, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var hasCharacter = reader.ReadBoolean();
        (string, byte, int)? character = null;
        if (hasCharacter)
        {
            var characterName = reader.ReadString();
            var characterClassId = reader.ReadByte();
            var characterLevel = reader.ReadInt32();
            character = (characterName, characterClassId, characterLevel);
        }

        return (success, message, character);
    }

    /// <summary>Envia um EnterWorldRequest (opcode 1020) e lê o EnterWorldResponse (1021).</summary>
    public async Task<(bool Success, string Message, int MapId, string MapName, int PositionX, int PositionY)> SendEnterWorldAsync(
        string characterName, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(characterName);
        }

        var (_, plaintext) = await SendRequestAsync(1020, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var mapId = reader.ReadInt32();
        var mapName = reader.ReadString();
        var positionX = reader.ReadInt32();
        var positionY = reader.ReadInt32();

        return (success, message, mapId, mapName, positionX, positionY);
    }

    /// <summary>
    /// Selecionar personagem (Diretor, 2026-12-09): LeaveWorldRequest (1194, sem campos) → LeaveWorldResponse (1195),
    /// no formato do LoginResponse (sucesso, mensagem, lista de personagens da conta). A conexão continua aberta e
    /// autenticada; os avisos guardados do personagem que saiu (convites, cartas, controle) são esquecidos aqui pra
    /// não aparecerem no próximo.
    /// </summary>
    public async Task<(bool Success, string Message, List<(string Name, byte ClassId, int Level)> Characters)> SendLeaveWorldAsync(
        CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1194, Array.Empty<byte>(), cancellationToken);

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

        (TradeInvite, TradeOpen, GuildInvite, FriendInvite, UnreadLetters, Control) = (null, false, null, null, 0, 0);
        return (success, message, characters);
    }

    /// <summary>Envia um MoveRequest (opcode 1030) e lê o MoveResponse (1031).</summary>
    public async Task<(bool Success, string Message, int ActualX, int ActualY)> SendMoveAsync(
        int targetX, int targetY, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(targetX);
            writer.Write(targetY);
        }

        var (_, plaintext) = await SendRequestAsync(1030, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var actualX = reader.ReadInt32();
        var actualY = reader.ReadInt32();

        return (success, message, actualX, actualY);
    }

    /// <summary>Envia um AttackMonsterRequest (opcode 1040) e lê o AttackMonsterResponse (1041).</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool WasCritical, bool WasExcellent,
        bool MonsterKilled, int MonsterRemainingHp, int MonsterMaxHp, long XpGained, long ZenGained, bool LeveledUp, int NewLevel,
        string? DroppedItemName, bool DroppedItemIsExcellent, MonsterCounterInfo? Counter)> SendAttackMonsterAsync(
        int spawnId, CancellationToken cancellationToken = default, ushort opcode = 1040)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(spawnId);
        }

        var (_, plaintext) = await SendRequestAsync(opcode, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var damageDealt = reader.ReadInt32();
        var wasCritical = reader.ReadBoolean();
        var wasExcellent = reader.ReadBoolean();
        var monsterKilled = reader.ReadBoolean();
        var monsterRemainingHp = reader.ReadInt32();
        var monsterMaxHp = reader.ReadInt32();
        var xpGained = reader.ReadInt64();
        var zenGained = reader.ReadInt64();
        var leveledUp = reader.ReadBoolean();
        var newLevel = reader.ReadInt32();
        var hasDrop = reader.ReadBoolean();
        string? droppedItemName = null;
        var droppedItemIsExcellent = false;
        if (hasDrop)
        {
            droppedItemName = reader.ReadString();
            droppedItemIsExcellent = reader.ReadBoolean();
        }

        var counter = ReadMonsterCounter(reader);
        return (success, message, damageDealt, wasCritical, wasExcellent, monsterKilled, monsterRemainingHp, monsterMaxHp, xpGained, zenGained, leveledUp, newLevel, droppedItemName, droppedItemIsExcellent, counter);
    }

    /// <summary>Decisão #82 — RavenAttackRequest (1162): o Corvo Sombrio ataca; a resposta é igual à do ataque normal.</summary>
    public Task<(bool Success, string Message, int DamageDealt, bool WasCritical, bool WasExcellent,
        bool MonsterKilled, int MonsterRemainingHp, int MonsterMaxHp, long XpGained, long ZenGained, bool LeveledUp, int NewLevel,
        string? DroppedItemName, bool DroppedItemIsExcellent, MonsterCounterInfo? Counter)> SendRavenAttackAsync(int spawnId, CancellationToken cancellationToken = default) =>
        SendAttackMonsterAsync(spawnId, cancellationToken, 1162);

    /// <summary>Decisão #82 — TrainerRequest (1164): 1 criar o corvo, 2 criar o cavalo, 3 curar os pets.</summary>
    /// <summary>Decisão #89 — conserto no NPC (ou npcId 0 = na mochila, 2,5×); itemId vazio = todos os equipados: 1172 → 1173.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendRepairAsync(int npcId, Guid itemId, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(itemId.ToByteArray());
        return SendInventoryRequestAsync(1172, stream.ToArray(), cancellationToken);
    }

    /// <summary>Decisão #87 — missão de classe no NPC (1 aceitar, 2 entregar): opcode 1170 → 1171 (devolve a mochila).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendQuestAsync(int npcId, byte action, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(action);
        return SendInventoryRequestAsync(1170, stream.ToArray(), cancellationToken);
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> SendTrainerAsync(int npcId, byte action, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(action);
        return SendInventoryRequestAsync(1164, stream.ToArray(), cancellationToken);
    }

    /// <summary>Decisão #65 — GetMonstersRequest (1132): monstros do mapa, golpes levados desde a última consulta, morte e HP atual.</summary>
    public async Task<(bool Success, List<MonsterViewData> Monsters, List<MonsterHitData> Hits, (int MapId, int X, int Y)? Died, int Hp, int MaxHp, List<PlayerViewData> Players, List<ChatLineData> Chat,
        List<PartyMemberData> Party, (Guid InviterId, string InviterName)? Invite, (int MapId, int X, int Y)? Teleport, List<SummonViewData> Summons)> SendGetMonstersAsync(
        CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1132, Array.Empty<byte>(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        reader.ReadString();
        var hp = reader.ReadInt32();
        var maxHp = reader.ReadInt32();
        var monsters = new List<MonsterViewData>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
        {
            monsters.Add(new MonsterViewData(reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean()));
        }
        var hits = new List<MonsterHitData>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            hits.Add(new MonsterHitData(reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean()));
        (int, int, int)? died = reader.ReadBoolean() ? (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()) : null;
        // Decisão #72: os outros jogadores por perto vêm no fim da mesma resposta.
        var players = new List<PlayerViewData>();
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
                players.Add(new PlayerViewData(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadByte(), reader.ReadInt32(),
                    reader.ReadSingle(), reader.ReadSingle(), reader.ReadBoolean(), reader.ReadByte(), reader.ReadString(), reader.ReadString(), reader.ReadString(),
                    reader.ReadInt32())); // #94 PK; #96 loja; #97 guilda; #108 missões (2ª classe)
        // Decisão #73: as linhas de chat que chegaram desde a última consulta.
        var chat = new List<ChatLineData>();
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
                chat.Add(new ChatLineData(reader.ReadByte(), new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), reader.ReadString()));
        // Decisão #74: a party e o convite em aberto.
        var party = new List<PartyMemberData>();
        (Guid, string)? invite = null;
        if (responseStream.Position < responseStream.Length)
        {
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
                party.Add(new PartyMemberData(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                    reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle()));
            if (reader.ReadBoolean()) invite = (new Guid(reader.ReadBytes(16)), reader.ReadString());
        }
        // Decisão #82: convocado pelo Dark Lord.
        (int, int, int)? teleport = responseStream.Position < responseStream.Length && reader.ReadBoolean()
            ? (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()) : null;
        // Decisão #86: invocações da elfa por perto.
        var summons = new List<SummonViewData>();
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
                summons.Add(new SummonViewData(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle(),
                    reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean()));
        // Decisão #95: convite de troca e troca aberta.
        TradeInvite = responseStream.Position < responseStream.Length && reader.ReadBoolean() ? (new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        TradeOpen = responseStream.Position < responseStream.Length && reader.ReadBoolean();
        // Decisão #97: convite de guilda.
        GuildInvite = responseStream.Position < responseStream.Length && reader.ReadBoolean() ? (new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        // Decisão #99: pedido de amizade e cartas não lidas.
        FriendInvite = responseStream.Position < responseStream.Length && reader.ReadBoolean() ? (new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        UnreadLetters = responseStream.Position < responseStream.Length ? reader.ReadInt32() : 0;
        Control = responseStream.Position < responseStream.Length ? reader.ReadByte() : (byte)0; // decisão #106: lento/congelado
        return (success, monsters, hits, died, hp, maxHp, players, chat, party, invite, teleport, summons);
    }

    /// <summary>Decisão #77 — TravelRequest (1160): 1 portão (onde o personagem está), 2 /move pro mapa pedido.</summary>
    public async Task<(bool Success, string Message, int MapId, string MapName, int X, int Y)> SendTravelAsync(byte kind, int targetMapId, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(kind);
            writer.Write(targetMapId);
        }
        var (_, plaintext) = await SendRequestAsync(1160, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32());
    }

    /// <summary>Decisão #74 — PartyRequest (1158): 1 convidar (nome), 2 aceitar / 3 recusar (id de quem convidou), 4 sair, 5 expulsar (nome).</summary>
    public async Task<(bool Success, string Message)> SendPartyAsync(byte action, string name = "", Guid otherId = default, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(action);
            writer.Write(name);
            writer.Write(otherId.ToByteArray());
        }
        var (_, plaintext) = await SendRequestAsync(1158, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>Decisão #73 — ChatRequest (1156): o texto como foi digitado; o servidor entende e entrega.</summary>
    public async Task<(bool Success, string Message)> SendChatAsync(string text, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true)) writer.Write(text);
        var (_, plaintext) = await SendRequestAsync(1156, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>Revide do monstro no fim da resposta de ataque (decisão #64).</summary>
    private static MonsterCounterInfo? ReadMonsterCounter(BinaryReader reader)
    {
        if (reader.BaseStream.Position >= reader.BaseStream.Length || !reader.ReadBoolean()) return null;
        return new MonsterCounterInfo(reader.ReadInt32(), reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(),
            reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    }

    /// <summary>Envia um UseSkillOnMonsterRequest (opcode 1114) e lê o UseSkillOnMonsterResponse (1115) — Etapa 4e, decisão #45.</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool WasCritical, bool WasExcellent,
        bool MonsterKilled, int MonsterRemainingHp, int MonsterMaxHp, long XpGained, long ZenGained, bool LeveledUp, int NewLevel,
        string? DroppedItemName, bool DroppedItemIsExcellent, MonsterCounterInfo? Counter)> SendUseSkillOnMonsterAsync(
        int skillId, int spawnId, CancellationToken cancellationToken = default, bool forcePvp = false)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(skillId);
            writer.Write(spawnId);
            writer.Write(forcePvp); // decisão #106: Ctrl — a área também acerta jogadores no mundo aberto
        }

        var (_, plaintext) = await SendRequestAsync(1114, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var damageDealt = reader.ReadInt32();
        var wasCritical = reader.ReadBoolean();
        var wasExcellent = reader.ReadBoolean();
        var monsterKilled = reader.ReadBoolean();
        var monsterRemainingHp = reader.ReadInt32();
        var monsterMaxHp = reader.ReadInt32();
        var xpGained = reader.ReadInt64();
        var zenGained = reader.ReadInt64();
        var leveledUp = reader.ReadBoolean();
        var newLevel = reader.ReadInt32();
        var hasDrop = reader.ReadBoolean();
        string? droppedItemName = null;
        var droppedItemIsExcellent = false;
        if (hasDrop)
        {
            droppedItemName = reader.ReadString();
            droppedItemIsExcellent = reader.ReadBoolean();
        }

        var counter = ReadMonsterCounter(reader);
        return (success, message, damageDealt, wasCritical, wasExcellent, monsterKilled, monsterRemainingHp, monsterMaxHp, xpGained, zenGained, leveledUp, newLevel, droppedItemName, droppedItemIsExcellent, counter);
    }

    /// <summary>Envia um UseSkillOnPlayerRequest (opcode 1116) e lê o UseSkillOnPlayerResponse (1117) — Etapa 4f, decisão #46. Só funciona no Chaos Castle ou no Castle Siege.</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> SendUseSkillOnPlayerAsync(
        int skillId, string targetCharacterName, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(skillId);
            writer.Write(targetCharacterName);
        }

        var (_, plaintext) = await SendRequestAsync(1116, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean());
    }

    /// <summary>Decisão #84 — Cura/Defesa Maior/Dano Maior da elfa num jogador (nome vazio = nela mesma): opcode 1166 → 1167.</summary>
    public async Task<(bool Success, string Message)> SendUseAllySkillAsync(int skillId, string targetName, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(skillId);
            writer.Write(targetName);
        }

        var (_, plaintext) = await SendRequestAsync(1166, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>Decisão #84 — Teleporte do mago pro ponto lógico (x, y): opcode 1168 → 1169 (devolve a posição final).</summary>
    public async Task<(bool Success, string Message, int X, int Y)> SendTeleportSkillAsync(int skillId, int x, int y, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(skillId);
            writer.Write(x);
            writer.Write(y);
        }

        var (_, plaintext) = await SendRequestAsync(1168, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32());
    }

    /// <summary>Decisão #47 — envia um UseBuffSkillRequest (opcode 1118) e lê o UseBuffSkillResponse (1119).</summary>
    public async Task<(bool Success, string Message)> SendUseBuffSkillAsync(
        int skillId, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(skillId);
        }

        var (_, plaintext) = await SendRequestAsync(1118, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>Decisão #59 — GetCharacterStatsRequest (1120) / Response (1121).</summary>
    public Task<(bool Success, string Message, CharacterStatsInfo? Stats)> SendGetCharacterStatsAsync(
        CancellationToken cancellationToken = default) =>
        SendCharacterStatsRequestAsync(1120, Array.Empty<byte>(), cancellationToken);

    /// <summary>Decisão #59 — AllocatePointsRequest (1122) / Response (1123). Atributo: 1=STR, 2=AGI, 3=VIT, 4=ENE, 5=Comando.</summary>
    public Task<(bool Success, string Message, CharacterStatsInfo? Stats)> SendAllocatePointsAsync(
        byte attribute, int amount, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(attribute);
            writer.Write(amount);
        }

        return SendCharacterStatsRequestAsync(1122, requestStream.ToArray(), cancellationToken);
    }

    private async Task<(bool Success, string Message, CharacterStatsInfo? Stats)> SendCharacterStatsRequestAsync(
        ushort opcode, byte[] payload, CancellationToken cancellationToken)
    {
        var (_, plaintext) = await SendRequestAsync(opcode, payload, cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        if (!reader.ReadBoolean())
            return (success, message, null);

        var stats = new CharacterStatsInfo(
            reader.ReadInt32(), reader.ReadInt64(), reader.ReadInt64(),
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        // Decisão #79: habilidades aprendidas (pergaminho/orbe) no fim da ficha; #87: missões de classe.
        if (responseStream.Position < responseStream.Length) stats = stats with { LearnedSkills = reader.ReadString() };
        if (responseStream.Position < responseStream.Length) stats = stats with { QuestState = reader.ReadInt32() };
        if (responseStream.Position < responseStream.Length) stats = stats with { PkLevel = reader.ReadInt32(), PkSecondsLeft = reader.ReadInt32() }; // #94
        if (responseStream.Position < responseStream.Length) stats = stats with { CurrentSd = reader.ReadInt32(), MaxSd = reader.ReadInt32() }; // #105
        return (success, message, stats);
    }

    /// <summary>GetInventoryRequest (1050) / Response (1051) — formato da decisão #63 (Zen + posição/tamanho/dica de cada item).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendGetInventoryAsync(CancellationToken cancellationToken = default) =>
        SendInventoryRequestAsync(1050, Array.Empty<byte>(), cancellationToken);

    /// <summary>Decisão #63 — MoveItemRequest (1124): pra célula da mochila (target 0, x/y) ou espaço de equipamento (target 1, slot).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendMoveItemAsync(
        Guid itemId, byte target, int x, int y, int equipmentSlot, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(itemId.ToByteArray());
            writer.Write(target);
            writer.Write(x);
            writer.Write(y);
            writer.Write(equipmentSlot);
        }

        return SendInventoryRequestAsync(1124, requestStream.ToArray(), cancellationToken);
    }

    /// <summary>Decisão #63 — DropItemRequest (1126): larga o item no chão.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendDropItemAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        SendInventoryRequestAsync(1126, itemId.ToByteArray(), cancellationToken);

    /// <summary>Decisão #63 — PickUpItemRequest (1128): pega um item do chão.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendPickUpItemAsync(Guid groundId, CancellationToken cancellationToken = default) =>
        SendInventoryRequestAsync(1128, groundId.ToByteArray(), cancellationToken);

    /// <summary>Decisão #63 — GetGroundItemsRequest (1130): itens no chão do mapa atual.</summary>
    public async Task<(bool Success, string Message, List<GroundItemData> Items)> SendGetGroundItemsAsync(CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1130, Array.Empty<byte>(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var count = reader.ReadInt32();
        var items = new List<GroundItemData>(count);
        for (var i = 0; i < count; i++)
        {
            items.Add(new GroundItemData(new Guid(reader.ReadBytes(16)), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(),
                reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
        }

        return (success, message, items);
    }

    /// <summary>Decisão #95: convite de troca pendente e se há troca aberta (vêm na consulta do mundo).</summary>
    public (Guid InviterId, string InviterName)? TradeInvite { get; private set; }
    public bool TradeOpen { get; private set; }

    /// <summary>Decisão #97: convite de guilda pendente (vem na consulta do mundo).</summary>
    public (Guid InviterId, string InviterName)? GuildInvite { get; private set; }

    /// <summary>Decisão #100 — BloodCastleRequest (1182) → BloodCastleResponse (1183).</summary>
    public async Task<(bool Success, string Message, MuClassicEvolution.Server.Network.BloodCastleView View)> SendBloodCastleAsync(byte action, CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1182, [action], cancellationToken);
        return MuClassicEvolution.Server.Network.BloodCastleResponseMessage.Read(plaintext);
    }

    /// <summary>Decisão #103 — CastleSiegeRequest (1188) → CastleSiegeResponse (1189).</summary>
    public async Task<(bool Success, string Message, MuClassicEvolution.Server.Network.CastleSiegeView View)> SendCastleSiegeAsync(byte action, long value = 0, CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1188,
            MuClassicEvolution.Server.Network.CastleSiegeRequestMessage.Write((MuClassicEvolution.Server.Network.CastleSiegeAction)action, value), cancellationToken); // #104: com o valor
        return MuClassicEvolution.Server.Network.CastleSiegeResponseMessage.Read(plaintext);
    }

    /// <summary>Decisão #102 — ChaosCastleRequest (1186) → ChaosCastleResponse (1187).</summary>
    public async Task<(bool Success, string Message, MuClassicEvolution.Server.Network.BloodCastleView View)> SendChaosCastleAsync(byte action, CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1186, [action], cancellationToken);
        return MuClassicEvolution.Server.Network.BloodCastleResponseMessage.Read(plaintext);
    }

    /// <summary>Decisão #101 — DevilSquareRequest (1184) → DevilSquareResponse (1185), mesma visão do Blood Castle.</summary>
    public async Task<(bool Success, string Message, MuClassicEvolution.Server.Network.BloodCastleView View)> SendDevilSquareAsync(byte action, CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1184, [action], cancellationToken);
        return MuClassicEvolution.Server.Network.BloodCastleResponseMessage.Read(plaintext);
    }

    /// <summary>Decisão #99: pedido de amizade pendente e cartas não lidas (vêm na consulta do mundo).</summary>
    public (Guid InviterId, string InviterName)? FriendInvite { get; private set; }
    public int UnreadLetters { get; private set; }
    /// <summary>Decisão #106: 0 nada, 1 lento (Gelo), 2 congelado (Flecha de Gelo).</summary>
    public byte Control { get; private set; }

    /// <summary>Decisão #99 — SocialRequest (1180) → SocialResponse (1181): amigos e cartas.</summary>
    public async Task<(bool Success, string Message, SocialViewData View)> SendSocialAsync(byte action, string text, string text2, Guid id, CancellationToken cancellationToken = default)
    {
        using var request = new MemoryStream();
        using (var writer = new BinaryWriter(request, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(action);
            writer.Write(text ?? "");
            writer.Write(text2 ?? "");
            writer.Write(id.ToByteArray());
        }
        var (_, plaintext) = await SendRequestAsync(1180, request.ToArray(), cancellationToken);
        using var stream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var friends = new List<FriendData>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            friends.Add(new FriendData(reader.ReadString(), reader.ReadInt32(), reader.ReadByte(), reader.ReadBoolean(), reader.ReadString()));
        var letters = new List<LetterData>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            letters.Add(new LetterData(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), DateTimeOffset.FromUnixTimeSeconds(reader.ReadInt64()), reader.ReadBoolean()));
        return (success, message, new SocialViewData(friends, letters, new Guid(reader.ReadBytes(16)), reader.ReadString()));
    }

    /// <summary>Decisão #97 — GuildRequest (1178) → GuildResponse (1179): a guilda de quem pede.</summary>
    public async Task<(bool Success, string Message, GuildViewData View)> SendGuildAsync(byte action, string text, string text2, Guid id, CancellationToken cancellationToken = default)
    {
        using var request = new MemoryStream();
        using (var writer = new BinaryWriter(request, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(action);
            writer.Write(text ?? "");
            writer.Write(text2 ?? "");
            writer.Write(id.ToByteArray());
        }
        var (_, plaintext) = await SendRequestAsync(1178, request.ToArray(), cancellationToken);
        using var stream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (inGuild, name, notice, emblem, isMaster) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadString(), reader.ReadString(), reader.ReadBoolean());
        var members = new List<GuildMemberData>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            members.Add(new GuildMemberData(reader.ReadString(), reader.ReadInt32(), reader.ReadByte(), reader.ReadBoolean(), reader.ReadBoolean()));
        var (enemy, mine, theirs, left, pending) = (reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadString()); // #98
        var (alliance, pendingAlliance) = (reader.ReadString(), reader.ReadString()); // #103
        var (hostile, pendingHostility) = stream.Position < stream.Length ? (reader.ReadString(), reader.ReadString()) : ("", ""); // #111
        return (success, message, new GuildViewData(inGuild, name, notice, emblem, isMaster, members, enemy, mine, theirs, left, pending, alliance, pendingAlliance,
            hostile, pendingHostility));
    }

    /// <summary>Decisão #95 — TradeRequest (1174) → TradeResponse (1175): a troca e a própria mochila.</summary>
    public async Task<(bool Success, string Message, TradeViewData View, InventoryData Bag)> SendTradeAsync(
        byte action, string name, Guid id, long amount, CancellationToken cancellationToken = default)
    {
        using var request = new MemoryStream();
        using (var writer = new BinaryWriter(request, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(action);
            writer.Write(name ?? "");
            writer.Write(id.ToByteArray());
            writer.Write(amount);
        }
        var (_, plaintext) = await SendRequestAsync(1174, request.ToArray(), cancellationToken);
        using var stream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (open, partner, myZen, theirZen, myOk, theirOk) =
            (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadBoolean(), reader.ReadBoolean());
        InventoryData Part() => ParseInventory(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var (mine, theirs, bag) = (Part(), Part(), Part());
        return (success, message, new TradeViewData(open, partner, mine, theirs, myZen, theirZen, myOk, theirOk), bag);
    }

    /// <summary>Decisão #96 — StoreRequest (1176) → StoreResponse (1177): a loja (a sua ou a de outro) e a própria mochila.</summary>
    public async Task<(bool Success, string Message, StoreViewData View, InventoryData Bag)> SendStoreAsync(
        byte action, string text, Guid id, long price, CancellationToken cancellationToken = default)
    {
        using var request = new MemoryStream();
        using (var writer = new BinaryWriter(request, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(action);
            writer.Write(text ?? "");
            writer.Write(id.ToByteArray());
            writer.Write(price);
        }
        var (_, plaintext) = await SendRequestAsync(1176, request.ToArray(), cancellationToken);
        using var stream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (open, name, owner) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadString());
        var prices = new Dictionary<Guid, long>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++) prices[new Guid(reader.ReadBytes(16))] = reader.ReadInt64();
        InventoryData Part() => ParseInventory(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var (items, bag) = (Part(), Part());
        return (success, message, new StoreViewData(open, name, owner, items, prices), bag);
    }

    private async Task<(bool Success, string Message, InventoryData Inventory)> SendInventoryRequestAsync(
        ushort opcode, byte[] payload, CancellationToken cancellationToken)
    {
        var (_, plaintext) = await SendRequestAsync(opcode, payload, cancellationToken);
        return ParseInventory(plaintext);
    }

    private static (bool Success, string Message, InventoryData Inventory) ParseInventory(byte[] plaintext)
    {
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var zen = reader.ReadInt64();
        var count = reader.ReadInt32();
        var items = new List<InventoryItemData>(count);
        for (var i = 0; i < count; i++)
        {
            items.Add(new InventoryItemData(
                new Guid(reader.ReadBytes(16)), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadInt32(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                reader.ReadInt32()));
        }
        // Decisão #82: nível, experiência e vida dos pets, num bloco no fim.
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { PetLevel = reader.ReadInt32(), PetExperience = reader.ReadInt64(), PetLife = reader.ReadInt32() };
            }
        // Decisão #89: durabilidade atual e máxima dos itens que gastam.
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { Durability = reader.ReadInt32(), MaxDurability = reader.ReadInt32() };
            }
        // Decisão #90: opções dos itens.
        if (responseStream.Position < responseStream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { Options = reader.ReadInt32() };
            }

        return (success, message, new InventoryData(zen, items));
    }

    /// <summary>
    /// Decisão #69 — baú da conta: 1142 abrir, 1144 guardar (mochila → baú), 1146 retirar (baú → mochila),
    /// 1148 mover dentro do baú, 1150 Zen (positivo guarda, negativo retira). x = -1 = primeiro lugar livre.
    /// Resposta: inventário e baú inteiros.
    /// </summary>
    public async Task<(bool Success, string Message, InventoryData Inventory, VaultData Vault)> SendVaultAsync(
        ushort opcode, int npcId, Guid itemId = default, int x = 0, int y = 0, long zenAmount = 0, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(npcId); writer.Write(itemId.ToByteArray()); writer.Write(x); writer.Write(y); writer.Write(zenAmount);
        }
        var (_, plaintext) = await SendRequestAsync(opcode, stream.ToArray(), cancellationToken);
        return ParseVaultResponse(plaintext);
    }

    /// <summary>Decisão #110 — senha do baú (1190): 1 pôr senha, 2 destrancar, 3 trancar, 4 tirar a senha.</summary>
    public async Task<(bool Success, string Message, InventoryData Inventory, VaultData Vault)> SendVaultLockAsync(
        int npcId, byte action, string pin, string accountPassword, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(npcId); writer.Write(action); writer.Write(pin); writer.Write(accountPassword);
        }
        var (_, plaintext) = await SendRequestAsync(1190, stream.ToArray(), cancellationToken);
        return ParseVaultResponse(plaintext);
    }

    private (bool Success, string Message, InventoryData Inventory, VaultData Vault) ParseVaultResponse(byte[] plaintext)
    {
        var memory = new MemoryStream(plaintext);
        using var reader = new BinaryReader(memory);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var inventory = ParseInventory(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var vault = ParseInventory(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var lockState = memory.Position < memory.Length ? reader.ReadByte() : (byte)0; // decisão #110
        return (success, message, inventory, new VaultData(vault.Zen, vault.Items, lockState));
    }

    /// <summary>Decisão #68 — GetShopRequest (1134): estoque de um NPC (dados de dica + preço).</summary>
    public async Task<(bool Success, string Message, List<(InventoryItemData Item, long Price)> Items)> SendGetShopAsync(int npcId, CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1134, BitConverter.GetBytes(npcId), cancellationToken);
        using var reader = new BinaryReader(new MemoryStream(plaintext));
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        reader.ReadInt32(); // npcId
        var items = new List<(InventoryItemData, long)>();
        for (int k = 0, n = reader.ReadInt32(); k < n; k++)
        {
            var templateId = reader.ReadInt32();
            var name = reader.ReadString();
            var (w, h, slot) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            var (min, max, def, level) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            var (attr, attrAmount, price) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt64());
            items.Add((new InventoryItemData(Guid.Empty, templateId, name, 0, false, 0, -1, -1, w, h, slot, min, max, def, level, attr, attrAmount, 1), price));
        }
        return (success, message, items);
    }

    /// <summary>Decisão #68 — BuyItemRequest (1136).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendBuyAsync(int npcId, int templateId, int quantity, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(npcId); writer.Write(templateId); writer.Write(quantity);
        }
        return SendInventoryRequestAsync(1136, stream.ToArray(), cancellationToken);
    }

    /// <summary>Decisão #68 — SellItemRequest (1138).</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendSellAsync(int npcId, Guid itemId, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(npcId); writer.Write(itemId.ToByteArray());
        }
        return SendInventoryRequestAsync(1138, stream.ToArray(), cancellationToken);
    }

    /// <summary>Decisão #68 — UseItemRequest (1140): poção, pergaminho.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendUseItemAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        SendInventoryRequestAsync(1140, itemId.ToByteArray(), cancellationToken);

    /// <summary>Decisão #70 — ApplyJewelRequest (1152): joia (Bênção/Alma) solta num equipamento da mochila.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendApplyJewelAsync(Guid jewelId, Guid targetId, CancellationToken cancellationToken = default) =>
        SendInventoryRequestAsync(1152, [.. jewelId.ToByteArray(), .. targetId.ToByteArray()], cancellationToken);

    /// <summary>Decisão #71 — ChaosMixRequest (1154): NPC da máquina + itens da mochila colocados nela.</summary>
    public Task<(bool Success, string Message, InventoryData Inventory)> SendChaosMixAsync(int npcId, IReadOnlyList<Guid> itemIds, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(itemIds.Count);
        foreach (var id in itemIds) writer.Write(id.ToByteArray());
        return SendInventoryRequestAsync(1154, stream.ToArray(), cancellationToken);
    }

    /// <summary>Envia um EquipItemRequest (1060) ou UnequipItemRequest (1062) e lê a resposta correspondente.</summary>
    public async Task<(bool Success, string Message)> SendEquipItemAsync(Guid itemId, bool equip, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(itemId.ToByteArray());
        }

        var (_, plaintext) = await SendRequestAsync(equip ? (ushort)1060 : (ushort)1062, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    private async Task<(bool Success, string Message)> SendNameRequestAsync(ushort opcode, string name, CancellationToken cancellationToken)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(name);
        }

        var (_, plaintext) = await SendRequestAsync(opcode, requestStream.ToArray(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>CreateGuildRequest (1070)/Response (1071).</summary>
    public Task<(bool Success, string Message)> SendCreateGuildAsync(string guildName, CancellationToken cancellationToken = default) =>
        SendNameRequestAsync(1070, guildName, cancellationToken);

    /// <summary>InviteToGuildRequest (1074)/Response (1075).</summary>
    public Task<(bool Success, string Message)> SendInviteToGuildAsync(string targetCharacterName, CancellationToken cancellationToken = default) =>
        SendNameRequestAsync(1074, targetCharacterName, cancellationToken);

    /// <summary>KickFromGuildRequest (1076)/Response (1077).</summary>
    public Task<(bool Success, string Message)> SendKickFromGuildAsync(string targetCharacterName, CancellationToken cancellationToken = default) =>
        SendNameRequestAsync(1076, targetCharacterName, cancellationToken);

    /// <summary>LeaveGuildRequest (1078)/Response (1079).</summary>
    public async Task<(bool Success, string Message)> SendLeaveGuildAsync(CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1078, Array.Empty<byte>(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>GetGuildInfoRequest (1072)/Response (1073).</summary>
    public async Task<(bool Success, string Message, bool InGuild, string GuildName, string Notice, List<(string Name, int Level, bool IsMaster)> Members)> SendGetGuildInfoAsync(
        CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1072, Array.Empty<byte>(), cancellationToken);

        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var inGuild = reader.ReadBoolean();
        var guildName = reader.ReadString();
        var notice = reader.ReadString();
        var count = reader.ReadInt32();
        var members = new List<(string, int, bool)>(count);
        for (var i = 0; i < count; i++)
        {
            members.Add((reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean()));
        }

        return (success, message, inGuild, guildName, notice, members);
    }

    /// <summary>EnterEventRequest (1080)/Response (1081). eventType: 1=BloodCastle, 2=DevilSquare, 3=ChaosCastle.</summary>
    public async Task<(bool Success, string Message, int MapId)> SendEnterEventAsync(byte eventType, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(eventType);
        }

        var (_, plaintext) = await SendRequestAsync(1080, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32());
    }

    /// <summary>ExitEventRequest (1082)/Response (1083).</summary>
    public async Task<(bool Success, string Message)> SendExitEventAsync(CancellationToken cancellationToken = default)
    {
        var (_, plaintext) = await SendRequestAsync(1082, Array.Empty<byte>(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString());
    }

    /// <summary>AttackPlayerRequest (1090)/Response (1091) — só funciona no Chaos Castle.</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> SendAttackPlayerAsync(
        string targetCharacterName, CancellationToken cancellationToken = default)
    {
        using var requestStream = new MemoryStream();
        using (var writer = new BinaryWriter(requestStream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(targetCharacterName);
        }

        var (_, plaintext) = await SendRequestAsync(1090, requestStream.ToArray(), cancellationToken);
        using var responseStream = new MemoryStream(plaintext);
        using var reader = new BinaryReader(responseStream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean());
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _tcpClient?.Dispose();
    }
}

/// <summary>Espelha CharacterStats do servidor (decisão #59).</summary>
public readonly record struct CharacterStatsInfo(
    int Level, long Experience, long ExperienceToNextLevel,
    int Strength, int Agility, int Vitality, int Energy, int Command, int FreePoints,
    int CurrentHp = 0, int MaxHp = 0, int CurrentMp = 0, int MaxMp = 0, int CurrentAg = 0, int MaxAg = 0,
    string LearnedSkills = "",
    int QuestState = 0, // decisão #87: missões de classe
    int PkLevel = 0, int PkSecondsLeft = 0, // decisão #94: PK
    int CurrentSd = 0, int MaxSd = 0); // decisão #105: SD

/// <summary>
/// Espelha InventoryItemInfo do servidor (decisão #63). EquippedSlot 0 = na mochila (GridX/GridY
/// valem); senão, número do espaço (1 Elmo, 2 Armadura, 3 Calça, 4 Luvas, 5 Botas, 6 Asas,
/// 7 Arma, 8 Escudo, 9 Colar, 10/11 Anéis, 12 Pet). ItemSlot = espaço a que o item pertence (13 = consumível).
/// </summary>
public readonly record struct InventoryItemData(
    Guid ItemId, int TemplateId, string Name, int UpgradeLevel, bool IsExcellent, int EquippedSlot,
    int GridX, int GridY, int Width, int Height, int ItemSlot,
    int MinDamage, int MaxDamage, int Defense, int LevelRequirement, int RequiredAttribute, int RequiredAttributeAmount, int Quantity = 1,
    int PetLevel = 0, long PetExperience = 0, int PetLife = 0, // decisão #82
    int Durability = 0, int MaxDurability = 0, // decisão #89
    int Options = 0) // decisão #90: Excelentes, Sorte e Joia da Vida (ItemOptions)
{
    public bool IsEquipped => EquippedSlot != 0;
}

public readonly record struct InventoryData(long Zen, List<InventoryItemData> Items);

/// <summary>Espelha SocialView do servidor (decisão #99).</summary>
public readonly record struct FriendData(string Name, int Level, byte ClassId, bool Online, string MapName);

public readonly record struct LetterData(Guid Id, string From, string Subject, DateTimeOffset SentAt, bool Read);

public readonly record struct SocialViewData(List<FriendData> Friends, List<LetterData> Letters, Guid OpenLetter, string OpenBody)
{
    public static readonly SocialViewData Empty = new(new(), new(), Guid.Empty, "");
}

/// <summary>Espelha GuildView do servidor (decisão #97).</summary>
public readonly record struct GuildMemberData(string Name, int Level, byte ClassId, bool IsMaster, bool Online);

public readonly record struct GuildViewData(bool InGuild, string Name, string Notice, string Emblem, bool IsMaster, List<GuildMemberData> Members,
    string WarEnemy = "", int WarMine = 0, int WarTheirs = 0, int WarSecondsLeft = 0, string PendingWarFrom = "", // decisão #98
    string Alliance = "", string PendingAllianceFrom = "", // decisão #103
    string Hostile = "", string PendingHostilityFrom = "") // decisão #111
{
    public static readonly GuildViewData None = new(false, "", "", "", false, new());
}

/// <summary>Espelha StoreView do servidor (decisão #96).</summary>
public readonly record struct StoreViewData(bool Open, string Name, string Owner, InventoryData Items, Dictionary<Guid, long> Prices)
{
    public static readonly StoreViewData Empty = new(false, "", "", new InventoryData(0, new()), new());
}

/// <summary>Espelha TradeView do servidor (decisão #95).</summary>
public readonly record struct TradeViewData(bool Open, string Partner, InventoryData Mine, InventoryData Theirs, long MyZen, long TheirZen, bool MyOk, bool TheirOk)
{
    public static readonly TradeViewData Closed = new(false, "", new InventoryData(0, new()), new InventoryData(0, new()), 0, 0, false, false);
}

/// <summary>Baú da conta (decisão #69): Zen guardado + itens (GridX/GridY na grade 8×15 do baú).</summary>
public readonly record struct VaultData(long Zen, List<InventoryItemData> Items, byte LockState = 0); // #110: 0 sem senha, 1 trancado, 2 destrancado

/// <summary>Espelha PartyMemberView do servidor (decisão #74). Near = perto e no mesmo mapa (divide a XP).</summary>
public readonly record struct PartyMemberData(Guid CharacterId, string Name, int Level, int Hp, int MaxHp, bool Near, bool Leader,
    int MapId = 0, float X = 0, float Y = 0);

/// <summary>Espelha ChatLine do servidor (decisão #73). Kind = ChatKind (1 normal, 2 sussurro, 3 guilda, 4 party).</summary>
public readonly record struct ChatLineData(byte Kind, Guid FromId, string From, string To, string Text);

/// <summary>Espelha PlayerView do servidor (decisão #72): outro jogador por perto. X/Y em unidades lógicas.</summary>
public readonly record struct PlayerViewData(Guid CharacterId, string Name, byte ClassId, int Level, float X, float Y, bool Dead,
    byte PkLevel = 0, // decisão #94
    string StoreName = "", // decisão #96: loja pessoal aberta
    string GuildName = "", string GuildEmblem = "", // decisão #97
    int QuestState = 0); // decisão #108: a 2ª classe dos outros

/// <summary>Espelha MonsterView do servidor (decisão #65). X/Y em unidades lógicas.</summary>
/// <summary>Invocação da elfa por perto (decisão #86).</summary>
public readonly record struct SummonViewData(Guid Id, string OwnerName, string Name, int Level, float X, float Y, int Hp, int MaxHp, bool Moving, bool Mine);

public readonly record struct MonsterViewData(int SpawnId, string Name, int Level, float X, float Y, int Hp, int MaxHp, bool Alive, bool Moving, bool TargetingYou);

/// <summary>Espelha MonsterHitInfo do servidor (decisão #65).</summary>
public readonly record struct MonsterHitData(int SpawnId, int Damage, bool Missed);

/// <summary>Espelha MonsterCounter do servidor (decisão #64): o revide do monstro e, se morreu, onde o personagem renasceu.</summary>
public readonly record struct MonsterCounterInfo(
    int Damage, bool Missed, int PlayerHp, int PlayerMaxHp, bool PlayerDied, int RespawnMapId, int RespawnX, int RespawnY);

/// <summary>Espelha GroundItemInfo do servidor (decisão #63). X/Y em unidades lógicas do mapa.</summary>
public readonly record struct GroundItemData(Guid GroundId, int TemplateId, string Name, int UpgradeLevel, bool IsExcellent, int X, int Y, int ItemSlot, int Quantity = 1);
