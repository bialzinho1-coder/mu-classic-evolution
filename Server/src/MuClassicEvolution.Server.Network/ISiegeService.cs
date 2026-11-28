namespace MuClassicEvolution.Server.Network;

public interface ISiegeService
{
    Task<(bool Success, string Message)> RegisterForSiegeAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, int MapId)> EnterSiegeAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackInSiegeAsync(
        Guid attackerCharacterId, string targetCharacterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> ClaimCastleAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, string CastleName, string OwnerGuildName, int RegisteredAttackers)> GetCastleInfoAsync(CancellationToken cancellationToken);
}
