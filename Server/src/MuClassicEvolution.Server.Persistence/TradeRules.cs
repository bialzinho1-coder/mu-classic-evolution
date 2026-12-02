using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Troca entre jogadores (decisão #95, Era 12a), como no original: um convida (menu do jogador), o outro aceita; cada um
/// põe itens da mochila e Zen na sua metade da janela (grade 8×4, como no original); os dois apertam OK — e qualquer mudança
/// na oferta desfaz os dois OK. Fecha quando os dois confirmam e cabe tudo nas mochilas. Arquivo compartilhado com o cliente.
/// </summary>
public static class TradeRules
{
    /// <summary>Grade de cada lado da troca, como no original.</summary>
    public const int Columns = 8;
    public const int Rows = 4;

    /// <summary>Distância máxima pra trocar (próprio: ~12 m).</summary>
    public const float MaxDistance = 100f;

    /// <summary>Convite vale por 30 s (próprio).</summary>
    public const int InviteSeconds = 30;

    /// <summary>Decisão #110: o item oferecido fica preso na troca (no original ele sai da mochila pra janela da troca).</summary>
    public const string OfferedLock = "Esse item está na troca — tire ele da troca antes.";

#if !GODOT
    /// <summary>Por que esse item não entra na troca (nulo = entra).</summary>
    public static string? OfferProblem(Item item) =>
        item.EquippedSlot is not null ? "Tire o item do corpo antes de oferecer."
        : item.GridX is null ? "Esse item não está na mochila."
        : null;

    /// <summary>
    /// Cabe na grade da troca? Os itens oferecidos ficam arrumados por ordem de chegada na grade 8×4 (devolve a posição
    /// de cada um, ou nulo se não couber mais).
    /// </summary>
    public static Dictionary<Guid, (int X, int Y)>? Layout(IEnumerable<Item> offered)
    {
        var placed = new List<GridItem>();
        var result = new Dictionary<Guid, (int X, int Y)>();
        foreach (var item in offered)
        {
            var (w, h) = ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);
            if (InventoryGrid.FindFreeSpot(placed, w, h, null, Columns, Rows) is not { } spot) return null;
            placed.Add(new GridItem(item.Id, spot.X, spot.Y, w, h));
            result[item.Id] = spot;
        }
        return result;
    }

    /// <summary>
    /// Onde cada item recebido entra na mochila de quem recebe — contando que os itens que ele mesmo dá já saíram.
    /// Nulo = não cabe. Coloca os maiores primeiro.
    /// </summary>
    public static Dictionary<Guid, (int X, int Y)>? PlanReceive(IEnumerable<Item> receiverItems, IReadOnlyCollection<Guid> giving, IEnumerable<Item> incoming)
    {
        var bag = receiverItems
            .Where(i => i.EquippedSlot is null && i.GridX is not null && !giving.Contains(i.Id))
            .Select(i =>
            {
                var (w, h) = ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);
                return new GridItem(i.Id, i.GridX!.Value, i.GridY!.Value, w, h);
            })
            .ToList();
        var plan = new Dictionary<Guid, (int X, int Y)>();
        foreach (var item in incoming.OrderByDescending(i => ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t) ? ItemCatalog.SizeOf(t).Width * ItemCatalog.SizeOf(t).Height : 1))
        {
            var (w, h) = ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);
            if (InventoryGrid.FindFreeSpot(bag, w, h) is not { } spot) return null;
            bag.Add(new GridItem(item.Id, spot.X, spot.Y, w, h));
            plan[item.Id] = spot;
        }
        return plan;
    }
#endif
}
