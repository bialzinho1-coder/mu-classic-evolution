using System.Collections.Generic;
using System.Linq;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Pedido do Diretor (2026-12-09, Documentation/Reports/2026-12-09_ferreiro_e_armeiro/DECISOES_DO_DIRETOR.md): o Hanzo vende
/// só as armas e os escudos do Dark Knight que já vendia; um NPC novo de Lorencia, o Armeiro, vende o resto do estoque antigo
/// do Hanzo. Ajuste do Diretor no mesmo dia: Arco Curto e Flechas ficam só em Noria (Eo) e o Cajado Curto só com a Pasi.
/// Nenhum preço muda e nenhum item novo entra à venda.
/// </summary>
public class ArmorerShopTests
{
    /// <summary>O estoque do Hanzo até 2026-12-09, na ordem de antes.</summary>
    private static readonly int[] OldHanzoStock =
    [
        25, 26, 27, 1, 7, 8, 9, 10, 3, 2, 2102, 5, 4, 2110, 2111, 2112, 2113, 2114, 15, 901, 902,
        2401, 2402, 2403, 2404, 2411, 2412, 2413, 2414, 2500, 2501, 2502, 2503, 2504, 2510, 2511, 2512, 2513, 2514, 74, 75, 76, 77, 78,
        3000, 3004, 3001, 3002,
    ];

    /// <summary>Preço de cada um desses itens antes da divisão (ShopCatalog.PriceOf no código de 2026-12-09, antes da mudança).</summary>
    private static readonly Dictionary<int, long> OldPrices = new()
    {
        [1] = 800, [901] = 9_000, [902] = 80_000, [25] = 7_700, [26] = 67_700, [27] = 270_200,
        [3000] = 227, [3004] = 308, [3001] = 443, [15] = 6_000, [3002] = 632,
        [3] = 700, [2] = 1_500, [2102] = 203, [5] = 500, [4] = 500,
        [2110] = 1_400, [2111] = 1_400, [2112] = 1_400, [2113] = 1_400, [2114] = 1_400,
        [2401] = 203, [2402] = 203, [2403] = 203, [2404] = 203, [2411] = 1_400, [2412] = 1_400, [2413] = 1_400, [2414] = 1_400,
        [2500] = 203, [2501] = 203, [2502] = 203, [2503] = 203, [2504] = 203, [2510] = 1_400, [2511] = 1_400, [2512] = 1_400, [2513] = 1_400, [2514] = 1_400,
        [74] = 19_200, [75] = 43_200, [76] = 76_800, [77] = 86_700, [78] = 67_500,
        [7] = 800, [8] = 800, [9] = 3, [10] = 800,
    };

    private static NpcTemplate Hanzo => ShopCatalog.Npcs[1];
    private static NpcTemplate Armorer => ShopCatalog.Npcs[ShopCatalog.ArmorerNpcId];

    /// <summary>Ajuste do Diretor: o que sai de Lorencia e fica só com o NPC da classe (elfa em Noria, mago com a Pasi).</summary>
    private static readonly int[] ToClassNpcs = [7, 8, 9];

    [Fact]
    public void TheTwoStocks_AddUpToTheOldHanzoStock_MinusTheElfAndWizardItems_WithNothingRepeated()
    {
        Assert.Equal(48, OldHanzoStock.Length);
        Assert.Equal(Hanzo.Stock.Length, Hanzo.Stock.Distinct().Count());
        Assert.Equal(Armorer.Stock.Length, Armorer.Stock.Distinct().Count());
        Assert.Empty(Hanzo.Stock.Intersect(Armorer.Stock));
        Assert.Equal(OldHanzoStock.Except(ToClassNpcs).Order(), Hanzo.Stock.Concat(Armorer.Stock).Order());
        Assert.Equal(45, Hanzo.Stock.Length + Armorer.Stock.Length);
    }

