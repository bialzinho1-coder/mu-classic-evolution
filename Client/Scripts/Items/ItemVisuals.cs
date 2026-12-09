using System.Collections.Generic;
using Godot;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Items;

/// <summary>Espaços de equipamento — mesmos números do EquipmentSlot do servidor.</summary>
public static class Slots
{
    public const int Helm = 1, Armor = 2, Pants = 3, Gloves = 4, Boots = 5, Wings = 6, Weapon = 7, Shield = 8,
        Pendant = 9, RingLeft = 10, RingRight = 11, Pet = 12, Consumable = 13;

    public static string Name(int slot) => slot switch
    {
        Helm => "Elmo", Armor => "Armadura", Pants => "Calça", Gloves => "Luvas", Boots => "Botas", Wings => "Asas",
        Weapon => "Arma", Shield => "Escudo", Pendant => "Colar", RingLeft or RingRight => "Anel", Pet => "Pet",
        Consumable => "Consumível", _ => "Item",
    };

    /// <summary>O item (pelo espaço a que pertence) entra nesse espaço? Anel serve nos dois dedos.</summary>
    public static bool Accepts(int equipmentSlot, int itemSlot)
    {
        if (itemSlot == Consumable || itemSlot == 0) return false;
        var isRing = itemSlot is RingLeft or RingRight;
        return isRing ? equipmentSlot is RingLeft or RingRight : equipmentSlot == itemSlot;
    }

    /// <summary>
    /// Como <see cref="Accepts(int, int)"/>, e a mão esquerda também aceita a arma que essa classe pode pôr nela (duas armas,
    /// Diretor 2026-12-09) — a mesma regra do servidor (<see cref="MuClassicEvolution.Server.Persistence.DualWieldRules.FitsSlot"/>).
    /// </summary>
    public static bool Accepts(int equipmentSlot, int itemSlot, int templateId, MuClassicEvolution.Server.Persistence.CharacterClass characterClass) =>
        Accepts(equipmentSlot, itemSlot)
        || equipmentSlot == Shield && MuClassicEvolution.Server.Persistence.ItemCatalog.Templates.TryGetValue(templateId, out var t)
            && MuClassicEvolution.Server.Persistence.DualWieldRules.FitsSlot(t, MuClassicEvolution.Server.Persistence.EquipmentSlot.WeaponLeft, characterClass);

    public static string AttributeName(int attribute) => attribute switch
    {
        1 => "Força", 2 => "Agilidade", 3 => "Vitalidade", 4 => "Energia", 5 => "Comando", _ => "",
    };
}

/// <summary>
/// As duas mãos no cliente (duas armas, Diretor 2026-12-09): só para avisar antes de pedir e para o modo offline — quem
/// decide online é o servidor (<c>InventoryRules.EquipItem</c>). As perguntas são as funções compartilhadas
/// (<see cref="DualWieldRules"/>, <see cref="ItemCatalog.IsTwoHanded"/>, <see cref="ShieldRules.IsShield"/>); a ordem e os textos
/// espelham <c>InventoryRules.TwoHandProblem</c>, que lê a entidade Item do banco e por isso não vem para o cliente.
/// </summary>
public static class HandRules
{
    /// <summary>
    /// Por que esse item não vai nesse espaço de mão, com o que está na outra mão (nulo = vai; espaços que não são de
    /// mão dão nulo). <paramref name="otherRight"/>/<paramref name="otherLeft"/> = o que fica nas mãos, sem o próprio item.
    /// </summary>
    public static string? Problem(int templateId, int slot, int? otherRight, int? otherLeft, CharacterClass characterClass)
    {
        if (slot is not (Slots.Weapon or Slots.Shield) || !ItemCatalog.Templates.TryGetValue(templateId, out var t)) return null;
        var isWeapon = DualWieldRules.IsWeapon(templateId);
        if (slot == Slots.Shield && isWeapon && DualWieldRules.LeftHandProblem(t, characterClass) is { } left) return left;
        if (slot == Slots.Weapon && ItemCatalog.IsTwoHanded(templateId) && otherLeft is { } l1 && ShieldRules.IsShield(l1))
            return $"{t.Name} usa as duas mãos: tire o escudo antes.";
        if (slot == Slots.Shield && ShieldRules.IsShield(templateId) && otherRight is { } r1 && ItemCatalog.IsTwoHanded(r1))
            return $"{ItemCatalog.Templates[r1].Name} usa as duas mãos: não dá pra usar escudo junto.";
        if (slot == Slots.Weapon && isWeapon && otherLeft is { } l2 && DualWieldRules.IsWeapon(l2) && !DualWieldRules.IsPairableWeapon(templateId))
            return ItemCatalog.IsTwoHanded(templateId)
                ? $"{t.Name} usa as duas mãos: tire a arma da mão esquerda antes."
                : $"{t.Name} não faz par com outra arma: tire a arma da mão esquerda antes.";
        if (slot == Slots.Shield && isWeapon && otherRight is { } r2 && DualWieldRules.IsWeapon(r2) && !DualWieldRules.IsPairableWeapon(r2))
            return ItemCatalog.IsTwoHanded(r2)
                ? $"{ItemCatalog.Templates[r2].Name} usa as duas mãos: não dá pra pôr arma na mão esquerda."
                : $"{ItemCatalog.Templates[r2].Name} não faz par com outra arma.";
        return null;
    }

