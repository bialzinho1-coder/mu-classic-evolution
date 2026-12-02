using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Troca entre jogadores (decisão #95, Era 12a). Fica em memória: convites (valem 30 s) e as trocas abertas. Os itens
/// oferecidos continuam na mochila do dono até a troca fechar; aí o servidor confere tudo de novo (ainda é dele, ainda
/// está na mochila, o Zen dá, cabe na mochila do outro) e passa os itens e o Zen de uma vez.
/// </summary>
public sealed class TradeService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, ILogger<TradeService> logger,
    Func<DateTimeOffset>? clock = null) : ITradeService
{
    private sealed class Side(Guid id, string name)
    {
        public Guid Id { get; } = id;
        public string Name { get; } = name;
        public List<Guid> Items { get; } = new();
        public long Zen { get; set; }
        public bool Ok { get; set; }
    }

    private sealed class Session(Side a, Side b)
    {
        public Side A { get; } = a;
        public Side B { get; } = b;
        public Side Me(Guid id) => A.Id == id ? A : B;
        public Side Other(Guid id) => A.Id == id ? B : A;
    }

    private readonly object _lock = new();
    private readonly Dictionary<Guid, Session> _sessions = new();
    private readonly Dictionary<Guid, (Guid From, string Name, DateTimeOffset At)> _invites = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    /// <summary>Decisão #110: o item está oferecido numa troca aberta? (não pode ser vendido, largado, usado, equipado, guardado...)</summary>
    public bool IsOffered(Guid itemId)
    {
        lock (_lock) return _sessions.Values.Any(s => s.A.Items.Contains(itemId) || s.B.Items.Contains(itemId));
    }

    /// <summary>Convite de troca pendente pra esse personagem (pro aviso na tela).</summary>
    public PartyInviteView? InviteFor(Guid characterId)
    {
        lock (_lock)
            return _invites.TryGetValue(characterId, out var i) && _clock() - i.At < TimeSpan.FromSeconds(TradeRules.InviteSeconds)
                ? new PartyInviteView(i.From, i.Name) : null;
    }

    public bool IsOpen(Guid characterId)
    {
        lock (_lock) return _sessions.ContainsKey(characterId);
    }

    /// <summary>Fecha a troca de quem saiu do jogo ou morreu (sem passar nada).</summary>
    public void Close(Guid characterId)
    {
        lock (_lock)
            if (_sessions.TryGetValue(characterId, out var s)) { _sessions.Remove(s.A.Id); _sessions.Remove(s.B.Id); }
    }

    private string? NearProblem(Guid me, Guid other, string otherName)
    {
        if (world.Info(me) is not { } a || world.Info(other) is not { } b) return $"{otherName} não está conectado.";
        if (a.Dead || b.Dead) return "Não dá pra trocar agora.";
        if (a.MapId != b.MapId || (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) > TradeRules.MaxDistance * TradeRules.MaxDistance)
            return $"Chegue mais perto de {otherName} pra trocar.";
        return null;
    }

    public async Task<(bool Success, string Message, TradeView View, InventorySnapshot Bag)> HandleAsync(
        Guid characterId, TradeAction action, string name, Guid id, long amount, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", TradeView.Closed, InventorySnapshot.Empty);
        var (ok, message) = action switch
        {
            TradeAction.Get => (true, ""),
            TradeAction.Invite => InviteLocked(me, name),
            TradeAction.Accept => AcceptLocked(me, id),
            TradeAction.Decline => DeclineLocked(me, id),
            TradeAction.AddItem or TradeAction.RemoveItem or TradeAction.SetZen => await ChangeAsync(db, me, action, id, amount, cancellationToken),
            TradeAction.Confirm => await ConfirmAsync(db, me, cancellationToken),
            TradeAction.Cancel => CancelLocked(me),
            _ => (false, "Ação de troca desconhecida."),
        };

        // Parceiro saiu/sumiu: a troca fecha sozinha.
        Session? session;
        lock (_lock) _sessions.TryGetValue(characterId, out session);
        if (session is not null && NearProblem(characterId, session.Other(characterId).Id, session.Other(characterId).Name) is { } far)
        {
            Close(characterId);
            world.EnqueueChat([session.Other(characterId).Id], System("A troca foi cancelada."));
            (ok, message) = (false, $"Troca cancelada: {far}");
        }
        var bagItems = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        await db.Entry(me).ReloadAsync(cancellationToken);
        return (ok, message, await ViewAsync(db, characterId, cancellationToken), ItemService.Snapshot(me, bagItems));
    }

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    private (bool, string) InviteLocked(Character me, string name)
    {
        if (world.FindOnline(name) is not { } target) return (false, $"{name} não está conectado.");
        if (target.CharacterId == me.Id) return (false, "Você não pode trocar consigo mesmo.");
        if (world.Blocks(target.CharacterId, me.Name)) return (false, $"{target.Name} não está aceitando convites seus."); // decisão #111
        if (NearProblem(me.Id, target.CharacterId, target.Name) is { } problem) return (false, problem);
        lock (_lock)
        {
            if (_sessions.ContainsKey(me.Id)) return (false, "Você já está numa troca.");
            if (_sessions.ContainsKey(target.CharacterId)) return (false, $"{target.Name} já está numa troca.");
            _invites[target.CharacterId] = (me.Id, me.Name, _clock());
        }
        world.EnqueueChat([target.CharacterId], System($"{me.Name} quer trocar com você."));
        return (true, $"Convite de troca enviado pra {target.Name}.");
    }

    private (bool, string) AcceptLocked(Character me, Guid inviterId)
    {
        lock (_lock)
        {
            if (!_invites.TryGetValue(me.Id, out var invite) || invite.From != inviterId || _clock() - invite.At >= TimeSpan.FromSeconds(TradeRules.InviteSeconds))
                return (false, "O convite de troca expirou.");
            _invites.Remove(me.Id);
            if (_sessions.ContainsKey(inviterId) || _sessions.ContainsKey(me.Id)) return (false, "Um de vocês já está numa troca.");
            if (NearProblem(me.Id, inviterId, invite.Name) is { } problem) return (false, problem);
            var session = new Session(new Side(inviterId, invite.Name), new Side(me.Id, me.Name));
            _sessions[inviterId] = session;
            _sessions[me.Id] = session;
            world.EnqueueChat([inviterId], System($"{me.Name} aceitou a troca."));
            return (true, $"Trocando com {invite.Name}.");
        }
    }

    private (bool, string) DeclineLocked(Character me, Guid inviterId)
    {
        lock (_lock)
            if (_invites.TryGetValue(me.Id, out var invite) && invite.From == inviterId)
            {
                _invites.Remove(me.Id);
                world.EnqueueChat([inviterId], System($"{me.Name} recusou a troca."));
            }
        return (true, "Convite recusado.");
    }

    private (bool, string) CancelLocked(Character me)
    {
        Guid? other = null;
        lock (_lock)
            if (_sessions.TryGetValue(me.Id, out var s)) { other = s.Other(me.Id).Id; _sessions.Remove(s.A.Id); _sessions.Remove(s.B.Id); }
        if (other is { } o) world.EnqueueChat([o], System($"{me.Name} cancelou a troca."));
        return (true, "Troca cancelada.");
    }

    /// <summary>Pôr/tirar item ou mudar o Zen: qualquer mudança desfaz os dois OK, como no original.</summary>
    private async Task<(bool, string)> ChangeAsync(MuDbContext db, Character me, TradeAction action, Guid itemId, long amount, CancellationToken cancellationToken)
    {
        Session? session;
        lock (_lock) _sessions.TryGetValue(me.Id, out session);
        if (session is null) return (false, "Você não está numa troca.");
        var side = session.Me(me.Id);
        if (action == TradeAction.SetZen)
        {
            if (amount < 0 || amount > me.Zen) return (false, $"Você tem {me.Zen:N0} Zen.");
            lock (_lock) { side.Zen = amount; session.A.Ok = session.B.Ok = false; }
            return (true, $"Zen na troca: {amount:N0}.");
        }
        if (action == TradeAction.RemoveItem)
        {
            lock (_lock) { side.Items.Remove(itemId); session.A.Ok = session.B.Ok = false; }
            return (true, "Item tirado da troca.");
        }
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CharacterId == me.Id, cancellationToken);
        if (item is null) return (false, "Item não encontrado.");
        if (TradeRules.OfferProblem(item) is { } problem) return (false, problem);
        if (side.Items.Contains(itemId)) return (true, "O item já está na troca.");
        var offered = await db.Items.Where(i => side.Items.Contains(i.Id)).ToListAsync(cancellationToken);
        if (TradeRules.Layout(offered.Append(item)) is null) return (false, "Não cabe mais nada na sua metade da troca.");
        lock (_lock) { side.Items.Add(itemId); session.A.Ok = session.B.Ok = false; }
        return (true, $"{ItemCatalog.Templates.GetValueOrDefault(item.TemplateId).Name} na troca.");
    }

    private async Task<(bool, string)> ConfirmAsync(MuDbContext db, Character me, CancellationToken cancellationToken)
    {
        Session? session;
        lock (_lock) _sessions.TryGetValue(me.Id, out session);
        if (session is null) return (false, "Você não está numa troca.");
        bool both;
        lock (_lock) { session.Me(me.Id).Ok = true; both = session.A.Ok && session.B.Ok; }
        if (!both)
        {
            world.EnqueueChat([session.Other(me.Id).Id], System($"{me.Name} deu OK na troca."));
            return (true, "OK! Esperando o outro lado confirmar.");
        }
        return await ExecuteAsync(db, session, cancellationToken);
    }

    /// <summary>Os dois deram OK: confere tudo de novo e passa itens e Zen de uma vez.</summary>
    private async Task<(bool, string)> ExecuteAsync(MuDbContext db, Session session, CancellationToken cancellationToken)
    {
        var a = await db.Characters.FirstAsync(c => c.Id == session.A.Id, cancellationToken);
        var b = await db.Characters.FirstAsync(c => c.Id == session.B.Id, cancellationToken);
        var itemsA = await db.Items.Where(i => i.CharacterId == a.Id).ToListAsync(cancellationToken);
        var itemsB = await db.Items.Where(i => i.CharacterId == b.Id).ToListAsync(cancellationToken);
        var giveA = itemsA.Where(i => session.A.Items.Contains(i.Id)).ToList();
        var giveB = itemsB.Where(i => session.B.Items.Contains(i.Id)).ToList();

        string? problem = null;
        if (giveA.Count != session.A.Items.Count || giveB.Count != session.B.Items.Count || giveA.Concat(giveB).Any(i => TradeRules.OfferProblem(i) is not null))
            problem = "Um item da troca não está mais disponível.";
        else if (session.A.Zen > a.Zen || session.B.Zen > b.Zen) problem = "Zen insuficiente pra troca.";
        var planB = problem is null ? TradeRules.PlanReceive(itemsB, session.B.Items, giveA) : null;
        var planA = problem is null ? TradeRules.PlanReceive(itemsA, session.A.Items, giveB) : null;
        if (problem is null && planB is null) problem = $"Não cabe na mochila de {b.Name}.";
        if (problem is null && planA is null) problem = $"Não cabe na mochila de {a.Name}.";
        if (problem is not null)
        {
            lock (_lock) session.A.Ok = session.B.Ok = false;
            world.EnqueueChat([a.Id, b.Id], System($"A troca não fechou: {problem}"));
            return (false, problem);
        }

        foreach (var item in giveA) (item.CharacterId, item.GridX, item.GridY) = (b.Id, planB![item.Id].X, planB[item.Id].Y);
        foreach (var item in giveB) (item.CharacterId, item.GridX, item.GridY) = (a.Id, planA![item.Id].X, planA[item.Id].Y);
        a.Zen += session.B.Zen - session.A.Zen;
        b.Zen += session.A.Zen - session.B.Zen;
        await db.SaveChangesAsync(cancellationToken);
        lock (_lock) { _sessions.Remove(a.Id); _sessions.Remove(b.Id); }
        world.EnqueueChat([a.Id, b.Id], System("Troca concluída!"));
        logger.LogInformation("Troca: {A} deu {ItemsA} itens + {ZenA} Zen; {B} deu {ItemsB} itens + {ZenB} Zen.",
            a.Name, giveA.Count, session.A.Zen, b.Name, giveB.Count, session.B.Zen);
        return (true, "Troca concluída!");
    }

    private async Task<TradeView> ViewAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        Session? session;
        lock (_lock) _sessions.TryGetValue(characterId, out session);
        if (session is null) return TradeView.Closed;
        var (mine, theirs) = (session.Me(characterId), session.Other(characterId));
        var ids = mine.Items.Concat(theirs.Items).ToList();
        var items = await db.Items.Where(i => ids.Contains(i.Id)).ToListAsync(cancellationToken);
        InventorySnapshot Half(Side side)
        {
            var offered = side.Items.Select(id => items.Find(i => i.Id == id)).OfType<Item>().ToList();
            var layout = TradeRules.Layout(offered) ?? new Dictionary<Guid, (int X, int Y)>();
            return new InventorySnapshot(side.Zen, offered.Where(i => layout.ContainsKey(i.Id))
                .Select(i => ItemService.ToInfo(i) with { GridX = layout[i.Id].X, GridY = layout[i.Id].Y }).ToList());
        }
        return new TradeView(true, theirs.Name, Half(mine), Half(theirs), mine.Zen, theirs.Zen, mine.Ok, theirs.Ok);
    }
}
