using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Implementação de <see cref="IItemService"/> — inventário e equipar/desequipar.</summary>
public sealed class ItemService(IDbContextFactory<MuDbContext> dbContextFactory) : IItemService
{
    public async Task<(bool Success, string Message, IReadOnlyList<InventoryItemInfo> Items)> GetInventoryAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var items = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);

        var result = items.Select(i => new InventoryItemInfo(
            i.Id,
            i.TemplateId,
            ItemCatalog.Templates.TryGetValue(i.TemplateId, out var template) ? template.Name : "Item desconhecido",
            i.UpgradeLevel,
            i.IsExcellent,
            i.EquippedSlot.HasValue ? (int)i.EquippedSlot.Value : 0)).ToList();

        return (true, "Inventário carregado.", result);
    }

    public async Task<(bool Success, string Message)> EquipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.");
        }

        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CharacterId == characterId, cancellationToken);
        if (item is null)
        {
            return (false, "Item não encontrado no seu inventário.");
        }

        if (!ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template))
        {
            return (false, "Item com template desconhecido.");
        }

        if (template.Slot == EquipmentSlot.Consumable)
        {
            return (false, "Esse item é consumível — não pode ser equipado.");
        }

        if (character.Level < template.LevelRequirement)
        {
            return (false, $"Requer nível {template.LevelRequirement} para equipar.");
        }

        if (template.RequiredClass is not null && template.RequiredClass.Value != character.Class)
        {
            return (false, $"Esse item é exclusivo da classe {template.RequiredClass.Value}.");
        }

        if (template.RequiredAttribute != AttributeType.None)
        {
            var characterAttributeValue = template.RequiredAttribute switch
            {
                AttributeType.Strength => character.Strength,
                AttributeType.Agility => character.Agility,
                AttributeType.Vitality => character.Vitality,
                AttributeType.Energy => character.Energy,
                _ => int.MaxValue,
            };

            if (characterAttributeValue < template.RequiredAttributeAmount)
            {
                return (false, $"Requer {template.RequiredAttributeAmount} de {template.RequiredAttribute} para equipar.");
            }
        }

        var currentlyInSlot = await db.Items.FirstOrDefaultAsync(
            i => i.CharacterId == characterId && i.EquippedSlot == template.Slot, cancellationToken);

        if (currentlyInSlot is not null)
        {
            currentlyInSlot.EquippedSlot = null;
        }

        item.EquippedSlot = template.Slot;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"{template.Name} equipado.");
    }

    public async Task<(bool Success, string Message)> UnequipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CharacterId == characterId, cancellationToken);
        if (item is null)
        {
            return (false, "Item não encontrado no seu inventário.");
        }

        if (item.EquippedSlot is null)
        {
            return (false, "Esse item já não está equipado.");
        }

        item.EquippedSlot = null;
        await db.SaveChangesAsync(cancellationToken);

        return (true, "Item desequipado.");
    }
}
