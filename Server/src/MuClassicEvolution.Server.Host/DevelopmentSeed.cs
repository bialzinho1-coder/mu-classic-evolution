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
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Username == "novato");
        if (account is null)
        {
            account = new Account { Id = Guid.NewGuid(), Username = "novato", PasswordHash = PasswordHasher.Hash(TestPassword), CreatedAt = DateTimeOffset.UtcNow };
            db.Accounts.Add(account);
        }

        // Nível 1, perto dos monstros (decisão #64).
        await EnsureCharacterAsync(db, account, new Character
        {
            Id = Guid.NewGuid(), AccountId = account.Id, Name = "TesteNovato", Class = CharacterClass.DarkKnight, Level = 1,
            Strength = 28, Agility = 20, Vitality = 25, Energy = 10, PositionX = MapCatalog.LorenciaSpawn.X, PositionY = MapCatalog.LorenciaSpawn.Y + 120, CreatedAt = DateTimeOffset.UtcNow,
        }, extraWeapon: null);

        // Decisão #66: Dark Knight nível 380 com todas as 6 habilidades liberadas (a última pede nível
        // e Força 350) e os pontos já distribuídos (83 da classe + 5 × 379 níveis = 1978), com a
        // espada de nível 380 — pra testar a barra de habilidades. Nenhum Dark Knight antigo passava do nível 2.
        await EnsureCharacterAsync(db, account, new Character
        {
            Id = Guid.NewGuid(), AccountId = account.Id, Name = "TesteVeterano", Class = CharacterClass.DarkKnight, Level = 380,
            Strength = 950, Agility = 380, Vitality = 400, Energy = 248, PositionX = MapCatalog.LorenciaSpawn.X, PositionY = MapCatalog.LorenciaSpawn.Y + 120, CreatedAt = DateTimeOffset.UtcNow,
        }, extraWeapon: 904);
        await db.SaveChangesAsync();
    }

    private static async Task EnsureCharacterAsync(MuDbContext db, Account account, Character character, int? extraWeapon)
    {
        if (await db.Characters.AnyAsync(c => c.Name == character.Name)) return;
        db.Characters.Add(character);
        foreach (var (templateId, slot) in CharacterService.StarterKit)
        {
            var id = slot == EquipmentSlot.WeaponRight && extraWeapon is { } weapon ? weapon : templateId;
            db.Items.Add(new Item { Id = Guid.NewGuid(), CharacterId = character.Id, TemplateId = id, EquippedSlot = slot, CreatedAt = DateTimeOffset.UtcNow });
        }
    }
}
