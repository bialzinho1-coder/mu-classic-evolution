using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #77 (Era 6f): portões entre mapas, /move com Zen e nível mínimo, e Devias.</summary>
public class TravelTests
{
    [Fact]
    public void Gates_LinkLorenciaToNoriaAndDevias_AndBack()
    {
        Assert.Equal((3, 500, 950), Arrival(1, 500, 10));  // Lorencia norte → Devias
        Assert.Equal((2, 50, 500), Arrival(1, 990, 500));  // Lorencia leste → Noria
        Assert.Equal((1, 950, 500), Arrival(2, 10, 500));  // Noria oeste → Lorencia
        Assert.Equal((1, 500, 50), Arrival(3, 500, 990));  // Devias sul → Lorencia

        // Quem chega não cai de volta no portão do mapa novo.
        foreach (var gate in MapTravelRules.Gates)
            Assert.Null(MapTravelRules.GateAt(gate.ToMap, gate.ToX, gate.ToY));
    }

    private static (int, int, int) Arrival(int map, int x, int y)
    {
        var plan = WorldService.PlanTravel(map, x, y, 50, 0, TravelKind.Gate, 0, dead: false);
        Assert.Null(plan.Error);
        return (plan.MapId, plan.X, plan.Y);
    }

    [Fact]
    public void Gate_NeedsToBeAtTheExit_AndLevel10ForNoriaAndDevias()
    {
        Assert.NotNull(WorldService.PlanTravel(1, 500, 575, 50, 0, TravelKind.Gate, 0, false).Error); // praça: nada
        Assert.Null(WorldService.PlanTravel(1, 500, 45, 50, 0, TravelKind.Gate, 0, false).Error);     // folga de 30
        Assert.Contains("nível 10", WorldService.PlanTravel(1, 500, 10, 9, 0, TravelKind.Gate, 0, false).Error);
        Assert.Null(WorldService.PlanTravel(3, 500, 990, 1, 0, TravelKind.Gate, 0, false).Error);     // voltar pra Lorencia não exige
        Assert.NotNull(WorldService.PlanTravel(1, 500, 10, 50, 0, TravelKind.Gate, 0, dead: true).Error);
    }

    [Fact]
    public void Move_ChargesZen_AndLandsInTown()
    {
        var plan = WorldService.PlanTravel(1, 500, 575, 30, 5_000, TravelKind.Move, 3, false);
        Assert.Null(plan.Error);
        Assert.Equal((3, 500, 585, 2_000L), (plan.MapId, plan.X, plan.Y, plan.Cost));

        Assert.Contains("2.000", WorldService.PlanTravel(1, 500, 575, 30, 1_999, TravelKind.Move, 3, false).Error ?? "", StringComparison.Ordinal);
        Assert.NotNull(WorldService.PlanTravel(1, 500, 575, 5, 9_000, TravelKind.Move, 2, false).Error);  // nível 10
        Assert.NotNull(WorldService.PlanTravel(1, 500, 575, 50, 9_000, TravelKind.Move, 4, false).Error); // Dungeon não existe ainda
        Assert.Equal(1, MapTravelRules.FindMove("LORENCIA")!.Value.MapId);
        Assert.Null(MapTravelRules.FindMove("atlans"));
    }

    [Fact]
    public void Devias_HasCarenAndItsMonsters()
    {
        var caren = ShopCatalog.Npcs.Values.Single(n => n.MapId == 3 && n.Name == "Caren"); // decisão #87: a Sebina também está em Devias
        Assert.Equal(("Caren", NpcKind.Shop), (caren.Name, caren.Kind));
        Assert.Contains(35, caren.Stock); // pergaminho de retorno
        Assert.Equal(new[] { "Assassin", "Elite Yeti", "Hommerd", "Ice Monster", "Ice Queen", "Worm", "Yeti" }, MonsterCatalog.SpawnsByMap[3].Where(s => !s.Guard && !InvasionRules.IsInvasionSpawn(s.SpawnId)).Select(s => s.Name).Distinct().OrderBy(n => n));
        Assert.All(MonsterCatalog.SpawnsByMap[3].Where(s => !s.Guard && !InvasionRules.IsInvasionSpawn(s.SpawnId)), s => Assert.True(Math.Sqrt(Math.Pow(s.HomeX - 500, 2) + Math.Pow(s.HomeY - 500, 2)) > 220));
        Assert.Equal((3, 500, 585), MapCatalog.RespawnPoint(3));
    }

    [Fact]
    public void TravelMessages_RoundTrip()
    {
        Assert.Equal(((byte)2, 3), TravelMessage.ReadRequest(TravelMessage.WriteRequest(2, 3)));
        Assert.Equal((true, "ok", 2, "Noria", 50, 500), TravelMessage.ReadResponse(TravelMessage.WriteResponse(true, "ok", 2, "Noria", 50, 500)));
        Assert.Equal(1160, (int)GameOpcode.TravelRequest);
    }
}
