using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Lista de amigos e correio (decisão #99, Era 13c), como no original: pedir amizade (o outro aceita; vale 30 s), a lista
/// mostra quem está conectado e em que mapa, e as cartas chegam mesmo com o destinatário desconectado (aviso na hora se
/// estiver conectado; contagem de não lidas na consulta do mundo).
/// </summary>
public sealed class SocialService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, Func<DateTimeOffset>? clock = null)
    : ISocialService
{
    private readonly object _lock = new();
    private readonly Dictionary<Guid, (Guid From, string Name, DateTimeOffset At)> _invites = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    public PartyInviteView? InviteFor(Guid characterId)
    {
        lock (_lock)
            return _invites.TryGetValue(characterId, out var i) && _clock() - i.At < TimeSpan.FromSeconds(SocialRules.InviteSeconds)
                ? new PartyInviteView(i.From, i.Name) : null;
    }

    public async Task<int> UnreadAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Letters.CountAsync(l => l.ToCharacterId == characterId && !l.IsRead, cancellationToken);
    }

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    public async Task<(bool Success, string Message, SocialView View)> HandleAsync(
        Guid characterId, SocialAction action, string text, string text2, Guid id, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", SocialView.Empty);
        var open = (Id: Guid.Empty, Body: "");
        (bool, string) result;
        switch (action)
        {
            case SocialAction.Get: result = (true, ""); break;
            case SocialAction.AddFriend: result = await AddFriendAsync(db, me, text, cancellationToken); break;
            case SocialAction.AcceptFriend: result = await AcceptAsync(db, me, id, cancellationToken); break;
            case SocialAction.DeclineFriend:
                lock (_lock) if (_invites.TryGetValue(me.Id, out var inv) && inv.From == id) _invites.Remove(me.Id);
                world.EnqueueChat([id], System($"{me.Name} recusou a amizade."));
                result = (true, "Pedido recusado.");
                break;
            case SocialAction.RemoveFriend: result = await RemoveFriendAsync(db, me, text, cancellationToken); break;
            case SocialAction.SendLetter: result = await SendLetterAsync(db, me, text, text2, cancellationToken); break;
            case SocialAction.ReadLetter:
                var letter = await db.Letters.FirstOrDefaultAsync(l => l.Id == id && l.ToCharacterId == me.Id, cancellationToken);
                if (letter is null) { result = (false, "Carta não encontrada."); break; }
                letter.IsRead = true;
                await db.SaveChangesAsync(cancellationToken);
                open = (letter.Id, letter.Body);
                result = (true, "");
                break;
            case SocialAction.DeleteLetter:
                var gone = await db.Letters.FirstOrDefaultAsync(l => l.Id == id && l.ToCharacterId == me.Id, cancellationToken);
                if (gone is not null) { db.Letters.Remove(gone); await db.SaveChangesAsync(cancellationToken); }
                result = (true, "Carta apagada.");
                break;
            default: result = (false, "Ação desconhecida."); break;
        }
        return (result.Item1, result.Item2, await ViewAsync(db, me.Id, open.Id, open.Body, cancellationToken));
    }

    private async Task<(bool, string)> AddFriendAsync(MuDbContext db, Character me, string name, CancellationToken cancellationToken)
    {
        if (world.FindOnline(name) is not { } target) return (false, $"{name} não está conectado — a amizade é pedida com os dois no jogo.");
        if (target.CharacterId == me.Id) return (false, "Você não pode ser seu próprio amigo.");
        if (await db.Friendships.AnyAsync(f => f.CharacterId == me.Id && f.FriendId == target.CharacterId, cancellationToken))
            return (false, $"{target.Name} já é seu amigo.");
        if (await db.Friendships.CountAsync(f => f.CharacterId == me.Id, cancellationToken) >= SocialRules.MaxFriends)
            return (false, $"Sua lista já tem {SocialRules.MaxFriends} amigos.");
        lock (_lock) _invites[target.CharacterId] = (me.Id, me.Name, _clock());
        world.EnqueueChat([target.CharacterId], System($"{me.Name} quer ser seu amigo."));
        return (true, $"Pedido de amizade enviado pra {target.Name}.");
    }

    private async Task<(bool, string)> AcceptAsync(MuDbContext db, Character me, Guid fromId, CancellationToken cancellationToken)
    {
        string fromName;
        lock (_lock)
        {
            if (!_invites.TryGetValue(me.Id, out var invite) || invite.From != fromId || _clock() - invite.At >= TimeSpan.FromSeconds(SocialRules.InviteSeconds))
                return (false, "O pedido de amizade expirou.");
            _invites.Remove(me.Id);
            fromName = invite.Name;
        }
        if (!await db.Friendships.AnyAsync(f => f.CharacterId == me.Id && f.FriendId == fromId, cancellationToken))
        {
            db.Friendships.Add(new Friendship { Id = Guid.NewGuid(), CharacterId = me.Id, FriendId = fromId, CreatedAt = _clock() });
            db.Friendships.Add(new Friendship { Id = Guid.NewGuid(), CharacterId = fromId, FriendId = me.Id, CreatedAt = _clock() });
            await db.SaveChangesAsync(cancellationToken);
        }
        world.EnqueueChat([fromId], System($"{me.Name} agora é seu amigo."));
        return (true, $"{fromName} agora é seu amigo.");
    }

    private static async Task<(bool, string)> RemoveFriendAsync(MuDbContext db, Character me, string name, CancellationToken cancellationToken)
    {
        var friend = await db.Characters.FirstOrDefaultAsync(c => c.Name == name, cancellationToken);
        if (friend is null) return (false, "Personagem não encontrado.");
        var rows = await db.Friendships.Where(f => (f.CharacterId == me.Id && f.FriendId == friend.Id) || (f.CharacterId == friend.Id && f.FriendId == me.Id))
            .ToListAsync(cancellationToken);
        db.Friendships.RemoveRange(rows);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"{friend.Name} saiu da sua lista de amigos.");
    }

    /// <summary>Carta: text = destinatário; text2 = "título\ntexto".</summary>
    private async Task<(bool, string)> SendLetterAsync(MuDbContext db, Character me, string to, string content, CancellationToken cancellationToken)
    {
        var split = (content ?? "").Split('\n', 2);
        var (subject, body) = (split[0].Trim(), split.Length > 1 ? split[1].Trim() : "");
        if (SocialRules.LetterProblem(subject, body) is { } problem) return (false, problem);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == to, cancellationToken);
        if (target is null) return (false, $"Não existe personagem chamado {to}.");
        if (await db.Letters.CountAsync(l => l.ToCharacterId == target.Id, cancellationToken) >= SocialRules.MaxLetters)
            return (false, $"A caixa de correio de {target.Name} está cheia.");
        db.Letters.Add(new Letter { Id = Guid.NewGuid(), ToCharacterId = target.Id, FromName = me.Name, Subject = subject, Body = body, SentAt = _clock() });
        await db.SaveChangesAsync(cancellationToken);
        if (world.IsOnline(target.Id)) world.EnqueueChat([target.Id], System($"Você recebeu uma carta de {me.Name}: \"{subject}\" (F)."));
        return (true, $"Carta enviada pra {target.Name}.");
    }

    private async Task<SocialView> ViewAsync(MuDbContext db, Guid characterId, Guid openId, string openBody, CancellationToken cancellationToken)
    {
        var friendIds = await db.Friendships.Where(f => f.CharacterId == characterId).Select(f => f.FriendId).ToListAsync(cancellationToken);
        var friends = await db.Characters.Where(c => friendIds.Contains(c.Id)).ToListAsync(cancellationToken);
        var letters = await db.Letters.Where(l => l.ToCharacterId == characterId).OrderByDescending(l => l.SentAt).ToListAsync(cancellationToken);
        return new SocialView(
            friends.Select(f =>
            {
                var info = world.Info(f.Id);
                return new FriendView(f.Name, f.Level, (byte)f.Class, info is not null, info is { } i ? MapCatalog.Names.GetValueOrDefault(i.MapId, "") : "");
            }).OrderByDescending(f => f.Online).ThenBy(f => f.Name).ToList(),
            letters.Select(l => new LetterView(l.Id, l.FromName, l.Subject, l.SentAt, l.IsRead)).ToList(),
            openId, openBody);
    }
}
