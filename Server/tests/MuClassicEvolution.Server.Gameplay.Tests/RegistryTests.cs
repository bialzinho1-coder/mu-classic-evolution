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
    public void AbilityGauge_StartsEmpty_GainsInCombat_AndIsCapped()
    {
        var registry = new AbilityGaugeRegistry();
        var id = Guid.NewGuid();

        Assert.Equal(0, registry.GetCurrentAg(id));
        Assert.False(registry.TryConsume(id, 1));

        for (var i = 0; i < 3; i++)
            registry.GainOnAttackDealt(id, maxAg: 100);
        registry.GainOnAttackTaken(id, maxAg: 100);
        Assert.Equal(3 * 2 + 1, registry.GetCurrentAg(id));

        for (var i = 0; i < 100; i++)
            registry.GainOnAttackDealt(id, maxAg: 10);
        Assert.Equal(10, registry.GetCurrentAg(id));

        Assert.True(registry.TryConsume(id, 10));
        Assert.Equal(0, registry.GetCurrentAg(id));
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
