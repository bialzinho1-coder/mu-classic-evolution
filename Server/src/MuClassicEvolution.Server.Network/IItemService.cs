namespace MuClassicEvolution.Server.Network;

public interface IItemService
{
    Task<(bool Success, string Message, IReadOnlyList<InventoryItemInfo> Items)> GetInventoryAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> EquipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> UnequipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);
}
