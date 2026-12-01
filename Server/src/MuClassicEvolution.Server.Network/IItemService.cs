namespace MuClassicEvolution.Server.Network;

public interface IItemService
{
    Task<(bool Success, string Message, InventorySnapshot Inventory)> GetInventoryAsync(Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> EquipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> UnequipItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);

    /// <summary>Decisão #63 — <paramref name="target"/> é <see cref="MoveItemRequestMessage.TargetGrid"/> (usa x/y) ou <see cref="MoveItemRequestMessage.TargetEquipment"/> (usa o espaço).</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> MoveItemAsync(
        Guid characterId, Guid itemId, byte target, int x, int y, int equipmentSlot, CancellationToken cancellationToken);

    Task<(bool Success, string Message, InventorySnapshot Inventory)> DropItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, InventorySnapshot Inventory)> PickUpItemAsync(Guid characterId, Guid groundId, CancellationToken cancellationToken);

    /// <summary>Decisão #70 — usa a joia (Bênção/Alma) no equipamento alvo; os dois na mochila.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> ApplyJewelAsync(Guid characterId, Guid jewelId, Guid targetId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, IReadOnlyList<GroundItemInfo> Items)> GetGroundItemsAsync(Guid characterId, CancellationToken cancellationToken);
}
