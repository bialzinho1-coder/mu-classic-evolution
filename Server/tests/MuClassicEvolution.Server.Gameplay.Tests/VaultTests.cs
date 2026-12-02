using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #69 (Era 5b): baú da conta — grade 8×15, taxa de retirada e Zen guardado.</summary>
public class VaultTests
{
    [Fact]
    public void LorenciaHasTheTwoVaultsOfTheOriginal_InTown_AndTheyAreNotShops()
    {
        // Decisão #118: os dois guardiões do baú de Lorencia nos tiles do original (146,110) e (147,145).
        var guardians = ShopCatalog.Npcs.Values.Where(n => n.Kind == NpcKind.Vault && n.MapId == 1).ToList();
        Assert.Equal(2, guardians.Count);
        Assert.All(guardians, g => Assert.Empty(g.Stock));
        Assert.All(guardians, g => Assert.True(PkRules.IsSafe(1, g.X, g.Y)));
        Assert.Contains(guardians, g => (g.X, g.Y) == (MapCatalog.FromTile(146), MapCatalog.FromTile(110)));
    }

    [Fact]
    public void Grid_VaultIs8By15_ButBagStays8By8()
    {
        var empty = new List<GridItem>();
        Assert.True(InventoryGrid.Fits(empty, 1, 3, 0, 12, null, VaultRules.Columns, VaultRules.Rows)); // linhas 12-14
        Assert.False(InventoryGrid.Fits(empty, 1, 3, 0, 13, null, VaultRules.Columns, VaultRules.Rows));
        Assert.False(InventoryGrid.Fits(empty, 1, 3, 0, 12));                                             // mochila: só 8 linhas
        Assert.False(InventoryGrid.Fits(empty, 1, 1, 8, 0, null, VaultRules.Columns, VaultRules.Rows));

        // Baú cheio de armaduras 2×3: 4 por linha de blocos × 5 blocos = 20; a 21ª não cabe.
        var full = new List<GridItem>();
        for (var i = 0; i < 20; i++)
        {
            var spot = InventoryGrid.FindFreeSpot(full, 2, 3, null, VaultRules.Columns, VaultRules.Rows);
            Assert.NotNull(spot);
            full.Add(new GridItem(Guid.NewGuid(), spot!.Value.X, spot.Value.Y, 2, 3));
        }
        Assert.Null(InventoryGrid.FindFreeSpot(full, 2, 3, null, VaultRules.Columns, VaultRules.Rows));
    }

    [Fact]
    public void WithdrawFee_GrowsWithLevel()
    {
        Assert.Equal(12, VaultRules.WithdrawFee(1));
        Assert.Equal(770, VaultRules.WithdrawFee(380));
        Assert.Equal(12, VaultRules.WithdrawFee(0)); // nunca abaixo do nível 1
    }

    [Fact]
    public void Zen_DepositAndWithdraw_AreClamped()
    {
        Assert.Equal((500L, (string?)null), VaultRules.ZenTransfer(500, 2_000, 0));
        Assert.Equal((2_000L, (string?)null), VaultRules.ZenTransfer(9_999, 2_000, 0));                 // só o que tem
        Assert.Equal((10L, (string?)null), VaultRules.ZenTransfer(500, 2_000, VaultRules.MaxZen - 10)); // até o teto
        Assert.NotNull(VaultRules.ZenTransfer(500, 2_000, VaultRules.MaxZen).Error);
        Assert.Equal((-300L, (string?)null), VaultRules.ZenTransfer(-300, 0, 1_000));
        Assert.Equal((-1_000L, (string?)null), VaultRules.ZenTransfer(-5_000, 0, 1_000));               // só o que o baú tem
        Assert.NotNull(VaultRules.ZenTransfer(-1, 0, 0).Error);
        Assert.NotNull(VaultRules.ZenTransfer(10, 0, 0).Error);
        Assert.NotNull(VaultRules.ZenTransfer(0, 100, 100).Error);
    }

    [Fact]
    public void VaultItemInfo_KeepsVaultPositionAndStack()
    {
        var info = VaultService.ToInfo(new VaultItem { Id = Guid.NewGuid(), TemplateId = 31, GridX = 7, GridY = 14, Quantity = 20 });
        Assert.Equal((7, 14, 20, 0), (info.GridX, info.GridY, info.Quantity, info.EquippedSlot));
        Assert.Equal("Poção de Vida Pequena", info.TemplateName);
    }
}
