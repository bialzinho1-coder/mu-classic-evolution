using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>
/// Selecionar personagem (Diretor, 2026-12-09; revisão de QA): o despacho de verdade do <see cref="GameTcpListener"/>,
/// por TCP e canal cifrado, com conta e mundo falsos em memória. Confere a ordem: depois do 1194 a mensagem de jogo é
/// recusada sem chegar ao serviço; o 1020 é recusado com personagem no mundo; a lista é só da conta da conexão; login de
/// outra conta é recusado com personagem no mundo.
/// </summary>
public class SelectCharacterDispatchTests
{
    private static readonly Guid AccountA = Guid.NewGuid(), AccountB = Guid.NewGuid();
    private static readonly Guid Ana = Guid.NewGuid(), Bia = Guid.NewGuid(), Zed = Guid.NewGuid();

    private sealed class FakeLogin : ILoginService
    {
        public int ListCalls;

        private static List<LoginCharacterInfo> Of(Guid account) => account == AccountA
            ? [new("Ana", 1, 10), new("Bia", 2, 20)]
            : [new("Zed", 3, 30)];

        public Task<(bool Success, string Message, Guid? AccountId, IReadOnlyList<LoginCharacterInfo> Characters)> AuthenticateAsync(
            string username, string password, CancellationToken cancellationToken)
        {
            Guid? account = (username, password) switch { ("contaA", "senhaA") => AccountA, ("contaB", "senhaB") => AccountB, _ => null };
            return Task.FromResult(account is { } id
                ? (true, "Login bem-sucedido.", (Guid?)id, (IReadOnlyList<LoginCharacterInfo>)Of(id))
                : (false, "Usuário ou senha inválidos.", (Guid?)null, (IReadOnlyList<LoginCharacterInfo>)[]));
        }

        public Task<(bool Success, string Message)> RegisterAsync(string username, string password, CancellationToken cancellationToken) =>
            Task.FromResult((false, "não usado"));

        public Task<IReadOnlyList<LoginCharacterInfo>> ListCharactersAsync(Guid accountId, CancellationToken cancellationToken)
        {
            ListCalls++;
            return Task.FromResult((IReadOnlyList<LoginCharacterInfo>)Of(accountId));
        }
    }

    private sealed class FakeWorld : IWorldService
    {
        public int MoveCalls;
        public readonly List<Guid> Entered = new();

        public Task<(bool Success, string Message, Guid? CharacterId, int MapId, string MapName, int PositionX, int PositionY)> EnterWorldAsync(
            Guid accountId, string characterName, CancellationToken cancellationToken)
        {
            Guid? id = (accountId == AccountA, characterName) switch { (true, "Ana") => Ana, (true, "Bia") => Bia, (false, "Zed") => Zed, _ => null };
            if (id is { } found) Entered.Add(found);
            return Task.FromResult(id is not null
                ? (true, "Entrou no mundo.", id, 1, "Lorencia", 100, 200)
                : (false, "Personagem não encontrado nesta conta.", (Guid?)null, 0, "", 0, 0));
        }

        public Task<(bool Success, string Message, int ActualX, int ActualY)> MoveAsync(Guid characterId, int targetX, int targetY, CancellationToken cancellationToken)
        {
            MoveCalls++;
            return Task.FromResult((true, "Movimento aplicado.", targetX, targetY));
        }

        public Task<(bool Success, string Message, int MapId, string MapName, int X, int Y)> TravelAsync(Guid characterId, byte kind, int targetMapId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("não usado");
    }

    /// <summary>Cliente mínimo do protocolo: handshake e um pedido por vez.</summary>
    private sealed class TestClient : IDisposable
    {
        private readonly TcpClient _tcp = new();
        private NetworkStream _stream = null!;
        private readonly SecureChannel _channel = new();
        private uint _sequence;

        public async Task ConnectAsync(int port, ServerIdentity identity)
        {
            await _tcp.ConnectAsync(IPAddress.Loopback, port);
            _stream = _tcp.GetStream();
            var (privateKey, publicKey) = SecureChannel.GenerateEphemeralKeyPair();
            var hello = new byte[2 + publicKey.Length];
            BinaryPrimitives.WriteUInt16LittleEndian(hello, 1);
            publicKey.CopyTo(hello, 2);
            await _stream.WriteAsync(hello);
            var serverHello = await ReadAsync(SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize + SecureChannel.SessionSaltSize);
            var serverKey = serverHello[..SecureChannel.X25519PublicKeySize];
            var signature = serverHello[SecureChannel.X25519PublicKeySize..(SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize)];
            var salt = serverHello[(SecureChannel.X25519PublicKeySize + SecureChannel.Ed25519SignatureSize)..];
            Assert.True(_channel.PerformClientHandshake(privateKey, publicKey, serverKey, signature, salt, identity.PublicKey));
        }

        public async Task<(ushort Opcode, byte[] Payload)> RequestAsync(GameOpcode opcode, byte[] payload)
        {
            var sequence = _sequence++;
            var encrypted = _channel.Encrypt(sequence, payload);
            var packet = new byte[PacketHeader.Size + encrypted.Length];
            new PacketHeader((ushort)packet.Length, (ushort)opcode, sequence).WriteTo(packet);
            encrypted.CopyTo(packet, PacketHeader.Size);
            await _stream.WriteAsync(packet);

            var header = PacketHeader.ReadFrom(await ReadAsync(PacketHeader.Size));
            var body = await ReadAsync(header.TotalLength - PacketHeader.Size);
            return (header.Opcode, _channel.Decrypt(header.SequenceNumber, body));
        }

