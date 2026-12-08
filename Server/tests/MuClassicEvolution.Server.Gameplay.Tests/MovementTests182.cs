using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>DEC-182: fora da cidade o personagem começa andando e, depois de 0,8 s sem parar, corre.</summary>
public class MovementTests182
{
    private const float Frame = 1f / 60f;

    private static MovementRules.Momentum After(float seconds, bool moving = true, bool inTown = false, MovementRules.Momentum from = default)
    {
        for (var t = 0f; t < seconds - Frame / 2; t += Frame) from.Advance(Frame, moving, inTown);
        return from;
    }

    [Fact]
    public void StartsWalking_AndRunsAfterTheMomentumTime()
    {
        var m = After(MovementRules.RunAfter - 0.1f);
        Assert.False(m.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, m.Speed);

        m = After(0.1f + MovementRules.GaitBlend + 0.1f, from: m);
        Assert.True(m.Running);
        Assert.Equal(MovementRules.RunSpeed, m.Speed, 3);
    }

    [Fact]
    public void SpeedPassesFromWalkToRun_WithoutAJump()
    {
        var m = After(MovementRules.RunAfter);
        var last = m.Speed;
        for (var i = 0; i < 30; i++)
        {
            m.Advance(Frame, true, false);
            Assert.InRange(m.Speed - last, 0f, (MovementRules.RunSpeed - MovementRules.TownWalkSpeed) * Frame / MovementRules.GaitBlend + 0.001f);
            last = m.Speed;
        }
        Assert.Equal(MovementRules.RunSpeed, last, 3);
    }

    [Fact]
    public void AShortStopBetweenClicks_KeepsTheRun_ALongOneStartsOver()
    {
        var running = After(2f);
        var blink = After(MovementRules.MomentumStopGrace - 0.05f, moving: false, from: running);
        Assert.True(blink.Running);
        Assert.Equal(MovementRules.RunSpeed, blink.Speed, 3);

        var stopped = After(MovementRules.MomentumStopGrace + 0.05f, moving: false, from: running);
        Assert.False(stopped.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, stopped.Speed);
        Assert.False(After(MovementRules.RunAfter - 0.1f, from: stopped).Running); // anda de novo o tempo todo
    }

    [Fact]
    public void InTown_AlwaysWalks_AndTheClockStartsAtTheEdge()
    {
        var m = After(5f, inTown: true);
        Assert.False(m.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, m.Speed);
        Assert.False(After(MovementRules.RunAfter - 0.1f, from: m).Running); // saiu da cidade: ainda anda
        Assert.True(After(MovementRules.RunAfter + 0.05f, from: m).Running);
    }

    [Fact]
    public void EnteringTownRunning_WalksAtOnce_AndSlowsDownInTheBlendTime()
    {
        var m = After(2f);
        m.Advance(Frame, true, true);
        Assert.False(m.Running);
        Assert.True(m.Speed < MovementRules.RunSpeed && m.Speed > MovementRules.TownWalkSpeed);
        Assert.Equal(MovementRules.TownWalkSpeed, After(MovementRules.GaitBlend + 0.05f, inTown: true, from: m).Speed, 3);
    }

    [Fact]
    public void AShortWalk_NeverRuns()
    {
        var m = After(MovementRules.RunAfter - 0.05f); // o clique perto: chega antes de embalar
        Assert.False(m.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, m.Speed);
        m = After(1f, moving: false, from: m);
        Assert.Equal(0f, m.MovingFor);
    }

    [Fact]
    public void PushingAWall_IsStopped_AndTheNextClickWalks()
    {
        // #133: mandou andar e o corpo não saiu do lugar. Quem chama passa "não andou"; o embalo zera como numa parada.
        var stuck = After(MovementRules.MomentumStopGrace + 0.05f, moving: false, from: After(2f));
        Assert.False(stuck.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, stuck.Speed);
        Assert.False(After(0.3f, from: stuck).Running);
    }

    [Fact]
    public void AnotherPlayerSeenRunning_DoesNotWaitTheMomentumAgain()
    {
        var m = default(MovementRules.Momentum);
        m.Advance(Frame, true, false, MovementRules.RunSpeed); // apareceu na tela já correndo
        Assert.True(m.Running);

        m = default;
        m.Advance(Frame, true, false, MovementRules.TownWalkSpeed); // vem andando: conta o tempo normal
        Assert.False(m.Running);

        m = default;
        m.Advance(Frame, true, true, MovementRules.RunSpeed); // na cidade anda sempre
        Assert.False(m.Running);

        m = default;
        m.Advance(Frame, false, false, MovementRules.RunSpeed); // parado não embala
        Assert.False(m.Running);
    }

    [Fact]
    public void Reset_StartsOverWalking()
    {
        var m = After(2f);
        m.Reset();
        Assert.False(m.Running);
        Assert.Equal(MovementRules.TownWalkSpeed, m.Speed);
    }
}
