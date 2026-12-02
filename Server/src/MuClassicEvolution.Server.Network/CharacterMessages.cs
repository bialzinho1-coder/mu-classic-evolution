namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Nível, XP, atributos (decisão #59) e vitais pro HUD (decisão #62). Desde a decisão #64 o HP
/// atual é o de verdade (monstros revidam) e HP/MP já vêm com a regeneração aplicada.
/// </summary>
public readonly record struct CharacterStats(
    int Level, long Experience, long ExperienceToNextLevel,
    int Strength, int Agility, int Vitality, int Energy, int Command, int FreePoints,
    int CurrentHp = 0, int MaxHp = 0, int CurrentMp = 0, int MaxMp = 0, int CurrentAg = 0, int MaxAg = 0,
    string LearnedSkills = "", // decisão #79: ids das habilidades aprendidas, "1001,1002"
    int QuestState = 0, // decisão #87: missões de classe (QuestRules)
    int PkLevel = 0, int PkSecondsLeft = 0, // decisão #94: PK
    int CurrentSd = 0, int MaxSd = 0); // decisão #105: SD

public static class AllocatePointsRequestMessage
{
    public static byte[] Write(byte attribute, int amount)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(attribute);
        writer.Write(amount);
        return stream.ToArray();
    }

    public static (byte Attribute, int Amount) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadByte(), reader.ReadInt32());
    }
}

/// <summary>Resposta usada tanto por GetCharacterStats quanto por AllocatePoints.</summary>
public static class CharacterStatsResponseMessage
{
    public static byte[] Write(bool success, string message, CharacterStats? stats)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(stats.HasValue);
        if (stats is { } s)
        {
            writer.Write(s.Level);
            writer.Write(s.Experience);
            writer.Write(s.ExperienceToNextLevel);
            writer.Write(s.Strength);
            writer.Write(s.Agility);
            writer.Write(s.Vitality);
            writer.Write(s.Energy);
            writer.Write(s.Command);
            writer.Write(s.FreePoints);
            writer.Write(s.CurrentHp);
            writer.Write(s.MaxHp);
            writer.Write(s.CurrentMp);
            writer.Write(s.MaxMp);
            writer.Write(s.CurrentAg);
            writer.Write(s.MaxAg);
            writer.Write(s.LearnedSkills ?? "");
            writer.Write(s.QuestState);
            writer.Write(s.PkLevel);
            writer.Write(s.PkSecondsLeft);
            writer.Write(s.CurrentSd);
            writer.Write(s.MaxSd);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, CharacterStats? Stats) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        if (!reader.ReadBoolean())
            return (success, message, null);

        var stats = new CharacterStats(
            reader.ReadInt32(), reader.ReadInt64(), reader.ReadInt64(),
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        if (stream.Position < stream.Length) stats = stats with { LearnedSkills = reader.ReadString() };
        if (stream.Position < stream.Length) stats = stats with { QuestState = reader.ReadInt32() };
        if (stream.Position < stream.Length) stats = stats with { PkLevel = reader.ReadInt32(), PkSecondsLeft = reader.ReadInt32() };
        if (stream.Position < stream.Length) stats = stats with { CurrentSd = reader.ReadInt32(), MaxSd = reader.ReadInt32() };
        return (success, message, stats);
    }
}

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
