namespace MuClassicEvolution.Server.Network;

/// <summary>Monstro como o cliente o vê (decisão #65). X/Y em unidades lógicas, com fração.</summary>
public readonly record struct MonsterView(
    int SpawnId, string Name, int Level, float X, float Y, int Hp, int MaxHp, bool Alive, bool Moving, bool TargetingYou);

/// <summary>Golpe que um monstro deu no personagem desde a última consulta.</summary>
public readonly record struct MonsterHitInfo(int SpawnId, int Damage, bool Missed);

/// <summary>O personagem morreu e o servidor o levou pra cá.</summary>
public readonly record struct RespawnInfo(int MapId, int X, int Y);

/// <summary>
/// Outro jogador perto (decisão #72, Era 6a): quem é e onde está. X/Y em unidades lógicas. <see cref="Dead"/>
/// = caiu há pouco (o cliente mostra a animação de morte até ele renascer).
/// </summary>
public readonly record struct PlayerView(Guid CharacterId, string Name, byte ClassId, int Level, float X, float Y, bool Dead);

/// <summary>
/// Uma linha de chat entregue (decisão #73). <see cref="Kind"/> = ChatKind (1 normal, 2 sussurro, 3 guilda,
/// 4 party). No sussurro, <see cref="To"/> é o destinatário (quem mandou recebe a cópia "Para Fulano").
/// </summary>
public readonly record struct ChatLine(byte Kind, Guid FromId, string From, string To, string Text);

/// <summary>Consulta do mundo: monstros, golpes levados, morte, (decisão #72) os outros jogadores por perto e (#73) o chat.</summary>
public readonly record struct MonstersSnapshot(IReadOnlyList<MonsterView> Monsters, IReadOnlyList<MonsterHitInfo> Hits, RespawnInfo? Died,
    IReadOnlyList<PlayerView>? Players = null, IReadOnlyList<ChatLine>? Chat = null);

public interface IChatService
{
    /// <summary>Manda o que o jogador digitou (decisão #73). Falha = motivo pra mostrar (não conectado, spam, sem guilda...).</summary>
    Task<(bool Success, string Message)> SendAsync(Guid characterId, string text, CancellationToken cancellationToken);
}

/// <summary>Pedido de chat (1156): só o texto digitado. Resposta (1157): sucesso + mensagem.</summary>
public static class ChatRequestMessage
{
    public static byte[] Write(string text)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(text);
        return stream.ToArray();
    }

    public static string Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var text = reader.ReadString();
        return text.Length > 200 ? text[..200] : text; // o resto é recusado por tamanho de qualquer jeito
    }
}

public interface IMonsterService
{
    /// <summary>Monstros do mapa + golpes recebidos + HP atual do personagem (consultado ~5×/s pelo cliente).</summary>
    Task<(MonstersSnapshot Snapshot, int PlayerHp, int PlayerMaxHp)> PollAsync(Guid characterId, CancellationToken cancellationToken);
}

/// <summary>Resposta de GetMonsters (1133).</summary>
public static class MonstersResponseMessage
{
    public static byte[] Write(bool success, string message, MonstersSnapshot snapshot, int playerHp, int playerMaxHp)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(playerHp);
        writer.Write(playerMaxHp);
        writer.Write(snapshot.Monsters.Count);
        foreach (var m in snapshot.Monsters)
        {
            writer.Write(m.SpawnId);
            writer.Write(m.Name);
            writer.Write(m.Level);
            writer.Write(m.X);
            writer.Write(m.Y);
            writer.Write(m.Hp);
            writer.Write(m.MaxHp);
            writer.Write(m.Alive);
            writer.Write(m.Moving);
            writer.Write(m.TargetingYou);
        }
        writer.Write(snapshot.Hits.Count);
        foreach (var h in snapshot.Hits)
        {
            writer.Write(h.SpawnId);
            writer.Write(h.Damage);
            writer.Write(h.Missed);
        }
        writer.Write(snapshot.Died.HasValue);
        if (snapshot.Died is { } d)
        {
            writer.Write(d.MapId);
            writer.Write(d.X);
            writer.Write(d.Y);
        }
        var players = snapshot.Players ?? [];
        writer.Write(players.Count);
        foreach (var p in players)
        {
            writer.Write(p.CharacterId.ToByteArray());
            writer.Write(p.Name);
            writer.Write(p.ClassId);
            writer.Write(p.Level);
            writer.Write(p.X);
            writer.Write(p.Y);
            writer.Write(p.Dead);
        }
        var chat = snapshot.Chat ?? [];
        writer.Write(chat.Count);
        foreach (var c in chat)
        {
            writer.Write(c.Kind);
            writer.Write(c.FromId.ToByteArray());
            writer.Write(c.From);
            writer.Write(c.To);
            writer.Write(c.Text);
        }
        return stream.ToArray();
    }

    public static (bool Success, string Message, MonstersSnapshot Snapshot, int PlayerHp, int PlayerMaxHp) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var hp = reader.ReadInt32();
        var maxHp = reader.ReadInt32();
        var monsters = new List<MonsterView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
        {
            monsters.Add(new MonsterView(reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean()));
        }
        var hits = new List<MonsterHitInfo>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            hits.Add(new MonsterHitInfo(reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean()));
        RespawnInfo? died = reader.ReadBoolean() ? new RespawnInfo(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()) : null;
        var players = new List<PlayerView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            players.Add(new PlayerView(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadByte(), reader.ReadInt32(),
                reader.ReadSingle(), reader.ReadSingle(), reader.ReadBoolean()));
        var chat = new List<ChatLine>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            chat.Add(new ChatLine(reader.ReadByte(), new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), reader.ReadString()));
        return (success, message, new MonstersSnapshot(monsters, hits, died, players, chat), hp, maxHp);
    }
}
