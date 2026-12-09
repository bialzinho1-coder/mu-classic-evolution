using System.Linq;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// DEC-139, etapa 4 (conflito C-3, decidido pelo Diretor em 2026-12-09): a zona segura de Lorencia segue o desenho da cidade
/// nova — o interior da muralha e as quatro pontes inteiras, até a cabeceira de fora. Uma regra só (MapCatalog.IsInTown, lida
/// por PkRules.IsSafe): PvP, andar em vez de correr, AG/SD da cidade, guardas, sorteio de monstros e de invasões.
/// </summary>
public class SafeZoneTests139
{
    private static bool Safe(int tx, int ty) => PkRules.IsSafe(1, MapCatalog.FromTile(tx), MapCatalog.FromTile(ty));

    [Fact]
    public void EachBridge_IsSafeUpToItsOuterHead_AndTheNextTileIsField()
    {
        foreach (var (inX, inY, outX, outY, name) in new[]
                 {
                     (133, 89, 133, 88, "sul"), (134, 166, 134, 167, "norte"), (96, 127, 95, 127, "oeste"), (172, 128, 173, 128, "leste"),
                 })
        {
            Assert.True(Safe(inX, inY), $"cabeceira da ponte {name} fora da zona segura");
            Assert.False(Safe(outX, outY), $"o campo depois da ponte {name} ficou seguro");
        }
        // As bordas exatas, em unidades: o primeiro e o último ponto do tile da cabeceira sul.
        Assert.True(PkRules.IsSafe(1, 132 * 8, 89 * 8));
        Assert.False(PkRules.IsSafe(1, 132 * 8, 89 * 8 - 1));
        Assert.False(PkRules.IsSafe(1, 131 * 8 + 7, 95 * 8)); // o parapeito ao lado da ponte sul
    }

    [Fact]
    public void FractionalPositions_OnEachBridgeSeam_StaySafe()
    {
        // O cliente pergunta com float (Game.cs, Game.Players.cs). Na junção entre o interior e cada ponte não pode haver
        // fresta: o fim de um tile é o começo do seguinte (MapCatalog.IsInTown, intervalos semiabertos).
        foreach (var (x, y, name) in new[]
                 {
                     (887.5f, 128 * 8f, "oeste"), (887.99f, 1020.25f, "oeste"),
                     (157 * 8 - 0.5f, 128 * 8f, "leste"), (157 * 8 + 0.01f, 1030.75f, "leste"),
                     (134 * 8f, 105 * 8 - 0.5f, "sul"), (1070.3f, 839.99f, "sul"),
                     (134 * 8f, 151 * 8 - 0.5f, "norte"), (1075.6f, 1207.99f, "norte"),
                 })
            Assert.True(PkRules.IsSafe(1, x, y), $"fresta na junção da ponte {name} em ({x}, {y})");
        // A borda de fora continua exata, também em float: a cabeceira sul começa em y 712, a norte termina antes de 1336.
        Assert.False(PkRules.IsSafe(1, 134 * 8f, 712 - 0.01f));
        Assert.True(PkRules.IsSafe(1, 134 * 8f, 712f));
        Assert.True(PkRules.IsSafe(1, 134 * 8f, 1336 - 0.01f));
        Assert.False(PkRules.IsSafe(1, 134 * 8f, 1336f));
        // O parapeito ao lado da ponte sul (tile 131) segue fora até o último instante antes do tile 132.
        Assert.False(PkRules.IsSafe(1, 132 * 8 - 0.01f, 95 * 8f));
    }

    [Fact]
    public void TheNorthGateAndTheTown_AreSafe_AndTheFieldAroundTheMoatIsNot()
    {
        Assert.True(Safe(133, 149));  // vão do portão norte
        Assert.True(Safe(133, 148));  // a fileira de dentro do portão norte (fora do retângulo antigo)
        Assert.True(Safe(113, 108) && Safe(153, 148)); // cantos do interior
        Assert.True(Safe(144, 127));  // ao lado da fonte
        // Campo entre o fosso e o retângulo antigo: era "cidade" e deixa de ser.
        foreach (var (tx, ty) in new[] { (95, 89), (157, 89), (95, 131), (169, 146) })
        {
            Assert.False(MapObstacles.IsBlocked(1, MapCatalog.FromTile(tx), MapCatalog.FromTile(ty)), $"({tx}, {ty}) deveria ser chão de campo");
            Assert.False(Safe(tx, ty), $"campo ({tx}, {ty}) ficou seguro");
        }
        Assert.False(Safe(140, 100)); // o fosso
    }

    [Fact]
    public void WalkingIsSlowOnTheBridges_AndRunningResumesInTheField()
    {
        Assert.True(MovementRules.WalksAt(1, MapCatalog.FromTile(133), MapCatalog.FromTile(95)));
        Assert.False(MovementRules.WalksAt(1, MapCatalog.FromTile(133), MapCatalog.FromTile(85)));
    }

    [Fact]
    public void TheSafeGround_MeetsTheField_OnlyAtTheFourBridgeHeads()
    {
        // Chão livre seguro encostado em chão livre não seguro (vizinhança de 4, por célula da grade): só nas cabeceiras.
        // Falha se a grade de paredes mudar e a zona não acompanhar.
        var size = MapObstacles.GridSize(1);
        const int cell = MapObstacles.Cell;
        bool Free(int gx, int gy) => !MapObstacles.IsBlocked(1, gx * cell + cell / 2, gy * cell + cell / 2);
        bool SafeCell(int gx, int gy) => PkRules.IsSafe(1, gx * cell + cell / 2, gy * cell + cell / 2);
        static bool AtAHead(int ux, int uy)
        {
            var (tx, ty) = (ux / 8, uy / 8);
            return (ty is 88 or 89 or 166 or 167 && tx is >= 132 and <= 135) || (tx is 95 or 96 or 172 or 173 && ty is >= 126 and <= 129);
        }
        for (var gx = 90 * 2; gx < 178 * 2; gx++)
            for (var gy = 84 * 2; gy < 172 * 2; gy++)
            {
                if (!Free(gx, gy) || !SafeCell(gx, gy)) continue;
                foreach (var (nx, ny) in new[] { (gx + 1, gy), (gx - 1, gy), (gx, gy + 1), (gx, gy - 1) })
                    if (nx >= 0 && ny >= 0 && nx < size && ny < size && Free(nx, ny) && !SafeCell(nx, ny))
                        Assert.True(AtAHead(nx * cell, ny * cell), $"a zona segura encosta no campo fora de uma ponte, na célula ({nx}, {ny})");
            }
    }

    [Fact]
    public void TownArea_IsTheBoxAroundTheTownAndBridges()
    {
        Assert.Equal((96 * 8, 89 * 8, 172 * 8 + 7, 166 * 8 + 7), MapCatalog.TownArea(1));
        Assert.Equal(5, MapCatalog.TownAreas(1).Count);
        Assert.Null(MapCatalog.TownArea(2));
        Assert.Empty(MapCatalog.TownAreas(110));
    }
}
