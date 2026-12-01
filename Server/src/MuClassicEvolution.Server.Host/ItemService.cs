using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IItemService"/> — mochila 8×8 com posição e tamanho por item,
/// equipar/desequipar (com troca quando o espaço está ocupado), largar no chão e pegar do chão
/// (decisão #63, Era 2). O servidor é a autoridade: o cliente só pede, e toda regra de espaço,
/// requisito e distância é conferida aqui.
/// </summary>
public sealed class ItemService(IDbContextFactory<MuDbContext> dbContextFactory, GroundItemRegistry groundItems) : IItemService
{
    private readonly Random _random = new();

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> GetInventoryAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (InventoryRules.PlaceUnplacedItems(items)) await db.SaveChangesAsync(cancellationToken);
        return (true, "Inventário carregado.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> MoveItemAsync(
        Guid characterId, Guid itemId, byte target, int x, int y, int equipmentSlot, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (success, message) = target switch
        {
            MoveItemRequestMessage.TargetGrid => InventoryRules.MoveToGrid(items, itemId, x, y),
            MoveItemRequestMessage.TargetEquipment => Enum.IsDefined(typeof(EquipmentSlot), equipmentSlot) && equipmentSlot != (int)EquipmentSlot.Consumable
                ? InventoryRules.Equip(character, items, itemId, (EquipmentSlot)equipmentSlot)
                : (false, "Espaço de equipamento inválido."),
            _ => (false, "Destino inválido."),
        };

        if (success) await db.SaveChangesAsync(cancellationToken);
        return (success, message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message)> EquipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.");

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null || !ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template))
            return (false, "Item não encontrado no seu inventário.");

        var (success, message) = InventoryRules.Equip(character, items, itemId, InventoryRules.DefaultSlotFor(template, items));
        if (success) await db.SaveChangesAsync(cancellationToken);
        return (success, message);
    }

    public async Task<(bool Success, string Message)> UnequipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");
        if (item.EquippedSlot is null) return (false, "Esse item já não está equipado.");

        var (w, h) = InventoryRules.SizeOf(item);
        if (InventoryGrid.FindFreeSpot(InventoryRules.BagItems(items), w, h) is not { } spot)
            return (false, "Inventário cheio — libere espaço antes de desequipar.");

        (item.EquippedSlot, item.GridX, item.GridY) = (null, spot.X, spot.Y);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "Item desequipado.");
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> DropItemAsync(
        Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.", Snapshot(character, items));
        if (item.EquippedSlot is not null) return (false, "Desequipe o item antes de largar no chão.", Snapshot(character, items));

        groundItems.Drop(character.MapId, character.PositionX + _random.Next(-3, 4), character.PositionY + _random.Next(-3, 4),
            item.TemplateId, item.UpgradeLevel, item.IsExcellent, quantity: item.Quantity);
        db.Items.Remove(item);
        items.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"{InventoryRules.NameOf(item.TemplateId)} largado no chão.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> PickUpItemAsync(
        Guid characterId, Guid groundId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (taken, message, ground) = groundItems.TryTake(groundId, characterId, character.MapId, character.PositionX, character.PositionY);
        if (!taken || ground is null) return (false, message, Snapshot(character, items));

        var template = ItemCatalog.Templates[ground.TemplateId];
        // Decisão #68: poção pega do chão completa pilhas que já existem na mochila.
        if (InventoryRules.PlanAdd(items, ground.TemplateId, ground.Quantity, ground.UpgradeLevel, ground.IsExcellent) is not { } plan)
        {
            groundItems.Restore(ground);
            return (false, "Inventário cheio — não cabe esse item.", Snapshot(character, items));
        }

        foreach (var created in InventoryRules.ApplyAdd(items, plan, characterId, ground.TemplateId, ground.UpgradeLevel, ground.IsExcellent))
            db.Items.Add(created);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"Você pegou {template.Name}{(ground.Quantity > 1 ? $" ×{ground.Quantity}" : "")}{(ground.IsExcellent ? " (Excelente)" : "")}.", Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> ApplyJewelAsync(
        Guid characterId, Guid jewelId, Guid targetId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        var (success, message, _, consumed) = InventoryRules.ApplyJewel(items, jewelId, targetId, _random);
        if (success)
        {
            if (consumed is not null) db.Items.Remove(consumed);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (success, message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> ChaosMixAsync(
        Guid characterId, int npcId, IReadOnlyList<Guid> itemIds, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (!ShopCatalog.Npcs.TryGetValue(npcId, out var npc) || npc.Kind != NpcKind.ChaosMachine)
            return (false, "Esse NPC não tem máquina do Caos.", Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {npc.Name}.", Snapshot(character, items));

        var result = InventoryRules.ChaosMix(character, items, itemIds, _random);
        if (result.Success)
        {
            db.Items.RemoveRange(result.Removed);
            db.Items.AddRange(result.Created);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (result.Success, result.Message, Snapshot(character, items));
    }

    public async Task<(bool Success, string Message, IReadOnlyList<GroundItemInfo> Items)> GetGroundItemsAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", Array.Empty<GroundItemInfo>());

        var list = groundItems.ListMap(character.MapId)
            .Where(g => ItemCatalog.Templates.ContainsKey(g.TemplateId))
            .Select(g => new GroundItemInfo(g.GroundId, g.TemplateId, ItemCatalog.Templates[g.TemplateId].Name, g.UpgradeLevel, g.IsExcellent,
                g.X, g.Y, (int)ItemCatalog.Templates[g.TemplateId].Slot, g.Quantity))
            .ToList();
        return (true, "OK", list);
    }

    private static readonly Random PetRandom = new();

    /// <summary>Decisão #82 — Treinador (perto dele): criar o corvo/cavalo ou curar os pets.</summary>
    public async Task<(bool Success, string Message, InventorySnapshot Inventory)> TrainerAsync(Guid characterId, int npcId, byte action, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", InventorySnapshot.Empty);
        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        if (npcId != PetRules.TrainerNpcId || !ShopCatalog.Npcs.TryGetValue(npcId, out var npc))
            return (false, "Só o Treinador cuida dos pets.", Snapshot(character, items));
        if (!ShopCatalog.IsNear(npc, character.MapId, character.PositionX, character.PositionY))
            return (false, $"Chegue mais perto do {npc.Name}.", Snapshot(character, items));

        if (action == TrainerRequestMessage.Heal)
        {
            var (healed, message) = InventoryRules.HealPets(character, items);
            if (healed) await db.SaveChangesAsync(cancellationToken);
            return (healed, message, Snapshot(character, items));
        }

        var recipe = action switch
        {
            TrainerRequestMessage.CraftRaven => PetRules.RavenRecipe,
            TrainerRequestMessage.CraftHorse => PetRules.HorseRecipe,
            _ => (PetRules.PetRecipe?)null,
        };
        if (recipe is not { } r) return (false, "Ação do Treinador inválida.", Snapshot(character, items));
        PetRules.PetRecipe chosen = r;
        InventoryRules.PetCraftResult result;
        lock (PetRandom) result = InventoryRules.CraftPet(character, items, chosen, PetRandom);
        if (result.Removed.Count > 0 || result.Created is not null)
        {
            db.Items.RemoveRange(result.Removed);
            if (result.Created is { } created) db.Items.Add(created);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (result.Success, result.Message, Snapshot(character, items));
    }

    public static InventorySnapshot Snapshot(Character character, IEnumerable<Item> items) => new(
        character.Zen,
        items.Where(i => i.EquippedSlot is not null || (i.GridX is not null && i.GridY is not null)).Select(ToInfo).ToList());

    public static InventoryItemInfo ToInfo(Item i)
    {
        if (!ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t))
            return new InventoryItemInfo(i.Id, i.TemplateId, "Item desconhecido", i.UpgradeLevel, i.IsExcellent, (int?)i.EquippedSlot ?? 0, i.GridX ?? -1, i.GridY ?? -1);

        var (w, h) = ItemCatalog.SizeOf(t);
        var hasDamage = t.MaxDamage > 0;
        return new InventoryItemInfo(
            i.Id, i.TemplateId, t.Name, i.UpgradeLevel, i.IsExcellent, (int?)i.EquippedSlot ?? 0,
            i.GridX ?? -1, i.GridY ?? -1, w, h, (int)t.Slot,
            hasDamage ? t.MinDamage + i.UpgradeLevel * ItemCatalog.DamageBonusPerUpgrade : 0,
            hasDamage ? t.MaxDamage + i.UpgradeLevel * ItemCatalog.DamageBonusPerUpgrade : 0,
            t.BaseDefense > 0 ? ItemCatalog.EffectiveDefense(t, i.UpgradeLevel) : 0,
            t.LevelRequirement, (int)t.RequiredAttribute, t.RequiredAttributeAmount, Math.Max(1, i.Quantity),
            i.PetLevel, i.PetExperience, i.PetLife);
    }
}
