using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #106: o PvP com tudo o que vale contra monstro.</summary>
public class PvpParityTests
{
    private static MonsterWorld World() =>
        new(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));

    [Fact]
    public void Summon_ChasesAndHitsThePlayerItsOwnerAttacked()
    {
        var world = World();
        Guid elf = Guid.NewGuid(), rival = Guid.NewGuid();
        world.UpdatePresence(elf, 1, 500, 905);
        world.UpdatePresence(rival, 1, 540, 905);
        Assert.Null(world.Summon(elf, SummonRules.Kinds[5]));
        world.SetSummonPlayerTarget(elf, rival);
        for (var i = 0; i < 60; i++) world.Tick(0.1);
        var hits = world.TakeSummonPvpHits();
        Assert.NotEmpty(hits);
        Assert.All(hits, h => Assert.Equal((elf, rival, SummonRules.Kinds[5].Level), (h.Owner, h.Target, h.Level)));

        // Longe demais da dona: larga o jogador.
        world.UpdatePresence(rival, 1, 900, 100);
        for (var i = 0; i < 20; i++) world.Tick(0.1);
        world.TakeSummonPvpHits();
        for (var i = 0; i < 40; i++) world.Tick(0.1);
        Assert.Empty(world.TakeSummonPvpHits());
    }

    [Fact]
    public void AreaSkillRequest_CarriesCtrl_AndOldRequestsStillWork()
    {
        Assert.Equal((1008, 7, true), UseSkillOnMonsterRequestMessage.Read(UseSkillOnMonsterRequestMessage.Write(1008, 7, forcePvp: true)));
        var old = new byte[8];
        BitConverter.GetBytes(1008).CopyTo(old, 0);
        BitConverter.GetBytes(7).CopyTo(old, 4);
        Assert.Equal((1008, 7, false), UseSkillOnMonsterRequestMessage.Read(old));
    }

    [Fact]
    public void Snapshot_TellsTheClientItIsSlowedOrFrozen()
    {
        var snapshot = new MonstersSnapshot([], [], null, Control: 2);
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal(2, back.Control);
    }

    [Fact]
    public void Controls_FollowTheAntiStunlockCap()
    {
        var controls = new ActiveControlRegistry();
        var id = Guid.NewGuid();
        Assert.True(controls.TryApplyControl(id, ControlType.Stun, 1));   // Flecha de Gelo congela
        Assert.True(controls.IsStunned(id));
        Assert.False(controls.TryApplyControl(id, ControlType.Stun, 1));  // imune logo em seguida (#48)
        Assert.True(controls.TryApplyControl(id, ControlType.Slow, 0.5)); // Gelo deixa lento
        Assert.Equal(0.5, controls.GetMagnitude(id, ControlType.Slow));
    }
}
