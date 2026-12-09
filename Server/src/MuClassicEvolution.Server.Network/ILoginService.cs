namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Abstração para autenticação — implementada no Host (que tem acesso à Persistence),
/// para a Network não depender diretamente de EF Core/Postgres (ver Documentation/ARCHITECTURE.md).
/// </summary>
public interface ILoginService
{
    Task<(bool Success, string Message, Guid? AccountId, IReadOnlyList<LoginCharacterInfo> Characters)> AuthenticateAsync(
        string username, string password, CancellationToken cancellationToken);

    /// <summary>Decisão #134: cria a conta (a tela de entrada tem "Criar conta"). Não entra sozinho — o cliente faz o login em seguida.</summary>
    Task<(bool Success, string Message)> RegisterAsync(string username, string password, CancellationToken cancellationToken);

    /// <summary>Selecionar personagem (Diretor, 2026-12-09): a lista da tela de escolha, a mesma que o login devolve.</summary>
    Task<IReadOnlyList<LoginCharacterInfo>> ListCharactersAsync(Guid accountId, CancellationToken cancellationToken);
}
