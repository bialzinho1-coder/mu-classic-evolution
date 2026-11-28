namespace MuClassicEvolution.Server.Network;

/// <summary>Etapa 4e (decisão #45) — pedido de uso de habilidade contra um monstro (PvE).</summary>
public static class UseSkillOnMonsterRequestMessage
{
    public static byte[] Write(int skillId, int spawnId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        writer.Write(spawnId);
        return stream.ToArray();
    }

    public static (int SkillId, int SpawnId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadInt32());
    }
}

/// <summary>Etapa 4f (decisão #46) — pedido de uso de habilidade contra um jogador (Chaos Castle/Castle Siege).</summary>
public static class UseSkillOnPlayerRequestMessage
{
    public static byte[] Write(int skillId, string targetCharacterName)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        writer.Write(targetCharacterName);
        return stream.ToArray();
    }

    public static (int SkillId, string TargetCharacterName) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadString());
    }
}

/// <summary>Decisão #47 — pedido de uso de uma habilidade de tipo Buff (sem alvo).</summary>
public static class UseBuffSkillRequestMessage
{
    public static byte[] Write(int skillId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        return stream.ToArray();
    }

    public static int Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return reader.ReadInt32();
    }
}
