namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Item na mochila/equipado — espelha Server/src/.../Persistence/Item.cs sem expor EF Core na Network.
/// Campos depois de <see cref="EquippedSlot"/> chegaram na decisão #63 (Era 2): posição e tamanho
/// na grade 8×8 e os dados que o cliente precisa pra dica do item (dano, defesa, requisitos).
/// </summary>
public readonly record struct InventoryItemInfo(
    Guid ItemId, int TemplateId, string TemplateName, int UpgradeLevel, bool IsExcellent, int EquippedSlot,
    int GridX = -1, int GridY = -1, int Width = 1, int Height = 1, int ItemSlot = 0,
    int MinDamage = 0, int MaxDamage = 0, int Defense = 0, int LevelRequirement = 0,
    int RequiredAttribute = 0, int RequiredAttributeAmount = 0, int Quantity = 1,
    int PetLevel = 0, long PetExperience = 0, int PetLife = 0, // decisão #82: pets do Dark Lord
    int Durability = 0, int MaxDurability = 0, // decisão #89
    int Options = 0); // decisão #90: Excelentes, Sorte e Joia da Vida (ItemOptions)

/// <summary>Mochila + equipamento + Zen do personagem — resposta de toda ação de inventário.</summary>
public readonly record struct InventorySnapshot(long Zen, IReadOnlyList<InventoryItemInfo> Items)
{
    public static readonly InventorySnapshot Empty = new(0, Array.Empty<InventoryItemInfo>());
}

/// <summary>Item caído no chão (decisão #63). X/Y em unidades lógicas do mapa.</summary>
public readonly record struct GroundItemInfo(
    Guid GroundId, int TemplateId, string Name, int UpgradeLevel, bool IsExcellent, int X, int Y, int ItemSlot, int Quantity = 1);

public static class GetInventoryRequestMessage
{
    public static byte[] Write() => Array.Empty<byte>();
}

/// <summary>Resposta de GetInventory (1051), MoveItem (1125), DropItem (1127) e PickUpItem (1129).</summary>
public static class GetInventoryResponseMessage
{
    public static byte[] Write(bool success, string message, InventorySnapshot inventory)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(inventory.Zen);
        writer.Write(inventory.Items.Count);
        foreach (var item in inventory.Items)
        {
            writer.Write(item.ItemId.ToByteArray());
            writer.Write(item.TemplateId);
            writer.Write(item.TemplateName);
            writer.Write(item.UpgradeLevel);
            writer.Write(item.IsExcellent);
            writer.Write(item.EquippedSlot);
            writer.Write(item.GridX);
            writer.Write(item.GridY);
            writer.Write(item.Width);
            writer.Write(item.Height);
            writer.Write(item.ItemSlot);
            writer.Write(item.MinDamage);
            writer.Write(item.MaxDamage);
            writer.Write(item.Defense);
            writer.Write(item.LevelRequirement);
            writer.Write(item.RequiredAttribute);
            writer.Write(item.RequiredAttributeAmount);
            writer.Write(item.Quantity);
        }

        // Decisão #82: dados dos pets (nível, experiência, vida) num bloco no fim — índice do item + valores.
        var pets = inventory.Items.Select((item, index) => (item, index)).Where(x => x.item.PetLevel > 0).ToList();
        writer.Write(pets.Count);
        foreach (var (item, index) in pets)
        {
            writer.Write(index);
            writer.Write(item.PetLevel);
            writer.Write(item.PetExperience);
            writer.Write(item.PetLife);
        }

        // Decisão #89: durabilidade (atual e máxima) dos itens que gastam, noutro bloco no fim.
        var worn = inventory.Items.Select((item, index) => (item, index)).Where(x => x.item.MaxDurability > 0).ToList();
        writer.Write(worn.Count);
        foreach (var (item, index) in worn)
        {
            writer.Write(index);
            writer.Write(item.Durability);
            writer.Write(item.MaxDurability);
        }

