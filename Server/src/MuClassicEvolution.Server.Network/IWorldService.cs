namespace MuClassicEvolution.Server.Network;

public interface IWorldService
{
    Task<(bool Success, string Message, Guid? CharacterId, int MapId, string MapName, int PositionX, int PositionY)> EnterWorldAsync(
        Guid accountId, string characterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message, int ActualX, int ActualY)> MoveAsync(
        Guid characterId, int targetX, int targetY, CancellationToken cancellationToken);

    /// <summary>
    /// Viagem entre mapas (decisão #77): <paramref name="kind"/> 1 = portão (onde o personagem está),
    /// 2 = /move pro mapa <paramref name="targetMapId"/>. Devolve o mapa e a posição de chegada.
    /// </summary>
    Task<(bool Success, string Message, int MapId, string MapName, int X, int Y)> TravelAsync(
        Guid characterId, byte kind, int targetMapId, CancellationToken cancellationToken);
}

/// <summary>Pedido de viagem (1160): tipo (1 portão, 2 /move) e o mapa do /move. Resposta (1161): sucesso, mensagem, mapa e posição.</summary>
public static class TravelMessage
{
    public static byte[] WriteRequest(byte kind, int targetMapId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(kind);
        writer.Write(targetMapId);
        return stream.ToArray();
    }

    public static (byte Kind, int TargetMapId) ReadRequest(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadByte(), reader.ReadInt32());
    }

    public static byte[] WriteResponse(bool success, string message, int mapId, string mapName, int x, int y)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(mapId);
        writer.Write(mapName);
        writer.Write(x);
        writer.Write(y);
        return stream.ToArray();
    }

    public static (bool Success, string Message, int MapId, string MapName, int X, int Y) ReadResponse(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadInt32());
    }
}
