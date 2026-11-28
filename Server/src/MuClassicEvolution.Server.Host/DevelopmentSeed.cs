using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Aplica migrações e, em ambiente de Desenvolvimento, garante uma conta de teste — decisão
/// explícita de não ter tela de registro ainda (ver Documentation/DECISIONS.md). Nunca roda
/// em outros ambientes.
/// </summary>
public static class DevelopmentSeed
{
    private const string TestUsername = "testuser";
    private const string TestPassword = "test1234";
    private const string TestCharacterName = "TesteHeroi";

    public static async Task ApplyMigrationsAndSeedAsync(IServiceProvider services, IHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<MuDbContext>>();
        await using var db = await dbContextFactory.CreateDbContextAsync();

        await db.Database.MigrateAsync();

        if (!environment.IsDevelopment())
            return;

        var existingAccount = await db.Accounts
            .Include(a => a.Characters)
            .FirstOrDefaultAsync(a => a.Username == TestUsername);

        if (existingAccount is not null)
            return;

        var account = new Account
        {
            Id = Guid.NewGuid(),
            Username = TestUsername,
            PasswordHash = PasswordHasher.Hash(TestPassword),
            CreatedAt = DateTimeOffset.UtcNow,
        };

        account.Characters.Add(new Character
        {
            Id = Guid.NewGuid(),
            AccountId = account.Id,
            Name = TestCharacterName,
            Class = CharacterClass.DarkKnight,
            Level = 1,
            Strength = 28,
            Agility = 20,
            Vitality = 25,
            Energy = 10,
            CreatedAt = DateTimeOffset.UtcNow,
        });

        db.Accounts.Add(account);
        await db.SaveChangesAsync();
    }
}
