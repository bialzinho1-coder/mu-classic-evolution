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
public readonly record struct PlayerView(Guid CharacterId, string Name, byte ClassId, int Level, float X, float Y, bool Dead,
    byte PkLevel = 0, // decisão #94: degrau de PK (cor do nome)
    string StoreName = "", // decisão #96: loja pessoal aberta (nome em cima do personagem)
    string GuildName = "", string GuildEmblem = "", // decisão #97: guilda e emblema em cima do personagem
    int QuestState = 0); // decisão #108: missões (a 2ª classe aparece pros outros)

/// <summary>
/// Uma linha de chat entregue (decisão #73). <see cref="Kind"/> = ChatKind (1 normal, 2 sussurro, 3 guilda,
/// 4 party). No sussurro, <see cref="To"/> é o destinatário (quem mandou recebe a cópia "Para Fulano").
/// </summary>
public readonly record struct ChatLine(byte Kind, Guid FromId, string From, string To, string Text);

/// <summary>
/// Membro da party como o cliente vê (decisão #74). <see cref="Near"/> = no mesmo mapa e perto (divide a XP).
/// Desde a decisão #75 leva também mapa e posição, pro minimapa mostrar onde ele está.
/// </summary>
public readonly record struct PartyMemberView(Guid CharacterId, string Name, int Level, int Hp, int MaxHp, bool Near, bool Leader,
    int MapId = 0, float X = 0, float Y = 0);

/// <summary>Convite de party esperando resposta (decisão #74).</summary>
public readonly record struct PartyInviteView(Guid InviterId, string InviterName);

/// <summary>
/// Consulta do mundo: monstros, golpes levados, morte, (decisão #72) os outros jogadores por perto,
/// (#73) o chat e (#74) a party e o convite em aberto.
/// </summary>
public readonly record struct MonstersSnapshot(IReadOnlyList<MonsterView> Monsters, IReadOnlyList<MonsterHitInfo> Hits, RespawnInfo? Died,
    IReadOnlyList<PlayerView>? Players = null, IReadOnlyList<ChatLine>? Chat = null,
    IReadOnlyList<PartyMemberView>? Party = null, PartyInviteView? Invite = null,
    RespawnInfo? Teleport = null, // decisão #82: convocado pelo Dark Lord — o cliente vai pra lá
    IReadOnlyList<SummonView>? Summons = null, // decisão #86: invocações da elfa por perto
    PartyInviteView? TradeInvite = null, bool TradeOpen = false, // decisão #95: convite de troca e troca aberta
    PartyInviteView? GuildInvite = null, // decisão #97: convite de guilda
    PartyInviteView? FriendInvite = null, int UnreadLetters = 0, // decisão #99: pedido de amizade e cartas não lidas
    byte Control = 0); // decisão #106: 0 nada, 1 lento (Gelo), 2 congelado (Flecha de Gelo)

/// <summary>Invocação da elfa como o cliente vê (decisão #86). <see cref="Mine"/> = é de quem consulta.</summary>
public readonly record struct SummonView(Guid Id, string OwnerName, string Name, int Level, float X, float Y, int Hp, int MaxHp, bool Moving, bool Mine);

public enum PartyAction : byte
{
    Invite = 1,  // nome
    Accept = 2,  // id de quem convidou
    Decline = 3, // id de quem convidou
    Leave = 4,
    Kick = 5,    // nome
}

public interface IPartyService
{
    Task<(bool Success, string Message)> ActAsync(Guid characterId, PartyAction action, string name, Guid otherId, CancellationToken cancellationToken);
}