        // Decisão #90: opções dos itens (Excelentes, Sorte, Joia da Vida).
        var withOptions = inventory.Items.Select((item, index) => (item, index)).Where(x => x.item.Options != 0).ToList();
        writer.Write(withOptions.Count);
        foreach (var (item, index) in withOptions)
        {
            writer.Write(index);
            writer.Write(item.Options);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, InventorySnapshot Inventory) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var zen = reader.ReadInt64();
        var count = reader.ReadInt32();
        var items = new List<InventoryItemInfo>(count);
        for (var i = 0; i < count; i++)
        {
            items.Add(new InventoryItemInfo(
                new Guid(reader.ReadBytes(16)), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadInt32(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
                reader.ReadInt32()));
        }
        if (stream.Position < stream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { PetLevel = reader.ReadInt32(), PetExperience = reader.ReadInt64(), PetLife = reader.ReadInt32() };
            }
        if (stream.Position < stream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { Durability = reader.ReadInt32(), MaxDurability = reader.ReadInt32() };
            }
        if (stream.Position < stream.Length)
            for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            {
                var index = reader.ReadInt32();
                items[index] = items[index] with { Options = reader.ReadInt32() };
            }

        return (success, message, new InventorySnapshot(zen, items));
    }
}

/// <summary>Mover item (1124): pra uma célula da mochila ou pra um espaço de equipamento.</summary>
public static class MoveItemRequestMessage
{
    public const byte TargetGrid = 0;
    public const byte TargetEquipment = 1;

    public static byte[] Write(Guid itemId, byte target, int x, int y, int equipmentSlot)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(itemId.ToByteArray());
        writer.Write(target);
        writer.Write(x);
        writer.Write(y);
        writer.Write(equipmentSlot);
        return stream.ToArray();
    }

    public static (Guid ItemId, byte Target, int X, int Y, int EquipmentSlot) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (new Guid(reader.ReadBytes(16)), reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    }
}

/// <summary>Resposta de GetGroundItems (1131): itens no chão do mapa do personagem.</summary>
public static class GroundItemsResponseMessage
{
    public static byte[] Write(bool success, string message, IReadOnlyList<GroundItemInfo> items)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(items.Count);
        foreach (var item in items)
        {
            writer.Write(item.GroundId.ToByteArray());
            writer.Write(item.TemplateId);
            writer.Write(item.Name);
            writer.Write(item.UpgradeLevel);
            writer.Write(item.IsExcellent);
            writer.Write(item.X);
            writer.Write(item.Y);
            writer.Write(item.ItemSlot);
            writer.Write(item.Quantity);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, List<GroundItemInfo> Items) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var count = reader.ReadInt32();
        var items = new List<GroundItemInfo>(count);
        for (var i = 0; i < count; i++)
        {
            items.Add(new GroundItemInfo(new Guid(reader.ReadBytes(16)), reader.ReadInt32(), reader.ReadString(), reader.ReadInt32(),
                reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
        }

        return (success, message, items);
    }
}

/// <summary>Item à venda num NPC (decisão #68): os dados de dica (mesmo formato do inventário) + preço por unidade.</summary>
public readonly record struct ShopItemInfo(InventoryItemInfo Item, long Price);

public static class ShopResponseMessage
{
    public static byte[] Write(bool success, string message, int npcId, IReadOnlyList<ShopItemInfo> items)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(npcId);
        writer.Write(items.Count);
        foreach (var s in items)
        {
            var i = s.Item;
            writer.Write(i.TemplateId); writer.Write(i.TemplateName); writer.Write(i.Width); writer.Write(i.Height); writer.Write(i.ItemSlot);
            writer.Write(i.MinDamage); writer.Write(i.MaxDamage); writer.Write(i.Defense); writer.Write(i.LevelRequirement);
            writer.Write(i.RequiredAttribute); writer.Write(i.RequiredAttributeAmount); writer.Write(s.Price);
        }
        return stream.ToArray();
    }

    public static (bool Success, string Message, int NpcId, List<ShopItemInfo> Items) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var npcId = reader.ReadInt32();
        var items = new List<ShopItemInfo>();
        for (int k = 0, n = reader.ReadInt32(); k < n; k++)
        {
            var templateId = reader.ReadInt32();
            var name = reader.ReadString();
            var (w, h, slot) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            var (min, max, def, level) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            var (attr, attrAmount, price) = (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt64());
            items.Add(new ShopItemInfo(new InventoryItemInfo(Guid.Empty, templateId, name, 0, false, 0, -1, -1, w, h, slot, min, max, def, level, attr, attrAmount), price));
        }
        return (success, message, npcId, items);
    }
}

