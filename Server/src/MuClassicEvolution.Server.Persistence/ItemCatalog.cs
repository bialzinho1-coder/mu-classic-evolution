using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

public readonly record struct ItemTemplate(
    int TemplateId, string Name, EquipmentSlot Slot, int MinDamage, int MaxDamage, int BaseDefense, int LevelRequirement,
    AttributeType RequiredAttribute = AttributeType.None, int RequiredAttributeAmount = 0,
    CharacterClass? RequiredClass = null);

/// <summary>
/// Catálogo de itens (decisão #25, revisado nas decisões #38-#41 e #52, Documentation/COMBAT_AND_ITEMS.md).
/// Nomes e conceitos são criação própria do projeto, não cópia de nenhum asset/dado do Mu-Linux
/// (decisão #9). Dano de arma é uma faixa (MinDamage-MaxDamage), não um valor fixo — decisão #41,
/// Opção B: essa faixa é a variância do golpe, substituindo o multiplicador aleatório final que
/// `CombatFormulas.ComputeDamage` tinha antes. 64 armas no total (32 das 8 classes modernas +
/// 32 das 8 classes clássicas, decisão #52), mesma curva de dano/requisito dos 4 tiers.
/// </summary>
public static class ItemCatalog
{
    /// <summary>
    /// Pedido do Diretor de 2026-12-09 (drop de Zen): o Zen do monstro cai no chão como pilha e é pego como item
    /// (decisão #63). Na lista do chão (1131) a pilha vem com este modelo, que não existe em <see cref="Templates"/>,
    /// e com a quantia no campo de quantidade.
    /// </summary>
    public const int ZenTemplateId = -1;

    /// <summary>
    /// Chance de cair Zen num abate em que não saiu item nenhum ("Só cai o zen ou itens como no original", Diretor,
    /// 2026-12-09): 50%, a do original (referência de leitura: OpenMU, GameConfigurationInitializerBase). Usada pelo
    /// servidor (ZenDropRules.Roll) e pelo modo offline do cliente.
    /// </summary>
    public const double ZenDropChance = 0.5;

