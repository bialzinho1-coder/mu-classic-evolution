namespace MuClassicEvolution.Server.Network;

/// <summary>Loja pessoal (decisão #96) — implementado no Host.</summary>
public interface IPersonalStoreService
{
    Task<(bool Success, string Message, StoreView View, InventorySnapshot Bag)> HandleAsync(
        Guid characterId, StoreAction action, string text, Guid id, long price, CancellationToken cancellationToken);
}

/// <summary>
/// Ação da loja pessoal (decisão #96): 0 a minha loja, 1 pôr item (id, preço), 2 tirar item (id), 3 abrir (nome),
/// 4 fechar, 5 ver a loja de outro (nome do dono), 6 comprar (nome do dono, id do item).
/// </summary>
public enum StoreAction : byte
{
    Mine = 0,
    SetItem = 1,
    RemoveItem = 2,
    Open = 3,
    Close = 4,
    Browse = 5,
    Buy = 6,
}

/// <summary>Uma loja como o cliente vê: aberta?, nome, dono, os itens (arrumados na grade 8×4) e o preço de cada um.</summary>
public sealed record StoreView(bool Open, string Name, string Owner, InventorySnapshot Items, IReadOnlyDictionary<Guid, long> Prices)
{
    public static readonly StoreView Empty = new(false, "", "", InventorySnapshot.Empty, new Dictionary<Guid, long>());
}

public static class StoreRequestMessage
{
    public static byte[] Write(StoreAction action, string text, Guid id, long price)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)action);
        writer.Write(text ?? "");
        writer.Write(id.ToByteArray());
        writer.Write(price);
        return stream.ToArray();
    }

    public static (StoreAction Action, string Text, Guid Id, long Price) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return ((StoreAction)reader.ReadByte(), reader.ReadString(), new Guid(reader.ReadBytes(16)), reader.ReadInt64());
    }
}

public static class StoreResponseMessage
{
    public static byte[] Write(bool success, string message, StoreView view, InventorySnapshot bag)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(view.Open);
        writer.Write(view.Name);
        writer.Write(view.Owner);
        writer.Write(view.Prices.Count);
        foreach (var (id, price) in view.Prices)
        {
            writer.Write(id.ToByteArray());
            writer.Write(price);
        }
        foreach (var part in new[] { view.Items, bag })
        {
            var blob = GetInventoryResponseMessage.Write(true, "", part);
            writer.Write(blob.Length);
            writer.Write(blob);
        }
        return stream.ToArray();
    }

    public static (bool Success, string Message, StoreView View, InventorySnapshot Bag) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (open, name, owner) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadString());
        var prices = new Dictionary<Guid, long>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++) prices[new Guid(reader.ReadBytes(16))] = reader.ReadInt64();
        InventorySnapshot Part() => GetInventoryResponseMessage.Read(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var (items, bag) = (Part(), Part());
        return (success, message, new StoreView(open, name, owner, items, prices), bag);
    }
}
