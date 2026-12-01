namespace MuClassicEvolution.Server.Network;

public static class AttackMonsterRequestMessage
{
    public static byte[] Write(int spawnId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(spawnId);
        return stream.ToArray();
    }

    public static int Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return reader.ReadInt32();
    }
}

public readonly record struct AttackResult(
    bool Success, string Message, int DamageDealt, bool WasCritical, bool WasExcellent,
    bool MonsterKilled, int MonsterRemainingHp, int MonsterMaxHp, long XpGained, long ZenGained, bool LeveledUp, int NewLevel,
    string? DroppedItemName = null, bool DroppedItemIsExcellent = false, MonsterCounter? Counter = null);

/// <summary>
/// Revide do monstro que sobreviveu ao golpe (decisão #64). Se o personagem morreu, o servidor
/// já o levou pro ponto de renascimento (<see cref="RespawnX"/>/<see cref="RespawnY"/>) com HP cheio.
/// </summary>
public readonly record struct MonsterCounter(
    int Damage, bool Missed, int PlayerHp, int PlayerMaxHp, bool PlayerDied, int RespawnMapId, int RespawnX, int RespawnY);

public static class AttackMonsterResponseMessage
{
    public static byte[] Write(AttackResult result)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(result.Success);
        writer.Write(result.Message);
        writer.Write(result.DamageDealt);
        writer.Write(result.WasCritical);
        writer.Write(result.WasExcellent);
        writer.Write(result.MonsterKilled);
        writer.Write(result.MonsterRemainingHp);
        writer.Write(result.MonsterMaxHp);
        writer.Write(result.XpGained);
        writer.Write(result.ZenGained);
        writer.Write(result.LeveledUp);
        writer.Write(result.NewLevel);
        writer.Write(result.DroppedItemName is not null);
        if (result.DroppedItemName is not null)
        {
            writer.Write(result.DroppedItemName);
            writer.Write(result.DroppedItemIsExcellent);
        }

        writer.Write(result.Counter.HasValue);
        if (result.Counter is { } c)
        {
            writer.Write(c.Damage);
            writer.Write(c.Missed);
            writer.Write(c.PlayerHp);
            writer.Write(c.PlayerMaxHp);
            writer.Write(c.PlayerDied);
            writer.Write(c.RespawnMapId);
            writer.Write(c.RespawnX);
            writer.Write(c.RespawnY);
        }

        return stream.ToArray();
    }

    public static AttackResult Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var baseResult = new AttackResult(
            reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(),
            reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadBoolean(), reader.ReadInt32());

        if (reader.ReadBoolean())
            baseResult = baseResult with { DroppedItemName = reader.ReadString(), DroppedItemIsExcellent = reader.ReadBoolean() };

        if (reader.ReadBoolean())
        {
            baseResult = baseResult with
            {
                Counter = new MonsterCounter(reader.ReadInt32(), reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(),
                    reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()),
            };
        }

        return baseResult;
    }
}
