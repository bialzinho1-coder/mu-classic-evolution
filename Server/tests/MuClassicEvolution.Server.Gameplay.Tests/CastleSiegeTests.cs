using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #103 (Era 14d): Castle Siege.</summary>
public class CastleSiegeTests
{
    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 11, day, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void WeeklyCycle_FollowsTheOriginal()
    {
        // 29/11/2026 é domingo.
        Assert.Equal((SiegePhase.Registration, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)), CastleSiegeRules.PhaseAt(At(29, 10)));
        Assert.Equal(SiegePhase.Registration, CastleSiegeRules.PhaseAt(At(30, 23, 59)).Phase); // segunda
        var tue = new DateTimeOffset(2026, 12, 1, 13, 0, 0, TimeSpan.Zero);
        Assert.Equal(SiegePhase.Marks, CastleSiegeRules.PhaseAt(tue).Phase);
        Assert.Equal(SiegePhase.Waiting, CastleSiegeRules.PhaseAt(tue.AddDays(1)).Phase);              // quarta
        Assert.Equal(SiegePhase.Waiting, CastleSiegeRules.PhaseAt(tue.AddDays(2).AddHours(-2)).Phase); // quinta 11h
        Assert.Equal(SiegePhase.Announced, CastleSiegeRules.PhaseAt(tue.AddDays(2).AddHours(-1)).Phase); // quinta 12h
        var saturday = new DateTimeOffset(2026, 12, 5, 21, 30, 0, TimeSpan.Zero);
        Assert.Equal((SiegePhase.Battle, saturday.AddMinutes(90)), CastleSiegeRules.PhaseAt(saturday)); // sábado 21h–23h
        Assert.Equal(SiegePhase.Rest, CastleSiegeRules.PhaseAt(saturday.AddHours(2)).Phase);
        Assert.Equal(saturday.AddMinutes(-30), CastleSiegeRules.NextBattle(tue));
        Assert.Equal(saturday.AddMinutes(-30).AddDays(7), CastleSiegeRules.NextBattle(saturday.AddHours(2)));
    }

    [Fact]
    public void Ranking_UsesMarksMembersAndMasterLevel()
    {
        Assert.Equal(10 * 5 + 20 + 400 / 4, CastleSiegeRules.RankScore(10, 20, 400));
        Assert.True(CastleSiegeRules.RankScore(1, 20, 200) > CastleSiegeRules.RankScore(0, 22, 200));
    }

    [Fact]
    public void SignOfLord_StacksAndIsNotANormalDrop()
    {
        Assert.Equal("Marca do Lorde", ItemCatalog.Templates[CastleSiegeRules.SignOfLord].Name);
        Assert.True(ItemCatalog.IsSpecialOrCrafted(CastleSiegeRules.SignOfLord));
        Assert.Equal(255, ConsumableCatalog.MaxStackOf(CastleSiegeRules.SignOfLord));
    }

    [Fact]
    public void Seal_NeedsTheShieldDownTheMasterAndBothSwitches()
    {
        Assert.Null(CastleSiegeRules.SealProblem(true, true, true, true, true, true, true));
        Assert.Contains("cerco", CastleSiegeRules.SealProblem(false, true, true, true, true, true, true));
        Assert.Contains("ataca", CastleSiegeRules.SealProblem(true, false, true, true, true, true, true));
        Assert.Contains("mestre", CastleSiegeRules.SealProblem(true, true, false, true, true, true, true));
        Assert.Contains("estátuas", CastleSiegeRules.SealProblem(true, true, true, true, false, true, true));
        Assert.Contains("pedestal", CastleSiegeRules.SealProblem(true, true, true, false, true, true, true));
        Assert.Contains("interruptores", CastleSiegeRules.SealProblem(true, true, true, true, true, true, false));
        Assert.True(CastleSiegeRules.AtSeal(505, 245));
        Assert.True(CastleSiegeRules.OnSwitch(1, 552, 288));
        Assert.False(CastleSiegeRules.OnSwitch(0, 552, 288));
    }

    [Fact]
    public void Castle_HasThreeGatesAndFourStatues_ReachedFromLorencia()
    {
        var spawns = MonsterCatalog.SpawnsByMap[CastleSiegeRules.MapId];
        Assert.Equal(3, spawns.Count(s => CastleSiegeRules.IsGate(s.SpawnId)));
        Assert.Equal(4, spawns.Count(s => CastleSiegeRules.IsStatue(s.SpawnId)));
        Assert.All(spawns, s => Assert.True(s.Passive && s.NoRespawn && s.StartsDormant));
        Assert.Equal(500_000, CastleSiegeRules.StructureHp(1) * CastleSiegeRules.DebugHpDivisor);
        Assert.Equal((100, 80), (CastleSiegeRules.StructureDefense(2), CastleSiegeRules.StructureDefense(5)));
        Assert.Equal(CastleSiegeRules.MapId, MapTravelRules.FindMove("vale")!.Value.MapId);   // #118: "/move vale" (Lorencia não tem estrada pro Vale no original)
        Assert.Equal((CastleSiegeRules.MapId, 500, 950), (WorldService.PlanTravel(1, 1140, 1012, 50, 10_000, TravelKind.Move, CastleSiegeRules.MapId, false) is var p ? (p.MapId, p.X, p.Y) : default));
        Assert.Equal(1, MapTravelRules.GateAt(CastleSiegeRules.MapId, 500, 990)!.Value.ToMap);
        Assert.Equal(CastleSiegeRules.MapId, ShopCatalog.Npcs[CastleSiegeRules.GuardsmanNpcId].MapId);
        Assert.True(CastleSiegeRules.InCastle(CastleSiegeRules.DefenderSpawn.X, CastleSiegeRules.DefenderSpawn.Y));
        Assert.False(CastleSiegeRules.InCastle(CastleSiegeRules.AttackerCamp.X, CastleSiegeRules.AttackerCamp.Y));
    }

    [Fact]
    public void World_LetsOnlyAllowedHitsThrough_AndRespawnsBySide()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var map = CastleSiegeRules.MapId;
        world.SetAwake(map, _ => true);
        Guid attacker = Guid.NewGuid(), defender = Guid.NewGuid();
        world.HitAllowed = (_, _, who) => who == attacker;
        Assert.Null(world.Hit(map, 2, 1000, defender));
        Assert.NotNull(world.Hit(map, 2, 1000, attacker));

        world.UpdatePresence(defender, map, 500, 500);
        world.RespawnOverride = (who, m) => who == defender && m == map ? (map, CastleSiegeRules.DefenderSpawn.X, CastleSiegeRules.DefenderSpawn.Y) : null;
        Assert.Equal((map, CastleSiegeRules.DefenderSpawn.X, CastleSiegeRules.DefenderSpawn.Y), world.KillPlayer(defender));
        world.UpdatePresence(attacker, map, 500, 700);
        Assert.Equal(MapCatalog.RespawnPoint(map), world.KillPlayer(attacker)); // sem lado: volta pra Lorencia
    }

    [Fact]
    public void Lord_TaxesUpTo3Percent_AndTheSeniorIsInTheTower()
    {
        Assert.Equal(30, CastleSiegeRules.Tax(1000, 3));
        Assert.Equal(30, CastleSiegeRules.Tax(1000, 9)); // no máximo 3%
        Assert.Equal(0, CastleSiegeRules.Tax(1000, -1));
        Assert.Equal(1020, CastleSiegeRules.WithTax(1000, 2));
        var senior = ShopCatalog.Npcs[CastleSiegeRules.SeniorNpcId];
        Assert.Equal((CastleSiegeRules.MapId, NpcKind.CastleLord), (senior.MapId, senior.Kind));
        Assert.InRange(senior.X, CastleSiegeRules.TowerLeft, CastleSiegeRules.TowerRight);
        Assert.InRange(senior.Y, CastleSiegeRules.WallBack, CastleSiegeRules.TowerFront);
        Assert.Equal((CastleSiegeAction.Withdraw, 50_000_000L), CastleSiegeRequestMessage.Read(CastleSiegeRequestMessage.Write(CastleSiegeAction.Withdraw, CastleSiegeRules.MaxWithdraw)));
        Assert.Equal((CastleSiegeAction.Get, 0L), CastleSiegeRequestMessage.Read([0])); // pedido antigo, só a ação
    }

    [Fact]
    public void Messages_CarryTheSiegeAndTheAlliance()
    {
        var view = new CastleSiegeView(5, 3600, "Lobos", "Ursos", true, 12, "1. Ursos — 170 pts", 1, 0b1111_0010, 7, "Ursos, Corvos", "Lobos", true, "sáb 21:00",
            OwnsCastle: true, IsLord: true, StoreTax: 2, ChaosTax: 3, Treasury: 1_234_567, LordMixReady: true);
        var (ok, message, back) = CastleSiegeResponseMessage.Read(CastleSiegeResponseMessage.Write(true, "oi", view));
        Assert.True(ok);
        Assert.Equal("oi", message);
        Assert.Equal(view, back);

        var guild = new GuildView(true, "Lobos", "", GuildEmblemRules.WithColor(GuildEmblemRules.Empty, 0, 0, 1), true, [], Alliance: "Corvos", PendingAllianceFrom: "Ursos");
        var (_, _, read) = GuildResponseMessage.Read(GuildResponseMessage.Write(true, "", guild));
        Assert.Equal(("Corvos", "Ursos"), (read.Alliance, read.PendingAllianceFrom));
    }
}
