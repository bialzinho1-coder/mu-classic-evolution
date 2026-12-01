namespace MuClassicEvolution.Server.Network;

/// <summary>Amigos e correio (decisão #99) — implementado no Host.</summary>
public interface ISocialService
{
    Task<(bool Success, string Message, SocialView View)> HandleAsync(Guid characterId, SocialAction action, string text, string text2, Guid id, CancellationToken cancellationToken);
}

/// <summary>
/// Ação (decisão #99): 0 consultar, 1 pedir amizade (nome), 2 aceitar (id), 3 recusar (id), 4 remover amigo (nome),
/// 5 mandar carta (destinatário, "título\nTexto"), 6 ler carta (id), 7 apagar carta (id).
/// </summary>
public enum SocialAction : byte
{
    Get = 0,
    AddFriend = 1,
    AcceptFriend = 2,
    DeclineFriend = 3,
    RemoveFriend = 4,
    SendLetter = 5,
    ReadLetter = 6,
    DeleteLetter = 7,
}

public readonly record struct FriendView(string Name, int Level, byte ClassId, bool Online, string MapName);

public readonly record struct LetterView(Guid Id, string From, string Subject, DateTimeOffset SentAt, bool Read);

/// <summary>Amigos, cartas (a mais nova primeiro) e, se pediu pra ler, a carta aberta.</summary>
public sealed record SocialView(IReadOnlyList<FriendView> Friends, IReadOnlyList<LetterView> Letters, Guid OpenLetter, string OpenBody)
{
    public static readonly SocialView Empty = new([], [], Guid.Empty, "");
}

public static class SocialRequestMessage
{
    public static byte[] Write(SocialAction action, string text, string text2, Guid id)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)action);
        writer.Write(text ?? "");
        writer.Write(text2 ?? "");
        writer.Write(id.ToByteArray());
        return stream.ToArray();
    }

    public static (SocialAction Action, string Text, string Text2, Guid Id) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        return ((SocialAction)reader.ReadByte(), reader.ReadString(), reader.ReadString(), new Guid(reader.ReadBytes(16)));
    }
}

public static class SocialResponseMessage
{
    public static byte[] Write(bool success, string message, SocialView view)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(success);
        writer.Write(message);
        writer.Write(view.Friends.Count);
        foreach (var f in view.Friends)
        {
            writer.Write(f.Name);
            writer.Write(f.Level);
            writer.Write(f.ClassId);
            writer.Write(f.Online);
            writer.Write(f.MapName);
        }
        writer.Write(view.Letters.Count);
        foreach (var l in view.Letters)
        {
            writer.Write(l.Id.ToByteArray());
            writer.Write(l.From);
            writer.Write(l.Subject);
            writer.Write(l.SentAt.ToUnixTimeSeconds());
            writer.Write(l.Read);
        }
        writer.Write(view.OpenLetter.ToByteArray());
        writer.Write(view.OpenBody);
        return stream.ToArray();
    }

    public static (bool Success, string Message, SocialView View) Read(byte[] payload)
    {
        using var stream = new MemoryStream(payload);
        using var reader = new BinaryReader(stream);
        var success = reader.ReadBoolean();
        var message = reader.ReadString();
        var friends = new List<FriendView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            friends.Add(new FriendView(reader.ReadString(), reader.ReadInt32(), reader.ReadByte(), reader.ReadBoolean(), reader.ReadString()));
        var letters = new List<LetterView>();
        for (int i = 0, n = reader.ReadInt32(); i < n; i++)
            letters.Add(new LetterView(new Guid(reader.ReadBytes(16)), reader.ReadString(), reader.ReadString(),
                DateTimeOffset.FromUnixTimeSeconds(reader.ReadInt64()), reader.ReadBoolean()));
        return (success, message, new SocialView(friends, letters, new Guid(reader.ReadBytes(16)), reader.ReadString()));
    }
}
