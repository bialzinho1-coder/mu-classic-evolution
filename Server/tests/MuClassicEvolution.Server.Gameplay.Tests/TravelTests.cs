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
        // Decisão #118: as saídas de Lorencia nos tiles do original.
        Assert.Equal((3, 500, 950), Arrival(1, 45, 320));     // Lorencia (tiles 5–6 × 38–41) → Devias
        Assert.Equal((2, 50, 500), Arrival(1, 1720, 1975));   // Lorencia (tiles 213–217 × 246–247) → Noria
        Assert.Equal((1, MapCatalog.FromTile(215), MapCatalog.FromTile(239)), Arrival(2, 10, 500)); // Noria oeste → Lorencia
        Assert.Equal((1, MapCatalog.FromTile(14), MapCatalog.FromTile(39)), Arrival(3, 500, 990));  // Devias sul → Lorencia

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
        var (sx, sy) = MapCatalog.LorenciaSpawn;
        Assert.NotNull(WorldService.PlanTravel(1, sx, sy, 50, 0, TravelKind.Gate, 0, false).Error); // cidade: nada
        Assert.Null(WorldService.PlanTravel(1, 80, 320, 50, 0, TravelKind.Gate, 0, false).Error);     // folga de 30
        Assert.Contains("nível 10", WorldService.PlanTravel(1, 45, 320, 9, 0, TravelKind.Gate, 0, false).Error);
        Assert.Null(WorldService.PlanTravel(3, 500, 990, 1, 0, TravelKind.Gate, 0, false).Error);     // voltar pra Lorencia não exige
        Assert.NotNull(WorldService.PlanTravel(1, 45, 320, 50, 0, TravelKind.Gate, 0, dead: true).Error);
        // #118: a entrada do Dungeon está no lugar do original, mas o mapa ainda não foi feito.
        Assert.Contains("ainda não está aberto", WorldService.PlanTravel(1, 980, 1860, 50, 0, TravelKind.Gate, 0, false).Error);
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
