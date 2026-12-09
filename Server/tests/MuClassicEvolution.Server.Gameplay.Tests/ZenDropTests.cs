using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Drop de Zen no chão (pedido do Diretor de 2026-12-09 e as decisões dele em
/// Documentation/Reports/2026-12-09_zen_no_chao/DECISOES_DO_DIRETOR.md): pilha com a mesma reserva e o mesmo sumiço do
/// item (#63) e só de quem matou, Zen ou item (nunca os dois), sem divisão na party (quem pega fica com tudo), sem Zen de
/// monstro na Devil Square, lista do chão por perto.
/// </summary>
public class ZenDropTests
{
    private const int Lorencia = 1;

    [Fact]
    public void DropZen_ShowsInTheList_WithTheAmount()
    {
        var registry = new GroundItemRegistry();
        var killer = Guid.NewGuid();
        var pile = registry.DropZen(Lorencia, 1000, 1000, 1234, killer)!;

        var listed = Assert.Single(registry.ListNear(Lorencia, 1000, 1000));
        Assert.Equal(pile.GroundId, listed.GroundId);
        Assert.True(listed.IsZen);
        Assert.Equal(ItemCatalog.ZenTemplateId, listed.TemplateId);
        Assert.Equal(1234, listed.Zen);
        Assert.Equal(1234, listed.Quantity);
        Assert.Equal("1.234 Zen", ItemCatalog.ZenName(listed.Zen));
        Assert.Equal("40 Zen", ItemCatalog.ZenName(40));
        Assert.Equal("1.234.567 Zen", ItemCatalog.ZenName(1_234_567));
    }

    [Fact]
    public void DropZen_NothingForZeroOrNegative()
    {
        var registry = new GroundItemRegistry();
        Assert.Null(registry.DropZen(Lorencia, 10, 10, 0, null));
        Assert.Null(registry.DropZen(Lorencia, 10, 10, -5, null));
        Assert.Empty(registry.ListMap(Lorencia));
    }

    [Fact]
    public void Pile_ReservedFifteenSeconds_ThenFree_AndGoneAfterTwoMinutes()
    {
        var now = DateTimeOffset.UtcNow;
        var registry = new GroundItemRegistry(() => now);
        var killer = Guid.NewGuid();
        var other = Guid.NewGuid();
        var first = registry.DropZen(Lorencia, 500, 500, 100, killer)!;

        Assert.False(registry.TryTake(first.GroundId, other, Lorencia, 500, 500).Success);                 // reservada
        Assert.False(registry.TryTake(first.GroundId, killer, Lorencia, 500 + GroundItemRegistry.PickUpRange + 1, 500).Success); // longe
        Assert.False(registry.TryTake(first.GroundId, killer, 2, 500, 500).Success);                      // outro mapa
        now += GroundItemRegistry.OwnerPriority - TimeSpan.FromMilliseconds(1);
        Assert.False(registry.TryTake(first.GroundId, other, Lorencia, 500, 500).Success);                 // ainda reservada
        now += TimeSpan.FromMilliseconds(2);
        var taken = registry.TryTake(first.GroundId, other, Lorencia, 500, 500);
        Assert.True(taken.Success);
        Assert.Equal(100, taken.Item!.Zen);
        Assert.False(registry.TryTake(first.GroundId, other, Lorencia, 500, 500).Success);                 // pegar de novo

        var second = registry.DropZen(Lorencia, 500, 500, 100, killer)!;
        now += GroundItemRegistry.Lifetime;
        Assert.Single(registry.ListNear(Lorencia, 500, 500));
        now += TimeSpan.FromMilliseconds(1);
        Assert.Empty(registry.ListNear(Lorencia, 500, 500));
        Assert.False(registry.TryTake(second.GroundId, killer, Lorencia, 500, 500).Success);
    }

    [Fact]
    public void Reservation_OnlyTheKiller_LikeAnItem()
    {
        // O Diretor tirou a divisão: a pilha é de quem matou nos 15 s, como o item; o colega de party espera como todo mundo.
        var now = DateTimeOffset.UtcNow;
        var registry = new GroundItemRegistry(() => now);
        var killer = Guid.NewGuid();
        var mate = Guid.NewGuid();
        var pile = registry.DropZen(Lorencia, 500, 500, 100, killer)!;
        Assert.False(registry.TryTake(pile.GroundId, mate, Lorencia, 500, 500).Success);
        now += GroundItemRegistry.OwnerPriority + TimeSpan.FromMilliseconds(1);
        Assert.Equal(100, registry.TryTake(pile.GroundId, mate, Lorencia, 500, 500).Item!.Zen);
    }

    [Fact]
    public void TwoTakesAtTheSameTime_PayOnce()
    {
        for (var round = 0; round < 200; round++)
        {
            var registry = new GroundItemRegistry();
            var a = Guid.NewGuid();
            var pile = registry.DropZen(Lorencia, 500, 500, 777, null)!;
            var results = new bool[8];
            using var start = new ManualResetEventSlim();
            var threads = Enumerable.Range(0, results.Length).Select(i => new Thread(() =>
            {
                start.Wait();
                results[i] = registry.TryTake(pile.GroundId, i % 2 == 0 ? a : Guid.NewGuid(), Lorencia, 500, 500).Success;
            })).ToList();
            threads.ForEach(t => t.Start());
            start.Set();
            threads.ForEach(t => t.Join());
            Assert.Equal(1, results.Count(r => r));
        }
    }

    [Fact]
    public void List_OnlyWithin450_AndAtMost300Nearest()
    {
        var registry = new GroundItemRegistry();
        registry.DropZen(Lorencia, 1000 + 450, 1000, 1, null);   // na borda: entra
        registry.DropZen(Lorencia, 1000 + 451, 1000, 2, null);   // fora
        registry.DropZen(Lorencia, 1000, 1000 - 451, 3, null);   // fora
        registry.DropZen(2, 1000, 1000, 4, null);                // outro mapa
        Assert.Equal([1L], registry.ListNear(Lorencia, 1000, 1000).Select(g => g.Zen));

        for (var i = 0; i < 400; i++) registry.DropZen(Lorencia, 1000 + i, 1000, 1000 + i, null); // 400 dentro do raio
        var listed = registry.ListNear(Lorencia, 1000, 1000);
        Assert.Equal(GroundItemRegistry.MaxListed, listed.Count);
        Assert.All(listed, g => Assert.True(g.X - 1000 < GroundItemRegistry.MaxListed)); // os 300 mais perto
        Assert.DoesNotContain(listed, g => g.X == 1450);
    }

    [Fact]
    public void Roll_ZenOrItem_NeverBoth_AboutHalfOfTheKillsWithoutItem()
    {
        var random = new Random(20261209);
        int kills = 40_000, withItem = 0, withZen = 0, nothing = 0;
        for (var i = 0; i < kills; i++)
        {
            var loot = ZenDropRules.Roll("Bull Fighter", 6, CharacterClass.DarkKnight, 0, Lorencia, random);
            Assert.False(loot.AnyItem && loot.Zen > 0);
            if (loot.AnyItem) withItem++;
            else if (loot.Zen > 0)
            {
                withZen++;
                Assert.InRange(loot.Zen, (long)(6 * 50 * 0.8), (long)(6 * 50 * 1.2));
            }
            else nothing++;
        }
        Assert.True(withItem > 0);
        var fraction = withZen / (double)(withZen + nothing);
        Assert.InRange(fraction, ItemCatalog.ZenDropChance - 0.02, ItemCatalog.ZenDropChance + 0.02);
    }

    [Fact]
    public void Roll_GoldenInvasionMonster_AlwaysItem_SoNeverZen()
    {
        var random = new Random(7);
        for (var i = 0; i < 2000; i++)
        {
            var loot = ZenDropRules.Roll("Golden Budge Dragon", 10, CharacterClass.DarkKnight, 0, Lorencia, random);
            Assert.True(loot.AnyItem);
            Assert.Equal(0, loot.Zen);
        }
    }

    [Fact]
    public void Roll_DevilSquare_NoZen_ButItemsStay_OtherEventsKeepZen()
    {
        for (var map = 120; map <= 125; map++) Assert.True(DevilSquareRules.IsDevilSquare(map));
        var random = new Random(99);
        var items = 0;
        for (var i = 0; i < 20_000; i++)
        {
            var loot = ZenDropRules.Roll("Bull Fighter", 30, CharacterClass.DarkKnight, 0, 121, random);
            Assert.Equal(0, loot.Zen);
            if (loot.AnyItem) items++;
        }
        Assert.True(items > 0);

        // Blood Castle e Chaos Castle seguem a regra geral.
        var bloodCastle = Enumerable.Range(0, 400).Where(BloodCastleRules.IsBloodCastle).First();
        var chaosCastle = Enumerable.Range(0, 400).Where(ChaosCastleRules.IsChaosCastle).First();
        foreach (var map in new[] { bloodCastle, chaosCastle })
            Assert.Contains(Enumerable.Range(0, 200).Select(_ => ZenDropRules.Roll("Bull Fighter", 30, CharacterClass.DarkKnight, 0, map, random)), l => l.Zen > 0);
    }

    [Fact]
    public void Roll_DrawsInvasionThenQuestThenCommonDrop_SameItemsAsCallingThemDirectly()
    {
        // Roll chama os três sorteios de item de sempre, nesta ordem e com as chances deles (o Zen vem depois, só sem item).
        for (var seed = 0; seed < 300; seed++)
        {
            var old = new Random(seed);
            var oldInvasion = InvasionRules.Drops("Red Dragon", old).ToList();
            var oldQuest = QuestRules.RollQuestDrop(CharacterClass.DarkKnight, 0, 70, old);
            var oldDrop = ItemCatalog.RollMonsterDrop(70, old);
            var loot = ZenDropRules.Roll("Red Dragon", 70, CharacterClass.DarkKnight, 0, Lorencia, new Random(seed));
            Assert.Equal(oldInvasion, loot.InvasionItems);
            Assert.Equal(oldQuest, loot.QuestItem);
            Assert.Equal(oldDrop, loot.Drop);
        }
    }

    [Fact]
    public void DropLoot_ZenPileAtTheSpot_ItemsAroundIt()
    {
        var registry = new GroundItemRegistry();
        var killer = Guid.NewGuid();
        registry.DropLoot(new KillLoot([], null, null, 300), 420, Lorencia, 800, 900, killer, new Random(1));
        var pile = Assert.Single(registry.ListMap(Lorencia));
        Assert.Equal((800, 900, 420L, (Guid?)killer), (pile.X, pile.Y, pile.Zen, pile.ReservedFor));

        var other = new GroundItemRegistry();
        var (name, _) = other.DropLoot(new KillLoot([], null, (1, false, 0), 0), 0, Lorencia, 800, 900, killer, new Random(1));
        var item = Assert.Single(other.ListMap(Lorencia));
        Assert.False(item.IsZen);
        Assert.NotNull(name);
        Assert.InRange(item.X, 796, 804);
    }

    [Fact]
    public void ZenCapPerMap_DropsTheOldestPile_NeverAnItem_AndOtherMapsAreUntouched()
    {
        var now = DateTimeOffset.UtcNow;
        var registry = new GroundItemRegistry(() => now);
        var items = Enumerable.Range(0, 10).Select(_ => registry.Drop(Lorencia, 500, 500, 1, 0, false)).ToList();
        var other = registry.DropZen(2, 500, 500, 5, null)!;
        var piles = new List<GroundItem>();
        for (var i = 0; i < GroundItemRegistry.MaxZenPilesPerMap + 5; i++)
        {
            now += TimeSpan.FromMilliseconds(10);
            piles.Add(registry.DropZen(Lorencia, 500, 500, i + 1, null)!);
        }

        var onMap = registry.ListMap(Lorencia);
        Assert.Equal(GroundItemRegistry.MaxZenPilesPerMap, onMap.Count(g => g.IsZen));
        Assert.All(items, it => Assert.Contains(onMap, g => g.GroundId == it.GroundId));          // item nunca sai pelo teto
        Assert.All(piles.Take(5), p => Assert.DoesNotContain(onMap, g => g.GroundId == p.GroundId)); // as 5 mais antigas saíram
        Assert.Contains(onMap, g => g.GroundId == piles[^1].GroundId);
        Assert.Equal(other.GroundId, Assert.Single(registry.ListMap(2)).GroundId);

        // Pegar e devolver não deixa o contador errado: o teto continua exato.
        var taken = registry.TryTake(piles[^1].GroundId, Guid.NewGuid(), Lorencia, 500, 500).Item!;
        registry.Restore(taken);
        registry.DropZen(Lorencia, 500, 500, 1, null);
        Assert.Equal(GroundItemRegistry.MaxZenPilesPerMap, registry.ListMap(Lorencia).Count(g => g.IsZen));
    }

    [Fact]
    public void EachMapIsSeparate_ListAndTakeOnlySeeTheirOwnMap()
    {
        var registry = new GroundItemRegistry();
        var here = registry.DropZen(Lorencia, 500, 500, 10, null)!;
        var there = registry.DropZen(2, 500, 500, 20, null)!;
        Assert.Equal([here.GroundId], registry.ListNear(Lorencia, 500, 500).Select(g => g.GroundId));
        Assert.Equal([there.GroundId], registry.ListNear(2, 500, 500).Select(g => g.GroundId));
        Assert.Empty(registry.ListNear(3, 500, 500));
        Assert.False(registry.TryTake(there.GroundId, Guid.NewGuid(), Lorencia, 500, 500).Success);
        Assert.True(registry.TryTake(there.GroundId, Guid.NewGuid(), 2, 500, 500).Success);
        Assert.Single(registry.ListNear(Lorencia, 500, 500));
    }
}
