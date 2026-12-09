using System.Collections.Generic;
using System.Linq;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Decisão #119, revista na promoção da Lorencia nova (DEC-139, etapa 4): a grade de paredes do servidor passa a ser a da
/// planta do original (DEC-156: a colisão segue a grade do mapa). Os testes do cenário antigo (muralha retangular em
/// 95–172 × 89–147, portões em (131, 89), (131, 147), (95, 127), (172, 125) e ruas retas até a praça) não valem para a
/// planta nova; estes conferem o mesmo propósito nela: dá para chegar a todo NPC, saída e chegada; o anel tem quatro
/// portões abertos e é fechado no resto; as quatro pontes ligam a cidade ao campo.
/// </summary>
public class LorenciaSceneryTests119
{
    private const int Cell = MapObstacles.Cell;

    private static bool FreeAround(int x, int y, int radius) =>
        Enumerable.Range(-radius, 2 * radius + 1).All(dx => Enumerable.Range(-radius, 2 * radius + 1).All(dy => !MapObstacles.IsBlocked(1, x + dx, y + dy)));

    /// <summary>As células livres ligadas a pé (vizinhança de 4) ao ponto de nascimento.</summary>
    private static bool[,] ReachableFromSpawn()
    {
        var size = MapObstacles.GridSize(1);
        var seen = new bool[size, size];
        bool Free(int gx, int gy) => !MapObstacles.IsBlocked(1, gx * Cell + Cell / 2, gy * Cell + Cell / 2);
        var (sx, sy) = (MapCatalog.LorenciaSpawn.X / Cell, MapCatalog.LorenciaSpawn.Y / Cell);
        Assert.True(Free(sx, sy), "o ponto de nascimento cai numa parede");
        var queue = new Queue<(int, int)>();
        seen[sx, sy] = true;
        queue.Enqueue((sx, sy));
        while (queue.Count > 0)
        {
            var (gx, gy) = queue.Dequeue();
            foreach (var (nx, ny) in new[] { (gx + 1, gy), (gx - 1, gy), (gx, gy + 1), (gx, gy - 1) })
                if (nx >= 0 && ny >= 0 && nx < size && ny < size && !seen[nx, ny] && Free(nx, ny))
                {
                    seen[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
        }
        return seen;
    }

    /// <summary>Alguma célula alcançável fica a até <paramref name="range"/> unidades do ponto.</summary>
    private static bool Reaches(bool[,] reach, int x, int y, int range)
    {
        var size = reach.GetLength(0);
        for (var gx = System.Math.Max(0, (x - range) / Cell); gx <= System.Math.Min(size - 1, (x + range) / Cell); gx++)
            for (var gy = System.Math.Max(0, (y - range) / Cell); gy <= System.Math.Min(size - 1, (y + range) / Cell); gy++)
            {
                var (cx, cy) = (gx * Cell + Cell / 2 - x, gy * Cell + Cell / 2 - y);
                if (reach[gx, gy] && cx * cx + cy * cy <= range * range) return true;
            }
        return false;
    }

    [Fact]
    public void SpawnNpcsExitsAndArrivals_AreReachableOnFoot()
    {
        var (x, y) = MapCatalog.LorenciaSpawn;
        Assert.True(FreeAround(x, y, 12), $"o ponto de nascimento ({x}, {y}) encosta numa parede");
        var reach = ReachableFromSpawn();
        // Todo NPC fica em chão livre (raio de 4 unidades, como no cenário antigo) e alcançável a pé. Exceções pela
        // coordenada exata, para que um NPC novo ou movido não herde a folga:
        //  - Lumen (123, 135), atrás do balcão como no original, e Treinador (128, 120), na mureta do bar (o Diretor decidiu
        //    mantê-lo lá em 2026-12-09, C-2): ficam em tile bloqueado; basta o jogador chegar ao alcance de fala (InteractRange).
        //  - Guardião do Baú (147, 145): de costas para a parede da casa, que começa 4 unidades ao norte dele; exige raio 3.
        var talkOnly = new HashSet<(int, int)> { (MapCatalog.FromTile(123), MapCatalog.FromTile(135)), (MapCatalog.FromTile(128), MapCatalog.FromTile(120)) };
        var againstTheWall = (MapCatalog.FromTile(147), MapCatalog.FromTile(145));
        foreach (var npc in ShopCatalog.Npcs.Values.Where(n => n.MapId == 1))
        {
            if (!talkOnly.Contains((npc.X, npc.Y)))
                Assert.True(FreeAround(npc.X, npc.Y, (npc.X, npc.Y) == againstTheWall ? 3 : 4), $"{npc.Name} ({npc.X}, {npc.Y}) encosta numa parede");
            Assert.True(Reaches(reach, npc.X, npc.Y, ShopCatalog.InteractRange), $"{npc.Name} ({npc.X}, {npc.Y}) fora do alcance a pé");
        }
        foreach (var gate in MapTravelRules.Gates.Where(g => g.FromMap == 1))
        {
            var (gx, gy) = ((gate.MinX + gate.MaxX) / 2, (gate.MinY + gate.MaxY) / 2);
            Assert.True(FreeAround(gx, gy, 4) && Reaches(reach, gx, gy, 4), $"saída pra {gate.ToMap} bloqueada ou isolada");
        }
        foreach (var arrival in MapTravelRules.Gates.Where(g => g.ToMap == 1))
            Assert.True(FreeAround(arrival.ToX, arrival.ToY, 4) && Reaches(reach, arrival.ToX, arrival.ToY, 4),
                $"chegada em Lorencia ({arrival.ToX}, {arrival.ToY}) bloqueada ou isolada");
    }

    [Fact]
    public void TheFourGatesOfTheRing_AreOpen_AndTheRingIsClosedElsewhere()
    {
        // DEC-139: portões de 4 tiles — sul e norte em x 132–135 (anel em y 105–107 e 149–150), oeste e leste em y 126–129
        // (anel em x 111–112 e 154–156). O meio do vão fica na divisa dos tiles 133/134 e 127/128.
        const int midX = 134 * 8, midY = 128 * 8;
        foreach (var (gx, gy, name) in new[] { (midX, 106 * 8 + 4, "sul"), (midX, 150 * 8, "norte"), (112 * 8, midY, "oeste"), (155 * 8 + 4, midY, "leste") })
            Assert.True(FreeAround(gx, gy, 8), $"portão {name} fechado");
        static bool CrossesY(int x, int wallY) => Enumerable.Range(wallY - 12, 25).Any(y => MapObstacles.IsBlocked(1, x, y));
        static bool CrossesX(int wallX, int y) => Enumerable.Range(wallX - 12, 25).Any(x => MapObstacles.IsBlocked(1, x, y));
        foreach (var tx in new[] { 114, 120, 126, 130, 138, 144, 150, 153 })
        {
            Assert.True(CrossesY(MapCatalog.FromTile(tx), 106 * 8 + 4), $"anel sul aberto no tile {tx}");
            Assert.True(CrossesY(MapCatalog.FromTile(tx), 150 * 8), $"anel norte aberto no tile {tx}");
        }
        foreach (var ty in new[] { 109, 114, 120, 124, 132, 138, 144, 148 })
        {
            Assert.True(CrossesX(112 * 8, MapCatalog.FromTile(ty)), $"anel oeste aberto no tile {ty}");
            Assert.True(CrossesX(155 * 8 + 4, MapCatalog.FromTile(ty)), $"anel leste aberto no tile {ty}");
        }
    }

    [Fact]
    public void TheFourBridges_LinkTheTownToTheField()
    {
        // A ponta de fora de cada ponte (DEC-141) é chão livre e se chega nela a pé, saindo do nascimento.
        var reach = ReachableFromSpawn();
        foreach (var (x, y, name) in new[] { (134 * 8, 89 * 8 + 4, "sul"), (134 * 8, 166 * 8 + 4, "norte"), (96 * 8 + 4, 128 * 8, "oeste"), (172 * 8 + 4, 128 * 8, "leste") })
            Assert.True(FreeAround(x, y, 8) && Reaches(reach, x, y, 4), $"ponte {name} fechada");
        // O fosso bloqueia: no meio dele, entre a ponte sul e a leste, não se anda.
        Assert.True(MapObstacles.IsBlocked(1, MapCatalog.FromTile(160), MapCatalog.FromTile(100)));
        Assert.True(MapObstacles.IsBlocked(1, MapCatalog.FromTile(105), MapCatalog.FromTile(155)));
    }
}
