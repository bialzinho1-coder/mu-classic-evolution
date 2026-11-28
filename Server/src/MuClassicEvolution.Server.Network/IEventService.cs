namespace MuClassicEvolution.Server.Network;

public interface IEventService
{
    Task<(bool Success, string Message, int MapId)> EnterEventAsync(Guid characterId, EventType eventType, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> ExitEventAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackPlayerAsync(
        Guid attackerCharacterId, string targetCharacterName, CancellationToken cancellationToken);
}
