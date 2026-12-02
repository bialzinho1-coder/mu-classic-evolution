namespace MuClassicEvolution.Server.Network;

/// <summary>Guilda no jogo (decisão #97) — implementado no Host.</summary>
public interface IGuildWorldService
{
    Task<(bool Success, string Message, GuildView View)> HandleAsync(Guid characterId, GuildAction action, string text, string text2, Guid id, CancellationToken cancellationToken);
}

/// <summary>
/// Ação de guilda no jogo (decisão #97): 0 consultar, 1 fundar (nome, emblema; perto do Mestre da Guilda), 2 convidar (nome),
/// 3 aceitar (id de quem convidou), 4 recusar, 5 expulsar (nome), 6 sair (o mestre dissolve), 7 aviso do dia (texto).
/// </summary>
public enum GuildAction : byte
{
    Get = 0,
    Create = 1,
    Invite = 2,
    Accept = 3,
    Decline = 4,
    Kick = 5,
    Leave = 6,
    SetNotice = 7,
    // Decisão #98: guerra de guildas.
    DeclareWar = 8,
    AcceptWar = 9,
    DeclineWar = 10,
    // Decisão #103: aliança (até 4 guildas) com o consentimento do mestre da outra guilda.
    RequestAlliance = 11,
    AcceptAlliance = 12,
    DeclineAlliance = 13,
    LeaveAlliance = 14,
    // Decisão #111: hostilidade entre alianças, como no original (com o aceite do mestre da outra).
    DeclareHostility = 15,
    AcceptHostility = 16,
    DeclineHostility = 17,
    EndHostility = 18,
}

public readonly record struct GuildMemberView(string Name, int Level, byte ClassId, bool IsMaster, bool Online);

/// <summary>A guilda de quem consulta.</summary>
public sealed record GuildView(bool InGuild, string Name, string Notice, string Emblem, bool IsMaster, IReadOnlyList<GuildMemberView> Members,
    string WarEnemy = "", int WarMine = 0, int WarTheirs = 0, int WarSecondsLeft = 0, string PendingWarFrom = "", // decisão #98
    string Alliance = "", string PendingAllianceFrom = "", // decisão #103: as outras guildas da aliança e o pedido pendente
    string Hostile = "", string PendingHostilityFrom = "") // decisão #111: as guildas do lado hostil e o pedido pendente
{
    public static readonly GuildView None = new(false, "", "", "", false, []);
}

public static class GuildRequestMessage
{
    public static byte[] Write(GuildAction action, string text, string text2, Guid id)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)action);
        writer.Write(text ?? "");
        writer.Write(text2 ?? "");
        writer.Write(id.ToByteArray());
        return stream.ToArray();
    }

    public static (GuildAction Action, string Text, string Text2, Guid Id) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return ((GuildAction)reader.ReadByte(), reader.ReadString(), reader.ReadString(), new Guid(reader.ReadBytes(16)));
    }
}

public static class GuildResponseMessage
{
    public static byte[] Write(bool success, string message, GuildView view)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(view.InGuild);
        writer.Write(view.Name);
        writer.Write(view.Notice);
        writer.Write(view.Emblem);
        writer.Write(view.IsMaster);
        writer.Write(view.Members.Count);
        foreach (var m in view.Members)
        {
            writer.Write(m.Name);
            writer.Write(m.Level);
            writer.Write(m.ClassId);
            writer.Write(m.IsMaster);
            writer.Write(m.Online);
        }
        writer.Write(view.WarEnemy);
        writer.Write(view.WarMine);
        writer.Write(view.WarTheirs);
        writer.Write(view.WarSecondsLeft);
        writer.Write(view.PendingWarFrom);
        writer.Write(view.Alliance);
        writer.Write(view.PendingAllianceFrom);
        writer.Write(view.Hostile); // decisão #111
        writer.Write(view.PendingHostilityFrom);
        return stream.ToArray();
    }

    public static (bool Success, string Message, GuildView View) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (inGuild, name, notice, emblem, isMaster) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadString(), reader.ReadString(), reader.ReadBoolean());
        var members = new List<GuildMemberView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            members.Add(new GuildMemberView(reader.ReadString(), reader.ReadInt32(), reader.ReadByte(), reader.ReadBoolean(), reader.ReadBoolean()));
        var (enemy, mine, theirs, left, pending) = (reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadString());
        var (alliance, pendingAlliance) = (reader.ReadString(), reader.ReadString());
        var (hostile, pendingHostility) = stream.Position < stream.Length ? (reader.ReadString(), reader.ReadString()) : ("", ""); // #111
        return (success, message, new GuildView(inGuild, name, notice, emblem, isMaster, members, enemy, mine, theirs, left, pending, alliance, pendingAlliance,
            hostile, pendingHostility));
    }
}