    /// <summary>
    /// Troca com o ocupante (revisão de QA, 2026-12-09): o item sai de um espaço equipado (<paramref name="fromSlot"/>) para
    /// um ocupado; a peça que estava lá vai para o espaço que ele deixou e precisa servir nele — senão o servidor recusa
    /// (<c>InventoryRules.Equip</c>, "Desequipe a peça atual antes."). Ex.: arma da direita para a esquerda com escudo lá.
    /// Nulo = vai (ou não há troca entre espaços: o item vem da mochila, ou o espaço está vazio).
    /// </summary>
    public static string? OccupantSwapProblem(int fromSlot, int? occupantItemSlot, int occupantTemplateId, CharacterClass characterClass) =>
        fromSlot > 0 && occupantItemSlot is { } occupantSlot && !Slots.Accepts(fromSlot, occupantSlot, occupantTemplateId, characterClass)
            ? "Desequipe a peça atual antes." : null;

    /// <summary>
    /// "Usar" a arma sem dizer a mão, como o servidor (<c>InventoryRules.DefaultSlotFor</c>): vai para a direita se ela está
    /// vazia; se a direita tem arma que faz par, a esquerda está vazia e a classe pode, vai para a esquerda; senão, direita.
    /// </summary>
    public static int DefaultHand(int templateId, int? right, bool leftTaken, CharacterClass characterClass) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) && DualWieldRules.CanGoInLeftHand(t, characterClass)
        && right is { } r && DualWieldRules.IsPairableWeapon(r) && !leftTaken
            ? Slots.Shield
            : Slots.Weapon;
}

/// <summary>
/// Ícones e cores dos itens (decisão #63). Os ícones foram renderizados no Blender a partir das
/// peças do próprio herói (espada, elmo, armadura, luvas, calça, botas) e de modelos simples
/// feitos lá (escudo, asas, pergaminho, anel, colar) — ver Tools/Blender, cena "Icons".
/// </summary>
public static class ItemVisuals
{
    private static readonly Dictionary<string, Texture2D?> Cache = new();

    public static readonly Color NormalName = new(0.93f, 0.89f, 0.80f);
    public static readonly Color UpgradedName = new(0.55f, 0.75f, 1.0f);
    public static readonly Color ExcellentName = new(0.35f, 0.95f, 0.35f);
    /// <summary>Decisão #93: itens Ancient (nome e opções do set).</summary>
    public static readonly Color AncientName = new(0.35f, 0.85f, 1f);
    public static readonly Color Requirement = new(0.95f, 0.30f, 0.25f);

    /// <summary>Joias (decisão #70) aparecem com nome lilás no chão, pra se destacar como no MU.</summary>
    public static readonly Color JewelName = new(0.80f, 0.65f, 1.0f);

    /// <summary>Ícone do item: primeiro um específico do modelo (Assets/Icons/item_{id}.png — poções, decisão #68), senão o do espaço.</summary>
    public static Texture2D? Icon(int itemSlot, int templateId)
    {
        var specific = $"item_{templateId}";
        if (!Cache.TryGetValue(specific, out var texture))
        {
            texture = ResourceLoader.Exists($"res://Assets/Icons/{specific}.png") ? GD.Load<Texture2D>($"res://Assets/Icons/{specific}.png") : null;
            Cache[specific] = texture;
        }
        return texture ?? Icon(itemSlot);
    }

    public static Texture2D? Icon(int itemSlot)
    {
        var file = itemSlot switch
        {
            Slots.Helm => "helm", Slots.Armor => "armor", Slots.Pants => "pants", Slots.Gloves => "gloves",
            Slots.Boots => "boots", Slots.Wings => "wings", Slots.Weapon => "sword", Slots.Shield => "shield",
            Slots.Pendant => "pendant", Slots.RingLeft or Slots.RingRight => "ring", _ => "scroll",
        };
        if (!Cache.TryGetValue(file, out var texture))
        {
            texture = ResourceLoader.Exists($"res://Assets/Icons/{file}.png") ? GD.Load<Texture2D>($"res://Assets/Icons/{file}.png") : null;
            Cache[file] = texture;
        }
        return texture;
    }

    public static Color NameColor(bool excellent, int upgradeLevel) =>
        excellent ? ExcellentName : upgradeLevel >= 7 ? new Color(1f, 0.8f, 0.3f) : upgradeLevel > 0 ? UpgradedName : NormalName;

    public static string DisplayName(string name, bool excellent, int upgradeLevel) =>
        (excellent ? "Excelente " : "") + name + (upgradeLevel > 0 ? $" +{upgradeLevel}" : "");

    public static string DisplayName(InventoryItemData item) => DisplayName(item.Name, item.IsExcellent, item.UpgradeLevel);
}
