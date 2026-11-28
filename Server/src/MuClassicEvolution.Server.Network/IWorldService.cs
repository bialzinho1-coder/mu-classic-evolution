namespace MuClassicEvolution.Server.Network;

public interface IWorldService
{
    Task<(bool Success, string Message, Guid? CharacterId, int MapId, string MapName, int PositionX, int PositionY)> EnterWorldAsync(
        Guid accountId, string characterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message, int ActualX, int ActualY)> MoveAsync(
        Guid characterId, int targetX, int targetY, CancellationToken cancellationToken);
}
