using System.Linq;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #119: o cenário novo de Lorencia não fecha NPC, saída, portão da muralha nem o lugar de nascer.</summary>
public class LorenciaSceneryTests119
{
    private static bool FreeAround(int x, int y, int radius) =>
        Enumerable.Range(-radius, 2 * radius + 1).All(dx => Enumerable.Range(-radius, 2 * radius + 1).All(dy => !MapObstacles.IsBlocked(1, x + dx, y + dy)));

    [Fact]
    public void NpcsExitsAndSpawn_AreOnFreeGround()
    {
        foreach (var npc in ShopCatalog.Npcs.Values.Where(n => n.MapId == 1))
            Assert.True(FreeAround(npc.X, npc.Y, 4), $"{npc.Name} ({npc.X}, {npc.Y}) encostado numa parede");
        foreach (var gate in MapTravelRules.Gates.Where(g => g.FromMap == 1))
            Assert.True(FreeAround((gate.MinX + gate.MaxX) / 2, (gate.MinY + gate.MaxY) / 2, 4), $"saída pra {gate.ToMap} bloqueada");
        var (x, y) = MapCatalog.LorenciaSpawn;
        Assert.True(FreeAround(x, y, 12));
    }

    [Fact]
    public void TheFourGatesOfTheTownWall_AreOpen_AndTheWallIsClosedElsewhere()
    {
        // Os portões da muralha nos tiles do original (onde os guardas ficam): S (131, 89), N (131, 148), O (95, 127), L (173, 125).
        foreach (var (tx, ty) in new[] { (131, 89), (131, 147), (95, 127), (172, 125) })
            Assert.True(FreeAround(MapCatalog.FromTile(tx), MapCatalog.FromTile(ty), 8), $"portão ({tx}, {ty}) fechado");
        // Longe dos portões, a muralha bloqueia: atravessando o muro (de baixo e de cima) sempre se bate nele. A grade
        // marca a casca dos sólidos (a colisão é a superfície), então basta uma célula bloqueada na faixa do muro.
        static bool Crosses(int x, int wallY) => Enumerable.Range(wallY - 12, 25).Any(y => MapObstacles.IsBlocked(1, x, y));
        foreach (var tx in new[] { 100, 105, 115, 145, 160, 168 })
        {
            Assert.True(Crosses(MapCatalog.FromTile(tx), 89 * 8), $"muro de baixo aberto no tile {tx}");
            Assert.True(Crosses(MapCatalog.FromTile(tx), 148 * 8), $"muro de cima aberto no tile {tx}");
        }
    }

    [Fact]
    public void TheStreetsFromThePlazaToTheGates_AreClear()
    {
        static void Street(int fromX, int fromY, int toX, int toY)
        {
            var steps = System.Math.Max(System.Math.Abs(toX - fromX), System.Math.Abs(toY - fromY));
            for (var i = 0; i <= steps; i++)
            {
                var (tx, ty) = (fromX + (toX - fromX) * i / steps, fromY + (toY - fromY) * i / steps);
                Assert.True(FreeAround(MapCatalog.FromTile(tx), MapCatalog.FromTile(ty), 6), $"rua bloqueada no tile ({tx}, {ty})");
            }
        }
        Street(96, 127, 128, 127);  // oeste
        Street(142, 125, 172, 125); // leste
        Street(131, 90, 131, 120);  // sul
        Street(131, 134, 131, 147); // norte
    }
}
