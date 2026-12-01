using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Items;

/// <summary>
/// De onde vem o inventário: do servidor (online) ou de uma simulação local com as mesmas regras
/// (offline, F5 direto no Godot). O Game e a janela não precisam saber qual é qual.
/// </summary>
public interface IInventoryBackend
{
    Task<(bool Success, string Message, InventoryData Inventory)> GetAsync();
    Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y);
    Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot);
    Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId);
    Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId);
    Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync();
}

public sealed class OnlineInventoryBackend(ServerConnection connection) : IInventoryBackend
{
    public Task<(bool Success, string Message, InventoryData Inventory)> GetAsync() => connection.SendGetInventoryAsync();
    public Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y) => connection.SendMoveItemAsync(itemId, 0, x, y, 0);
    public Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot) => connection.SendMoveItemAsync(itemId, 1, 0, 0, slot);
    public Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId) => connection.SendDropItemAsync(itemId);
    public Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId) => connection.SendPickUpItemAsync(groundId);
    public Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync() => connection.SendGetGroundItemsAsync();
}

/// <summary>
/// Inventário simulado do modo offline — mesma grade (InventoryGrid, arquivo compartilhado com o
/// servidor), mesmas regras de troca e requisitos do servidor (InventoryRules), com um mini
/// catálogo dos itens iniciais. Itens no chão ficam numa lista local.
/// </summary>
public sealed class OfflineInventory(PlayerStats stats, Func<(int X, int Y)> playerLogicalPosition) : IInventoryBackend
{
    private readonly record struct Template(int Id, string Name, int Slot, int Min, int Max, int Defense, int Level, int Attribute, int AttributeAmount, int W, int H);

    // Espelha ItemCatalog 1-6, 14, 15 e 901 do servidor (decisão #25/#52), com os tamanhos da decisão #63.
    private static readonly Dictionary<int, Template> Catalog = new Template[]
    {
        new(1, "Espada Curta", Slots.Weapon, 12, 18, 0, 1, 0, 0, 1, 3),
        new(2, "Armadura de Couro", Slots.Armor, 0, 0, 10, 1, 0, 0, 2, 3),
        new(3, "Elmo de Couro", Slots.Helm, 0, 0, 5, 1, 0, 0, 2, 2),
        new(4, "Botas de Couro", Slots.Boots, 0, 0, 3, 1, 0, 0, 2, 2),
        new(5, "Luvas de Couro", Slots.Gloves, 0, 0, 3, 1, 0, 0, 2, 2),
        new(6, "Convite do Diabo", Slots.Consumable, 0, 0, 0, 1, 0, 0, 1, 1),
        new(14, "Asas Iniciais", Slots.Wings, 0, 0, 8, 10, 0, 0, 3, 2),
        new(15, "Escudo de Ferro", Slots.Shield, 0, 0, 10, 10, 0, 0, 2, 2),
        new(901, "Lâmina do Recruta", Slots.Weapon, 8, 18, 0, 20, 1, 24, 1, 3),
    }.ToDictionary(t => t.Id);

    private const int GroundPickUpRange = 25;
    private readonly List<InventoryItemData> _items = new();
    private readonly List<GroundItemData> _ground = new();
    private readonly Random _random = new();
    public long Zen { get; set; }

    public void GiveStarterKit()
    {
        foreach (var (id, slot) in new[] { (1, Slots.Weapon), (2, Slots.Armor), (3, Slots.Helm), (4, Slots.Boots), (5, Slots.Gloves) })
            _items.Add(Make(id, slot, -1, -1));
        // Na mochila, pra testar arrastar/equipar e os requisitos em vermelho.
        _items.Add(Make(901, 0, 0, 0));
        _items.Add(Make(15, 0, 1, 0));
        _items.Add(Make(6, 0, 3, 0));
    }

