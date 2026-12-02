using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Loja pessoal (decisão #96, Era 12b), como no original: o jogador põe itens da mochila na vitrine (grade 8×4) com um
/// preço em Zen cada, dá um nome e abre; o nome aparece em cima do personagem e quem clica vê e compra. A loja fica em
/// memória e os itens continuam na mochila do dono até serem vendidos. Andar, sair do jogo ou morrer fecha a loja.
/// </summary>
public sealed class PersonalStoreService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, ILogger<PersonalStoreService> logger,
    TradeService? trades = null)
    : IPersonalStoreService
{
    public const int NameMaxLength = 24;
    public const long MaxPrice = 2_000_000_000;

    private sealed class Store
    {
        public string Name { get; set; } = "";
        public bool Open { get; set; }
        public List<Guid> Items { get; } = new();
        public Dictionary<Guid, long> Prices { get; } = new();
    }

    private readonly object _lock = new();
    private readonly Dictionary<Guid, Store> _stores = new();

    public bool IsOpen(Guid ownerId)
    {
        lock (_lock) return _stores.TryGetValue(ownerId, out var s) && s.Open;
    }

    /// <summary>O dono andou, morreu ou saiu: a loja fecha (a vitrine continua montada pra abrir de novo).</summary>
    public void Close(Guid ownerId)
    {
        lock (_lock)
        {
            if (!_stores.TryGetValue(ownerId, out var s) || !s.Open) return;
            s.Open = false;
        }
        world.UpdateStore(ownerId, "");
        world.EnqueueChat([ownerId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", "Sua loja fechou."));
    }

    public async Task<(bool Success, string Message, StoreView View, InventorySnapshot Bag)> HandleAsync(
        Guid characterId, StoreAction action, string text, Guid id, long price, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.", StoreView.Empty, InventorySnapshot.Empty);

        Guid viewOwner = characterId;
        (bool, string) result;
        switch (action)
        {
            case StoreAction.Mine: result = (true, ""); break;
            case StoreAction.SetItem: result = await SetItemAsync(db, me, id, price, cancellationToken); break;
            case StoreAction.RemoveItem: result = Edit(me.Id, s => { s.Items.Remove(id); s.Prices.Remove(id); return (true, "Item tirado da loja."); }); break;
            case StoreAction.Open: result = OpenStore(me, text); break;
            case StoreAction.Close: Close(me.Id); result = (true, "Loja fechada."); break;
            case StoreAction.Browse:
            case StoreAction.Buy:
                if (world.FindOnline(text) is not { } owner || !IsOpen(owner.CharacterId)) { result = (false, $"{text} não está com a loja aberta."); break; }
                viewOwner = owner.CharacterId;
                result = action == StoreAction.Buy ? await BuyAsync(db, me, owner.CharacterId, id, cancellationToken) : (true, "");
                break;
            default: result = (false, "Ação de loja desconhecida."); break;
        }

        await db.Entry(me).ReloadAsync(cancellationToken);
        var bag = await db.Items.Where(i => i.CharacterId == characterId).ToListAsync(cancellationToken);
        return (result.Item1, result.Item2, await ViewAsync(db, viewOwner, cancellationToken), ItemService.Snapshot(me, bag));
    }

    private (bool, string) Edit(Guid ownerId, Func<Store, (bool, string)> change)
    {
        lock (_lock)
        {
            if (!_stores.TryGetValue(ownerId, out var s)) _stores[ownerId] = s = new Store();
            if (s.Open) return (false, "Feche a loja pra mexer na vitrine.");
            return change(s);
        }
    }

    private async Task<(bool, string)> SetItemAsync(MuDbContext db, Character me, Guid itemId, long price, CancellationToken cancellationToken)
    {
        if (price < 1 || price > MaxPrice) return (false, "Ponha um preço em Zen (de 1 a 2 bilhões).");
        if (trades?.IsOffered(itemId) == true) return (false, TradeRules.OfferedLock); // decisão #110
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CharacterId == me.Id, cancellationToken);
        if (item is null) return (false, "Item não encontrado.");
        if (TradeRules.OfferProblem(item) is { } problem) return (false, problem);
        List<Guid> current;
        lock (_lock) current = _stores.TryGetValue(me.Id, out var s) ? s.Items.ToList() : [];
        if (!current.Contains(itemId))
        {
            var shown = await db.Items.Where(i => current.Contains(i.Id)).ToListAsync(cancellationToken);
            if (TradeRules.Layout(shown.Append(item)) is null) return (false, "Não cabe mais nada na vitrine.");
        }
        var name = ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? AncientRules.Name(t.Name, item.Options) : "Item";
        return Edit(me.Id, s =>
        {
            if (!s.Items.Contains(itemId)) s.Items.Add(itemId);
            s.Prices[itemId] = price;
            return (true, $"{name} na vitrine por {price:N0} Zen.");
        });
    }

    private (bool, string) OpenStore(Character me, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) name = $"Loja de {me.Name}";
        if (name.Length > NameMaxLength) name = name[..NameMaxLength];
        if (world.Info(me.Id) is not { } here || here.Dead) return (false, "Não dá pra abrir a loja agora.");
        lock (_lock)
        {
            if (!_stores.TryGetValue(me.Id, out var s) || s.Items.Count == 0) return (false, "Ponha pelo menos um item na vitrine.");
            s.Name = name;
            s.Open = true;
        }
        world.UpdateStore(me.Id, name);
        return (true, $"Loja \"{name}\" aberta! Se você andar, ela fecha.");
    }

    private async Task<(bool, string)> BuyAsync(MuDbContext db, Character buyer, Guid ownerId, Guid itemId, CancellationToken cancellationToken)
    {
        if (ownerId == buyer.Id) return (false, "Essa loja é sua.");
        long price;
        lock (_lock)
        {
            if (!_stores.TryGetValue(ownerId, out var s) || !s.Open || !s.Prices.TryGetValue(itemId, out price)) return (false, "Esse item não está mais à venda.");
        }
        if (world.Info(buyer.Id) is not { } a || world.Info(ownerId) is not { } b || a.MapId != b.MapId
            || (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) > TradeRules.MaxDistance * TradeRules.MaxDistance)
            return (false, "Chegue mais perto da loja.");
        if (buyer.Zen < price) return (false, $"Zen insuficiente: custa {price:N0}.");

        var owner = await db.Characters.FirstAsync(c => c.Id == ownerId, cancellationToken);
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == itemId && i.CharacterId == ownerId, cancellationToken);
        if (item is null || TradeRules.OfferProblem(item) is not null)
        {
            lock (_lock) if (_stores.TryGetValue(ownerId, out var s)) { s.Items.Remove(itemId); s.Prices.Remove(itemId); }
            return (false, "Esse item não está mais à venda.");
        }
        var buyerItems = await db.Items.Where(i => i.CharacterId == buyer.Id).ToListAsync(cancellationToken);
        if (TradeRules.PlanReceive(buyerItems, [], [item]) is not { } plan) return (false, "Sem espaço na mochila.");

        (item.CharacterId, item.GridX, item.GridY) = (buyer.Id, plan[item.Id].X, plan[item.Id].Y);
        buyer.Zen -= price;
        owner.Zen += price;
        await db.SaveChangesAsync(cancellationToken);
        var name = ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? AncientRules.Name(t.Name, item.Options) : "Item";
        bool empty;
        lock (_lock)
        {
            var s = _stores[ownerId];
            s.Items.Remove(itemId);
            s.Prices.Remove(itemId);
            empty = s.Items.Count == 0;
        }
        world.EnqueueChat([ownerId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"{buyer.Name} comprou {name} por {price:N0} Zen."));
        if (empty) Close(ownerId);
        logger.LogInformation("Loja: {Buyer} comprou {Item} de {Owner} por {Price} Zen.", buyer.Name, name, owner.Name, price);
        return (true, $"Comprou {name} por {price:N0} Zen.");
    }

    private async Task<StoreView> ViewAsync(MuDbContext db, Guid ownerId, CancellationToken cancellationToken)
    {
        Store? store;
        List<Guid> ids;
        lock (_lock)
        {
            _stores.TryGetValue(ownerId, out store);
            ids = store?.Items.ToList() ?? [];
        }
        if (store is null) return StoreView.Empty;
        var items = await db.Items.Where(i => ids.Contains(i.Id) && i.CharacterId == ownerId).ToListAsync(cancellationToken);
        var ordered = ids.Select(id => items.Find(i => i.Id == id)).OfType<Item>().ToList();
        var layout = TradeRules.Layout(ordered) ?? new Dictionary<Guid, (int X, int Y)>();
        var owner = world.Info(ownerId)?.Name ?? "";
        Dictionary<Guid, long> prices;
        lock (_lock) prices = new Dictionary<Guid, long>(store.Prices);
        return new StoreView(store.Open, store.Name, owner,
            new InventorySnapshot(0, ordered.Where(i => layout.ContainsKey(i.Id)).Select(i => ItemService.ToInfo(i) with { GridX = layout[i.Id].X, GridY = layout[i.Id].Y }).ToList()),
            prices);
    }
}
