using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Revisão de QA do drop de Zen (2026-12-09): bordas e recusas que os testes da entrega não cobriam — a pilha devolvida
/// ao chão (falha de gravação) mantém reserva e prazo, teto do campo de quantidade, posição presa ao mapa, a reserva
/// de quem matou e a limpeza das pilhas vencidas. (Os testes da divisão na party saíram quando o Diretor tirou a divisão.)
/// </summary>
public class ZenDropQaTests
{
    private const int Lorencia = 1;

    [Fact]
    public void Restore_KeepsTheReservationAndTheLifetimeOfTheFirstDrop()
    {
        var t0 = DateTimeOffset.UtcNow;
        var now = t0;
        var registry = new GroundItemRegistry(() => now);
        var killer = Guid.NewGuid();
        var other = Guid.NewGuid();
        var pile = registry.DropZen(Lorencia, 500, 500, 250, killer)!;

        now = t0 + TimeSpan.FromSeconds(5);
        var taken = registry.TryTake(pile.GroundId, killer, Lorencia, 500, 500);
        Assert.True(taken.Success);
        registry.Restore(taken.Item!); // a gravação falhou: a pilha volta

        now = t0 + TimeSpan.FromSeconds(10);
        Assert.False(registry.TryTake(pile.GroundId, other, Lorencia, 500, 500).Success); // a reserva não foi renovada nem perdida
        now = t0 + GroundItemRegistry.OwnerPriority + TimeSpan.FromMilliseconds(1);
        var restored = Assert.Single(registry.ListNear(Lorencia, 500, 500));
        Assert.Equal((pile.GroundId, 250L, t0), (restored.GroundId, restored.Zen, restored.DroppedAt));

        now = t0 + GroundItemRegistry.Lifetime + TimeSpan.FromMilliseconds(1); // o prazo conta do abate, não da devolução
        Assert.Empty(registry.ListNear(Lorencia, 500, 500));
    }

    [Fact]
    public void Restore_OfAPileThatExpiredMeanwhile_IsPurged()
    {
        var t0 = DateTimeOffset.UtcNow;
        var now = t0;
        var registry = new GroundItemRegistry(() => now);
        var pile = registry.DropZen(Lorencia, 500, 500, 90, null)!;
        var taken = registry.TryTake(pile.GroundId, Guid.NewGuid(), Lorencia, 500, 500).Item!;
        now = t0 + GroundItemRegistry.Lifetime + TimeSpan.FromSeconds(1);
        registry.Restore(taken);
        Assert.False(registry.TryTake(pile.GroundId, Guid.NewGuid(), Lorencia, 500, 500).Success);
    }

    [Fact]
    public void DropZen_AboveIntMax_KeepsTheFullAmount_QuantityIsCapped()
    {
        var registry = new GroundItemRegistry();
        var pile = registry.DropZen(Lorencia, 500, 500, 5_000_000_000L, null)!;
        Assert.Equal(5_000_000_000L, pile.Zen);
        Assert.Equal(int.MaxValue, pile.Quantity);
        Assert.Equal(5_000_000_000L, registry.TryTake(pile.GroundId, Guid.NewGuid(), Lorencia, 500, 500).Item!.Zen); // paga a pilha, não a quantidade
    }

    [Fact]
    public void DropZen_OutsideTheMap_IsClampedInside()
    {
        var registry = new GroundItemRegistry();
        var size = MapCatalog.SizeOf(Lorencia);
        var low = registry.DropZen(Lorencia, -40, -3, 10, null)!;
        var high = registry.DropZen(Lorencia, size + 99, size + 1, 10, null)!;
        Assert.Equal((0, 0), (low.X, low.Y));
        Assert.Equal((size - 1, size - 1), (high.X, high.Y));
    }

    [Fact]
    public void PileWithoutOwner_IsFreeForAnyone()
    {
        var registry = new GroundItemRegistry();
        var someone = Guid.NewGuid();
        var free = registry.DropZen(Lorencia, 500, 500, 100, null)!; // sem dono: livre para todos
        Assert.True(registry.TryTake(free.GroundId, someone, Lorencia, 500, 500).Success);
    }

    [Fact]
    public void ListingAnyMap_PurgesExpiredPilesOfOtherMaps()
    {
        var t0 = DateTimeOffset.UtcNow;
        var now = t0;
        var registry = new GroundItemRegistry(() => now);
        for (var i = 0; i < 50; i++) registry.DropZen(Lorencia, 500, 500, 10, null);
        now = t0 + GroundItemRegistry.Lifetime + TimeSpan.FromSeconds(1);
        registry.ListNear(2, 0, 0); // ninguém em Lorencia lista; a limpeza é global
        now = t0; // volta o relógio: se a pilha ainda estivesse na memória, apareceria de novo
        Assert.Empty(registry.ListMap(Lorencia));
    }

    [Fact]
    public void Roll_MonsterThatAlwaysDropsAJewel_NeverDropsZen()
    {
        // Red Dragon (invasão #115) sempre deixa uma joia: pela regra "Zen ou item", ele nunca deixa Zen.
        var random = new Random(11);
        for (var i = 0; i < 500; i++)
            Assert.Equal(0, ZenDropRules.Roll("Red Dragon", 70, CharacterClass.DarkKnight, 0, Lorencia, random).Zen);
    }

    [Fact]
    public void Roll_ManySeeds_ZenFractionAmongKillsWithoutItem_IsHalf_AtEveryLevel()
    {
        // O caminho ao vivo (CombatService, SkillService, corvo, laço dos monstros) chama este mesmo Roll: a fração
        // esperada é 50% em qualquer nível de monstro e com missão ativa (o item de missão é raro: 0,1%).
        foreach (var level in new[] { 1, 4, 13, 40, 90 })
        {
            int zen = 0, none = 0;
            for (var seed = 0; seed < 20_000; seed++)
            {
                var loot = ZenDropRules.Roll("Spider", level, CharacterClass.DarkWizard, 1, Lorencia, new Random(seed * 7919 + level));
                if (loot.AnyItem) continue;
                if (loot.Zen > 0) zen++; else none++;
            }
            Assert.InRange(zen / (double)(zen + none), 0.48, 0.52);
        }
    }
}
