namespace MuClassicEvolution.Server.Persistence;

public readonly record struct ItemTemplate(
    int TemplateId, string Name, EquipmentSlot Slot, int MinDamage, int MaxDamage, int BaseDefense, int LevelRequirement,
    AttributeType RequiredAttribute = AttributeType.None, int RequiredAttributeAmount = 0,
    CharacterClass? RequiredClass = null);

/// <summary>
/// Catálogo de itens (decisão #25, revisado nas decisões #38-#41, Documentation/COMBAT_AND_ITEMS.md).
/// Nomes e conceitos são criação própria do projeto, não cópia de nenhum asset/dado do Mu-Linux
/// (decisão #9). Dano de arma é uma faixa (MinDamage-MaxDamage), não um valor fixo — decisão #41,
/// Opção B: essa faixa é a variância do golpe, substituindo o multiplicador aleatório final que
/// `CombatFormulas.ComputeDamage` tinha antes.
/// </summary>
public static class ItemCatalog
{
    public static readonly Dictionary<int, ItemTemplate> Templates = new()
    {
        [1] = new ItemTemplate(1, "Espada Curta", EquipmentSlot.WeaponRight, MinDamage: 12, MaxDamage: 18, BaseDefense: 0, LevelRequirement: 1),
        [2] = new ItemTemplate(2, "Armadura de Couro", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 10, LevelRequirement: 1),
        [3] = new ItemTemplate(3, "Elmo de Couro", EquipmentSlot.Helm, MinDamage: 0, MaxDamage: 0, BaseDefense: 5, LevelRequirement: 1),
        [4] = new ItemTemplate(4, "Botas de Couro", EquipmentSlot.Boots, MinDamage: 0, MaxDamage: 0, BaseDefense: 3, LevelRequirement: 1),
        [5] = new ItemTemplate(5, "Luvas de Couro", EquipmentSlot.Gloves, MinDamage: 0, MaxDamage: 0, BaseDefense: 3, LevelRequirement: 1),

        /// <summary>Ticket consumível do Devil Square (decisão #25/#30, Documentation/COMBAT_AND_ITEMS.md).</summary>
        [6] = new ItemTemplate(6, "Convite do Diabo", EquipmentSlot.Consumable, MinDamage: 0, MaxDamage: 0, BaseDefense: 0, LevelRequirement: 1),

        /// <summary>Exemplo de Asas (decisão #34) — alimenta o Shield Defense junto com um escudo.</summary>
        [14] = new ItemTemplate(14, "Asas Iniciais", EquipmentSlot.Wings, MinDamage: 0, MaxDamage: 0, BaseDefense: 8, LevelRequirement: 10),

        /// <summary>Exemplo de Escudo no slot WeaponLeft (decisão #34) — alimenta o Shield Defense.</summary>
        [15] = new ItemTemplate(15, "Escudo de Ferro", EquipmentSlot.WeaponLeft, MinDamage: 0, MaxDamage: 0, BaseDefense: 10, LevelRequirement: 10),

        // Peça "Armadura" do set Endgame de cada classe moderna (decisão #38/#39), travada por classe
        // (RequiredClass) — exemplo único por classe, não o set completo de 5 peças ainda (pendência).
        [17] = new ItemTemplate(17, "Set do Duelista Élfico - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.GrowLancer),
        [18] = new ItemTemplate(18, "Set do Guardião Rúnico - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.RuneMage),
        [19] = new ItemTemplate(19, "Set do Executor - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.Slayer),
        [20] = new ItemTemplate(20, "Set do Artilheiro Arcano - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.GunCrusher),
        [21] = new ItemTemplate(21, "Set da Luz Suprema - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.WhiteWizard),
        [22] = new ItemTemplate(22, "Set do Espelho Sombrio - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Strength, 912, CharacterClass.IllusionKnight),
        [23] = new ItemTemplate(23, "Set do Alquimista Supremo - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.Alchemist),
        [24] = new ItemTemplate(24, "Set de Lemuria - Armadura", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 105, LevelRequirement: 380, AttributeType.Energy, 912, CharacterClass.Lemuria),

        // Armas das 8 classes modernas, 4 tiers cada (decisão #38/#41), valores exatos de
        // EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md §1/§4. IDs seguem o mesmo esquema por classe
        // usado em SKILLS_CLASSES_MODERNAS_LVL400.md (1xx=Grow Lancer, 2xx=Rune Mage, ...).

        // Grow Lancer (STR)
        [101] = new ItemTemplate(101, "Adaga de Aço", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [102] = new ItemTemplate(102, "Florete Afiado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [103] = new ItemTemplate(103, "Machadinha Sombria", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [104] = new ItemTemplate(104, "Florete Élfico Lendário", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Rune Mage (ENE)
        [201] = new ItemTemplate(201, "Maça de Pedra Rúnica", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [202] = new ItemTemplate(202, "Maça Gravada", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [203] = new ItemTemplate(203, "Maça do Círculo Arcano", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [204] = new ItemTemplate(204, "Maça Rúnica Ancestral", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // Slayer (STR)
        [301] = new ItemTemplate(301, "Lâmina Curta", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [302] = new ItemTemplate(302, "Lâmina Serrilhada", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [303] = new ItemTemplate(303, "Lâmina do Caçador", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [304] = new ItemTemplate(304, "Lâmina Veloz Suprema", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Gun Crusher (ENE)
        [401] = new ItemTemplate(401, "Pistola de Faísca", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [402] = new ItemTemplate(402, "Arma de Chamas Menor", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [403] = new ItemTemplate(403, "Canhão de Gelo", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [404] = new ItemTemplate(404, "Arma de Fogo Mágica Suprema", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // White Wizard (ENE)
        [501] = new ItemTemplate(501, "Cajado de Madeira Sagrada", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [502] = new ItemTemplate(502, "Grimório da Luz Menor", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [503] = new ItemTemplate(503, "Cajado Radiante", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [504] = new ItemTemplate(504, "Cajado da Luz Suprema", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // Illusion Knight (STR)
        [601] = new ItemTemplate(601, "Lâmina do Enganador", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [602] = new ItemTemplate(602, "Espada Espectral", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [603] = new ItemTemplate(603, "Lâmina dos Mil Reflexos", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [604] = new ItemTemplate(604, "Espada Ilusória Suprema", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Alchemist (ENE)
        [701] = new ItemTemplate(701, "Bastão de Vidro", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [702] = new ItemTemplate(702, "Bastão com Frascos", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [703] = new ItemTemplate(703, "Bastão Alquímico Instável", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [704] = new ItemTemplate(704, "Bastão Alquímico Supremo", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // Lemuria (ENE)
        [801] = new ItemTemplate(801, "Esfera Opaca", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [802] = new ItemTemplate(802, "Orbe Gravado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [803] = new ItemTemplate(803, "Orbe de Convergência", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [804] = new ItemTemplate(804, "Orbe Arcano Supremo", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),
    };

    /// <summary>Upgrade de item (+0 a +15, decisão #25): bônus fixo por nível.</summary>
    public const int DamageBonusPerUpgrade = 2;
    public const int DefenseBonusPerUpgrade = 3;

    /// <summary>
    /// Dano efetivo da arma: sorteia dentro de [MinDamage, MaxDamage] e soma o bônus de upgrade.
    /// Essa faixa é a variância do golpe (decisão #41, Opção B) — não existe mais nenhum
    /// multiplicador aleatório adicional em <see cref="CombatFormulas.ComputeDamage"/>.
    /// </summary>
    public static int EffectiveDamage(ItemTemplate template, int upgradeLevel, Random random) =>
        random.Next(template.MinDamage, template.MaxDamage + 1) + upgradeLevel * DamageBonusPerUpgrade;

    public static int EffectiveDefense(ItemTemplate template, int upgradeLevel) =>
        template.BaseDefense + upgradeLevel * DefenseBonusPerUpgrade;
}
