namespace MuClassicEvolution.Server.Persistence;

public readonly record struct ItemTemplate(
    int TemplateId, string Name, EquipmentSlot Slot, int BaseDamage, int BaseDefense, int LevelRequirement,
    AttributeType RequiredAttribute = AttributeType.None, int RequiredAttributeAmount = 0,
    CharacterClass? RequiredClass = null);

/// <summary>
/// Catálogo inicial de itens (decisão #25, Documentation/COMBAT_AND_ITEMS.md) — esqueleto com
/// um item por poucos slots, não os 12 completos ainda (pendência). Nomes e conceitos são
/// criação própria do projeto, não cópia de nenhum asset/dado do Mu-Linux (decisão #9).
/// Itens 7-15 (decisão #34, CLASSES_MODERNAS_LVL400.md §1/§5): uma arma por classe "moderna",
/// mais Asas e Escudo de exemplo (necessários para o Shield Defense funcionar). Requisito de
/// atributo calculado pela curva da §5 (tier 1, nível 10): 10 × 1,2 × 1,0 ≈ 12.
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

        [7] = new ItemTemplate(7, "Florete Élfico", EquipmentSlot.WeaponRight, BaseDamage: 20, BaseDefense: 0, LevelRequirement: 10, AttributeType.Strength, 12),
        [8] = new ItemTemplate(8, "Maça Rúnica", EquipmentSlot.WeaponRight, BaseDamage: 18, BaseDefense: 0, LevelRequirement: 10, AttributeType.Energy, 12),
        [9] = new ItemTemplate(9, "Lâmina Veloz", EquipmentSlot.WeaponRight, BaseDamage: 22, BaseDefense: 0, LevelRequirement: 10, AttributeType.Strength, 12),
        [10] = new ItemTemplate(10, "Arma de Fogo Mágica", EquipmentSlot.WeaponRight, BaseDamage: 19, BaseDefense: 0, LevelRequirement: 10, AttributeType.Energy, 12),
        [11] = new ItemTemplate(11, "Cajado da Luz", EquipmentSlot.WeaponRight, BaseDamage: 17, BaseDefense: 0, LevelRequirement: 10, AttributeType.Energy, 12),
        [12] = new ItemTemplate(12, "Espada Ilusória", EquipmentSlot.WeaponRight, BaseDamage: 20, BaseDefense: 0, LevelRequirement: 10, AttributeType.Strength, 12),
        [13] = new ItemTemplate(13, "Bastão Alquímico", EquipmentSlot.WeaponRight, BaseDamage: 17, BaseDefense: 0, LevelRequirement: 10, AttributeType.Energy, 12),

        /// <summary>Arma de Lemuria (decisão #35) — 16ª classe, adicionada após a identidade das 7 originais.</summary>
        [16] = new ItemTemplate(16, "Orbe Arcano", EquipmentSlot.WeaponRight, BaseDamage: 18, BaseDefense: 0, LevelRequirement: 10, AttributeType.Energy, 12),

        /// <summary>Exemplo de Asas (decisão #34) — alimenta o Shield Defense junto com um escudo.</summary>
        [14] = new ItemTemplate(14, "Asas Iniciais", EquipmentSlot.Wings, BaseDamage: 0, BaseDefense: 8, LevelRequirement: 10),

        /// <summary>Exemplo de Escudo no slot WeaponLeft (decisão #34) — alimenta o Shield Defense.</summary>
        [15] = new ItemTemplate(15, "Escudo de Ferro", EquipmentSlot.WeaponLeft, BaseDamage: 0, BaseDefense: 10, LevelRequirement: 10),

        // Peça "Armadura" do set Endgame de cada classe moderna (decisão #38/#39), travada por classe
        // (RequiredClass) — exemplo único por classe, não o set completo de 5 peças ainda (pendência).
        [17] = new ItemTemplate(17, "Set do Duelista Élfico - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.GrowLancer),
        [18] = new ItemTemplate(18, "Set do Guardião Rúnico - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.RuneMage),
        [19] = new ItemTemplate(19, "Set do Executor - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.Slayer),
        [20] = new ItemTemplate(20, "Set do Artilheiro Arcano - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.GunCrusher),
        [21] = new ItemTemplate(21, "Set da Luz Suprema - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.WhiteWizard),
        [22] = new ItemTemplate(22, "Set do Espelho Sombrio - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.IllusionKnight),
        [23] = new ItemTemplate(23, "Set do Alquimista Supremo - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.Alchemist),
        [24] = new ItemTemplate(24, "Set de Lemuria - Armadura", EquipmentSlot.Armor, BaseDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.Lemuria),
    };

    /// <summary>Upgrade de item (+0 a +15, decisão #25): bônus fixo por nível.</summary>
    public const int DamageBonusPerUpgrade = 2;
    public const int DefenseBonusPerUpgrade = 3;

    public static int EffectiveDamage(ItemTemplate template, int upgradeLevel) =>
        template.BaseDamage + upgradeLevel * DamageBonusPerUpgrade;

    public static int EffectiveDefense(ItemTemplate template, int upgradeLevel) =>
        template.BaseDefense + upgradeLevel * DefenseBonusPerUpgrade;
}