/// <summary>Pedidos de loja (decisão #68): ver estoque (1134), comprar (1136), vender (1138).</summary>
public static class ShopRequestMessage
{
    public static byte[] WriteBuy(int npcId, int templateId, int quantity)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId); writer.Write(templateId); writer.Write(quantity);
        return stream.ToArray();
    }

    public static (int NpcId, int TemplateId, int Quantity) ReadBuy(byte[] payload)
    {
        using var reader = new BinaryReader(new MemoryStream(payload));
        return (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    }

    public static byte[] WriteSell(int npcId, Guid itemId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId); writer.Write(itemId.ToByteArray());
        return stream.ToArray();
    }

    public static (int NpcId, Guid ItemId) ReadSell(byte[] payload)
    {
        using var reader = new BinaryReader(new MemoryStream(payload));
        return (reader.ReadInt32(), new Guid(reader.ReadBytes(16)));
    }

    public static byte[] WriteNpc(int npcId) => BitConverter.GetBytes(npcId);

    public static int ReadNpc(byte[] payload) => BitConverter.ToInt32(payload, 0);
}

public interface IShopService
{
    Task<(bool Success, string Message, List<ShopItemInfo> Items)> GetShopAsync(Guid characterId, int npcId, CancellationToken cancellationToken);

    Task<(bool Success, string Message, InventorySnapshot Inventory)> BuyAsync(Guid characterId, int npcId, int templateId, int quantity, CancellationToken cancellationToken);

    Task<(bool Success, string Message, InventorySnapshot Inventory)> SellAsync(Guid characterId, int npcId, Guid itemId, CancellationToken cancellationToken);

    /// <summary>Usar um consumível (poção, pergaminho) — decisão #68. Resposta: inventário atualizado.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory)> UseItemAsync(Guid characterId, Guid itemId, CancellationToken cancellationToken);
}

/// <summary>Usar joia num item (1152, decisão #70): a joia e o equipamento alvo, os dois da mochila. Resposta = inventário.</summary>
public static class ApplyJewelRequestMessage
{
    public static byte[] Write(Guid jewelId, Guid targetId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(jewelId.ToByteArray());
        writer.Write(targetId.ToByteArray());
        return stream.ToArray();
    }

    public static (Guid JewelId, Guid TargetId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (new Guid(reader.ReadBytes(16)), new Guid(reader.ReadBytes(16)));
    }
}

/// <summary>Treinador (1164, decisão #82): ação 1 = criar o corvo, 2 = criar o cavalo, 3 = curar os pets. Resposta = inventário.</summary>
/// <summary>Decisão #89: conserto — no NPC (npcId) ou na mochila (npcId 0, 2,5× mais caro); itemId vazio = todos os equipados.</summary>
public static class RepairRequestMessage
{
    public static byte[] Write(int npcId, Guid itemId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(itemId.ToByteArray());
        return stream.ToArray();
    }

    public static (int NpcId, Guid ItemId) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), new Guid(reader.ReadBytes(16)));
    }
}

/// <summary>Decisão #87: missão de classe no NPC — aceitar (paga o Zen) ou entregar o item.</summary>
public static class QuestRequestMessage
{
    public const byte Accept = 1;
    public const byte Complete = 2;

    public static byte[] Write(int npcId, byte action)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(action);
        return stream.ToArray();
    }

    public static (int NpcId, byte Action) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadByte());
    }
}

public static class TrainerRequestMessage
{
    public const byte CraftRaven = 1;
    public const byte CraftHorse = 2;
    public const byte Heal = 3;

    public static byte[] Write(int npcId, byte action)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(action);
        return stream.ToArray();
    }

    public static (int NpcId, byte Action) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadByte());
    }
}

/// <summary>Máquina do Caos (1154, decisão #71): o NPC e os itens da mochila colocados na máquina. Resposta = inventário.</summary>
public static class ChaosMixRequestMessage
{
    public const int MaxItems = 32; // grade 8×4

    public static byte[] Write(int npcId, IReadOnlyList<Guid> itemIds)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(itemIds.Count);
        foreach (var id in itemIds) writer.Write(id.ToByteArray());
        return stream.ToArray();
    }

    public static (int NpcId, List<Guid> ItemIds) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var npcId = reader.ReadInt32();
        var count = Math.Clamp(reader.ReadInt32(), 0, MaxItems);
        var ids = new List<Guid>(count);
        for (var i = 0; i < count; i++) ids.Add(new Guid(reader.ReadBytes(16)));
        return (npcId, ids);
    }
}

