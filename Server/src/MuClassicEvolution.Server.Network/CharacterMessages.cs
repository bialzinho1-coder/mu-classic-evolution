namespace MuClassicEvolution.Server.Network;

public static class CharacterCreateRequestMessage
{
    public static byte[] Write(string name, byte classId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(name);
        writer.Write(classId);
        return stream.ToArray();
    }

    public static (string Name, byte ClassId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadString(), reader.ReadByte());
    }
}

public static class CharacterCreateResponseMessage
{
    public static byte[] Write(bool success, string message, LoginCharacterInfo? character)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(character.HasValue);
        if (character.HasValue)
        {
            writer.Write(character.Value.Name);
            writer.Write(character.Value.ClassId);
            writer.Write(character.Value.Level);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, LoginCharacterInfo? Character) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var hasCharacter = reader.ReadBoolean();
        LoginCharacterInfo? character = null;
        if (hasCharacter)
        {
            var name = reader.ReadString();
            var classId = reader.ReadByte();
            var level = reader.ReadInt32();
            character = new LoginCharacterInfo(name, classId, level);
        }

        return (success, message, character);
    }
}