    /// <summary>Drop de monstro no modo offline (chance maior que a do servidor, só pra dar pra testar sem caçar muito).</summary>
    public GroundItemData? RollOfflineDrop(int monsterLevel, int x, int y)
    {
        if (_random.NextDouble() >= 0.35) return null;
        var pool = Catalog.Values.Where(t => t.Level <= monsterLevel + 15).ToArray();
        var t = pool[_random.Next(pool.Length)];
        var drop = new GroundItemData(Guid.NewGuid(), t.Id, t.Name, 0, _random.NextDouble() < 0.1, x + _random.Next(-4, 5), y + _random.Next(-4, 5), t.Slot);
        _ground.Add(drop);
        return drop;
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> GetAsync() => Done(true, "Inventário carregado.");

    public Task<(bool Success, string Message, InventoryData Inventory)> MoveToGridAsync(Guid itemId, int x, int y)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (!InventoryGrid.Fits(Bag(), item.Width, item.Height, x, y, item.ItemId)) return Done(false, "O item não cabe nesse lugar da mochila.");
        _items[index] = item with { EquippedSlot = 0, GridX = x, GridY = y };
        return Done(true, item.IsEquipped ? $"{item.Name} desequipado." : "Item movido.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> EquipAsync(Guid itemId, int slot)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (item.ItemSlot == Slots.Consumable) return Done(false, "Esse item é consumível — não pode ser equipado.");
        if (!Slots.Accepts(slot, item.ItemSlot)) return Done(false, "Esse item não vai nesse espaço de equipamento.");
        if (stats.Level < item.LevelRequirement) return Done(false, $"Requer nível {item.LevelRequirement} para equipar.");
        if (item.RequiredAttribute == 1 && stats.Strength < item.RequiredAttributeAmount) return Done(false, $"Requer {item.RequiredAttributeAmount} de Força para equipar.");
        if (item.EquippedSlot == slot) return Done(true, $"{item.Name} já está equipado.");

        var occupantIndex = _items.FindIndex(i => i.EquippedSlot == slot && i.ItemId != itemId);
        if (occupantIndex >= 0)
        {
            var occupant = _items[occupantIndex];
            if (item.IsEquipped)
            {
                if (!Slots.Accepts(item.EquippedSlot, occupant.ItemSlot)) return Done(false, "Desequipe a peça atual antes.");
                _items[occupantIndex] = occupant with { EquippedSlot = item.EquippedSlot };
            }
            else
            {
                var bag = Bag().Where(g => g.Id != itemId).ToList();
                (int X, int Y)? spot = InventoryGrid.Fits(bag, occupant.Width, occupant.Height, item.GridX, item.GridY)
                    ? (item.GridX, item.GridY)
                    : InventoryGrid.FindFreeSpot(bag, occupant.Width, occupant.Height);
                if (spot is not { } s) return Done(false, "Sem espaço na mochila pra guardar a peça que você está trocando.");
                _items[occupantIndex] = occupant with { EquippedSlot = 0, GridX = s.X, GridY = s.Y };
            }
        }

        _items[index] = item with { EquippedSlot = slot, GridX = -1, GridY = -1 };
        return Done(true, $"{item.Name} equipado.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> DropAsync(Guid itemId)
    {
        var index = _items.FindIndex(i => i.ItemId == itemId);
        if (index < 0) return Done(false, "Item não encontrado.");
        var item = _items[index];
        if (item.IsEquipped) return Done(false, "Desequipe o item antes de largar no chão.");
        var (px, py) = playerLogicalPosition();
        _ground.Add(new GroundItemData(Guid.NewGuid(), item.TemplateId, item.Name, item.UpgradeLevel, item.IsExcellent, px + _random.Next(-3, 4), py + _random.Next(-3, 4), item.ItemSlot));
        _items.RemoveAt(index);
        return Done(true, $"{item.Name} largado no chão.");
    }

    public Task<(bool Success, string Message, InventoryData Inventory)> PickUpAsync(Guid groundId)
    {
        var index = _ground.FindIndex(g => g.GroundId == groundId);
        if (index < 0) return Done(false, "Esse item não está mais no chão.");
        var ground = _ground[index];
        var (px, py) = playerLogicalPosition();
        if ((ground.X - px) * (ground.X - px) + (ground.Y - py) * (ground.Y - py) > GroundPickUpRange * GroundPickUpRange)
            return Done(false, "Chegue mais perto do item pra pegar.");
        var template = Catalog[ground.TemplateId];
        if (InventoryGrid.FindFreeSpot(Bag(), template.W, template.H) is not { } spot) return Done(false, "Inventário cheio — não cabe esse item.");
        _ground.RemoveAt(index);
        _items.Add(Make(ground.TemplateId, 0, spot.X, spot.Y) with { IsExcellent = ground.IsExcellent });
        return Done(true, $"Você pegou {template.Name}{(ground.IsExcellent ? " (Excelente)" : "")}.");
    }

    public Task<(bool Success, string Message, List<GroundItemData> Items)> GroundItemsAsync() =>
        Task.FromResult((true, "OK", _ground.ToList()));

    private List<GridItem> Bag() => _items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height)).ToList();

    private Task<(bool, string, InventoryData)> Done(bool success, string message) =>
        Task.FromResult((success, message, new InventoryData(Zen, _items.ToList())));

    private static InventoryItemData Make(int templateId, int equippedSlot, int x, int y)
    {
        var t = Catalog[templateId];
        return new InventoryItemData(Guid.NewGuid(), t.Id, t.Name, 0, false, equippedSlot, x, y, t.W, t.H, t.Slot,
            t.Min, t.Max, t.Defense, t.Level, t.Attribute, t.AttributeAmount);
    }
}