    /// <summary>Nome da pilha de Zen no chão, com o separador de milhar do português ("1.234 Zen").</summary>
    public static string ZenName(long amount) =>
        amount.ToString("#,0", new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "." }) + " Zen";

    /// <summary>Junta os sets de armadura por classe (decisão #80) ao catálogo.</summary>
    static ItemCatalog()
    {
        foreach (var template in ArmorSetRules.Templates()) Templates[template.TemplateId] = template;
        foreach (var template in ShieldRules.Templates()) Templates[template.TemplateId] = template; // decisão #92: escudos do original
    }

    public static readonly Dictionary<int, ItemTemplate> Templates = new()
    {
        [1] = new ItemTemplate(1, "Espada Curta", EquipmentSlot.WeaponRight, MinDamage: 12, MaxDamage: 18, BaseDefense: 0, LevelRequirement: 1),
        [2] = new ItemTemplate(2, "Armadura de Couro", EquipmentSlot.Armor, MinDamage: 0, MaxDamage: 0, BaseDefense: 10, LevelRequirement: 1),
        [3] = new ItemTemplate(3, "Elmo de Couro", EquipmentSlot.Helm, MinDamage: 0, MaxDamage: 0, BaseDefense: 5, LevelRequirement: 1),
        [4] = new ItemTemplate(4, "Botas de Couro", EquipmentSlot.Boots, MinDamage: 0, MaxDamage: 0, BaseDefense: 3, LevelRequirement: 1),
        [5] = new ItemTemplate(5, "Luvas de Couro", EquipmentSlot.Gloves, MinDamage: 0, MaxDamage: 0, BaseDefense: 3, LevelRequirement: 1),

        // Armas iniciais da Era 7a (decisão #78), como no MU original: o Dark Wizard começa com um
        // cajado e a Fairy Elf com um arco curto e uma pilha de flechas (ArcheryRules).
        [7] = new ItemTemplate(7, "Cajado Curto", EquipmentSlot.WeaponRight, MinDamage: 6, MaxDamage: 11, BaseDefense: 0, LevelRequirement: 1),
        [8] = new ItemTemplate(8, "Arco Curto", EquipmentSlot.WeaponRight, MinDamage: 8, MaxDamage: 13, BaseDefense: 0, LevelRequirement: 1),
        [9] = new ItemTemplate(9, "Flechas", EquipmentSlot.WeaponLeft, 0, 0, 0, 1),
        // Decisão #81: cetro inicial do Dark Lord.
        [10] = new ItemTemplate(10, "Cetro Simples", EquipmentSlot.WeaponRight, MinDamage: 7, MaxDamage: 12, BaseDefense: 0, LevelRequirement: 1),

        /// <summary>Ticket consumível do Devil Square (decisão #25/#30, Documentation/COMBAT_AND_ITEMS.md).</summary>
        [6] = new ItemTemplate(6, "Convite do Diabo", EquipmentSlot.Consumable, MinDamage: 0, MaxDamage: 0, BaseDefense: 0, LevelRequirement: 1),

        // Consumíveis da loja da Lumen (decisão #68) — efeito em ConsumableCatalog, preço em ShopCatalog.
        [30] = new ItemTemplate(30, "Maçã", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [31] = new ItemTemplate(31, "Poção de Vida Pequena", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [32] = new ItemTemplate(32, "Poção de Vida", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [33] = new ItemTemplate(33, "Poção de Mana Pequena", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [34] = new ItemTemplate(34, "Poção de Mana", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [35] = new ItemTemplate(35, "Pergaminho de Retorno", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [36] = new ItemTemplate(36, "Poção de SD Pequena", EquipmentSlot.Consumable, 0, 0, 0, 1), // decisão #105
        [37] = new ItemTemplate(37, "Poção de SD", EquipmentSlot.Consumable, 0, 0, 0, 1),

        // Joias de upgrade (decisão #70) — regras em JewelRules; não entram no sorteio de drop normal.
        [40] = new ItemTemplate(40, "Joia da Bênção", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [41] = new ItemTemplate(41, "Joia da Alma", EquipmentSlot.Consumable, 0, 0, 0, 1),

        // Máquina do Caos (decisão #71) — ingredientes que caem dos monstros e o que só sai da máquina.
        [42] = new ItemTemplate(42, "Joia do Caos", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [43] = new ItemTemplate(43, "Olho do Diabo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [44] = new ItemTemplate(44, "Chave do Diabo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [45] = new ItemTemplate(45, "Machado do Dragão do Caos", EquipmentSlot.WeaponRight, 30, 52, 0, 70, AttributeType.Strength, 110),
        [46] = new ItemTemplate(46, "Arco da Natureza do Caos", EquipmentSlot.WeaponRight, 30, 52, 0, 70, AttributeType.Strength, 110),
        [47] = new ItemTemplate(47, "Cajado do Relâmpago do Caos", EquipmentSlot.WeaponRight, 30, 52, 0, 70, AttributeType.Energy, 110),
        // Decisão #92: defesa das asas como no original (Satã 20, Céu e Elfa 10); quem usa cada uma está em ItemClassRules (Satã e Céu servem pro MG).
        [48] = new ItemTemplate(48, "Asas de Satã", EquipmentSlot.Wings, 0, 0, 20, 180, RequiredClass: CharacterClass.DarkKnight),
        [49] = new ItemTemplate(49, "Asas do Céu", EquipmentSlot.Wings, 0, 0, 10, 180, RequiredClass: CharacterClass.DarkWizard),
        [50] = new ItemTemplate(50, "Asas da Elfa", EquipmentSlot.Wings, 0, 0, 10, 100, RequiredClass: CharacterClass.FairyElf),

        // Decisão #92: asas de 2º nível e a Capa do Lorde (máquina do Caos, com a Pena de Loch ou o Brasão do Monarca).
        [3101] = new ItemTemplate(3101, "Asas dos Espíritos", EquipmentSlot.Wings, 0, 0, 30, 215, RequiredClass: CharacterClass.FairyElf),
        [3102] = new ItemTemplate(3102, "Asas da Alma", EquipmentSlot.Wings, 0, 0, 30, 215, RequiredClass: CharacterClass.DarkWizard),
        [3103] = new ItemTemplate(3103, "Asas do Dragão", EquipmentSlot.Wings, 0, 0, 45, 215, RequiredClass: CharacterClass.DarkKnight),
        [3104] = new ItemTemplate(3104, "Asas das Trevas", EquipmentSlot.Wings, 0, 0, 40, 215, RequiredClass: CharacterClass.MagicGladiator),
        [3105] = new ItemTemplate(3105, "Capa do Lorde", EquipmentSlot.Wings, 0, 0, 15, 180, RequiredClass: CharacterClass.DarkLord),
        [91] = new ItemTemplate(91, "Pena de Loch", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [92] = new ItemTemplate(92, "Brasão do Monarca", EquipmentSlot.Consumable, 0, 0, 0, 1),
        // Decisão #100: Blood Castle — a capa (entrada, +1 a +7 = nível do castelo), os ingredientes e a arma da missão.
        [93] = new ItemTemplate(93, "Capa da Invisibilidade", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [94] = new ItemTemplate(94, "Osso de Sangue", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [95] = new ItemTemplate(95, "Pergaminho do Arcanjo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [96] = new ItemTemplate(96, "Arma do Arcanjo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        // Decisão #102: entrada do Chaos Castle (a Lumen vende).
        [97] = new ItemTemplate(97, "Armadura do Guardião", EquipmentSlot.Consumable, 0, 0, 0, 15),
        // Decisão #103: cai de qualquer monstro; as guildas entregam no Guarda do Cerco pra entrar no Castle Siege.
        [98] = new ItemTemplate(98, "Marca do Lorde", EquipmentSlot.Consumable, 0, 0, 0, 1),

        // Pergaminhos do mago e orbes da elfa (decisão #79; habilidades do original desde a #84): usar ensina a habilidade
        // (SkillLearningRules). Requisitos = os da habilidade (nível e Energia/Agilidade), travados pela classe.
        [51] = new ItemTemplate(51, "Pergaminho: Bola de Energia", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 0, CharacterClass.DarkWizard),
        // Decisão #113: os pergaminhos que faltavam (Energia do original; o "nível" é o nível de drop do original).
        // Decisão #114: anéis e colares do original (nível = o de drop do original) e as poções que faltavam.
        [JewelryRules.RingOfIce] = new ItemTemplate(JewelryRules.RingOfIce, "Anel de Gelo", EquipmentSlot.RingLeft, 0, 0, 0, 20),
        [JewelryRules.RingOfPoison] = new ItemTemplate(JewelryRules.RingOfPoison, "Anel de Veneno", EquipmentSlot.RingLeft, 0, 0, 0, 17),
        [JewelryRules.PendantOfLightning] = new ItemTemplate(JewelryRules.PendantOfLightning, "Colar do Relâmpago", EquipmentSlot.Pendant, 0, 0, 0, 21),
        [JewelryRules.PendantOfFire] = new ItemTemplate(JewelryRules.PendantOfFire, "Colar de Fogo", EquipmentSlot.Pendant, 0, 0, 0, 13),
        // Decisão #115: o que os monstros das invasões deixam cair.
        [InvasionRules.Rena] = new ItemTemplate(InvasionRules.Rena, "Rena", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [InvasionRules.BoxOfLuck] = new ItemTemplate(InvasionRules.BoxOfLuck, "Caixa da Sorte", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [InvasionRules.BoxOfKundun] = new ItemTemplate(InvasionRules.BoxOfKundun, "Caixa de Kundun", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [125] = new ItemTemplate(125, "Poção de Vida Grande", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [126] = new ItemTemplate(126, "Poção de Mana Grande", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [127] = new ItemTemplate(127, "Antídoto", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [128] = new ItemTemplate(128, "Cerveja", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [115] = new ItemTemplate(115, "Pergaminho: Veneno", EquipmentSlot.Consumable, 0, 0, 0, 30, AttributeType.Energy, 140, CharacterClass.DarkWizard),
        [116] = new ItemTemplate(116, "Pergaminho: Meteoro", EquipmentSlot.Consumable, 0, 0, 0, 21, AttributeType.Energy, 104, CharacterClass.DarkWizard),
        [117] = new ItemTemplate(117, "Pergaminho: Onda de Poder", EquipmentSlot.Consumable, 0, 0, 0, 9, AttributeType.Energy, 56, CharacterClass.DarkWizard),
        [118] = new ItemTemplate(118, "Pergaminho: Raio Aquático", EquipmentSlot.Consumable, 0, 0, 0, 74, AttributeType.Energy, 345, CharacterClass.DarkWizard),
        [119] = new ItemTemplate(119, "Pergaminho: Cometa", EquipmentSlot.Consumable, 0, 0, 0, 80, AttributeType.Energy, 436, CharacterClass.DarkWizard),
        [120] = new ItemTemplate(120, "Pergaminho: Inferno", EquipmentSlot.Consumable, 0, 0, 0, 100, AttributeType.Energy, 578, CharacterClass.DarkWizard),
        [52] = new ItemTemplate(52, "Pergaminho: Bola de Fogo", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 40, CharacterClass.DarkWizard),
        [53] = new ItemTemplate(53, "Pergaminho: Relâmpago", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 72, CharacterClass.DarkWizard),
        [54] = new ItemTemplate(54, "Pergaminho: Teleporte", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 88, CharacterClass.DarkWizard),
        [55] = new ItemTemplate(55, "Pergaminho: Gelo", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 120, CharacterClass.DarkWizard),
        [56] = new ItemTemplate(56, "Pergaminho: Chama", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 160, CharacterClass.DarkWizard),
        [57] = new ItemTemplate(57, "Pergaminho: Tornado", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 180, CharacterClass.DarkWizard),
        [58] = new ItemTemplate(58, "Pergaminho: Espírito Maligno", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 220, CharacterClass.DarkWizard),
        [59] = new ItemTemplate(59, "Pergaminho: Fogo Infernal", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 260, CharacterClass.DarkWizard),
        [60] = new ItemTemplate(60, "Pergaminho: Barreira de Alma", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 408, CharacterClass.DarkWizard),
        [61] = new ItemTemplate(61, "Orbe: Cura", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 52, CharacterClass.FairyElf),
        [62] = new ItemTemplate(62, "Orbe: Defesa Maior", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 72, CharacterClass.FairyElf),
        [63] = new ItemTemplate(63, "Orbe: Dano Maior", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 92, CharacterClass.FairyElf),
        [64] = new ItemTemplate(64, "Orbe: Tiro Triplo", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Agility, 0, CharacterClass.FairyElf),
        [65] = new ItemTemplate(65, "Orbe: Penetração", EquipmentSlot.Consumable, 0, 0, 0, 130, AttributeType.Agility, 0, CharacterClass.FairyElf),
        [66] = new ItemTemplate(66, "Orbe: Flecha de Gelo", EquipmentSlot.Consumable, 0, 0, 0, 160, AttributeType.Agility, 0, CharacterClass.FairyElf),

        // Decisão #90: Joia da Vida (opção adicional), como as outras joias: só cai de monstro.
        [90] = new ItemTemplate(90, "Joia da Vida", EquipmentSlot.Consumable, 0, 0, 0, 1),
        // Decisão #110: Joia da Criação e as frutas de atributo (saem da máquina do Caos).
        [FruitRules.Creation] = new ItemTemplate(FruitRules.Creation, "Joia da Criação", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [FruitRules.Strength] = new ItemTemplate(FruitRules.Strength, "Fruta de Força", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [FruitRules.Agility] = new ItemTemplate(FruitRules.Agility, "Fruta de Agilidade", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [FruitRules.Vitality] = new ItemTemplate(FruitRules.Vitality, "Fruta de Vitalidade", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [FruitRules.Energy] = new ItemTemplate(FruitRules.Energy, "Fruta de Energia", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [FruitRules.Command] = new ItemTemplate(FruitRules.Command, "Fruta de Comando", EquipmentSlot.Consumable, 0, 0, 0, 1),

        // Itens das missões de classe (decisão #87): caem de monstros na faixa de nível do original pra quem está na missão.
        [86] = new ItemTemplate(86, "Pergaminho do Imperador", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [87] = new ItemTemplate(87, "Espada Quebrada", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [88] = new ItemTemplate(88, "Fragmento da Alma do Mago", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [89] = new ItemTemplate(89, "Lágrima da Elfa", EquipmentSlot.Consumable, 0, 0, 0, 1),

        // Orbes de invocação da elfa (decisão #86, com a Elf Lala): Energia do original.
        [67] = new ItemTemplate(67, "Orbe: Invocar Goblin", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 90, CharacterClass.FairyElf),
        [68] = new ItemTemplate(68, "Orbe: Invocar Golem de Pedra", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 170, CharacterClass.FairyElf),
        [69] = new ItemTemplate(69, "Orbe: Invocar Assassino", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 190, CharacterClass.FairyElf),
        [79] = new ItemTemplate(79, "Orbe: Invocar Yeti de Elite", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 230, CharacterClass.FairyElf),
        [80] = new ItemTemplate(80, "Orbe: Invocar Cavaleiro Negro", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 250, CharacterClass.FairyElf),
        [85] = new ItemTemplate(85, "Orbe: Invocar Bali", EquipmentSlot.Consumable, 0, 0, 0, 1, AttributeType.Energy, 260, CharacterClass.FairyElf),

        // Orbes do Dark Knight e do Magic Gladiator (decisão #85; à venda no Armeiro de Lorencia desde 2026-12-09). O Golpe Giratório serve pros dois.
        [74] = new ItemTemplate(74, "Orbe: Golpe Giratório", EquipmentSlot.Consumable, 0, 0, 0, 80, AttributeType.Strength, 0, CharacterClass.DarkKnight),
        [75] = new ItemTemplate(75, "Orbe: Fortaleza Maior", EquipmentSlot.Consumable, 0, 0, 0, 120, AttributeType.Strength, 0, CharacterClass.DarkKnight),
        [76] = new ItemTemplate(76, "Orbe: Golpe Mortal", EquipmentSlot.Consumable, 0, 0, 0, 160, AttributeType.Strength, 0, CharacterClass.DarkKnight),
        [77] = new ItemTemplate(77, "Orbe: Golpe Furioso", EquipmentSlot.Consumable, 0, 0, 0, 170, AttributeType.Strength, 0, CharacterClass.DarkKnight),
        [78] = new ItemTemplate(78, "Orbe: Golpe Flamejante", EquipmentSlot.Consumable, 0, 0, 0, 150, AttributeType.Strength, 0, CharacterClass.MagicGladiator),

        // Dark Lord (decisão #82): espíritos que caem dos monstros, os pets que o Treinador cria e os pergaminhos.
        [70] = new ItemTemplate(70, "Espírito do Corvo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [71] = new ItemTemplate(71, "Espírito do Cavalo", EquipmentSlot.Consumable, 0, 0, 0, 1),
        [72] = new ItemTemplate(72, "Corvo Sombrio", EquipmentSlot.WeaponLeft, 0, 0, 0, 1, RequiredClass: CharacterClass.DarkLord),
        [73] = new ItemTemplate(73, "Cavalo Sombrio", EquipmentSlot.Pet, 0, 0, 0, PetRules.HorseLevelRequired, RequiredClass: CharacterClass.DarkLord),
        [81] = new ItemTemplate(81, "Pergaminho: Explosão de Fogo", EquipmentSlot.Consumable, 0, 0, 0, 60, AttributeType.Strength, 60, CharacterClass.DarkLord),
        [82] = new ItemTemplate(82, "Pergaminho: Convocar", EquipmentSlot.Consumable, 0, 0, 0, 120, AttributeType.Strength, 120, CharacterClass.DarkLord),
        [83] = new ItemTemplate(83, "Pergaminho: Aumentar Dano Crítico", EquipmentSlot.Consumable, 0, 0, 0, 180, AttributeType.Strength, 180, CharacterClass.DarkLord),
        [84] = new ItemTemplate(84, "Pergaminho: Lança Elétrica", EquipmentSlot.Consumable, 0, 0, 0, 350, AttributeType.Strength, 350, CharacterClass.DarkLord),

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

        // Armas das 8 classes clássicas, 4 tiers cada (decisão #52) — mesma curva de dano/
        // requisito já aprovada e implementada para as modernas (decisão #41), valores exatos de
        // Documentation/EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md. Atributo de cada classe é o
        // mesmo já usado em SkillCatalog (decisão #50): STR para a maioria, ENE para Dark
        // Wizard/Summoner.

        // Dark Knight (STR)
        [901] = new ItemTemplate(901, "Lâmina do Recruta", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [902] = new ItemTemplate(902, "Espada Longa Temperada", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [903] = new ItemTemplate(903, "Lâmina do Cavaleiro Negro", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [904] = new ItemTemplate(904, "Espada Soberana das Trevas", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),
        // Decisão #107: lanças (duas mãos; dão o Empalar). Do original; o dano e a exigência são próprios, na escala das espadas do mesmo tier.
        [25] = new ItemTemplate(25, "Lança Leve", EquipmentSlot.WeaponRight, 30, 55, 0, 50, AttributeType.Strength, 150),
        [26] = new ItemTemplate(26, "Lança", EquipmentSlot.WeaponRight, 70, 105, 0, 150, AttributeType.Strength, 300),
        [27] = new ItemTemplate(27, "Lança do Dragão", EquipmentSlot.WeaponRight, 125, 170, 0, 300, AttributeType.Strength, 620),

        // Dark Wizard (ENE)
        [1001] = new ItemTemplate(1001, "Cajado de Aprendiz", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [1002] = new ItemTemplate(1002, "Cajado Encantado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [1003] = new ItemTemplate(1003, "Cajado do Círculo Sombrio", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [1004] = new ItemTemplate(1004, "Cajado Supremo das Sombras", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // Fairy Elf (STR — ver nota de implementação em SKILLS_CLASSES_CLASSICAS_LVL400.md §1)
        [1101] = new ItemTemplate(1101, "Arco Curto de Carvalho", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [1102] = new ItemTemplate(1102, "Arco Élfico Trabalhado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [1103] = new ItemTemplate(1103, "Arco da Floresta Ancestral", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [1104] = new ItemTemplate(1104, "Arco Lendário da Elfa", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Magic Gladiator (STR — híbrido, ver nota)
        [1201] = new ItemTemplate(1201, "Espada Rúnica Simples", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [1202] = new ItemTemplate(1202, "Espada Encantada do Gladiador", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [1203] = new ItemTemplate(1203, "Lâmina Arcano-Marcial", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [1204] = new ItemTemplate(1204, "Espada Suprema do Gladiador Místico", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Dark Lord (STR — Comando continua só de distribuição de pontos)
        [1301] = new ItemTemplate(1301, "Cetro de Comando", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [1302] = new ItemTemplate(1302, "Cetro Real Gravado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [1303] = new ItemTemplate(1303, "Cetro do Império Sombrio", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [1304] = new ItemTemplate(1304, "Cetro Supremo do Imperador", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Summoner (ENE)
        [1401] = new ItemTemplate(1401, "Cajado Amaldiçoado Simples", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Energy, 24),
        [1402] = new ItemTemplate(1402, "Cajado do Pacto Sombrio", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Energy, 187),
        [1403] = new ItemTemplate(1403, "Cajado da Invocação Profana", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Energy, 422),
        [1404] = new ItemTemplate(1404, "Cajado Supremo das Maldições", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Energy, 912),

        // Rage Fighter (STR)
        [1501] = new ItemTemplate(1501, "Manoplas de Treino", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [1502] = new ItemTemplate(1502, "Manoplas de Aço Cravado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [1503] = new ItemTemplate(1503, "Punhos do Dragão Marcial", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [1504] = new ItemTemplate(1504, "Manoplas Supremas do Punho Furioso", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),

        // Crusader (STR — ver nota)
        [1601] = new ItemTemplate(1601, "Martelo de Guerra Simples", EquipmentSlot.WeaponRight, 8, 18, 0, 20, AttributeType.Strength, 24),
        [1602] = new ItemTemplate(1602, "Martelo Reforçado", EquipmentSlot.WeaponRight, 35, 65, 0, 120, AttributeType.Strength, 187),
        [1603] = new ItemTemplate(1603, "Martelo do Paladino", EquipmentSlot.WeaponRight, 70, 110, 0, 220, AttributeType.Strength, 422),
        [1604] = new ItemTemplate(1604, "Martelo Sagrado Supremo", EquipmentSlot.WeaponRight, 130, 170, 0, 380, AttributeType.Strength, 912),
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
        template.BaseDefense == 0 && !ShieldRules.IsShield(template.TemplateId) ? 0 // #114: anel/colar/arma sem defesa não ganham defesa com o nível
        : template.BaseDefense + upgradeLevel * (ShieldRules.IsShield(template.TemplateId) ? ShieldRules.DefensePerLevel : DefenseBonusPerUpgrade); // #92: escudo +1/nível

    // Arcos e o machado do Caos ocupam 2 colunas (como no MU clássico); as demais armas, 1×3.
    private static readonly HashSet<int> TwoColumnWeapons = [8, 1101, 1102, 1103, 1104, 45, 46];

    /// <summary>
    /// Tamanho do item na mochila 8×8 (decisão #63), no estilo do MU clássico: arma 1×3 (arco 2×3),
    /// armadura 2×3, elmo/calça/luvas/botas/escudo 2×2, asas 3×2, anel/colar/pet/consumível 1×1.
    /// </summary>
    public static (int Width, int Height) SizeOf(ItemTemplate template) => template.TemplateId == ArcheryRules.Arrows ? (1, 2) : PetRules.IsPet(template.TemplateId) ? (1, 1)
        : template.TemplateId == 3014 ? (2, 3) /* Escudo Lendário, como no original */ : template.Slot switch
    {
        EquipmentSlot.WeaponRight => TwoColumnWeapons.Contains(template.TemplateId) ? (2, 3) : (1, 3),
        EquipmentSlot.Armor => (2, 3),
        EquipmentSlot.Helm or EquipmentSlot.Pants or EquipmentSlot.Gloves or EquipmentSlot.Boots or EquipmentSlot.WeaponLeft => (2, 2),
        EquipmentSlot.Wings => (3, 2),
        _ => (1, 1),
    };

    /// <summary>Espaço de equipamento aceita o item? Anel serve nos dois dedos; o resto, só no próprio espaço.</summary>
    public static bool FitsEquipmentSlot(ItemTemplate template, EquipmentSlot slot)
    {
        if (template.Slot == EquipmentSlot.Consumable) return false;
        var isRing = template.Slot is EquipmentSlot.RingLeft or EquipmentSlot.RingRight;
        return isRing ? slot is EquipmentSlot.RingLeft or EquipmentSlot.RingRight : template.Slot == slot;
    }

    /// <summary>Chance de um monstro derrubar item (decisão #25) e, dentro dela, de nascer Excelente.</summary>
    public const double DropChance = 0.03;
    public const double ExcellentChance = 0.01;

    /// <summary>Um monstro só derruba itens de até 15 níveis acima do dele (decisão #63) — antes o sorteio era no catálogo inteiro, e uma Spider nível 10 podia soltar armadura de nível 380.</summary>
    public const int DropLevelMargin = 15;

    /// <summary>
    /// Drops especiais, cada um com chance própria por monstro abatido (decisões #70/#71): joias e os
    /// ingredientes do Convite do Devil Square. Sorteados antes do drop normal, que não os inclui.
    /// </summary>
    public static readonly (int TemplateId, double Chance)[] SpecialDrops =
    [
        (JewelRules.Bless, 0.005),
        (JewelRules.Soul, 0.0025),
        (ChaosMixRules.Chaos, 0.006),
        (ChaosMixRules.DevilEye, 0.003),
        (ChaosMixRules.DevilKey, 0.003),
        (PetRules.SpiritRaven, 0.002), // decisão #82
        (PetRules.SpiritHorse, 0.001),
        (JewelRules.Life, 0.002), // decisão #90
        (WingRules.LochFeather, 0.001), (WingRules.MonarchCrest, 0.0005), // decisão #92 (no original, de Icarus — mapa que ainda não temos)
        (BloodCastleRules.BloodBone, BloodCastleRules.IngredientChance), (BloodCastleRules.ArchangelScroll, BloodCastleRules.IngredientChance), // decisão #100
        (CastleSiegeRules.SignOfLord, CastleSiegeRules.SignOfLordChance), // decisão #103
        (FruitRules.Creation, FruitRules.CreationDropChance), // decisão #110 (no fim: não muda as faixas das outras)
    ];

    /// <summary>Itens que não entram no sorteio normal: os especiais acima e o que só sai da máquina do Caos.</summary>
    public static bool IsSpecialOrCrafted(int templateId) =>
        JewelRules.IsJewel(templateId) || ChaosMixRules.IsIngredient(templateId) || ChaosMixRules.IsCraftedOnly(templateId)
        || templateId is BloodCastleRules.Cloak or BloodCastleRules.ArchangelWeapon or ChaosCastleRules.GuardsmanArmor or CastleSiegeRules.SignOfLord
        || PetRules.IsSpirit(templateId) || PetRules.IsPet(templateId)
        || templateId == FruitRules.Creation || FruitRules.IsFruit(templateId) // decisão #110
        || templateId is InvasionRules.Rena or InvasionRules.BoxOfLuck or InvasionRules.BoxOfKundun; // decisão #115

    /// <summary>Um sorteio só pros drops especiais (faixas acumuladas); nulo = nenhum.</summary>
    public static int? RollSpecialDrop(Random random)
    {
        var roll = random.NextDouble();
        var edge = 0.0;
        foreach (var (templateId, chance) in SpecialDrops)
        {
            edge += chance;
            if (roll < edge) return templateId;
        }
        return null;
    }

    /// <summary>
    /// Sorteia o drop de um monstro abatido; nulo = não caiu nada. Primeiro os drops especiais
    /// (joias, Olho/Chave do Diabo), senão o drop normal — que não inclui esses nem os itens da máquina.
    /// </summary>
    /// <summary>Decisão #107: armas que ocupam as duas mãos (como no original: espada grande, lanças e arcos) — sem escudo junto.</summary>
    public static bool IsTwoHanded(int templateId) => templateId is 904 or (>= 25 and <= 27) || ArcheryRules.IsBow(templateId);

    public static (int TemplateId, bool IsExcellent, int Level)? RollMonsterDrop(int monsterLevel, Random random)
    {
        // Decisão #100: os ingredientes da Capa da Invisibilidade vêm com o nível do castelo pelo nível do monstro.
        if (RollSpecialDrop(random) is { } special)
            return (special, false, special is BloodCastleRules.BloodBone or BloodCastleRules.ArchangelScroll ? BloodCastleRules.IngredientTier(monsterLevel)
                : special is DevilSquareRules.DevilEye or DevilSquareRules.DevilKey ? DevilSquareRules.IngredientSquare(monsterLevel) : 0); // #101
        if (random.NextDouble() >= DropChance) return null;
        var pool = Templates.Values.Where(t => t.LevelRequirement <= monsterLevel + DropLevelMargin && !IsSpecialOrCrafted(t.TemplateId))
            .Select(t => t.TemplateId).ToArray();
        if (pool.Length == 0) return null;
        return (pool[random.Next(pool.Length)], random.NextDouble() < ExcellentChance, 0);
    }
}
