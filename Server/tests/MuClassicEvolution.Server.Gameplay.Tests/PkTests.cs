using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #94 (Era 11): PvP no mundo aberto, PK e a penalidade de morte.</summary>
public class PkTests
{
    [Fact]
    public void Killing_ClimbsWarning_Pk1_Pk2_AndTimeBringsItDown()
    {
        var s = PkRules.AfterKill(PkRules.Normal, 0, 0);
        Assert.Equal((PkRules.Warning, PkRules.StageSeconds, 1), s);
        s = PkRules.AfterKill(s.Level, s.Seconds, s.Kills);
        s = PkRules.AfterKill(s.Level, s.Seconds, s.Kills);
        Assert.Equal((PkRules.Outlaw2, PkRules.StageSeconds, 3), s);
        s = PkRules.AfterKill(s.Level, s.Seconds, s.Kills); // no PK 2, soma mais 3 h
        Assert.Equal((PkRules.Outlaw2, 2 * PkRules.StageSeconds, 4), s);

        Assert.Equal((PkRules.Outlaw1, PkRules.StageSeconds, 3), PkRules.Elapse(PkRules.Outlaw2, 60, 3, 60));
        Assert.Equal((PkRules.Normal, 0, 0), PkRules.Elapse(PkRules.Warning, 30, 1, 60)); // voltou ao normal: zera
        Assert.Equal((PkRules.Outlaw1, 100, 2), PkRules.Elapse(PkRules.Outlaw1, 100 + PkRules.MonsterKillSeconds, 2, PkRules.MonsterKillSeconds));
        Assert.True(PkRules.IsOutlaw(PkRules.Outlaw1));
        Assert.False(PkRules.IsOutlaw(PkRules.Warning));
    }

    [Fact]
    public void KillingAPk_OrInSelfDefense_DoesNotCount()
    {
        Assert.True(PkRules.KillCounts(PkRules.Normal, selfDefense: false));
        Assert.True(PkRules.KillCounts(PkRules.Warning, selfDefense: false));
        Assert.False(PkRules.KillCounts(PkRules.Outlaw1, selfDefense: false));
        Assert.False(PkRules.KillCounts(PkRules.Normal, selfDefense: true));

        var now = DateTimeOffset.UnixEpoch;
        var registry = new SelfDefenseRegistry(() => now);
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();
        registry.Grant(b, a); // A bateu em B
        Assert.True(registry.Has(b, a));
        Assert.False(registry.Has(a, b));
        now = now.AddSeconds(PkRules.SelfDefenseSeconds + 1);
        Assert.False(registry.Has(b, a));
    }

    [Fact]
    public void Town_IsSafe()
    {
        Assert.True(PkRules.IsSafe(1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y)); // #118: a cidade do original
        Assert.True(PkRules.IsSafe(2, 520, 600));
        Assert.False(PkRules.IsSafe(1, 500, 905)); // campo dos monstros
        Assert.False(PkRules.IsSafe(1, MapCatalog.FromTile(200), MapCatalog.FromTile(50))); // campo dos Bull Fighters
        Assert.False(PkRules.IsSafe(4, 500, 575)); // Dungeon: sem cidade
    }

    [Fact]
    public void Death_CostsXpAndZen_MoreForPks()
    {
        var need = CombatFormulas.ExpNeeded(100);
        Assert.Equal((long)(need * 0.02), PkRules.ExperienceLoss(100, need / 2, PkRules.Normal));
        Assert.Equal((long)(need * 0.10), PkRules.ExperienceLoss(100, need / 2, PkRules.Outlaw2));
        Assert.Equal(5, PkRules.ExperienceLoss(100, 5, PkRules.Outlaw2)); // nunca desce de nível
        Assert.Equal(0, PkRules.ExperienceLoss(9, 1000, PkRules.Normal)); // começo do jogo: sem perda
        Assert.Equal(20_000, PkRules.ZenLoss(100, 1_000_000, PkRules.Normal));
        Assert.Equal(60_000, PkRules.ZenLoss(100, 1_000_000, PkRules.Outlaw1));
        Assert.Equal((0, 0.2, 0.4), (PkRules.ItemDropChance(PkRules.Warning), PkRules.ItemDropChance(PkRules.Outlaw1), PkRules.ItemDropChance(PkRules.Outlaw2)));
    }

    [Fact]
    public void World_KillsAPlayer_SendsHimToTown_AndShowsPkToOthers()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        Guid victim = Guid.NewGuid(), viewer = Guid.NewGuid();
        world.UpdatePresence(victim, 1, 500, 905);
        world.UpdateIdentity(victim, "Vitima", 1);
        world.UpdatePresence(viewer, 1, 510, 900);
        world.UpdateIdentity(viewer, "Outro", 1);
        world.UpdatePk(victim, PkRules.Outlaw1);
        Assert.Equal((byte)PkRules.Outlaw1, world.PlayersNear(viewer).Single().PkLevel);

        Assert.Equal((1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y), world.KillPlayer(victim));
        Assert.Equal((1, 500f, 905f), world.TakeDeathSpot(victim));
        Assert.Null(world.TakeDeathSpot(victim));
        Assert.NotNull(world.Poll(victim).Died);
    }

    [Fact]
    public void Messages_CarryThePk()
    {
        var stats = new CharacterStats(10, 0, 100, 1, 1, 1, 1, 0, 0, PkLevel: PkRules.Outlaw2, PkSecondsLeft: 1234);
        var (_, _, read) = CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(true, "ok", stats));
        Assert.Equal((PkRules.Outlaw2, 1234), (read!.Value.PkLevel, read.Value.PkSecondsLeft));
    }
}