    [Fact]
    public void ElfItemsStayInNoria_WithEo_AndTheShortStaffWithPasi_AndNothingIsLeftWithoutASeller()
    {
        var eo = ShopCatalog.Npcs[6];
        var pasi = ShopCatalog.Npcs[9];
        var lumen = ShopCatalog.Npcs[2];
        Assert.Equal((2, "Eo, o Artesão"), (eo.MapId, eo.Name));
        Assert.Equal((1, "Pasi"), (pasi.MapId, pasi.Name));
        Assert.Contains(8, eo.Stock);                  // Arco Curto
        Assert.Contains(ArcheryRules.Arrows, eo.Stock); // Flechas
        Assert.Contains(7, pasi.Stock);                // Cajado Curto
        // Segundo ajuste do Diretor (2026-12-09): as flechas também no bar de Lorencia (Lumen), pelo mesmo preço (o preço é
        // do item, não do NPC). Arco só em Noria; cajado, em Lorencia, só com a Pasi.
        Assert.Equal((1, "Lumen"), (lumen.MapId, lumen.Name));
        Assert.Equal([2, 6], ShopCatalog.Npcs.Values.Where(n => n.Stock.Contains(ArcheryRules.Arrows)).Select(n => n.NpcId).Order());
        Assert.Equal([6], ShopCatalog.Npcs.Values.Where(n => n.Stock.Contains(8)).Select(n => n.NpcId));
        Assert.Equal([9], ShopCatalog.Npcs.Values.Where(n => n.MapId == 1 && n.Stock.Contains(7)).Select(n => n.NpcId));
        Assert.Equal(3, ShopCatalog.PriceOf(ArcheryRules.Arrows));
        // Nada de mago no Hanzo nem no Armeiro.
        Assert.All(Hanzo.Stock.Concat(Armorer.Stock), id => Assert.True(id != 7 && ItemCatalog.Templates[id].RequiredClass != CharacterClass.DarkWizard
            && ArmorSetRules.PieceOf(id)?.Class != CharacterClass.DarkWizard && ItemCatalog.Templates[id].RequiredAttribute != AttributeType.Energy, $"item {id} é de mago"));
        // Todo item do estoque antigo do Hanzo tem vendedor em Lorencia, menos o Arco Curto (só em Noria, por decisão).
        Assert.All(OldHanzoStock.Where(id => id != 8), id => Assert.Contains(ShopCatalog.Npcs.Values, n => n.MapId == 1 && n.Kind == NpcKind.Shop && n.Stock.Contains(id)));
        Assert.DoesNotContain(ShopCatalog.Npcs.Values, n => n.MapId == 1 && n.Stock.Contains(8));
    }

    [Fact]
    public void Hanzo_SellsOnlyTheDarkKnightWeaponsAndShields_SwordsSpearsThenShieldsByLevel()
    {
        Assert.Equal([1, 901, 902, 25, 26, 27, 3000, 3004, 3001, 15, 3002], Hanzo.Stock);
        foreach (var id in Hanzo.Stock)
        {
            var t = ItemCatalog.Templates[id];
            Assert.True(t.Slot == EquipmentSlot.WeaponRight || ShieldRules.IsShield(id), $"{t.Name} não é arma nem escudo");
            Assert.True(t.RequiredClass is null or CharacterClass.DarkKnight, $"{t.Name} é de outra classe");
            Assert.Null(ArmorSetRules.PieceOf(id));
            Assert.False(ConsumableCatalog.Definitions.ContainsKey(id), $"{t.Name} é consumível");
        }
        // As armas de outras classes ficaram fora (cajado, arco, flechas, cetro).
        Assert.DoesNotContain(7, Hanzo.Stock);
        Assert.DoesNotContain(8, Hanzo.Stock);
        Assert.DoesNotContain(9, Hanzo.Stock);
        Assert.DoesNotContain(10, Hanzo.Stock);
        // Escudos em ordem de nível exigido, depois das armas.
        var shields = Hanzo.Stock.SkipWhile(id => !ShieldRules.IsShield(id)).ToList();
        Assert.All(shields, id => Assert.True(ShieldRules.IsShield(id)));
        Assert.Equal(shields.OrderBy(id => ItemCatalog.Templates[id].LevelRequirement), shields);
    }

    [Fact]
    public void Armorer_IsALorenciaShop_WithTheArmorsOrbsAndTheScepter_InReadingOrder()
    {
        Assert.Equal((1, NpcKind.Shop), (Armorer.MapId, Armorer.Kind));
        Assert.False(string.IsNullOrWhiteSpace(Armorer.Name));
        Assert.NotEqual(Hanzo.Name, Armorer.Name);
        Assert.Equal(
        [
            3, 2, 2102, 5, 4, 2110, 2111, 2112, 2113, 2114,             // Dark Knight: couro, bronze
            2401, 2402, 2403, 2404, 2411, 2412, 2413, 2414,             // Magic Gladiator (sem elmo)
            2500, 2501, 2502, 2503, 2504, 2510, 2511, 2512, 2513, 2514, // Dark Lord
            74, 75, 76, 77, 78,                                         // orbes do DK e do MG
            10,                                                         // Cetro Simples (Dark Lord)
        ], Armorer.Stock);
        // Os sets vêm por classe e por nível.
        var pieces = Armor().ToList();
        Assert.Equal(pieces.OrderBy(p => p.Class switch { CharacterClass.DarkKnight => 0, CharacterClass.MagicGladiator => 1, _ => 2 }).ThenBy(p => p.Tier), pieces);
        IEnumerable<ArmorPiece> Armor() => Armorer.Stock.Select(ArmorSetRules.PieceOf).OfType<ArmorPiece>();
    }

