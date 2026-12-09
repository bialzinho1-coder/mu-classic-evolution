using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

public enum ConsumableEffect
{
    HealHpPercent = 1,
    HealMpPercent = 2,
    ReturnToTown = 3,
    LearnSkill = 4, // Amount = id da habilidade (decisão #79)
    HealSdPercent = 5, // decisão #105: poção de SD
    StatFruit = 6, // decisão #110: Amount = id da fruta
    Antidote = 7,  // decisão #114: tira o veneno ou o gelo
    Ale = 8,       // decisão #114: Cerveja — ataque mais rápido por um tempo
    OpenBox = 9,   // decisão #115: Caixa da Sorte / Caixa de Kundun
}

/// <summary>O que cada consumível faz ao ser usado (decisão #68).</summary>
public readonly record struct ConsumableDefinition(ConsumableEffect Effect, double Amount);

/// <summary>Consumíveis da Era 5a (decisão #68): poções curam uma fração do máximo; o pergaminho leva pra praça.</summary>
public static class ConsumableCatalog
{
    /// <summary>Quantos cabem num espaço da mochila (o MU clássico empilhava 3; aqui 20, pra mochila de 8×8 não lotar de poção).</summary>
    public const int MaxStack = 20;

    public static readonly Dictionary<int, ConsumableDefinition> Definitions = new()
    {
        [30] = new(ConsumableEffect.HealHpPercent, 0.10), // Maçã
        [31] = new(ConsumableEffect.HealHpPercent, 0.20), // Poção de Vida Pequena
        [32] = new(ConsumableEffect.HealHpPercent, 0.40), // Poção de Vida
        [33] = new(ConsumableEffect.HealMpPercent, 0.20), // Poção de Mana Pequena
        [34] = new(ConsumableEffect.HealMpPercent, 0.40), // Poção de Mana
        [125] = new(ConsumableEffect.HealHpPercent, 0.60), // decisão #114: Poção de Vida Grande (a escala é a própria da #68)
        [126] = new(ConsumableEffect.HealMpPercent, 0.60), // Poção de Mana Grande
        [127] = new(ConsumableEffect.Antidote, 0),          // Antídoto
        [128] = new(ConsumableEffect.Ale, 0.20),            // Cerveja: 20% mais rápido por 60 s (próprio)
        [InvasionRules.BoxOfLuck] = new(ConsumableEffect.OpenBox, 0),   // decisão #115
        [InvasionRules.BoxOfKundun] = new(ConsumableEffect.OpenBox, 0),
        [35] = new(ConsumableEffect.ReturnToTown, 0),     // Pergaminho de Retorno
        [VitalsRules.SmallShieldPotion] = new(ConsumableEffect.HealSdPercent, 0.20), // decisão #105: 20% como no original
        [VitalsRules.ShieldPotion] = new(ConsumableEffect.HealSdPercent, 0.40),      // 40% (próprio)
        // Pergaminhos do mago e orbes da elfa (decisão #79): ensinam a habilidade; não empilham.
        [51] = new(ConsumableEffect.LearnSkill, 1001),
        [52] = new(ConsumableEffect.LearnSkill, 1002),
        [53] = new(ConsumableEffect.LearnSkill, 1003),
        [54] = new(ConsumableEffect.LearnSkill, 1004),
        [55] = new(ConsumableEffect.LearnSkill, 1005),
        [56] = new(ConsumableEffect.LearnSkill, 1006),
        [57] = new(ConsumableEffect.LearnSkill, 1007),
        [58] = new(ConsumableEffect.LearnSkill, 1008),
        [59] = new(ConsumableEffect.LearnSkill, 1009),
        [60] = new(ConsumableEffect.LearnSkill, 1010),
        [115] = new(ConsumableEffect.LearnSkill, 1011), // decisão #113
        [116] = new(ConsumableEffect.LearnSkill, 1012),
        [117] = new(ConsumableEffect.LearnSkill, 1013),
        [118] = new(ConsumableEffect.LearnSkill, 1014),
        [119] = new(ConsumableEffect.LearnSkill, 1015),
        [120] = new(ConsumableEffect.LearnSkill, 1016),
        [61] = new(ConsumableEffect.LearnSkill, 1101),
        [62] = new(ConsumableEffect.LearnSkill, 1102),
        [63] = new(ConsumableEffect.LearnSkill, 1103),
        [64] = new(ConsumableEffect.LearnSkill, 1104),
        [65] = new(ConsumableEffect.LearnSkill, 1105),
        [66] = new(ConsumableEffect.LearnSkill, 1106),
        // Pergaminhos do Dark Lord (decisão #82).
        [67] = new(ConsumableEffect.LearnSkill, 1111), // decisão #86: orbes de invocação da elfa
        [68] = new(ConsumableEffect.LearnSkill, 1112),
        [69] = new(ConsumableEffect.LearnSkill, 1113),
        [79] = new(ConsumableEffect.LearnSkill, 1114),
        [80] = new(ConsumableEffect.LearnSkill, 1115),
        [85] = new(ConsumableEffect.LearnSkill, 1116),
        [74] = new(ConsumableEffect.LearnSkill, 906), // decisão #85: orbes do DK e do MG
        [75] = new(ConsumableEffect.LearnSkill, 909),
        [76] = new(ConsumableEffect.LearnSkill, 908),
        [77] = new(ConsumableEffect.LearnSkill, 907),
        [78] = new(ConsumableEffect.LearnSkill, 1202),
        [81] = new(ConsumableEffect.LearnSkill, 1302),
        [82] = new(ConsumableEffect.LearnSkill, 1303),
        [83] = new(ConsumableEffect.LearnSkill, 1304),
        [84] = new(ConsumableEffect.LearnSkill, 1306),
        [FruitRules.Strength] = new(ConsumableEffect.StatFruit, FruitRules.Strength), // decisão #110
        [FruitRules.Agility] = new(ConsumableEffect.StatFruit, FruitRules.Agility),
        [FruitRules.Vitality] = new(ConsumableEffect.StatFruit, FruitRules.Vitality),
        [FruitRules.Energy] = new(ConsumableEffect.StatFruit, FruitRules.Energy),
        [FruitRules.Command] = new(ConsumableEffect.StatFruit, FruitRules.Command),
    };

