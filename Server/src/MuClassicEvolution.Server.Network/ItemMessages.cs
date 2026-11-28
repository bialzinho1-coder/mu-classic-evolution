namespace MuClassicEvolution.Server.Network;

/// <summary>Item na mochila/equipado — espelha Server/src/.../Persistence/Item.cs sem expor EF Core na Network.</summary>
public readonly record struct InventoryItemInfo(
    Guid ItemId, int TemplateId, string TemplateName, int UpgradeLevel, bool IsExcellent, int EquippedSlot);

public static class GetInventoryRequestMessage
{
    public static byte[] Write() => Array.Empty<byte>();
}

public static class GetInventoryResponseMessage
{
    public static byte[] Write(bool success, string message, IReadOnlyList<InventoryItemInfo> items)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(items.Count);
        foreach (var item in items)
        {
            writer.Write(item.ItemId.ToByteArray());
            writer.Write(item.TemplateId);
            writer.Write(item.TemplateName);
            writer.Write(item.UpgradeLevel);
            writer.Write(item.IsExcellent);
            writer.Write(item.EquippedSlot);
        }

        return stream.ToArray();
    }

    public static (bool Success, string Message, List<InventoryItemInfo> Items) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var count = reader.ReadInt32();
        var items = new List<InventoryItemInfo>(count);
        for (var i = 0; i < count; i++)
        {
            var itemId = new Guid(reader.ReadBytes(16));
            var templateId = reader.ReadInt32();
            var templateName = reader.ReadString();
            var upgradeLevel = reader.ReadInt32();
            var isExcellent = reader.ReadBoolean();
            var equippedSlot = reader.ReadInt32();
            items.Add(new InventoryItemInfo(itemId, templateId, templateName, upgradeLevel, isExcellent, equippedSlot));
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
