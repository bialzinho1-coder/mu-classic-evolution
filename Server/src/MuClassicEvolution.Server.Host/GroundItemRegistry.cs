using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Item caído no chão de um mapa (decisão #63). Posição em unidades lógicas do mapa (0-999).</summary>
public sealed record GroundItem(
    Guid GroundId, int MapId, int X, int Y, int TemplateId, int UpgradeLevel, bool IsExcellent,
    DateTimeOffset DroppedAt, Guid? ReservedFor, DateTimeOffset ReservedUntil, int Quantity = 1,
    int Options = 0, int Durability = DurabilityRules.Full); // decisão #90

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

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Dictionary<Guid, GroundItem> _items = new();
    private readonly Lock _lock = new();

    public GroundItem Drop(int mapId, int x, int y, int templateId, int upgradeLevel, bool isExcellent, Guid? reservedFor = null, int quantity = 1,
        int options = 0, int durability = DurabilityRules.Full)
    {
        var now = _clock();
        var item = new GroundItem(Guid.NewGuid(), mapId, Math.Clamp(x, 0, MapCatalog.SizeOf(mapId) - 1), Math.Clamp(y, 0, MapCatalog.SizeOf(mapId) - 1), templateId, upgradeLevel, isExcellent,
            now, reservedFor, reservedFor is null ? now : now + OwnerPriority, Math.Max(1, quantity), options, durability);
        lock (_lock) _items[item.GroundId] = item;
        return item;
    }

    public IReadOnlyList<GroundItem> ListMap(int mapId)
    {
        lock (_lock)
        {
            PurgeExpired();
            return _items.Values.Where(i => i.MapId == mapId).OrderBy(i => i.DroppedAt).ToList();
        }
    }

    /// <summary>Tira o item do chão se o personagem pode pegá-lo agora (mesmo mapa, perto, sem reserva de outro).</summary>
    public (bool Success, string Message, GroundItem? Item) TryTake(Guid groundId, Guid characterId, int mapId, int x, int y)
    {
        lock (_lock)
        {
            PurgeExpired();
            if (!_items.TryGetValue(groundId, out var item) || item.MapId != mapId)
                return (false, "Esse item não está mais no chão.", null);

            var dx = item.X - x;
            var dy = item.Y - y;
            if (dx * dx + dy * dy > PickUpRange * PickUpRange)
                return (false, "Chegue mais perto do item pra pegar.", null);

            if (item.ReservedFor is { } owner && owner != characterId && _clock() < item.ReservedUntil)
                return (false, "Esse item ainda está reservado pra quem derrotou o monstro.", null);

            _items.Remove(groundId);
            return (true, "OK", item);
        }
    }

    /// <summary>Devolve um item ao chão sem mexer na posição/reserva (usado quando a mochila está cheia na hora de pegar).</summary>
    public void Restore(GroundItem item)
    {
        lock (_lock) _items[item.GroundId] = item;
    }

    private void PurgeExpired()
    {
        var now = _clock();
        foreach (var expired in _items.Values.Where(i => now - i.DroppedAt > Lifetime).Select(i => i.GroundId).ToList())
            _items.Remove(expired);
    }
}
