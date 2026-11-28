namespace MuClassicEvolution.Server.Network;

public static class EnterEventRequestMessage
{
    public static byte[] Write(EventType eventType)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)eventType);
        return stream.ToArray();
    }

    public static EventType Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (EventType)reader.ReadByte();
    }
}

public static class EnterEventResponseMessage
{
    public static byte[] Write(bool success, string message, int mapId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(mapId);
        return stream.ToArray();
    }

    public static (bool Success, string Message, int MapId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32());
    }
}

public static class AttackPlayerResponseMessage
{
    public static byte[] Write(bool success, string message, int damageDealt, bool targetEliminated)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(damageDealt);
        writer.Write(targetEliminated);
        return stream.ToArray();
    }

    public static (bool Success, string Message, int DamageDealt, bool TargetEliminated) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean());
    }
}
