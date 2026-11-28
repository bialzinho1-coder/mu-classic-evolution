namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Abstração para autenticação — implementada no Host (que tem acesso à Persistence),
/// para a Network não depender diretamente de EF Core/Postgres (ver Documentation/ARCHITECTURE.md).
/// </summary>
public interface ILoginService
{
    Task<(bool Success, string Message, Guid? AccountId, IReadOnlyList<LoginCharacterInfo> Characters)> AuthenticateAsync(
        string username, string password, CancellationToken cancellationToken);
}
