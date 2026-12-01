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

        await EnsureBeginnerAccountAsync(db);

        var existingAccount = await db.Accounts
            .Include(a => a.Characters)
            .FirstOrDefaultAsync(a => a.Username == TestUsername);

        if (existingAccount is not null)
        {
            // Decisão #63: personagens novos nascem com o kit inicial; o de teste, criado antes
            // disso, recebe o mesmo kit se ainda não tiver nenhum item.
            var hero = existingAccount.Characters.FirstOrDefault(c => c.Name == TestCharacterName);
            if (hero is not null && !await db.Items.AnyAsync(i => i.CharacterId == hero.Id))
            {
                foreach (var (templateId, slot) in CharacterService.StarterKit)
                    db.Items.Add(new Item { Id = Guid.NewGuid(), CharacterId = hero.Id, TemplateId = templateId, EquippedSlot = slot, CreatedAt = DateTimeOffset.UtcNow });
                await db.SaveChangesAsync();
            }
            return;
        }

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

    /// <summary>
    /// Segunda conta de teste (decisão #64): "novato"/"test1234" com um Dark Knight nível 1
    /// ("TesteNovato") e o kit inicial — a conta "testuser" só tem personagens de nível alto,
    /// que nenhum monstro de Lorencia consegue derrubar. Serve pra testar o começo do jogo.
    /// </summary>
    private static async Task EnsureBeginnerAccountAsync(MuDbContext db)
    {
        if (await db.Accounts.AnyAsync(a => a.Username == "novato"))
            return;

        var account = new Account { Id = Guid.NewGuid(), Username = "novato", PasswordHash = PasswordHasher.Hash(TestPassword), CreatedAt = DateTimeOffset.UtcNow };
        var hero = new Character
        {
            Id = Guid.NewGuid(), AccountId = account.Id, Name = "TesteNovato", Class = CharacterClass.DarkKnight, Level = 1,
            Strength = 28, Agility = 20, Vitality = 25, Energy = 10, PositionX = 450, PositionY = 860, CreatedAt = DateTimeOffset.UtcNow, // perto dos monstros
        };
        account.Characters.Add(hero);
        db.Accounts.Add(account);
        foreach (var (templateId, slot) in CharacterService.StarterKit)
            db.Items.Add(new Item { Id = Guid.NewGuid(), CharacterId = hero.Id, TemplateId = templateId, EquippedSlot = slot, CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
    }
}