    [Fact]
    public void Repair_StaysWithHanzo_AndIsNotOfferedByTheArmorer()
    {
        Assert.Contains(1, DurabilityRules.RepairNpcs);
        Assert.DoesNotContain(ShopCatalog.ArmorerNpcId, DurabilityRules.RepairNpcs);
    }

    [Fact]
    public void Prices_DoNotChange()
    {
        Assert.Equal(OldHanzoStock.Order(), OldPrices.Keys.Order());
        foreach (var id in OldHanzoStock) Assert.Equal(OldPrices[id], ShopCatalog.PriceOf(id));
    }

    [Fact]
    public void NoOtherShop_GainsOrLosesItems_AndTheIdIsUnique()
    {
        // Antes desta mudança nenhum outro NPC vendia a Espada Curta ou as armaduras do cavaleiro: só o Hanzo e o Armeiro.
        Assert.Equal(1, ShopCatalog.Npcs.Values.Count(n => n.NpcId == ShopCatalog.ArmorerNpcId));
        Assert.Single(ShopCatalog.Npcs.Values, n => n.Stock.Contains(2) && n.MapId == 1);
        Assert.Single(ShopCatalog.Npcs.Values, n => n.Stock.Contains(1) && n.MapId == 1);
    }

    [Fact]
    public void Armorer_StandsOnFreeGround_OutsideTheEastBridge_WhereTheDirectorMarked_AndReachableToTalk()
    {
        // Chão livre estrito (raio de 4 unidades, sem as folgas do teste do cenário 119).
        for (var dx = -4; dx <= 4; dx++)
            for (var dy = -4; dy <= 4; dy++)
                Assert.False(MapObstacles.IsBlocked(1, Armorer.X + dx, Armorer.Y + dy), $"parede em ({Armorer.X + dx}, {Armorer.Y + dy})");
        // Fora da cidade, como no MU original (o Diretor, 2026-12-09): nem zona segura, nem ponte.
        Assert.False(MapCatalog.IsInTown(1, Armorer.X, Armorer.Y));
        Assert.False(PkRules.IsSafe(1, Armorer.X, Armorer.Y));
        // A até 2 tiles do ponto que o Diretor marcou no jogo, (1434, 1065), e a até 12 tiles da cabeceira de fora da ponte leste.
        static double D(int ax, int ay, int bx, int by) => System.Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        Assert.True(D(Armorer.X, Armorer.Y, 1434, 1065) <= 2 * MapCatalog.UnitsPerTile);
        Assert.True(D(Armorer.X, Armorer.Y, 172 * 8 + 4, 128 * 8) <= 12 * MapCatalog.UnitsPerTile);
        // A pelo menos 2 tiles de qualquer outro NPC (não fica em cima de ninguém).
        static double Dist(NpcTemplate a, NpcTemplate b) => D(a.X, a.Y, b.X, b.Y);
        foreach (var other in ShopCatalog.Npcs.Values.Where(n => n.MapId == 1 && n.NpcId != ShopCatalog.ArmorerNpcId))
            Assert.True(Dist(Armorer, other) >= 2 * MapCatalog.UnitsPerTile, $"encosta em {other.Name}");
        // Há um anel de chão livre em volta, a até 2 tiles: o herói chega por qualquer lado sem precisar de folga.
        var ring = 0;
        for (var tx = -2; tx <= 2; tx++)
            for (var ty = -2; ty <= 2; ty++)
                if ((tx, ty) != (0, 0) && !MapObstacles.IsBlocked(1, Armorer.X + tx * MapCatalog.UnitsPerTile, Armorer.Y + ty * MapCatalog.UnitsPerTile)) ring++;
        Assert.True(ring >= 20, $"só {ring} tiles livres em volta");
        // De perto abre a loja; de longe, não.
        Assert.True(ShopCatalog.IsNear(Armorer, 1, Armorer.X + 2 * MapCatalog.UnitsPerTile, Armorer.Y));
        Assert.False(ShopCatalog.IsNear(Armorer, 1, Armorer.X + ShopCatalog.InteractRange + 1, Armorer.Y));
        Assert.False(ShopCatalog.IsNear(Armorer, 2, Armorer.X, Armorer.Y));
    }
}
