using MuClassicEvolution.Server.Host;

namespace MuClassicEvolution.Server.Gameplay.Tests;

public class RegistryTests
{
    [Fact]
    public void Mana_StartsFull_ConsumesAndNeverRestoresPastMax()
    {
        var registry = new ManaRegistry();
        var id = Guid.NewGuid();

        Assert.Equal(200, registry.GetCurrentMana(id, maxMana: 200));
        Assert.True(registry.TryConsume(id, 200, cost: 150));
        Assert.False(registry.TryConsume(id, 200, cost: 60));
        Assert.Equal(50, registry.GetCurrentMana(id, 200));

        registry.Restore(id, 200, amount: 1_000);
        Assert.Equal(200, registry.GetCurrentMana(id, 200));
    }

    [Fact]
    public void AbilityGauge_StartsFull_SpendsAndRegeneratesEvery3Seconds()
    {
        // Decisão #105: como no original — cheia ao entrar, a recarga é do relógio (5% do máximo no DK +2, +3 na cidade).
        var registry = new AbilityGaugeRegistry();
        var id = Guid.NewGuid();
        Assert.Equal(400, registry.GetCurrentAg(id, 400, CharacterClass.DarkKnight));
        Assert.True(registry.TryConsume(id, 350));
        Assert.False(registry.TryConsume(id, 60));
        registry.Tick(_ => false);
        Assert.Equal(50 + 20 + 2, registry.GetCurrentAg(id, 400, CharacterClass.DarkKnight));
        registry.Tick(_ => true);
        Assert.Equal(72 + 20 + 2 + 3, registry.GetCurrentAg(id, 400, CharacterClass.DarkKnight));
        registry.Tick(_ => null); // desconectado: não recarrega
        Assert.Equal(97, registry.GetCurrentAg(id, 400, CharacterClass.DarkKnight));
        for (var i = 0; i < 50; i++) registry.Tick(_ => true);
        Assert.Equal(400, registry.GetCurrentAg(id, 400, CharacterClass.DarkKnight));
    }

    [Fact]
    public void Shield_Absorbs90Percent_AndRegeneratesOnlyInTownAfter10s()
    {
        var now = DateTimeOffset.UnixEpoch;
        var registry = new ShieldRegistry(() => now);
        var id = Guid.NewGuid();
        Assert.Equal(1000, registry.GetCurrentSd(id, 1000));
        Assert.Equal((900, 100, 100), registry.Absorb(id, 1000, 1000));     // 90% no SD, 10% no HP
        Assert.Equal((100, 400, 0), registry.Absorb(id, 1000, 500));        // o SD acaba: o resto vai pro HP
        Assert.Equal((0, 300, 0), registry.Absorb(id, 1000, 300));          // sem SD, tudo no HP
        now = now.AddSeconds(5);
        registry.Tick(_ => true);
        Assert.Equal(0, registry.GetCurrentSd(id, 1000));                  // antes dos 10 s, nada
        now = now.AddSeconds(25);
        registry.Tick(_ => false);
        Assert.Equal(0, registry.GetCurrentSd(id, 1000));                  // fora da cidade, nada
        registry.Tick(_ => true);
        Assert.Equal(4, registry.GetCurrentSd(id, 1000));                  // 1000 × 100/75000 × 3
        Assert.Equal(204, registry.Restore(id, 1000, 200));                 // poção
        registry.Refill(id);
        Assert.Equal(1000, registry.GetCurrentSd(id, 1000));
    }

    [Fact]
    public void Control_StunBlocksAction_AndImmunityPreventsStunlock()
    {
        var registry = new ActiveControlRegistry();
        var id = Guid.NewGuid();

        Assert.True(registry.TryApplyControl(id, ControlType.Stun, 0));
        Assert.True(registry.IsStunned(id));

        // Segundo atordoamento dentro da janela de imunidade é recusado (regra anti-stunlock, decisão #48).
        Assert.False(registry.TryApplyControl(id, ControlType.Stun, 0));

        // A imunidade é por tipo: lentidão ainda pode ser aplicada.
        Assert.True(registry.TryApplyControl(id, ControlType.Slow, 0.5));
        Assert.Equal(0.5, registry.GetMagnitude(id, ControlType.Slow));
    }
}
