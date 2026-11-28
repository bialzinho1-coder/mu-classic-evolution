namespace MuClassicEvolution.Server.Network;

public interface ICharacterService
{
    Task<(bool Success, string Message, LoginCharacterInfo? Character)> CreateCharacterAsync(
        Guid accountId, string name, byte classId, CancellationToken cancellationToken);
}