    /// <summary>Empilha na mochila: os consumíveis e as flechas (decisão #78).</summary>
    public static bool IsStackable(int templateId) =>
        Definitions.TryGetValue(templateId, out var d) && d.Effect is not (ConsumableEffect.LearnSkill or ConsumableEffect.StatFruit) || templateId == ArcheryRules.Arrows
        || templateId == CastleSiegeRules.SignOfLord // decisão #103: a Marca do Lorde empilha até 255
        || templateId == InvasionRules.Rena; // decisão #115: as Renas empilham (até 50)

    /// <summary>Tamanho máximo da pilha desse item (1 = não empilha).</summary>
    public static int MaxStackOf(int templateId) =>
        templateId == ArcheryRules.Arrows ? ArcheryRules.ArrowStack : templateId == CastleSiegeRules.SignOfLord ? CastleSiegeRules.MaxSignStack
        : templateId == InvasionRules.Rena ? 50
        : IsStackable(templateId) ? MaxStack : 1;

    /// <summary>Quantas unidades um clique na loja compra (flechas vêm de 10 em 10; Shift compra 10 cliques).</summary>
    public static int BuyBundle(int templateId) => templateId == ArcheryRules.Arrows ? 10 : 1;
}

public enum NpcKind
{
    Shop = 1,
    Vault = 2,
    ChaosMachine = 3,
    GuildMaster = 4, // decisão #97: funda a guilda
    BloodCastle = 5, // decisão #100: Mensageiro do Arcanjo (entrada)
    Archangel = 6,   // decisão #100: Arcanjo (entrega da arma)
    DevilSquare = 7, // decisão #101: Charon (entrada do Devil Square)
    ChaosCastle = 8, // decisão #102: Guarda do Caos (entrada do Chaos Castle)
    CastleSiege = 9, // decisão #103: Guarda do Cerco (inscrição e Marcas do Lorde)
    CastleLord = 10, // decisão #104: Ancião do Castelo (taxas, cofre e Lord Mix)
    GoldenArcher = 11, // decisão #115: troca as Renas por prêmios
}

/// <summary>NPC fixo num mapa. Posição em unidades lógicas (0-999).</summary>
public readonly record struct NpcTemplate(int NpcId, string Name, string Title, int MapId, int X, int Y, NpcKind Kind, int[] Stock);

