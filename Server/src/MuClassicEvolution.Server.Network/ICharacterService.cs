namespace MuClassicEvolution.Server.Network;

public interface ICharacterService
{
    Task<(bool Success, string Message, LoginCharacterInfo? Character)> CreateCharacterAsync(
        Guid accountId, string name, byte classId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, CharacterStats? Stats)> GetStatsAsync(
        Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, CharacterStats? Stats)> AllocatePointsAsync(
        Guid characterId, byte attribute, int amount, CancellationToken cancellationToken);
}
