namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Regras de mochila e equipamento (decisão #63, Era 2), sem banco: operam na lista de itens já
/// carregada do personagem e só mudam os objetos em memória — quem chama decide se salva.
/// Separadas do ItemService pra serem testadas direto.
/// </summary>
public static class InventoryRules
{
    /// <summary>Move um item pra célula (x, y) da mochila — vale tanto pra reorganizar quanto pra desequipar.</summary>
    public static (bool Success, string Message) MoveToGrid(List<Item> items, Guid itemId, int x, int y)
    {
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");

        var (w, h) = SizeOf(item);
        if (!InventoryGrid.Fits(BagItems(items), w, h, x, y, item.Id))
            return (false, "O item não cabe nesse lugar da mochila.");

        var wasEquipped = item.EquippedSlot is not null;
        (item.EquippedSlot, item.GridX, item.GridY) = (null, x, y);
        return (true, wasEquipped ? $"{NameOf(item.TemplateId)} desequipado." : "Item movido.");
    }

    /// <summary>
    /// Equipa no espaço pedido. Se o espaço estiver ocupado, troca: a peça que sai vai pro lugar que
    /// o item novo deixou na mochila (ou pro primeiro livre); entre dois espaços (anéis), as peças
    /// trocam de espaço.
    /// </summary>
    public static (bool Success, string Message) Equip(Character character, List<Item> items, Guid itemId, EquipmentSlot slot)
    {
        var item = items.Find(i => i.Id == itemId);
        if (item is null) return (false, "Item não encontrado no seu inventário.");
        if (!ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template)) return (false, "Item com template desconhecido.");
        if (template.Slot == EquipmentSlot.Consumable) return (false, "Esse item é consumível — não pode ser equipado.");
        if (!ItemCatalog.FitsEquipmentSlot(template, slot)) return (false, "Esse item não vai nesse espaço de equipamento.");
        if (RequirementError(character, template) is { } error) return (false, error);
        if (item.EquippedSlot == slot) return (true, $"{template.Name} já está equipado.");

        var occupant = items.Find(i => i.EquippedSlot == slot && i.Id != item.Id);
        if (occupant is not null)
        {
            if (item.EquippedSlot is { } fromSlot)
            {
                if (!ItemCatalog.FitsEquipmentSlot(ItemCatalog.Templates[occupant.TemplateId], fromSlot))
                    return (false, "Desequipe a peça atual antes.");
                occupant.EquippedSlot = fromSlot;
            }
            else
            {
                var (ow, oh) = SizeOf(occupant);
                var bagWithoutItem = BagItems(items).Where(g => g.Id != item.Id).ToList();
                (int X, int Y)? spot = item.GridX is { } gx && item.GridY is { } gy && InventoryGrid.Fits(bagWithoutItem, ow, oh, gx, gy)
                    ? (gx, gy)
                    : InventoryGrid.FindFreeSpot(bagWithoutItem, ow, oh);
                if (spot is not { } s) return (false, "Sem espaço na mochila pra guardar a peça que você está trocando.");
                (occupant.EquippedSlot, occupant.GridX, occupant.GridY) = (null, s.X, s.Y);
            }
        }

        (item.EquippedSlot, item.GridX, item.GridY) = (slot, null, null);
        return (true, $"{template.Name} equipado.");
    }

    public static string? RequirementError(Character character, ItemTemplate template)
    {
        if (character.Level < template.LevelRequirement) return $"Requer nível {template.LevelRequirement} para equipar.";
        if (template.RequiredClass is { } cls && cls != character.Class) return $"Esse item é exclusivo da classe {cls}.";
        if (template.RequiredAttribute == AttributeType.None) return null;

        var value = template.RequiredAttribute switch
        {
            AttributeType.Strength => character.Strength,
            AttributeType.Agility => character.Agility,
            AttributeType.Vitality => character.Vitality,
            AttributeType.Energy => character.Energy,
            _ => int.MaxValue,
        };
        return value < template.RequiredAttributeAmount
            ? $"Requer {template.RequiredAttributeAmount} de {AttributeName(template.RequiredAttribute)} para equipar."
            : null;
    }

    public static string AttributeName(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => "Força",
        AttributeType.Agility => "Agilidade",
        AttributeType.Vitality => "Vitalidade",
        AttributeType.Energy => "Energia",
        _ => attribute.ToString(),
    };

    /// <summary>Espaço padrão de um item (anel: o esquerdo, ou o direito se o esquerdo já estiver ocupado).</summary>
    public static EquipmentSlot DefaultSlotFor(ItemTemplate template, List<Item> items)
    {
        if (template.Slot is not (EquipmentSlot.RingLeft or EquipmentSlot.RingRight)) return template.Slot;
        return items.Exists(i => i.EquippedSlot == EquipmentSlot.RingLeft) ? EquipmentSlot.RingRight : EquipmentSlot.RingLeft;
    }

    /// <summary>Itens sem lugar na mochila (de antes da Era 2) vão pro primeiro espaço livre. Devolve se mudou algo.</summary>
    public static bool PlaceUnplacedItems(List<Item> items)
    {
        var changed = false;
        foreach (var item in items.Where(i => i.EquippedSlot is null && (i.GridX is null || i.GridY is null)).ToList())
        {
            var (w, h) = SizeOf(item);
            if (InventoryGrid.FindFreeSpot(BagItems(items), w, h) is not { } spot) continue; // sem espaço: fica de fora até liberar
            (item.GridX, item.GridY) = (spot.X, spot.Y);
            changed = true;
        }
        return changed;
    }

    /// <summary>
    /// Defesa vinda do equipamento, como a <c>EventService</c> já fazia no PvP: soma das peças
    /// equipadas, menos armas e escudo (o escudo alimenta o Shield Defense, decisão #34).
    /// </summary>
    public static int EquippedArmorDefense(IEnumerable<Item> items) => items
        .Where(i => i.EquippedSlot is not null and not EquipmentSlot.WeaponRight and not EquipmentSlot.WeaponLeft)
        .Sum(i => ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t) ? ItemCatalog.EffectiveDefense(t, i.UpgradeLevel) : 0);

    public static List<GridItem> BagItems(IEnumerable<Item> items) => items
        .Where(i => i.EquippedSlot is null && i.GridX is not null && i.GridY is not null)
        .Select(i =>
        {
            var (w, h) = SizeOf(i);
            return new GridItem(i.Id, i.GridX!.Value, i.GridY!.Value, w, h);
        })
        .ToList();

    public static (int Width, int Height) SizeOf(Item item) =>
        ItemCatalog.Templates.TryGetValue(item.TemplateId, out var t) ? ItemCatalog.SizeOf(t) : (1, 1);

    public static string NameOf(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) ? t.Name : "Item desconhecido";
}
