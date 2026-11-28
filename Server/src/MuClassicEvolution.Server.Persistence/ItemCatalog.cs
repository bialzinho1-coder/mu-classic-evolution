namespace MuClassicEvolution.Server.Persistence;

public readonly record struct ItemTemplate(int TemplateId, string Name, EquipmentSlot Slot, int BaseDamage, int BaseDefense, int LevelRequirement);

/// <summary>
/// Catálogo inicial de itens (decisão #25, Documentation/COMBAT_AND_ITEMS.md) — esqueleto com
/// um item por poucos slots, não os 12 completos ainda (pendência). Nomes e conceitos são
/// criação própria do projeto, não cópia de nenhum asset/dado do Mu-Linux (decisão #9).
/// </summary>
public static class ItemCatalog
{
    public static readonly Dictionary<int, ItemTemplate> Templates = new()
    {
        [1] = new ItemTemplate(1, "Espada Curta", EquipmentSlot.WeaponRight, BaseDamage: 15, BaseDefense: 0, LevelRequirement: 1),
        [2] = new ItemTemplate(2, "Armadura de Couro", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 10, LevelRequirement: 1),
        [3] = new ItemTemplate(3, "Elmo de Couro", EquipmentSlot.Helm, BaseDamage: 0, BaseDefense: 5, LevelRequirement: 1),
        [4] = new ItemTemplate(4, "Botas de Couro", EquipmentSlot.Boots, BaseDamage: 0, BaseDefense: 3, LevelRequirement: 1),
        [5] = new ItemTemplate(5, "Luvas de Couro", EquipmentSlot.Gloves, BaseDamage: 0, BaseDefense: 3, LevelRequirement: 1),

        /// <summary>Ticket consumível do Devil Square (decisão #25/#30, Documentation/COMBAT_AND_ITEMS.md).</summary>
        [6] = new ItemTemplate(6, "Convite do Diabo", EquipmentSlot.Consumable, BaseDamage: 0, BaseDefense: 0, LevelRequirement: 1),
    };

    /// <summary>Upgrade de item (+0 a +15, decisão #25): bônus fixo por nível.</summary>
    public const int DamageBonusPerUpgrade = 2;
    public const int DefenseBonusPerUpgrade = 3;

    public static int EffectiveDamage(ItemTemplate template, int upgradeLevel) =>
        template.BaseDamage + upgradeLevel * DamageBonusPerUpgrade;

    public static int EffectiveDefense(ItemTemplate template, int upgradeLevel) =>
        template.BaseDefense + upgradeLevel * DefenseBonusPerUpgrade;
}
