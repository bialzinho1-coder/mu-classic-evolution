using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Durabilidade e conserto dos itens (decisão #89, Era 10a), como no original (referência de leitura: OpenMU,
/// licença MIT). A arma gasta batendo; as peças de armadura, o escudo e as asas gastam apanhando. Abaixo de 50% o
/// item dá 80% dos atributos, abaixo de 30% dá 70%, abaixo de 20% dá 50% e quebrado (0) não dá nada — mas não some.
/// Conserta no NPC que vende equipamento (Hanzo, Pasi, Elf Lala, Eo) ou na mochila, 2,5× mais caro.
/// <para>
/// O item guarda a durabilidade atual; o valor de fábrica (255) quer dizer "cheio" — a durabilidade de verdade é
/// sempre limitada ao máximo do item. Arquivo compartilhado com o cliente.
/// </para>
/// </summary>
public static class DurabilityRules
{
    /// <summary>Durabilidade guardada num item novo/cheio (vira o máximo do item).</summary>
    public const int Full = 255;

    /// <summary>Durabilidade a mais por +nível (original, +0 a +15).</summary>
    private static readonly int[] PerLevel = [0, 1, 2, 3, 4, 6, 8, 10, 12, 14, 17, 21, 26, 32, 39, 47];

    /// <summary>NPCs que consertam (os que vendem equipamento).</summary>
    public static readonly HashSet<int> RepairNpcs = [1, 5, 6, 9];

    /// <summary>Quantos golpes dados, em média, gastam 1 ponto da arma; quantos golpes levados gastam 1 ponto de uma peça (próprio).</summary>
    public const int HitsPerWeaponPoint = 40;
    public const int HitsPerArmorPoint = 20;

    /// <summary>Itens que gastam: armas, escudo, peças de armadura e asas (flechas, pets, anéis e colar não).</summary>
    public static bool Wears(ItemTemplate t) =>
        t.TemplateId != ArcheryRules.Arrows && t.TemplateId != PetRules.Raven &&
        t.Slot is EquipmentSlot.WeaponRight or EquipmentSlot.WeaponLeft or EquipmentSlot.Helm or EquipmentSlot.Armor
            or EquipmentSlot.Pants or EquipmentSlot.Gloves or EquipmentSlot.Boots or EquipmentSlot.Wings;

    /// <summary>
    /// Durabilidade de fábrica (própria — a referência não traz os valores por item): armas 22 + nível/6,
    /// peças de armadura e escudo 20 + nível/8, asas 150.
    /// </summary>
    public static int BaseDurability(ItemTemplate t) => !Wears(t) ? 0 : t.Slot switch
    {
        EquipmentSlot.Wings => 150,
        EquipmentSlot.WeaponRight => 22 + t.LevelRequirement / 6,
        _ => 20 + t.LevelRequirement / 8,
    };

    /// <summary>Durabilidade máxima: a de fábrica + a do +nível (+15 se Excelente), até 255.</summary>
    public static int Max(int templateId, int upgradeLevel, bool excellent) =>
        !ItemCatalog.Templates.TryGetValue(templateId, out var t) || !Wears(t) ? 0
            : Math.Min(255, BaseDurability(t) + PerLevel[Math.Clamp(upgradeLevel, 0, 15)] + (excellent ? 15 : 0));

    /// <summary>Quanto dos atributos o item ainda dá (original: 1 / 0,8 / 0,7 / 0,5 / 0).</summary>
    public static double Factor(int current, int max)
    {
        if (max <= 0) return 1;
        if (current <= 0) return 0;
        var ratio = (double)current / max;
        return ratio < 0.2 ? 0.5 : ratio < 0.3 ? 0.7 : ratio < 0.5 ? 0.8 : 1;
    }

#if !GODOT // a entidade Item só existe no servidor
    public static int Max(Item item) => Max(item.TemplateId, item.UpgradeLevel, item.IsExcellent);

    /// <summary>Durabilidade atual (o guardado, limitado ao máximo).</summary>
    public static int Current(Item item) => Math.Clamp(item.Durability, 0, Max(item));

    public static double Factor(Item item) => Factor(Current(item), Max(item));

    /// <summary>Dano da arma, já com a durabilidade.</summary>
    public static int WeaponDamage(ItemTemplate t, Item item, Random random) =>
        (int)((ItemCatalog.EffectiveDamage(t, item.UpgradeLevel, random) + ItemOptions.LifeBonus(item.Options)) * Factor(item)); // + Joia da Vida (#90)

    /// <summary>Defesa da peça, já com a durabilidade.</summary>
    public static int Defense(ItemTemplate t, Item item) =>
        (int)((ItemCatalog.EffectiveDefense(t, item.UpgradeLevel) + (t.BaseDefense > 0 && !WingRules.IsWing(t.TemplateId) ? ItemOptions.LifeBonus(item.Options) : 0)) * Factor(item));

    /// <summary>Gasta 1 ponto (se ainda tem). Devolve true se mudou.</summary>
    public static bool Wear(Item item)
    {
        var current = Current(item);
        if (current <= 0 || Max(item) <= 0) return false;
        item.Durability = current - 1;
        return true;
    }

    /// <summary>
    /// A arma equipada gasta, às vezes, num golpe que acertou. Devolve a arma se gastou. Com duas armas (Diretor,
    /// 2026-12-09, como no original), cada golpe gasta uma das duas, sorteada (<see cref="DualWieldRules.PickWeaponToWear"/>).
    /// </summary>
    public static Item? WearWeapon(IEnumerable<Item> items, Random random)
    {
        // Diretor, 2026-12-09: arma quebrada não conta como segunda arma — todo o desgaste vai para a inteira.
        var weapons = DualWieldRules.CountingWeapons(DualWieldRules.EquippedWeapons(items), DualWieldRules.IsBroken);
        if (weapons.Count == 0 || random.NextDouble() >= 1.0 / HitsPerWeaponPoint) return null;
        var weapon = DualWieldRules.PickWeaponToWear(weapons, random)!;
        return Wear(weapon) ? weapon : null;
    }

    /// <summary>Uma peça de defesa equipada, ao acaso, gasta 1 ponto (o sorteio de "se gasta" é feito por quem chama). Arma, em qualquer mão, não entra.</summary>
    public static Item? WearRandomArmor(IEnumerable<Item> items, Random random)
    {
        var pieces = items.Where(i => i.EquippedSlot is not null and not EquipmentSlot.WeaponRight && !DualWieldRules.IsWeapon(i.TemplateId)
                                      && ItemCatalog.Templates.TryGetValue(i.TemplateId, out var t) && Wears(t) && Current(i) > 0).ToList();
        if (pieces.Count == 0) return null;
        var piece = pieces[random.Next(0, pieces.Count)];
        return Wear(piece) ? piece : null;
    }

#endif

    /// <summary>
    /// Preço do conserto (original): 3 × B^0,75 × (parte que falta) + 1, com B = o que o NPC paga pelo item;
    /// ×1,4 se quebrado; ×2,5 consertando na mochila (sem NPC).
    /// </summary>
    public static long RepairPrice(int templateId, int upgradeLevel, bool excellent, int current, bool atNpc)
    {
        var max = Max(templateId, upgradeLevel, excellent);
        if (max <= 0 || current >= max) return 0;
        double basePrice = Math.Max(1, ShopCatalog.SellPriceOf(templateId, upgradeLevel, excellent, 1));
        var price = 3 * Math.Pow(basePrice, 0.75) * (1 - (double)Math.Max(0, current) / max) + 1;
        if (current <= 0) price *= 1.4;
        if (!atNpc) price *= 2.5;
        return Round((long)price);
    }

#if !GODOT
    public static long RepairPrice(Item item, bool atNpc) => RepairPrice(item.TemplateId, item.UpgradeLevel, item.IsExcellent, Current(item), atNpc);
#endif

    /// <summary>Arredonda como o original (de 100 em 100 a partir de 1000, de 10 em 10 a partir de 100).</summary>
    private static long Round(long price) => price >= 1000 ? price / 100 * 100 : price >= 100 ? price / 10 * 10 : price;
}
