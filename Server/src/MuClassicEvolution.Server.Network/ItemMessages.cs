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
    int RequiredAttribute = 0, int RequiredAttributeAmount = 0);

/// <summary>Mochila + equipamento + Zen do personagem — resposta de toda ação de inventário.</summary>
public readonly record struct InventorySnapshot(long Zen, IReadOnlyList<InventoryItemInfo> Items)
{
    public static readonly InventorySnapshot Empty = new(0, Array.Empty<InventoryItemInfo>());
}

/// <summary>Item caído no chão (decisão #63). X/Y em unidades lógicas do mapa.</summary>
public readonly record struct GroundItemInfo(
    Guid GroundId, int TemplateId, string Name, int UpgradeLevel, bool IsExcellent, int X, int Y, int ItemSlot);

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
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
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
                reader.ReadBoolean(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
        }

        return (success, message, items);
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
