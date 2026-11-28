using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ILoginService"/> usando Persistence/PostgreSQL. Fica no Host
/// (não na Network nem na Persistence) para manter a Network desacoplada de EF Core, conforme
/// Documentation/ARCHITECTURE.md.
/// </summary>
public sealed class LoginService(IDbContextFactory<MuDbContext> dbContextFactory) : ILoginService
{
    public async Task<(bool Success, string Message, Guid? AccountId, IReadOnlyList<LoginCharacterInfo> Characters)> AuthenticateAsync(
        string username, string password, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var account = await db.Accounts
            .Include(a => a.Characters)
            .FirstOrDefaultAsync(a => a.Username == username, cancellationToken);

        if (account is null || !PasswordHasher.Verify(password, account.PasswordHash))
        {
            return (false, "Usuário ou senha inválidos.", null, Array.Empty<LoginCharacterInfo>());
        }

        account.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var characters = account.Characters
            .Select(c => new LoginCharacterInfo(c.Name, (byte)c.Class, c.Level))
            .ToList();

        return (true, "Login bem-sucedido.", account.Id, characters);
    }
}
