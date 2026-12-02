namespace MuClassicEvolution.Server.Network;

/// <summary>Etapa 4e (decisão #45) — pedido de uso de habilidade contra um monstro (PvE).</summary>
public static class UseSkillOnMonsterRequestMessage
{
    public static byte[] Write(int skillId, int spawnId, bool forcePvp = false)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        writer.Write(spawnId);
        writer.Write(forcePvp); // decisão #106: Ctrl apertado — a área também acerta jogadores no mundo aberto
        return stream.ToArray();
    }

    public static (int SkillId, int SpawnId, bool ForcePvp) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadInt32(), stream.Position < stream.Length && reader.ReadBoolean());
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
/// <summary>Decisão #84: habilidade num jogador (nome vazio = em si mesmo) — Cura, Defesa Maior e Dano Maior da elfa.</summary>
public static class UseAllySkillRequestMessage
{
    public static byte[] Write(int skillId, string targetName)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        writer.Write(targetName);
        return stream.ToArray();
    }

    public static (int SkillId, string TargetName) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadString());
    }
}

/// <summary>Decisão #84: Teleporte do mago pro ponto (x, y). A resposta é a mesma do movimento (posição final).</summary>
public static class TeleportSkillRequestMessage
{
    public static byte[] Write(int skillId, int x, int y)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(skillId);
        writer.Write(x);
        writer.Write(y);
        return stream.ToArray();
    }

    public static (int SkillId, int X, int Y) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    }
}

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
