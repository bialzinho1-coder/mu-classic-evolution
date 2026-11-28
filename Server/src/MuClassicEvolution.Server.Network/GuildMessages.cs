namespace MuClassicEvolution.Server.Network;

public readonly record struct GuildMemberInfo(string Name, int Level, bool IsMaster);

public static class NameRequestMessage
{
    public static byte[] Write(string name)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(name);
        return stream.ToArray();
    }

    public static string Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return reader.ReadString();
    }
}

public static class SimpleResponseMessage
{
    public static byte[] Write(bool success, string message)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        return stream.ToArray();
    }

    public static (bool Success, string Message) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString());
    }
}

public static class GetGuildInfoResponseMessage
{
    public static byte[] Write(bool success, string message, bool inGuild, string guildName, string notice, IReadOnlyList<GuildMemberInfo> members)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(inGuild);
        writer.Write(guildName);
        writer.Write(notice);
        writer.Write(members.Count);
        foreach (var member in members)
        {
            writer.Write(member.Name);
            writer.Write(member.Level);
            writer.Write(member.IsMaster);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, bool InGuild, string GuildName, string Notice, List<GuildMemberInfo> Members) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var inGuild = reader.ReadBoolean();
        var guildName = reader.ReadString();
        var notice = reader.ReadString();
        var count = reader.ReadInt32();
        var members = new List<GuildMemberInfo>(count);
        for (var i = 0; i < count; i++)
        {
            members.Add(new GuildMemberInfo(reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean()));
        }

        return (success, message, inGuild, guildName, notice, members);
    }
}
