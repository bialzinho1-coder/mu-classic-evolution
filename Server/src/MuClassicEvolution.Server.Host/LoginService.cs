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

        return (true, "Login bem-sucedido.", account.Id, account.Characters.Select(ToInfo).ToList());
    }

    /// <summary>Selecionar personagem (Diretor, 2026-12-09): a mesma lista do login, relida (nível e classe de agora).</summary>
    public async Task<IReadOnlyList<LoginCharacterInfo>> ListCharactersAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await db.Characters.Where(c => c.AccountId == accountId)
            .Select(c => new { c.Name, c.Class, c.Level }).ToListAsync(cancellationToken);
        return rows.Select(c => new LoginCharacterInfo(c.Name, (byte)c.Class, c.Level)).ToList();
    }

    private static LoginCharacterInfo ToInfo(Character c) => new(c.Name, (byte)c.Class, c.Level);

    /// <summary>Decisão #134: cria a conta pedida na tela de entrada (regras em <see cref="AccountRules"/>).</summary>
    public async Task<(bool Success, string Message)> RegisterAsync(string username, string password, CancellationToken cancellationToken)
    {
        if (AccountRules.UsernameProblem(username) is { } badUsername) return (false, badUsername);
        if (AccountRules.PasswordProblem(password) is { } badPassword) return (false, badPassword);

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // "Heroi" e "heroi" são a mesma conta pra quem cria (o login continua exigindo como foi escrito).
        var lowered = username.ToLowerInvariant();
        if (await db.Accounts.AnyAsync(a => a.Username.ToLower() == lowered, cancellationToken))
            return (false, "Já existe uma conta com esse usuário.");

        db.Accounts.Add(new Account
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = PasswordHasher.Hash(password),
            CreatedAt = DateTimeOffset.UtcNow,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return (false, "Já existe uma conta com esse usuário."); // duas criações ao mesmo tempo
        }

        return (true, "Conta criada.");
    }
}
