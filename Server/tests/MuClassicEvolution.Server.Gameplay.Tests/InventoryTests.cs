using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #63 (Era 2): mochila 8×8, tamanhos, equipar com troca, drops e itens no chão.</summary>
public class InventoryTests
{
    private static Character DarkKnight(int level = 1, int strength = 28) =>
        new() { Id = Guid.NewGuid(), Name = "Teste", Class = CharacterClass.DarkKnight, Level = level, Strength = strength, Agility = 20, Vitality = 25, Energy = 10 };

    private static Item Bag(int templateId, int x, int y) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y };

    private static Item Worn(int templateId, EquipmentSlot slot) => new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot };

    // --- grade -------------------------------------------------------------------------------

    [Fact]
    public void Grid_RejectsOutOfBoundsAndOverlap_AcceptsTouchingItems()
    {
        var items = new[] { new GridItem(Guid.NewGuid(), 0, 0, 2, 3) }; // armadura no canto

        Assert.False(InventoryGrid.Fits(items, 1, 3, 7, 6));  // passa da última linha
        Assert.False(InventoryGrid.Fits(items, 2, 2, 7, 0));  // passa da última coluna
        Assert.False(InventoryGrid.Fits(items, 1, 1, 1, 2));  // dentro da armadura
        Assert.True(InventoryGrid.Fits(items, 1, 3, 2, 0));   // encostado do lado
        Assert.True(InventoryGrid.Fits(items, 2, 2, 0, 3));   // encostado embaixo
        Assert.True(InventoryGrid.Fits(items, 2, 3, 0, 0, ignoreId: items[0].Id)); // o próprio item pode ficar onde está
    }

    [Fact]
    public void Grid_FindFreeSpot_ScansRowByRow_AndReportsFull()
    {
        var items = new List<GridItem> { new(Guid.NewGuid(), 0, 0, 2, 3) };
        Assert.Equal((2, 0), InventoryGrid.FindFreeSpot(items, 1, 3));

        var full = new List<GridItem>();
        for (var y = 0; y < InventoryGrid.Rows; y++)
        for (var x = 0; x < InventoryGrid.Columns; x++)
            full.Add(new GridItem(Guid.NewGuid(), x, y, 1, 1));
        Assert.Null(InventoryGrid.FindFreeSpot(full, 1, 1));
    }

    [Fact]
    public void Catalog_EveryItemHasASizeThatFitsTheGrid()
    {
        foreach (var template in ItemCatalog.Templates.Values)
        {
            var (w, h) = ItemCatalog.SizeOf(template);
            Assert.InRange(w, 1, InventoryGrid.Columns);
            Assert.InRange(h, 1, InventoryGrid.Rows);
        }

        Assert.Equal((1, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[1]));    // espada
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[2]));    // armadura
        Assert.Equal((2, 2), ItemCatalog.SizeOf(ItemCatalog.Templates[3]));    // elmo
        Assert.Equal((3, 2), ItemCatalog.SizeOf(ItemCatalog.Templates[14]));   // asas
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[1101])); // arco
        Assert.Equal((1, 1), ItemCatalog.SizeOf(ItemCatalog.Templates[6]));    // consumível
    }

    // --- mover / equipar ---------------------------------------------------------------------

    [Fact]
    public void MoveToGrid_RejectsOverlap_AndUnequipsWhenTargetIsFree()
    {
        var armor = Bag(2, 0, 0);
        var helm = Worn(3, EquipmentSlot.Helm);
        var items = new List<Item> { armor, helm };

        Assert.False(InventoryRules.MoveToGrid(items, helm.Id, 1, 1).Success);
        Assert.Equal(EquipmentSlot.Helm, helm.EquippedSlot);

        Assert.True(InventoryRules.MoveToGrid(items, helm.Id, 2, 0).Success);
        Assert.Null(helm.EquippedSlot);
        Assert.Equal((2, 0), (helm.GridX!.Value, helm.GridY!.Value));
    }

    [Fact]
    public void Equip_IntoOccupiedSlot_SwapsOldPieceIntoTheFreedCell()
    {
        var oldSword = Worn(1, EquipmentSlot.WeaponRight);
        var newSword = Bag(901, 5, 2); // Lâmina do Recruta: nível 20, 24 STR
        var items = new List<Item> { oldSword, newSword };

        var (ok, _) = InventoryRules.Equip(DarkKnight(level: 20, strength: 30), items, newSword.Id, EquipmentSlot.WeaponRight);

        Assert.True(ok);
        Assert.Equal(EquipmentSlot.WeaponRight, newSword.EquippedSlot);
        Assert.Null(newSword.GridX);
        Assert.Null(oldSword.EquippedSlot);
        Assert.Equal((5, 2), (oldSword.GridX!.Value, oldSword.GridY!.Value));
    }

    [Fact]
    public void Equip_ChecksSlotLevelAndAttribute()
    {
        var helm = Bag(3, 0, 0);
        var blade = Bag(901, 2, 0);
        var items = new List<Item> { helm, blade };

        Assert.False(InventoryRules.Equip(DarkKnight(), items, helm.Id, EquipmentSlot.Armor).Success);
        Assert.Contains("nível 20", InventoryRules.Equip(DarkKnight(level: 1), items, blade.Id, EquipmentSlot.WeaponRight).Message);
        Assert.Contains("24", InventoryRules.Equip(DarkKnight(level: 20, strength: 10), items, blade.Id, EquipmentSlot.WeaponRight).Message);
        Assert.Equal(2, items.Count(i => i.EquippedSlot is null));
    }

    [Fact]
    public void Equip_SwapFailsCleanly_WhenBagHasNoRoomForTheOldPiece()
    {
        // Mochila lotada de itens 1×1, menos a coluna 0 (linhas 0-2) onde está a espada nova (1×3).
        // Equipada está um arco (2×3): ao trocar, o arco não cabe no buraco 1×3 que a espada deixa.
        var items = new List<Item>();
        for (var y = 0; y < InventoryGrid.Rows; y++)
        for (var x = 0; x < InventoryGrid.Columns; x++)
            if (!(x == 0 && y < 3)) items.Add(Bag(6, x, y));
        var newSword = Bag(1, 0, 0);
        var wornBow = Worn(1101, EquipmentSlot.WeaponRight);
        items.Add(newSword);
        items.Add(wornBow);

        var (ok, message) = InventoryRules.Equip(DarkKnight(), items, newSword.Id, EquipmentSlot.WeaponRight);

        Assert.False(ok);
        Assert.Contains("Sem espaço", message);
        Assert.Equal(EquipmentSlot.WeaponRight, wornBow.EquippedSlot); // nada mudou
        Assert.Equal((0, 0), (newSword.GridX!.Value, newSword.GridY!.Value));
    }

    [Fact]
    public void PlaceUnplacedItems_GivesOldItemsAFreeCell()
    {
        var oldItem = new Item { Id = Guid.NewGuid(), TemplateId = 2 }; // sem GridX/GridY (antes da Era 2)
        var items = new List<Item> { Bag(1, 0, 0), oldItem };

        Assert.True(InventoryRules.PlaceUnplacedItems(items));
        Assert.Equal((1, 0), (oldItem.GridX!.Value, oldItem.GridY!.Value));
        Assert.False(InventoryRules.PlaceUnplacedItems(items));
    }

    [Fact]
    public void Rings_FitEitherFinger_OtherItemsOnlyTheirOwnSlot()
    {
        var ring = new ItemTemplate(9999, "Anel de Teste", EquipmentSlot.RingLeft, 0, 0, 0, 1);
        Assert.True(ItemCatalog.FitsEquipmentSlot(ring, EquipmentSlot.RingLeft));
        Assert.True(ItemCatalog.FitsEquipmentSlot(ring, EquipmentSlot.RingRight));
        Assert.False(ItemCatalog.FitsEquipmentSlot(ring, EquipmentSlot.Pendant));
        Assert.False(ItemCatalog.FitsEquipmentSlot(ItemCatalog.Templates[6], EquipmentSlot.Helm)); // consumível
    }

    // --- drops -------------------------------------------------------------------------------

    [Fact]
    public void MonsterDrop_RespectsChance_AndOnlyRollsItemsNearTheMonsterLevel()
    {
        Assert.Null(ItemCatalog.RollMonsterDrop(10, new FixedRandom(nextDouble: 0.5)));

        for (var index = 0; index < 40; index++)
        {
            var drop = ItemCatalog.RollMonsterDrop(10, new FixedRandom(nextDouble: 0.0, nextInt: index));
            if (drop is not { } d) continue;
            Assert.True(ItemCatalog.Templates[d.TemplateId].LevelRequirement <= 10 + ItemCatalog.DropLevelMargin);
        }
    }

    // --- chão --------------------------------------------------------------------------------

    [Fact]
    public void Ground_ReservedForKiller_ThenFree_AndExpires()
    {
        var now = DateTimeOffset.UtcNow;
        var registry = new GroundItemRegistry(() => now);
        var killer = Guid.NewGuid();
        var other = Guid.NewGuid();
        var item = registry.Drop(mapId: 1, x: 500, y: 500, templateId: 1, upgradeLevel: 0, isExcellent: false, reservedFor: killer);

        Assert.False(registry.TryTake(item.GroundId, other, 1, 500, 500).Success);       // reservado
        Assert.False(registry.TryTake(item.GroundId, killer, 1, 560, 500).Success);      // longe demais
        Assert.False(registry.TryTake(item.GroundId, killer, 2, 500, 500).Success);      // outro mapa

        now += GroundItemRegistry.OwnerPriority + TimeSpan.FromSeconds(1);
        var taken = registry.TryTake(item.GroundId, other, 1, 510, 505);
        Assert.True(taken.Success);
        Assert.Empty(registry.ListMap(1));

        registry.Restore(taken.Item!);
        Assert.Single(registry.ListMap(1));

        now += GroundItemRegistry.Lifetime;
        Assert.Empty(registry.ListMap(1));
    }
}
