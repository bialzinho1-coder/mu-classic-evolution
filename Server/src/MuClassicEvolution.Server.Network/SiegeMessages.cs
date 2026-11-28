namespace MuClassicEvolution.Server.Network;

public static class GetCastleInfoResponseMessage
{
    public static byte[] Write(bool success, string message, string castleName, string ownerGuildName, int registeredAttackers)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(castleName);
        writer.Write(ownerGuildName);
        writer.Write(registeredAttackers);
        return stream.ToArray();
    }

    public static (bool Success, string Message, string CastleName, string OwnerGuildName, int RegisteredAttackers) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadString(), reader.ReadString(), reader.ReadInt32());
    }
}
