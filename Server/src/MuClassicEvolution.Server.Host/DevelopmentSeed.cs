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
        await RelocateBlockedTestCharactersAsync(db);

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
            Strength = 28, Agility = 20, Vitality = 25, Energy = 10, PositionX = MapCatalog.FromTile(133), PositionY = MapCatalog.FromTile(92) /* DEC-139, etapa 4: fora das construções */, CreatedAt = DateTimeOffset.UtcNow,
        }, extraWeapon: null);

        // Decisão #66: Dark Knight nível 380 com todas as 6 habilidades liberadas (a última pede nível
        // e Força 350) e os pontos já distribuídos (83 da classe + 5 × 379 níveis = 1978), com a
        // espada de nível 380 — pra testar a barra de habilidades. Nenhum Dark Knight antigo passava do nível 2.
        await EnsureCharacterAsync(db, account, new Character
        {
            Id = Guid.NewGuid(), AccountId = account.Id, Name = "TesteVeterano", Class = CharacterClass.DarkKnight, Level = 380,
            Strength = 950, Agility = 380, Vitality = 400, Energy = 248, PositionX = MapCatalog.FromTile(133), PositionY = MapCatalog.FromTile(92) /* DEC-139, etapa 4: fora das construções */, CreatedAt = DateTimeOffset.UtcNow,
        }, extraWeapon: 904);
        await db.SaveChangesAsync();
        await EnsureWeaponKitAsync(db, account);
    }

    /// <summary>
    /// Kit de teste das armas (decisão #190, pedido do Diretor em 2026-12-09: "pode ser no veterano"): uma unidade de
    /// cada arma e escudo com modelo em Client/Assets/Models/Armas/aparencia.json (seções "armas" e "escudos"; o teste
    /// WeaponKitSeedTests confere que a lista segue o arquivo). Só pro personagem de teste — não é regra do jogo.
    /// </summary>
    public static readonly int[] WeaponKit = [901, 902, 903, 904, 25, 26, 27, 45, 15, 3000, 3001, 3002, 3004, 3005, 3006, 3007, 3008, 3009, 3010, 3011, 3012, 3013];

    public readonly record struct KitPlan(List<Item> ToInventory, List<VaultItem> ToVault, List<int> NoRoom);

    /// <summary>
    /// Planeja o kit sem banco: só entra o que o personagem ainda não tem (equipado, na mochila ou no baú da conta).
    /// Cada peça vai pra mochila como na compra do ferreiro (<see cref="InventoryRules.PlanAdd"/>/<see cref="InventoryRules.ApplyAdd"/>);
    /// sem espaço, pro primeiro lugar livre do baú 8×15 (<see cref="VaultRules"/>), com os mesmos campos que o
    /// <see cref="VaultService"/> grava. Nada é equipado. <paramref name="items"/> e <paramref name="vault"/> recebem os novos.
    /// </summary>
    public static KitPlan PlanWeaponKit(List<Item> items, List<VaultItem> vault, Guid characterId, Guid accountId)
    {
        var plan = new KitPlan([], [], []);
        var owned = items.Select(i => i.TemplateId).Concat(vault.Select(v => v.TemplateId)).ToHashSet();
        foreach (var templateId in WeaponKit.Where(id => !owned.Contains(id)))
        {
            if (InventoryRules.PlanAdd(items, templateId, 1) is { } add)
            {
                plan.ToInventory.AddRange(InventoryRules.ApplyAdd(items, add, characterId, templateId));
                continue;
            }
            var (w, h) = ItemCatalog.SizeOf(ItemCatalog.Templates[templateId]);
            var grid = vault.Select(v =>
            {
                var (vw, vh) = ItemCatalog.Templates.TryGetValue(v.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);
                return new GridItem(v.Id, v.GridX, v.GridY, vw, vh);
            }).ToList();
            if (InventoryGrid.FindFreeSpot(grid, w, h, null, VaultRules.Columns, VaultRules.Rows) is not { } spot)
            {
                plan.NoRoom.Add(templateId);
                continue;
            }
            var stored = new VaultItem
            {
                Id = Guid.NewGuid(), AccountId = accountId, TemplateId = templateId, GridX = spot.X, GridY = spot.Y,
                Quantity = 1, CreatedAt = DateTimeOffset.UtcNow, Durability = DurabilityRules.Full,
            };
            vault.Add(stored);
            plan.ToVault.Add(stored);
        }
        return plan;
    }

    private static async Task EnsureWeaponKitAsync(MuDbContext db, Account account)
    {
        var veteran = await db.Characters.FirstOrDefaultAsync(c => c.Name == "TesteVeterano" && c.AccountId == account.Id);
        if (veteran is null) return;
        var items = await db.Items.Where(i => i.CharacterId == veteran.Id).ToListAsync();
        var vault = await db.VaultItems.Where(v => v.AccountId == account.Id).ToListAsync();
        InventoryRules.PlaceUnplacedItems(items); // o mesmo que o ItemService faz ao ler a mochila, pra grade ficar certa
        var plan = PlanWeaponKit(items, vault, veteran.Id, account.Id);
        db.Items.AddRange(plan.ToInventory);
        db.VaultItems.AddRange(plan.ToVault);
        await db.SaveChangesAsync();
        if (plan.ToInventory.Count + plan.ToVault.Count + plan.NoRoom.Count > 0)
            Console.WriteLine($"[DevelopmentSeed] Kit das armas (#190) no TesteVeterano: {plan.ToInventory.Count} na mochila, {plan.ToVault.Count} no baú"
                              + (plan.NoRoom.Count > 0 ? $", sem espaço: {string.Join(", ", plan.NoRoom)}" : "") + ".");
    }

    private static readonly string[] SeedCharacterNames = [TestCharacterName, "TesteNovato", "TesteVeterano"];

    /// <summary>
    /// Só os personagens de teste do seed (pedido de 2026-12-09; para jogadores é decisão pendente do Diretor): salvo em
    /// Lorencia numa célula que a grade do servidor bloqueia (sobra de testes, a Lorencia nova virou parede ali) volta pro
    /// ponto de nascimento da cidade. Devolve se mudou.
    /// </summary>
    public static bool RelocateIfBlocked(Character character)
    {
        if (character.MapId != 1 || !MapObstacles.IsBlocked(1, character.PositionX, character.PositionY)) return false;
        (character.PositionX, character.PositionY) = MapCatalog.LorenciaSpawn;
        return true;
    }

    private static async Task RelocateBlockedTestCharactersAsync(MuDbContext db)
    {
        var characters = await db.Characters.Where(c => SeedCharacterNames.Contains(c.Name)).ToListAsync();
        var moved = characters.Where(RelocateIfBlocked).Select(c => c.Name).ToList();
        if (moved.Count == 0) return;
        await db.SaveChangesAsync();
        Console.WriteLine($"[DevelopmentSeed] Fora de célula bloqueada de Lorencia: {string.Join(", ", moved)}.");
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
