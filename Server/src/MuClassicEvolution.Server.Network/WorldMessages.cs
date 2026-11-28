namespace MuClassicEvolution.Server.Network;

public static class EnterWorldRequestMessage
{
    public static byte[] Write(string characterName)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(characterName);
        return stream.ToArray();
    }

    public static string Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return reader.ReadString();
    }
}

public static class EnterWorldResponseMessage
{
    public static byte[] Write(bool success, string message, int mapId, string mapName, int positionX, int positionY)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(mapId);
        writer.Write(mapName);
        writer.Write(positionX);
        writer.Write(positionY);
        return stream.ToArray();
    }

    public static (bool Success, string Message, int MapId, string MapName, int PositionX, int PositionY) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32());
    }
}

public static class MoveRequestMessage
{
    public static byte[] Write(int targetX, int targetY)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(targetX);
        writer.Write(targetY);
        return stream.ToArray();
    }

    public static (int TargetX, int TargetY) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadInt32());
    }
}

public static class MoveResponseMessage
{
    public static byte[] Write(bool success, string message, int actualX, int actualY)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(actualX);
        writer.Write(actualY);
        return stream.ToArray();
    }

    public static (bool Success, string Message, int ActualX, int ActualY) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32());
    }
}
