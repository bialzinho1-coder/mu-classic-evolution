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