/// <summary>
/// NPCs e preços (decisão #68, Era 5a). Lorencia segue os NPCs do MU original: Hanzo, o ferreiro,
/// vende armas e escudos de cavaleiro (as armaduras passaram para o Armeiro em 2026-12-09); Lumen, a garçonete, vende comida, poções e o pergaminho
/// de volta pra cidade (no original ela vende bebida e pergaminho; as poções vieram pra ela porque
/// é a loja de "consumíveis" da praça). Pasi, a maga, entra com o Dark Wizard (Era 7).
/// </summary>
public static class ShopCatalog
{
    /// <summary>Distância máxima (unidades lógicas) pra negociar com um NPC — 50 = 6 m.</summary>
    public const int InteractRange = 50;

    /// <summary>O Armeiro de Lorencia (pedido do Diretor, 2026-12-09): armaduras, orbes do DK e do MG e o Cetro Simples.</summary>
    public const int ArmorerNpcId = 14;

    /// <summary>Onde fica o Armeiro, para os textos do jogo (muda junto com a posição dele em <see cref="Npcs"/>).</summary>
    public const string ArmorerPlace = "do lado de fora da ponte leste de Lorencia";

    /// <summary>Vender devolve 1/3 do preço de compra, como no MU.</summary>
    public const int SellDivisor = 3;

