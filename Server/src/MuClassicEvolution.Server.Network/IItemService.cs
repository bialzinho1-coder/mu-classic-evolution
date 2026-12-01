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

    /// <summary>Decisão #71 — combina na máquina do Caos (perto do Chaos Goblin) os itens da mochila pedidos.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> ChaosMixAsync(Guid characterId, int npcId, IReadOnlyList<Guid> itemIds, CancellationToken cancellationToken);

    /// <summary>Decisão #82 — Treinador: criar o corvo/cavalo a partir do espírito ou curar os pets.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> TrainerAsync(Guid characterId, int npcId, byte action, CancellationToken cancellationToken);

    /// <summary>Decisão #89: consertar um item (ou todos os equipados) no NPC ou na mochila.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> RepairAsync(Guid characterId, int npcId, Guid itemId, CancellationToken cancellationToken);

    /// <summary>Decisão #87: aceitar ou entregar a missão de classe na Sebina/no Marlon.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> QuestAsync(Guid characterId, int npcId, byte action, CancellationToken cancellationToken);

    Task<(bool Success, string Message, IReadOnlyList<GroundItemInfo> Items)> GetGroundItemsAsync(Guid characterId, CancellationToken cancellationToken);
}
