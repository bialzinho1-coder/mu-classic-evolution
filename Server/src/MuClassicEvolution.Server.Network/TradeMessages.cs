namespace MuClassicEvolution.Server.Network;

/// <summary>Troca entre jogadores (decisão #95) — implementado no Host.</summary>
public interface ITradeService
{
    Task<(bool Success, string Message, TradeView View, InventorySnapshot Bag)> HandleAsync(
        Guid characterId, TradeAction action, string name, Guid id, long amount, CancellationToken cancellationToken);
}

/// <summary>Ação de troca (decisão #95): 0 consultar, 1 convidar (nome), 2 aceitar (id), 3 recusar (id), 4 pôr item (id), 5 tirar item (id), 6 Zen, 7 OK, 8 cancelar.</summary>
public enum TradeAction : byte
{
    Get = 0,
    Invite = 1,
    Accept = 2,
    Decline = 3,
    AddItem = 4,
    RemoveItem = 5,
    SetZen = 6,
    Confirm = 7,
    Cancel = 8,
}

/// <summary>Como a troca está pra quem consulta: o parceiro, os itens e o Zen de cada lado e quem já deu OK.</summary>
public sealed record TradeView(bool Open, string Partner, InventorySnapshot Mine, InventorySnapshot Theirs, long MyZen, long TheirZen, bool MyOk, bool TheirOk)
{
    public static readonly TradeView Closed = new(false, "", InventorySnapshot.Empty, InventorySnapshot.Empty, 0, 0, false, false);
}

public static class TradeRequestMessage
{
    public static byte[] Write(TradeAction action, string name, Guid id, long amount)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)action);
        writer.Write(name ?? "");
        writer.Write(id.ToByteArray());
        writer.Write(amount);
        return stream.ToArray();
    }

    public static (TradeAction Action, string Name, Guid Id, long Amount) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return ((TradeAction)reader.ReadByte(), reader.ReadString(), new Guid(reader.ReadBytes(16)), reader.ReadInt64());
    }
}

/// <summary>
/// Resposta de troca: sucesso, mensagem, a troca (aberta?, parceiro, Zen de cada lado, OKs, e as duas metades no formato
/// da mochila) e a própria mochila — pra janela e a mochila se atualizarem juntas.
/// </summary>
public static class TradeResponseMessage
{
    public static byte[] Write(bool success, string message, TradeView view, InventorySnapshot bag)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(view.Open);
        writer.Write(view.Partner);
        writer.Write(view.MyZen);
        writer.Write(view.TheirZen);
        writer.Write(view.MyOk);
        writer.Write(view.TheirOk);
        foreach (var part in new[] { view.Mine, view.Theirs, bag })
        {
            var blob = GetInventoryResponseMessage.Write(true, "", part);
            writer.Write(blob.Length);
            writer.Write(blob);
        }
        return stream.ToArray();
    }

    public static (bool Success, string Message, TradeView View, InventorySnapshot Bag) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var (open, partner, myZen, theirZen, myOk, theirOk) =
            (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt64(), reader.ReadInt64(), reader.ReadBoolean(), reader.ReadBoolean());
        InventorySnapshot Part() => GetInventoryResponseMessage.Read(reader.ReadBytes(reader.ReadInt32())).Inventory;
        var (mine, theirs, bag) = (Part(), Part(), Part());
        return (success, message, new TradeView(open, partner, mine, theirs, myZen, theirZen, myOk, theirOk), bag);
    }
}