    public static readonly Dictionary<int, NpcTemplate> Npcs = new NpcTemplate[]
    {
        // Pedido do Diretor (2026-12-09, Documentation/Reports/2026-12-09_ferreiro_e_armeiro): o Hanzo vende só as armas e os
        // escudos do Dark Knight que já vendia (espadas e lanças por nível, depois os escudos por nível), para arma e escudo
        // ficarem juntos na janela. O resto do estoque antigo dele foi para o Armeiro (menos o
        // arco, as flechas e o cajado: ver abaixo), sem mudar preço.
        new(1, "Hanzo", "Ferreiro", 1, 932, 1132, NpcKind.Shop, [1, 901, 902, 25, 26, 27, 3000, 3004, 3001, 15, 3002]),
        // O Armeiro (mesmo pedido): os sets do cavaleiro (decisão #80: couro com a calça nova e bronze; escamas só caem de
        // monstro), do MG e do DL (#81), os orbes do DK e do MG (#85) e o Cetro Simples (#81), até o Diretor decidir sobre
        // as outras classes. Ajuste do Diretor no mesmo dia: os itens de elfa (Arco Curto e Flechas) ficam em Noria, com
        // o Eo (as flechas também na Lumen, no segundo ajuste), e o Cajado Curto só com a Pasi. Nome e função provisórios,
        // próprios do projeto, até o Diretor dar os definitivos: só aqui (os textos do jogo leem daqui).
        // Lugar (o Diretor marcou no jogo em 2026-12-09, "do lado de fora da cidade como é no MU original"): fora da zona
        // segura, logo depois da cabeceira de fora da ponte leste, entre o grupo de pedras e o pinheiro. Ele parou em
        // (1434, 1065), que encosta na quina das pedras (tile 178, 132, bloqueado); o NPC fica no centro do tile livre mais
        // próximo com um tile de folga em volta, (179, 134), a 1,3 m do ponto marcado, com espaço para a banca que virá.
        new(ArmorerNpcId, "Tobias", "Armeiro", 1, 1436, 1076, NpcKind.Shop, [3, 2, 2102, 5, 4, 2110, 2111, 2112, 2113, 2114,
            2401, 2402, 2403, 2404, 2411, 2412, 2413, 2414, 2500, 2501, 2502, 2503, 2504, 2510, 2511, 2512, 2513, 2514,
            74, 75, 76, 77, 78, 10]),
        new(2, "Lumen", "Garçonete", 1, 988, 1084, NpcKind.Shop, [30, 31, 32, 125, 33, 34, 126, 127, 128, 35, 36, 37, 97, 9]), // flechas: pedido do Diretor (2026-12-09), o bar de Lorencia // #114: grandes, Antídoto e Cerveja // #102: Armadura do Guardião; #105: poções de SD
        new(3, "Guardião do Baú", "Baú", 1, 1172, 884, NpcKind.Vault, []),
        new(13, "Guardião do Baú", "Baú", 1, 1180, 1164, NpcKind.Vault, []), // decisão #118: o segundo baú de Lorencia, como no original
        // Decisão #79: Pasi, a maga — itens do Dark Wizard: cajados, poções de mana e os pergaminhos de magia.
        // Decisão #82: o Treinador dos pets do Dark Lord (no original fica em Lorencia) — cria o corvo e o cavalo a
        // partir do espírito, cura os dois e, por enquanto, vende os espíritos e os pergaminhos do DL pra teste.
        new(PetRules.TrainerNpcId, "Treinador", "Pets do Dark Lord", 1, 1028, 964, NpcKind.Shop, [70, 71, 81, 82, 83, 84]),
        new(9, "Pasi", "Maga", 1, 948, 908, NpcKind.Shop, [7, 1001, 1002, 33, 34, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 115, 116, 117, 2200, 2201, 2202, 2203, 2204, 2210, 2211, 2212, 2213, 2214]), // sets Pad e de Osso (decisão #80)
        // Noria (decisão #76, Era 6e), como no original: o Chaos Goblin (decisão #71) com a máquina,
        // Elf Lala (poções e armaduras), Eo, o Artesão (armas de elfa) e o Guardião do Baú — em volta
        // da grande árvore no centro da vila.
        new(4, "Chaos Goblin", "Máquina do Caos", 2, 590, 470, NpcKind.ChaosMachine, []),
        new(5, "Elf Lala", "Poções, armaduras e orbes", 2, 440, 560, NpcKind.Shop, [30, 31, 32, 125, 33, 34, 126, 127, 35, 2300, 2301, 2302, 2303, 2304, 2310, 2311, 2312, 2313, 2314, 61, 62, 63, 64, 65, 66, 67, 68, 69, 79, 80, 85]), // sets de Vinha e de Seda (decisão #80)
        new(6, "Eo, o Artesão", "Armas de elfa", 2, 560, 560, NpcKind.Shop, [8, 9, 1101, 1102]),
        new(7, "Guardião do Baú", "Baú", 2, 410, 470, NpcKind.Vault, []),
        // Devias (decisão #77): Caren, a garçonete — comida, poções e o pergaminho de volta pra cidade.
        new(8, "Caren", "Garçonete", 3, 455, 540, NpcKind.Shop, [30, 31, 32, 125, 33, 34, 126, 127, 128, 35]), // #114
        // Decisão #87: missões de classe do original — a Sebina, em Devias, e o Marlon, em Lorencia. Até existirem os
        // mapas de onde os itens caem, eles vendem os itens das missões pra teste (escolha do usuário).
        new(QuestRules.SebinaNpcId, "Sebina", "Sacerdotisa — missões", 3, 520, 540, NpcKind.Shop, [86, 87, 88, 89]),
        new(QuestRules.MarlonNpcId, "Marlon", "Missões de herói", 1, 1108, 1052, NpcKind.Shop, [86, 87]),
        // Decisão #97: o Mestre da Guilda fica em Devias, como no original.
        new(20, "Mestre da Guilda", "Fundar guilda", 3, 560, 560, NpcKind.GuildMaster, []),
        // Decisão #100: o Mensageiro do Arcanjo leva ao Blood Castle (em Devias, como no original); o Arcanjo espera em cada castelo.
        new(BloodCastleRules.MessengerNpcId, "Mensageiro do Arcanjo", "Blood Castle", 3, 440, 610, NpcKind.BloodCastle, []),
        new(31, "Arcanjo", "Blood Castle 1", 110, 545, 225, NpcKind.Archangel, []),
        new(32, "Arcanjo", "Blood Castle 2", 111, 545, 225, NpcKind.Archangel, []),
        new(33, "Arcanjo", "Blood Castle 3", 112, 545, 225, NpcKind.Archangel, []),
        new(34, "Arcanjo", "Blood Castle 4", 113, 545, 225, NpcKind.Archangel, []),
        new(35, "Arcanjo", "Blood Castle 5", 114, 545, 225, NpcKind.Archangel, []),
        new(36, "Arcanjo", "Blood Castle 6", 115, 545, 225, NpcKind.Archangel, []),
        new(37, "Arcanjo", "Blood Castle 7", 116, 545, 225, NpcKind.Archangel, []),
        // Decisão #101: a Charon leva ao Devil Square (em Noria, como no original).
        new(ChaosCastleRules.NpcId, "Guarda do Caos", "Chaos Castle", 1, 1204, 964, NpcKind.ChaosCastle, []), // decisão #102
        new(CastleSiegeRules.GuardsmanNpcId, "Guarda do Cerco", "Castle Siege", CastleSiegeRules.MapId, 560, 940, NpcKind.CastleSiege, []), // decisão #103
        new(CastleSiegeRules.SeniorNpcId, "Ancião do Castelo", "Senhor do Castelo", CastleSiegeRules.MapId, CastleSiegeRules.Senior.X, CastleSiegeRules.Senior.Y, NpcKind.CastleLord, []), // decisão #104
        new(InvasionRules.GoldenArcherNpcId, "Golden Archer", "Renas", 3, 485, 565, NpcKind.GoldenArcher, []), // decisão #115
        new(DevilSquareRules.CharonNpcId, "Charon", "Devil Square", 2, 520, 610, NpcKind.DevilSquare, []),
    }.ToDictionary(n => n.NpcId);