/// <summary>Pedido de party (1158): ação, nome (convidar/expulsar) e id (aceitar/recusar). Resposta (1159): sucesso + mensagem.</summary>
public static class PartyRequestMessage
{
    public static byte[] Write(PartyAction action, string name = "", Guid otherId = default)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)action);
        writer.Write(name);
        writer.Write(otherId.ToByteArray());
        return stream.ToArray();
    }

    public static (PartyAction Action, string Name, Guid OtherId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var action = (PartyAction)reader.ReadByte();
        var name = reader.ReadString();
        return (action, name.Length > 20 ? name[..20] : name, new Guid(reader.ReadBytes(16)));
    }
}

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
            writer.Write(p.PkLevel);
            writer.Write(p.StoreName ?? "");
            writer.Write(p.GuildName ?? "");
            writer.Write(p.GuildEmblem ?? "");
            writer.Write(p.QuestState);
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
        var party = snapshot.Party ?? [];
        writer.Write(party.Count);
        foreach (var m in party)
        {
            writer.Write(m.CharacterId.ToByteArray());
            writer.Write(m.Name);
            writer.Write(m.Level);
            writer.Write(m.Hp);
            writer.Write(m.MaxHp);
            writer.Write(m.Near);
            writer.Write(m.Leader);
            writer.Write(m.MapId);
            writer.Write(m.X);
            writer.Write(m.Y);
        }
        writer.Write(snapshot.Invite.HasValue);
        if (snapshot.Invite is { } invite)
        {
            writer.Write(invite.InviterId.ToByteArray());
            writer.Write(invite.InviterName);
        }
        writer.Write(snapshot.Teleport.HasValue);
        if (snapshot.Teleport is { } teleport)
        {
            writer.Write(teleport.MapId);
            writer.Write(teleport.X);
            writer.Write(teleport.Y);
        }
        var summons = snapshot.Summons ?? [];
        writer.Write(summons.Count);
        foreach (var s in summons)
        {
            writer.Write(s.Id.ToByteArray());
            writer.Write(s.OwnerName);
            writer.Write(s.Name);
            writer.Write(s.Level);
            writer.Write(s.X);
            writer.Write(s.Y);
            writer.Write(s.Hp);
            writer.Write(s.MaxHp);
            writer.Write(s.Moving);
            writer.Write(s.Mine);
        }
        writer.Write(snapshot.TradeInvite.HasValue); // decisão #95
        if (snapshot.TradeInvite is { } trade)
        {
            writer.Write(trade.InviterId.ToByteArray());
            writer.Write(trade.InviterName);
        }
        writer.Write(snapshot.TradeOpen);
        writer.Write(snapshot.GuildInvite.HasValue); // decisão #97
        if (snapshot.GuildInvite is { } guildInvite)
        {
            writer.Write(guildInvite.InviterId.ToByteArray());
            writer.Write(guildInvite.InviterName);
        }
        writer.Write(snapshot.FriendInvite.HasValue); // decisão #99
        if (snapshot.FriendInvite is { } friendInvite)
        {
            writer.Write(friendInvite.InviterId.ToByteArray());
            writer.Write(friendInvite.InviterName);
        }
        writer.Write(snapshot.UnreadLetters);
        writer.Write(snapshot.Control);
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
                reader.ReadSingle(), reader.ReadSingle(), reader.ReadBoolean(), reader.ReadByte(), reader.ReadString(), reader.ReadString(), reader.ReadString(), reader.ReadInt32()));
        var chat = new List<ChatLine>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            chat.Add(new ChatLine(reader.ReadByte(), new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), reader.ReadString()));
        var party = new List<PartyMemberView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            party.Add(new PartyMemberView(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle()));
        PartyInviteView? invite = reader.ReadBoolean() ? new PartyInviteView(new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        RespawnInfo? teleport = stream.Position < stream.Length && reader.ReadBoolean() ? new RespawnInfo(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()) : null;
        var summons = new List<SummonView>();
        if (stream.Position < stream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
                summons.Add(new SummonView(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(), reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle(),
                    reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean()));
        PartyInviteView? tradeInvite = stream.Position < stream.Length && reader.ReadBoolean() ? new PartyInviteView(new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        var tradeOpen = stream.Position < stream.Length && reader.ReadBoolean();
        PartyInviteView? guildInvite = stream.Position < stream.Length && reader.ReadBoolean() ? new PartyInviteView(new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        PartyInviteView? friendInvite = stream.Position < stream.Length && reader.ReadBoolean() ? new PartyInviteView(new Guid(reader.ReadBytes(16)), reader.ReadString()) : null;
        var unread = stream.Position < stream.Length ? reader.ReadInt32() : 0;
        var control = stream.Position < stream.Length ? reader.ReadByte() : (byte)0; // decisão #106
        return (success, message, new MonstersSnapshot(monsters, hits, died, players, chat, party, invite, teleport, summons, tradeInvite, tradeOpen, guildInvite,
            friendInvite, unread, control), hp, maxHp);
    }
}
