using System.Text.Json;
using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Decisão #190, pedido do Diretor em 2026-12-09: o TesteVeterano do seed de desenvolvimento ganha uma unidade de cada
/// arma e escudo com modelo, e os personagens de teste saem de célula bloqueada de Lorencia. Só o seed — não é regra do jogo.
/// </summary>
public class WeaponKitSeedTests190
{
    private static readonly Guid Hero = Guid.NewGuid(), Account = Guid.NewGuid();

    private static List<Item> VeteranItems() =>
        CharacterService.StarterKit.Select(k => new Item
        {
            Id = Guid.NewGuid(), CharacterId = Hero, TemplateId = k.Slot == EquipmentSlot.WeaponRight ? 904 : k.TemplateId, EquippedSlot = k.Slot,
        }).ToList();

    [Fact]
    public void TheKit_IsExactlyTheWeaponsAndShieldsWithAModel()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Client", "Assets", "Models", "Armas", "aparencia.json"))) dir = dir.Parent;
        Assert.NotNull(dir);
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "Client", "Assets", "Models", "Armas", "aparencia.json")));
        var ids = json.RootElement.GetProperty("armas").EnumerateObject().Concat(json.RootElement.GetProperty("escudos").EnumerateObject())
            .Select(p => int.Parse(p.Name)).ToList();
        Assert.Equal(ids.OrderBy(i => i), DevelopmentSeed.WeaponKit.OrderBy(i => i));
    }

    [Fact]
    public void EveryKitPiece_IsAnItemOfTheCatalog_AndNoneRepeats()
    {
        Assert.Equal(DevelopmentSeed.WeaponKit.Length, DevelopmentSeed.WeaponKit.Distinct().Count());
        foreach (var id in DevelopmentSeed.WeaponKit)
        {
            Assert.True(ItemCatalog.Templates.TryGetValue(id, out var t), $"o item {id} não existe no catálogo");
            Assert.True(t!.Slot is EquipmentSlot.WeaponRight or EquipmentSlot.WeaponLeft, $"o item {id} não é arma nem escudo");
        }
    }

    [Fact]
    public void TheVeteran_GetsEverythingButTheSwordHeAlreadyHas_WithNothingEquipped()
    {
        var items = VeteranItems();
        var equippedBefore = items.Where(i => i.EquippedSlot is not null).Select(i => (i.Id, i.EquippedSlot)).ToList();
        var plan = DevelopmentSeed.PlanWeaponKit(items, [], Hero, Account);

        var given = plan.ToInventory.Select(i => i.TemplateId).Concat(plan.ToVault.Select(v => v.TemplateId)).ToList();
        Assert.Equal(DevelopmentSeed.WeaponKit.Length - 1, given.Count);
        Assert.DoesNotContain(904, given);
        Assert.Empty(plan.NoRoom);
        Assert.All(plan.ToInventory, i => Assert.Null(i.EquippedSlot));
        Assert.All(plan.ToInventory, i => Assert.Equal(Hero, i.CharacterId));
        Assert.All(plan.ToVault, v => Assert.Equal(Account, v.AccountId));
        Assert.Equal(equippedBefore, items.Where(i => i.EquippedSlot is not null).Select(i => (i.Id, i.EquippedSlot)).ToList());
        // Nenhuma peça da mochila encosta em outra (a mesma grade que o servidor valida).
        var bag = InventoryRules.BagItems(items);
        foreach (var cell in bag)
            Assert.True(InventoryGrid.Fits(bag, cell.Width, cell.Height, cell.X, cell.Y, cell.Id));
    }

    [Fact]
    public void RunningTheSeedAgain_AddsNothing()
    {
        var items = VeteranItems();
        var vault = new List<VaultItem>();
        DevelopmentSeed.PlanWeaponKit(items, vault, Hero, Account);
        var again = DevelopmentSeed.PlanWeaponKit(items, vault, Hero, Account);
        Assert.Empty(again.ToInventory);
        Assert.Empty(again.ToVault);
        Assert.Empty(again.NoRoom);
    }

    [Fact]
    public void APieceAlreadyInTheVault_IsNotGivenAgain()
    {
        var vault = new List<VaultItem> { new() { Id = Guid.NewGuid(), AccountId = Account, TemplateId = 3013, GridX = 0, GridY = 0 } };
        var plan = DevelopmentSeed.PlanWeaponKit(VeteranItems(), vault, Hero, Account);
        Assert.DoesNotContain(plan.ToInventory, i => i.TemplateId == 3013);
        Assert.DoesNotContain(plan.ToVault, v => v.TemplateId == 3013);
    }

    [Fact]
    public void WithTheBagFull_TheKitGoesToTheVault_AndWithBothFull_NothingIsForced()
    {
        var items = VeteranItems();
        for (var x = 0; x < InventoryGrid.Columns; x++)
            for (var y = 0; y < InventoryGrid.Rows; y++)
                items.Add(new Item { Id = Guid.NewGuid(), CharacterId = Hero, TemplateId = 1, GridX = x, GridY = y }); // qualquer coisa ocupando cada célula
        var plan = DevelopmentSeed.PlanWeaponKit(items, [], Hero, Account);
        Assert.Empty(plan.ToInventory);
        Assert.Equal(DevelopmentSeed.WeaponKit.Length - 1, plan.ToVault.Count + plan.NoRoom.Count);
        Assert.NotEmpty(plan.ToVault);

        var fullVault = new List<VaultItem>();
        for (var x = 0; x < VaultRules.Columns; x++)
            for (var y = 0; y < VaultRules.Rows; y++)
                fullVault.Add(new VaultItem { Id = Guid.NewGuid(), AccountId = Account, TemplateId = 1, GridX = x, GridY = y });
        var none = DevelopmentSeed.PlanWeaponKit(items, fullVault, Hero, Account);
        Assert.Empty(none.ToInventory);
        Assert.Empty(none.ToVault);
        Assert.Equal(DevelopmentSeed.WeaponKit.Length - 1, none.NoRoom.Count);
    }

    [Fact]
    public void ATestCharacterInsideAWallOfLorencia_GoesToTheTownSpawn()
    {
        Assert.False(MapObstacles.IsBlocked(1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y), "o ponto de nascimento está bloqueado");
        var stuck = new Character { Name = "TesteVeterano", MapId = 1, PositionX = -10, PositionY = -10 }; // fora do mapa conta como bloqueado
        Assert.True(DevelopmentSeed.RelocateIfBlocked(stuck));
        Assert.Equal(MapCatalog.LorenciaSpawn, (stuck.PositionX, stuck.PositionY));
    }

    [Fact]
    public void AFreeCellOrAnotherMap_IsLeftAlone()
    {
        var free = new Character { Name = "TesteVeterano", MapId = 1, PositionX = MapCatalog.LorenciaSpawn.X + 1, PositionY = MapCatalog.LorenciaSpawn.Y };
        Assert.False(DevelopmentSeed.RelocateIfBlocked(free));
        Assert.Equal(MapCatalog.LorenciaSpawn.X + 1, free.PositionX);

        var elsewhere = new Character { Name = "TesteVeterano", MapId = 2, PositionX = -10, PositionY = -10 };
        Assert.False(DevelopmentSeed.RelocateIfBlocked(elsewhere));
        Assert.Equal(-10, elsewhere.PositionX);
    }
}
