using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Item caído no chão de um mapa (decisão #63). Posição em unidades lógicas do mapa (0-999).</summary>
public sealed record GroundItem(
    Guid GroundId, int MapId, int X, int Y, int TemplateId, int UpgradeLevel, bool IsExcellent,
    DateTimeOffset DroppedAt, Guid? ReservedFor, DateTimeOffset ReservedUntil, int Quantity = 1,
    int Options = 0, int Durability = DurabilityRules.Full, // decisão #90
    long Zen = 0) // drop de Zen (pedido do Diretor de 2026-12-09): pilha com TemplateId = ItemCatalog.ZenTemplateId
{
    public bool IsZen => TemplateId == ItemCatalog.ZenTemplateId;
}

/// <summary>
/// Itens no chão (decisão #63, Era 2) — efêmeros em memória, como no MU: somem depois de
/// <see cref="Lifetime"/> e não sobrevivem a reinício do servidor. Drop de monstro fica reservado
/// pra quem matou por <see cref="OwnerPriority"/>; item largado pelo jogador fica livre na hora.
/// </summary>
public sealed class GroundItemRegistry(Func<DateTimeOffset>? clock = null)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan OwnerPriority = TimeSpan.FromSeconds(15);

    /// <summary>Distância máxima (unidades lógicas) entre o personagem e o item pra conseguir pegar — 25 = 3 m.</summary>
    public const int PickUpRange = 25;

    /// <summary>
    /// A lista do chão (1131) só leva o que está perto do personagem — o mesmo raio dos monstros (#118) — e no máximo
    /// <see cref="MaxListed"/> entradas, as mais próximas: com Zen em todo abate a lista do mapa inteiro passaria do teto
    /// de 65.535 bytes do pacote e derrubaria a conexão. 300 entradas cabem com folga mesmo com nomes longos.
    /// </summary>
    public const float ViewRange = MonsterWorld.MonsterViewRange;
    public const int MaxListed = 300;

    /// <summary>
    /// Teto de pilhas de Zen por mapa (revisão de QA do drop de Zen, 2026-12-09): passando dele, a pilha de Zen mais antiga
    /// do mapa sai. Item nunca é descartado por este teto. Com o sumiço em 2 min, 2.000 pilhas são ~17 abates com Zen por
    /// segundo num mapa só — longe do jogo normal; o teto só segura a memória e o custo da lista num abuso.
    /// </summary>
    public const int MaxZenPilesPerMap = 2000;

    /// <summary>A limpeza de todos os mapas roda no máximo uma vez a cada este intervalo; o mapa pedido é limpo sempre.</summary>
    private static readonly TimeSpan GlobalPurgeInterval = TimeSpan.FromSeconds(1);

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<int, MapGround> _maps = new(); // índice por mapa: cada pedido olha só o mapa do personagem
    private readonly Lock _lock = new();
    private DateTimeOffset _lastGlobalPurge = DateTimeOffset.MinValue;

    /// <summary>O chão de um mapa: as entradas e a fila das pilhas de Zen pela ordem em que caíram (para o teto).</summary>
    private sealed class MapGround
    {
        public readonly Dictionary<Guid, GroundItem> Items = new();
        private readonly Queue<Guid> _zenOrder = new();
        private int _zenCount;

        public void Add(GroundItem item)
        {
            Remove(item.GroundId);
            Items[item.GroundId] = item;
            if (!item.IsZen) return;
            _zenCount++;
            _zenOrder.Enqueue(item.GroundId);
        }

        public bool Remove(Guid id)
        {
            if (!Items.Remove(id, out var old)) return false;
            if (old.IsZen) _zenCount--;
            return true;
        }

        public void CapZen(int max)
        {
            while (_zenCount > max && _zenOrder.TryDequeue(out var id))
                if (Items.TryGetValue(id, out var it) && it.IsZen) Remove(id);
            if (_zenOrder.Count > 2 * max + 64) // ids de pilhas já pegas ou vencidas: refaz a fila
            {
                _zenOrder.Clear();
                foreach (var z in Items.Values.Where(i => i.IsZen).OrderBy(i => i.DroppedAt)) _zenOrder.Enqueue(z.GroundId);
            }
        }

        public void Purge(DateTimeOffset now)
        {
            foreach (var expired in Items.Values.Where(i => now - i.DroppedAt > Lifetime).Select(i => i.GroundId).ToList())
                Remove(expired);
        }
    }

    private MapGround MapOf(int mapId)
    {
        if (!_maps.TryGetValue(mapId, out var map)) _maps[mapId] = map = new MapGround();
        return map;
    }

    /// <summary>Guarda uma entrada (sob a trava), aplicando o teto de Zen do mapa.</summary>
    private void Put(GroundItem item)
    {
        lock (_lock)
        {
            var map = MapOf(item.MapId);
            map.Add(item);
            if (item.IsZen) map.CapZen(MaxZenPilesPerMap);
        }
    }

    /// <summary>Limpa as vencidas do mapa pedido e, no máximo uma vez por segundo, as de todos os mapas (sob a trava).</summary>
    private MapGround? Purged(int mapId)
    {
        var now = _clock();
        if (now - _lastGlobalPurge >= GlobalPurgeInterval || now < _lastGlobalPurge)
        {
            _lastGlobalPurge = now;
            foreach (var m in _maps.Values) m.Purge(now);
        }
        if (!_maps.TryGetValue(mapId, out var map)) return null;
        map.Purge(now);
        return map;
    }

    public GroundItem Drop(int mapId, int x, int y, int templateId, int upgradeLevel, bool isExcellent, Guid? reservedFor = null, int quantity = 1,
        int options = 0, int durability = DurabilityRules.Full)
    {
        var now = _clock();
        var item = new GroundItem(Guid.NewGuid(), mapId, Math.Clamp(x, 0, MapCatalog.SizeOf(mapId) - 1), Math.Clamp(y, 0, MapCatalog.SizeOf(mapId) - 1), templateId, upgradeLevel, isExcellent,
            now, reservedFor, reservedFor is null ? now : now + OwnerPriority, Math.Max(1, quantity), options, durability);
        Put(item);
        return item;
    }

    /// <summary>
    /// Pilha de Zen do monstro morto (pedido do Diretor de 2026-12-09): mesma reserva e mesmo sumiço do item (#63).
    /// Quantia zero ou negativa não cria nada.
    /// </summary>
    public GroundItem? DropZen(int mapId, int x, int y, long amount, Guid? reservedFor)
    {
        if (amount <= 0) return null;
        var now = _clock();
        var size = MapCatalog.SizeOf(mapId);
        var pile = new GroundItem(Guid.NewGuid(), mapId, Math.Clamp(x, 0, size - 1), Math.Clamp(y, 0, size - 1), ItemCatalog.ZenTemplateId, 0, false,
            now, reservedFor, reservedFor is null ? now : now + OwnerPriority, (int)Math.Min(amount, int.MaxValue), Zen: amount);
        Put(pile);
        return pile;
    }

    /// <summary>O que o personagem em (x, y) enxerga no chão: até <see cref="ViewRange"/>, as <see cref="MaxListed"/> mais próximas.</summary>
    public IReadOnlyList<GroundItem> ListNear(int mapId, int x, int y)
    {
        lock (_lock)
        {
            if (Purged(mapId) is not { } map) return [];
            return map.Items.Values
                .Select(i => (Item: i, D2: (double)(i.X - x) * (i.X - x) + (double)(i.Y - y) * (i.Y - y)))
                .Where(e => e.D2 <= (double)ViewRange * ViewRange)
                .OrderBy(e => e.D2).ThenBy(e => e.Item.DroppedAt)
                .Take(MaxListed)
                .Select(e => e.Item)
                .ToList();
        }
    }

    public IReadOnlyList<GroundItem> ListMap(int mapId)
    {
        lock (_lock)
        {
            return Purged(mapId) is { } map ? map.Items.Values.OrderBy(i => i.DroppedAt).ToList() : [];
        }
    }

    /// <summary>
    /// Tira o item do chão se o personagem pode pegá-lo agora (mesmo mapa, perto, sem reserva de outro). A pilha de Zen
    /// segue a mesma reserva do item, só de quem matou (#63; o Diretor tirou a divisão na party em 2026-12-09).
    /// </summary>
    public (bool Success, string Message, GroundItem? Item) TryTake(Guid groundId, Guid characterId, int mapId, int x, int y)
    {
        lock (_lock)
        {
            if (Purged(mapId) is not { } map || !map.Items.TryGetValue(groundId, out var item))
                return (false, "Esse item não está mais no chão.", null);

            var dx = item.X - x;
            var dy = item.Y - y;
            if (dx * dx + dy * dy > PickUpRange * PickUpRange)
                return (false, "Chegue mais perto do item pra pegar.", null);

            if (item.ReservedFor is { } owner && owner != characterId && _clock() < item.ReservedUntil)
                return (false, "Esse item ainda está reservado pra quem derrotou o monstro.", null);

            map.Remove(groundId);
            return (true, "OK", item);
        }
    }

    /// <summary>Devolve um item ao chão sem mexer na posição/reserva (usado quando a mochila está cheia na hora de pegar).</summary>
    public void Restore(GroundItem item)
    {
        Put(item);
    }

    /// <summary>
    /// Põe no chão o que o monstro deixou (<see cref="ZenDropRules.Roll"/>): os itens espalhados até 4 unidades em volta de
    /// (x, y), como antes, e a pilha de Zen em (x, y), reservados para <paramref name="owner"/>. <paramref name="zen"/> é a
    /// quantia já com o +40% do item quando ele vale. Devolve o nome do item comum que caiu, para a mensagem do abate.
    /// </summary>
    public (string? DropName, bool DropExcellent) DropLoot(KillLoot loot, long zen, int mapId, int x, int y, Guid owner, Random random)
    {
        foreach (var (dropId, dropLevel) in loot.InvasionItems) // decisão #115
            Drop(mapId, x + random.Next(-4, 5), y + random.Next(-4, 5), dropId, dropLevel, false, reservedFor: owner);
        if (loot.QuestItem is { } questItem) // decisão #87
            Drop(mapId, x, y, questItem, 0, false, reservedFor: owner);
        string? name = null;
        var excellent = false;
        if (loot.Drop is { } drop) // decisão #25; desde a #63 no chão, reservado por 15 s
        {
            var options = ItemOptions.RollDrop(drop.TemplateId, drop.IsExcellent, random);
            Drop(mapId, x + random.Next(-4, 5), y + random.Next(-4, 5), drop.TemplateId, drop.Level, drop.IsExcellent, reservedFor: owner, options: options);
            (name, excellent) = (AncientRules.Name(ItemCatalog.Templates[drop.TemplateId].Name, options), drop.IsExcellent); // #93
        }
        DropZen(mapId, x, y, zen, owner);
        return (name, excellent);
    }
}