    /// <summary>Preços fixos dos itens à venda; o resto usa <see cref="PriceOf"/> por nível.</summary>
    public static readonly Dictionary<int, long> Prices = new()
    {
        [1] = 800, [10] = 800, [7] = 800, [8] = 800, [9] = 3, [2] = 1_500, [3] = 700, [4] = 500, [5] = 500, [15] = 6_000, [901] = 9_000, [902] = 80_000,
        [30] = 10, [31] = 40, [32] = 150, [33] = 40, [34] = 150, [35] = 750, [6] = 20_000,
        [VitalsRules.SmallShieldPotion] = 500, [VitalsRules.ShieldPotion] = 2_000, // decisão #105 (próprio)
        [40] = 30_000, [41] = 45_000, [90] = 45_000, // joias (decisão #70, Vida #90): ninguém vende, mas o NPC compra por 1/3
        // Máquina do Caos (decisão #71): o preço também é o "valor" que pesa na chance das combinações.
        [42] = 24_000, [43] = 6_000, [44] = 6_000,
        [70] = 300_000, [71] = 1_000_000, // espíritos (decisão #82): à venda só pra teste
        [86] = 100_000, [87] = 100_000, [88] = 100_000, [89] = 100_000, // itens das missões (decisão #87): à venda só pra teste
        [45] = 150_000, [46] = 150_000, [47] = 150_000, [48] = 450_000, [49] = 450_000, [50] = 450_000,
        // Decisão #92: ingredientes e asas de 2º nível (ninguém vende; o valor pesa na chance da máquina).
        [91] = 300_000, [92] = 300_000, [93] = 150_000, [94] = 60_000, [95] = 60_000, [96] = 3, // decisão #100
        [3101] = 1_500_000, [3102] = 1_500_000, [3103] = 1_500_000, [3104] = 1_500_000, [3105] = 1_500_000, // asas de 2º nível (#92)
        [97] = 200_000, // decisão #102: Armadura do Guardião
    };

    /// <summary>Preço de compra de um item (por unidade). Sem preço fixo: cresce com o nível exigido.</summary>
    public static long PriceOf(int templateId)
    {
        if (Prices.TryGetValue(templateId, out var price)) return price;
        if (SkillLearningRules.SkillTaughtBy(templateId) is { } skill) return SkillLearningRules.Price(skill); // decisão #79
        var level = ItemCatalog.Templates.TryGetValue(templateId, out var t) ? t.LevelRequirement : 1;
        return 200 + (long)level * level * 3;
    }

    /// <summary>Quanto o NPC paga por um item: 1/3 do preço, ×2 se Excelente, mais um pouco por nível de upgrade.</summary>
    public static long SellPriceOf(int templateId, int upgradeLevel, bool isExcellent, int quantity)
    {
        var unit = PriceOf(templateId) / SellDivisor;
        if (isExcellent) unit *= 2;
        unit += unit * upgradeLevel / 5;
        return System.Math.Max(1, unit) * System.Math.Max(1, quantity);
    }

    public static bool IsNear(NpcTemplate npc, int mapId, int x, int y)
    {
        if (npc.MapId != mapId) return false;
        var dx = npc.X - x;
        var dy = npc.Y - y;
        return dx * dx + dy * dy <= InteractRange * InteractRange;
    }
}
