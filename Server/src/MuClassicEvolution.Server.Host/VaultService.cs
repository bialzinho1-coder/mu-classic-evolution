using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Baú da conta (decisão #69, Era 5b). Só abre perto do Guardião do Baú; os itens são da conta
/// (todos os personagens dela veem os mesmos), numa grade 8×15. Guardar é de graça; retirar item
/// cobra <see cref="VaultRules.WithdrawFee"/>; Zen vai e volta sem taxa, até <see cref="VaultRules.MaxZen"/>.
/// Toda resposta leva o inventário do personagem e o baú inteiros.
/// </summary>
public sealed class VaultService(IDbContextFactory<MuDbContext> dbContextFactory, VaultLockRegistry? locks = null, TradeService? trades = null) : IVaultService
{
    private const int AutoPlace = -1;
    private readonly VaultLockRegistry _locks = locks ?? new VaultLockRegistry();

    private sealed record Context(MuDbContext Db, Character Character, Account Account, List<Item> Items, List<VaultItem> Vault, NpcTemplate? Npc, byte LockState)
    {
        public InventorySnapshot Inventory => ItemService.Snapshot(Character, Items);
        public VaultSnapshot VaultView => new(Account.VaultZen, Vault.Select(ToInfo).ToList(), LockState);
        public bool IsLocked => LockState == VaultRules.Locked;
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> OpenAsync(
        Guid characterId, int npcId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await RunAsync(db, characterId, npcId, ctx => Task.FromResult((true, $"{ctx.Npc!.Value.Name}: baú da conta aberto.")), cancellationToken);
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> DepositAsync(
        Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await RunAsync(db, characterId, npcId, async ctx =>
        {
            var item = ctx.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null) return (false, "Item não encontrado na sua mochila.");
            if (item.EquippedSlot is not null) return (false, "Desequipe o item antes de guardar.");
            if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock); // decisão #110

            // Decisão #110: o que empilha completa as pilhas iguais que já estão no baú; o resto vai pro lugar escolhido.
            var max = ConsumableCatalog.MaxStackOf(item.TemplateId);
            if (max > 1)
            {
                foreach (var stack in ctx.Vault.Where(v => v.TemplateId == item.TemplateId && v.UpgradeLevel == item.UpgradeLevel
                                                           && v.IsExcellent == item.IsExcellent && v.Quantity < max))
                {
                    var add = Math.Min(max - stack.Quantity, item.Quantity);
                    (stack.Quantity, item.Quantity) = (stack.Quantity + add, item.Quantity - add);
                    if (item.Quantity == 0) break;
                }
                if (item.Quantity == 0)
                {
                    ctx.Db.Items.Remove(item);
                    ctx.Items.Remove(item);
                    await ctx.Db.SaveChangesAsync(cancellationToken);
                    return (true, $"{InventoryRules.NameOf(item.TemplateId)} juntado às pilhas do baú.");
                }
            }
            var (w, h) = InventoryRules.SizeOf(item);
            if (Place(ctx.Vault, w, h, x, y, null) is not { } spot) return (false, "Não cabe nesse lugar do baú.");

            var stored = new VaultItem
            {
                Id = item.Id, AccountId = ctx.Account.Id, TemplateId = item.TemplateId, UpgradeLevel = item.UpgradeLevel,
                IsExcellent = item.IsExcellent, GridX = spot.X, GridY = spot.Y, Quantity = item.Quantity, CreatedAt = item.CreatedAt,
                Options = item.Options, Durability = item.Durability, // decisão #90
            };
            ctx.Db.Items.Remove(item);
            ctx.Items.Remove(item);
            ctx.Db.VaultItems.Add(stored);
            ctx.Vault.Add(stored);
            await ctx.Db.SaveChangesAsync(cancellationToken);
            return (true, $"{Label(stored.TemplateId, stored.Quantity)} guardado no baú.");
        }, cancellationToken);
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> WithdrawAsync(
        Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await RunAsync(db, characterId, npcId, async ctx =>
        {
            if (ctx.IsLocked) return (false, VaultRules.LockedMessage); // decisão #110
            var stored = ctx.Vault.FirstOrDefault(v => v.Id == itemId);
            if (stored is null) return (false, "Esse item não está no baú.");
            var (w, h) = SizeOf(stored.TemplateId);
            var bag = InventoryRules.BagItems(ctx.Items);

            // Decisão #110: sem lugar escolhido, o que empilha completa as pilhas iguais da mochila primeiro.
            var max = ConsumableCatalog.MaxStackOf(stored.TemplateId);
            if (x == AutoPlace && max > 1)
            {
                var room = ctx.Items.Where(i => i.EquippedSlot is null && i.GridX is not null && i.TemplateId == stored.TemplateId
                                                && i.UpgradeLevel == stored.UpgradeLevel && i.IsExcellent == stored.IsExcellent && i.Quantity < max).ToList();
                if (room.Sum(i => max - i.Quantity) >= stored.Quantity)
                {
                    var stackFee = VaultRules.WithdrawFee(ctx.Character.Level);
                    if (ctx.Character.Zen < stackFee) return (false, $"Retirar custa {stackFee:N0} Zen e você não tem.");
                    ctx.Character.Zen -= stackFee;
                    var left = stored.Quantity;
                    foreach (var stack in room)
                    {
                        var add = Math.Min(max - stack.Quantity, left);
                        (stack.Quantity, left) = (stack.Quantity + add, left - add);
                        if (left == 0) break;
                    }
                    ctx.Db.VaultItems.Remove(stored);
                    ctx.Vault.Remove(stored);
                    await ctx.Db.SaveChangesAsync(cancellationToken);
                    return (true, $"{Label(stored.TemplateId, stored.Quantity)} juntado às pilhas da mochila (taxa {stackFee:N0} Zen).");
                }
            }
            (int X, int Y)? spot = x == AutoPlace
                ? InventoryGrid.FindFreeSpot(bag, w, h)
                : InventoryGrid.Fits(bag, w, h, x, y) ? (x, y) : null;
            if (spot is not { } s) return (false, x == AutoPlace ? "Sem espaço na mochila." : "Não cabe nesse lugar da mochila.");
            var fee = VaultRules.WithdrawFee(ctx.Character.Level);
            if (ctx.Character.Zen < fee) return (false, $"Retirar custa {fee:N0} Zen e você não tem.");

            ctx.Character.Zen -= fee;
            var item = new Item
            {
                Id = stored.Id, CharacterId = ctx.Character.Id, TemplateId = stored.TemplateId, UpgradeLevel = stored.UpgradeLevel,
                IsExcellent = stored.IsExcellent, GridX = s.X, GridY = s.Y, Quantity = stored.Quantity, CreatedAt = stored.CreatedAt,
                Options = stored.Options, Durability = stored.Durability, // decisão #90
            };
            ctx.Db.VaultItems.Remove(stored);
            ctx.Vault.Remove(stored);
            ctx.Db.Items.Add(item);
            ctx.Items.Add(item);
            await ctx.Db.SaveChangesAsync(cancellationToken);
            return (true, $"{Label(item.TemplateId, item.Quantity)} retirado do baú (taxa {fee:N0} Zen).");
        }, cancellationToken);
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> MoveAsync(
        Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await RunAsync(db, characterId, npcId, async ctx =>
        {
            if (ctx.IsLocked) return (false, VaultRules.LockedMessage); // decisão #110
            var stored = ctx.Vault.FirstOrDefault(v => v.Id == itemId);
            if (stored is null) return (false, "Esse item não está no baú.");
            var (w, h) = SizeOf(stored.TemplateId);
            if (Place(ctx.Vault, w, h, x, y, stored.Id) is not { } spot) return (false, "Não cabe nesse lugar do baú.");
            (stored.GridX, stored.GridY) = spot;
            await ctx.Db.SaveChangesAsync(cancellationToken);
            return (true, "Item movido no baú.");
        }, cancellationToken);
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> TransferZenAsync(
        Guid characterId, int npcId, long amount, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await RunAsync(db, characterId, npcId, async ctx =>
        {
            if (amount < 0 && ctx.IsLocked) return (false, VaultRules.LockedMessage); // decisão #110: guardar pode, tirar não
            var (moved, error) = VaultRules.ZenTransfer(amount, ctx.Character.Zen, ctx.Account.VaultZen);
            if (error is not null) return (false, error);
            ctx.Character.Zen -= moved;
            ctx.Account.VaultZen += moved;
            await ctx.Db.SaveChangesAsync(cancellationToken);
            return (true, moved > 0 ? $"Guardou {moved:N0} Zen no baú." : $"Retirou {-moved:N0} Zen do baú.");
        }, cancellationToken);
    }

    /// <summary>Decisão #110: pôr senha, destrancar, trancar, tirar a senha.</summary>
    public async Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> LockAsync(
        Guid characterId, int npcId, byte action, string pin, string accountPassword, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var result = await RunAsync(db, characterId, npcId, async ctx =>
        {
            var account = ctx.Account;
            switch (action)
            {
                case VaultLockRequestMessage.SetPin:
                    if (account.VaultPinHash is not null) return (false, "O baú já tem senha — tire a senha antes de pôr outra.");
                    if (VaultRules.PinProblem(pin) is { } pinProblem) return (false, pinProblem);
                    if (!PasswordHasher.Verify(accountPassword, account.PasswordHash)) return (false, "Senha da conta errada.");
                    account.VaultPinHash = PasswordHasher.Hash(pin);
                    await ctx.Db.SaveChangesAsync(cancellationToken);
                    _locks.Unlock(account.Id); // quem acabou de pôr a senha continua com o baú aberto
                    return (true, "Senha do baú definida. Ele vai começar trancado da próxima vez que você entrar no jogo.");
                case VaultLockRequestMessage.Unlock:
                    if (account.VaultPinHash is null) return (false, "O baú não tem senha.");
                    if (!PasswordHasher.Verify(pin, account.VaultPinHash)) return (false, "Senha do baú errada.");
                    _locks.Unlock(account.Id);
                    return (true, "Baú destrancado.");
                case VaultLockRequestMessage.Lock:
                    if (account.VaultPinHash is null) return (false, "Ponha uma senha antes de trancar o baú.");
                    _locks.Lock(account.Id);
                    return (true, "Baú trancado.");
                case VaultLockRequestMessage.RemovePin:
                    if (account.VaultPinHash is null) return (false, "O baú não tem senha.");
                    if (!PasswordHasher.Verify(accountPassword, account.PasswordHash)) return (false, "Senha da conta errada.");
                    account.VaultPinHash = null;
                    await ctx.Db.SaveChangesAsync(cancellationToken);
                    _locks.Lock(account.Id);
                    return (true, "Senha do baú removida.");
                default:
                    return (false, "Ação desconhecida.");
            }
        }, cancellationToken);
        // O estado pode ter mudado dentro da ação: manda o atual.
        return result.Item1 ? (result.Item1, result.Item2, result.Item3, result.Item4 with { LockState = await StateAsync(db, characterId, cancellationToken) }) : result;
    }

    private async Task<byte> StateAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var accountId = await db.Characters.Where(c => c.Id == characterId).Select(c => c.AccountId).FirstAsync(cancellationToken);
        var hash = await db.Accounts.Where(a => a.Id == accountId).Select(a => a.VaultPinHash).FirstAsync(cancellationToken);
        return hash is null ? VaultRules.NoPin : _locks.IsUnlocked(accountId) ? VaultRules.Unlocked : VaultRules.Locked;
    }

    /// <summary>Carrega personagem, conta, mochila e baú; confere o NPC e a distância; roda a ação.</summary>
    private async Task<(bool, string, InventorySnapshot, VaultSnapshot)> RunAsync(
        MuDbContext db, Guid characterId, int npcId, Func<Context, Task<(bool Success, string Message)>> action, CancellationToken cancellationToken)
    {
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty, VaultSnapshot.Empty);
        var account = await db.Accounts.FirstAsync(a => a.Id == character.AccountId, cancellationToken);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var vault = await db.VaultItems.Where(v => v.AccountId == account.Id).ToListAsync(cancellationToken);
        var lockState = account.VaultPinHash is null ? VaultRules.NoPin : _locks.IsUnlocked(account.Id) ? VaultRules.Unlocked : VaultRules.Locked; // #110
        var ctx = new Context(db, character, account, items, vault, null, lockState);

        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.Vault)
            return (false, "Esse NPC não guarda itens.", ctx.Inventory, VaultSnapshot.Empty);
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {npc.Name}.", ctx.Inventory, VaultSnapshot.Empty);

        ctx = ctx with { Npc = npc };
        var (success, message) = await action(ctx);
        return (success, message, ctx.Inventory, ctx.VaultView);
    }

    /// <summary>Lugar no baú: o pedido (se couber) ou, com x = -1, o primeiro livre.</summary>
    private static (int X, int Y)? Place(List<VaultItem> vault, int w, int h, int x, int y, Guid? ignoreId)
    {
        var grid = vault.Select(v =>
        {
            var (vw, vh) = SizeOf(v.TemplateId);
            return new GridItem(v.Id, v.GridX, v.GridY, vw, vh);
        }).ToList();
        if (x == AutoPlace) return InventoryGrid.FindFreeSpot(grid, w, h, ignoreId, VaultRules.Columns, VaultRules.Rows);
        return InventoryGrid.Fits(grid, w, h, x, y, ignoreId, VaultRules.Columns, VaultRules.Rows) ? (x, y) : null;
    }

    private static (int W, int H) SizeOf(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);

    private static string Label(int templateId, int quantity) =>
        InventoryRules.NameOf(templateId) + (quantity > 1 ? $" ×{quantity}" : "");

    /// <summary>Mesmo formato dos itens da mochila; GridX/GridY são as do baú.</summary>
    public static InventoryItemInfo ToInfo(VaultItem v) => ItemService.ToInfo(new Item
    {
        Id = v.Id, TemplateId = v.TemplateId, UpgradeLevel = v.UpgradeLevel, IsExcellent = v.IsExcellent,
        GridX = v.GridX, GridY = v.GridY, Quantity = v.Quantity, Options = v.Options, Durability = v.Durability,
    });
}