        public async Task<(bool Success, string Message, List<LoginCharacterInfo> Characters)> LoginAsync(string user, string password)
        {
            var (opcode, payload) = await RequestAsync(GameOpcode.LoginRequest, LoginRequestMessage.Write(user, password));
            Assert.Equal((ushort)GameOpcode.LoginResponse, opcode);
            return LoginResponseMessage.Read(payload);
        }

        public async Task<(bool Success, string Message)> EnterAsync(string name)
        {
            var (opcode, payload) = await RequestAsync(GameOpcode.EnterWorldRequest, EnterWorldRequestMessage.Write(name));
            Assert.Equal((ushort)GameOpcode.EnterWorldResponse, opcode);
            var r = EnterWorldResponseMessage.Read(payload);
            return (r.Success, r.Message);
        }

        public async Task<(bool Success, string Message, List<LoginCharacterInfo> Characters)> LeaveAsync()
        {
            var (opcode, payload) = await RequestAsync(GameOpcode.LeaveWorldRequest, []);
            Assert.Equal((ushort)GameOpcode.LeaveWorldResponse, opcode);
            return LoginResponseMessage.Read(payload);
        }

        public async Task<(bool Success, string Message)> MoveAsync()
        {
            var (opcode, payload) = await RequestAsync(GameOpcode.MoveRequest, MoveRequestMessage.Write(110, 200));
            Assert.Equal((ushort)GameOpcode.MoveResponse, opcode);
            var r = MoveResponseMessage.Read(payload);
            return (r.Success, r.Message);
        }

        private async Task<byte[]> ReadAsync(int count)
        {
            var buffer = new byte[count];
            var offset = 0;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (offset < count)
            {
                var read = await _stream.ReadAsync(buffer.AsMemory(offset), timeout.Token);
                if (read == 0) throw new EndOfStreamException("o servidor fechou a conexão");
                offset += read;
            }
            return buffer;
        }

        public void Dispose() => _tcp.Dispose();
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private static async Task<(GameTcpListener Server, int Port)> StartAsync(FakeLogin login, FakeWorld world)
    {
        var port = FreePort();
        // Só conta e mundo são usados; os outros serviços ficam nulos — se o despacho chamasse um deles sem personagem, a conexão cairia.
        var server = new GameTcpListener(NullLogger<GameTcpListener>.Instance, Options.Create(new NetworkOptions { Port = port }),
            login, null!, world, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!, null!);
        await server.StartAsync(CancellationToken.None);
        return (server, port);
    }

    [Fact]
    public async Task Leave_ThenGameMessagesAreRefused_TheListIsOnlyOfTheAccount_AndAnotherCharacterEnters()
    {
        var (login, world) = (new FakeLogin(), new FakeWorld());
        var (server, port) = await StartAsync(login, world);
        try
        {
            using var client = new TestClient();
            await client.ConnectAsync(port, server.Identity);

            Assert.True((await client.LoginAsync("contaA", "senhaA")).Success);
            Assert.True((await client.EnterAsync("Ana")).Success);
            Assert.True((await client.MoveAsync()).Success);
            Assert.Equal(1, world.MoveCalls);

            // 1020 com personagem no mundo: recusado, e o serviço nem é chamado.
            Assert.Equal((false, ConnectionSession.AlreadyInWorld), await client.EnterAsync("Bia"));
            Assert.Equal([Ana], world.Entered);

            // Login de outra conta com personagem no mundo: recusado (a conta da conexão não troca).
            var otherLogin = await client.LoginAsync("contaB", "senhaB");
            Assert.False(otherLogin.Success);
            Assert.Equal(ConnectionSession.LoginWhileInWorld, otherLogin.Message);
            Assert.Empty(otherLogin.Characters);

            var leave = await client.LeaveAsync();
            Assert.True(leave.Success);
            Assert.Equal(["Ana", "Bia"], leave.Characters.Select(c => c.Name));

            // Mensagem de jogo depois de sair: recusada antes de chegar ao serviço.
            var move = await client.MoveAsync();
            Assert.False(move.Success);
            Assert.Equal(1, world.MoveCalls);

            // Sair de novo: recusado, mas com a lista da conta (o cliente perdido numa troca de mapa vai pra seleção).
            var again = await client.LeaveAsync();
            Assert.False(again.Success);
            Assert.Equal(ConnectionSession.NotInWorld, again.Message);
            Assert.Equal(["Ana", "Bia"], again.Characters.Select(c => c.Name));

            // Personagem de outra conta: não entra. Da mesma conta: entra pela mesma conexão.
            Assert.False((await client.EnterAsync("Zed")).Success);
            Assert.True((await client.EnterAsync("Bia")).Success);
            Assert.True((await client.MoveAsync()).Success);
            Assert.Equal(2, world.MoveCalls);
            Assert.Equal([Ana, Bia], world.Entered);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Leave_WithoutLogin_IsRefused_WithAnEmptyList_AndNoLookup()
    {
        var (login, world) = (new FakeLogin(), new FakeWorld());
        var (server, port) = await StartAsync(login, world);
        try
        {
            using var client = new TestClient();
            await client.ConnectAsync(port, server.Identity);

            var leave = await client.LeaveAsync();
            Assert.False(leave.Success);
            Assert.Empty(leave.Characters);
            Assert.Equal(0, login.ListCalls);
            Assert.False((await client.MoveAsync()).Success);
            Assert.Equal(0, world.MoveCalls);

            // Depois de autenticar (sem personagem), o login de novo continua aceito como antes.
            Assert.True((await client.LoginAsync("contaA", "senhaA")).Success);
            Assert.True((await client.LoginAsync("contaA", "senhaA")).Success);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None);
        }
    }
}