public static class ItemIdRequestMessage
{
    public static byte[] Write(Guid itemId)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(itemId.ToByteArray());
        return stream.ToArray();
    }

    public static Guid Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return new Guid(reader.ReadBytes(16));
    }
}

public static class ItemActionResponseMessage
{
    public static byte[] Write(bool success, string message)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        return stream.ToArray();
    }

    public static (bool Success, string Message) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadBoolean(), reader.ReadString());
    }
}

/// <summary>Baú da conta (decisão #69): Zen guardado + itens na grade 8×15 (GridX/GridY de cada item são do baú).</summary>
public readonly record struct VaultSnapshot(long Zen, IReadOnlyList<InventoryItemInfo> Items, byte LockState = 0) // #110: 0 sem senha, 1 trancado, 2 destrancado
{
    public static readonly VaultSnapshot Empty = new(0, Array.Empty<InventoryItemInfo>());
}

/// <summary>Decisão #110: senha do baú — ação (1 pôr senha, 2 destrancar, 3 trancar, 4 tirar a senha), PIN e senha da conta.</summary>
public static class VaultLockRequestMessage
{
    public const byte SetPin = 1, Unlock = 2, Lock = 3, RemovePin = 4;

    public static byte[] Write(int npcId, byte action, string pin, string accountPassword)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(action);
        writer.Write(pin);
        writer.Write(accountPassword);
        return stream.ToArray();
    }

    public static (int NpcId, byte Action, string Pin, string AccountPassword) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), reader.ReadByte(), reader.ReadString(), reader.ReadString());
    }
}

/// <summary>Pedido de baú (1142 abrir, 1144 guardar, 1146 retirar, 1148 mover dentro do baú, 1150 Zen).</summary>
public static class VaultRequestMessage
{
    public static byte[] Write(int npcId, Guid itemId = default, int x = 0, int y = 0, long zenAmount = 0)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(npcId);
        writer.Write(itemId.ToByteArray());
        writer.Write(x);
        writer.Write(y);
        writer.Write(zenAmount);
        return stream.ToArray();
    }

    public static (int NpcId, Guid ItemId, int X, int Y, long ZenAmount) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return (reader.ReadInt32(), new Guid(reader.ReadBytes(16)), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt64());
    }
}

/// <summary>Resposta de toda ação de baú: inventário do personagem e baú, os dois inteiros e atualizados.</summary>
public static class VaultResponseMessage
{
    public static byte[] Write(bool success, string message, InventorySnapshot inventory, VaultSnapshot vault)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        var inv = GetInventoryResponseMessage.Write(true, "", inventory);
        writer.Write(inv.Length);
        writer.Write(inv);
        var box = GetInventoryResponseMessage.Write(true, "", new InventorySnapshot(vault.Zen, vault.Items));
        writer.Write(box.Length);
        writer.Write(box);
        writer.Write(vault.LockState); // decisão #110
        return stream.ToArray();
    }

    public static (bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var inventory = GetInventoryResponseMessage.Read(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var box = GetInventoryResponseMessage.Read(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var lockState = stream.Position < stream.Length ? reader.ReadByte() : (byte)0;
        return (success, message, inventory, new VaultSnapshot(box.Zen, box.Items, lockState));
    }
}

public interface IVaultService
{
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> OpenAsync(Guid characterId, int npcId, CancellationToken cancellationToken);

    /// <summary>Mochila → célula do baú.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> DepositAsync(Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken);

    /// <summary>Baú → célula da mochila (cobra a taxa de retirada).</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> WithdrawAsync(Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken);

    /// <summary>Reorganizar dentro do baú.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> MoveAsync(Guid characterId, int npcId, Guid itemId, int x, int y, CancellationToken cancellationToken);

    /// <summary>Zen: positivo guarda, negativo retira.</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> TransferZenAsync(Guid characterId, int npcId, long amount, CancellationToken cancellationToken);

    /// <summary>Decisão #110: senha do baú (ver <see cref="VaultLockRequestMessage"/>).</summary>
    Task<(bool Success, string Message, InventorySnapshot Inventory, VaultSnapshot Vault)> LockAsync(Guid characterId, int npcId, byte action, string pin,
        string accountPassword, CancellationToken cancellationToken);
}
