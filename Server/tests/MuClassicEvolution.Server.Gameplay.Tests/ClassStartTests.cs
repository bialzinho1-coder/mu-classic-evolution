using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #78 (Era 7a): Dark Wizard e Fairy Elf — kit inicial, a elfa em Noria, arco e flechas.</summary>
public class ClassStartTests
{
    private static Item Worn(int templateId, EquipmentSlot slot, int quantity = 1) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, Quantity = quantity };

    [Fact]
    public void StarterKit_GivesEachClassItsWeapon_AndLeatherToAll()
    {
        Assert.Contains((1, EquipmentSlot.WeaponRight, 1), CharacterService.StarterKitFor(CharacterClass.DarkKnight));
        Assert.Contains((7, EquipmentSlot.WeaponRight, 1), CharacterService.StarterKitFor(CharacterClass.DarkWizard));
        var elf = CharacterService.StarterKitFor(CharacterClass.FairyElf);
        Assert.Contains((8, EquipmentSlot.WeaponRight, 1), elf);
        Assert.Contains((ArcheryRules.Arrows, EquipmentSlot.WeaponLeft, ArcheryRules.ArrowStack), elf);

        foreach (var c in new[] { CharacterClass.DarkKnight, CharacterClass.DarkWizard, CharacterClass.FairyElf })
        {
            var kit = CharacterService.StarterKitFor(c);
            // Decisão #80: as 5 peças do set inicial da própria classe (antes era o couro pra todos).
            Assert.Equal(ArmorSetRules.StarterSet(c).Select(p => p.TemplateId).Order(),
                kit.Where(k => k.Slot is not (EquipmentSlot.WeaponRight or EquipmentSlot.WeaponLeft)).Select(k => k.TemplateId).Order());
            Assert.All(kit, k => Assert.True(ItemCatalog.FitsEquipmentSlot(ItemCatalog.Templates[k.TemplateId], k.Slot)));
        }
    }

    [Fact]
    public void FairyElf_StartsInNoria_AndEntersItAtLevel1()
    {
        Assert.Equal(2, CharacterService.StartMap(CharacterClass.FairyElf));
        Assert.Equal(1, CharacterService.StartMap(CharacterClass.DarkWizard));
        Assert.Equal(1, CharacterService.StartMap(CharacterClass.DarkKnight));

        // Noria é a casa da elfa: o portão de Lorencia leste a deixa passar no nível 1; os outros, só no 10.
        Assert.Null(WorldService.PlanTravel(1, 1720, 1975, 1, 0, TravelKind.Gate, 0, false, CharacterClass.FairyElf).Error); // #118: saída pra Noria
        Assert.NotNull(WorldService.PlanTravel(1, 1720, 1975, 1, 0, TravelKind.Gate, 0, false, CharacterClass.DarkWizard).Error);
        Assert.NotNull(WorldService.PlanTravel(1, 45, 320, 1, 0, TravelKind.Gate, 0, false, CharacterClass.FairyElf).Error); // Devias continua 10
    }

    [Fact]
    public void Bow_ShootsOneArrowPerAttack_AndStopsWithoutArrows()
    {
        var items = new List<Item> { Worn(8, EquipmentSlot.WeaponRight), Worn(ArcheryRules.Arrows, EquipmentSlot.WeaponLeft, 2) };

        var first = InventoryRules.ShootArrow(items);
        Assert.Equal((null, true, null), (first.Problem, first.IsBow, first.Emptied));
        Assert.Equal(1, items.Single(i => i.TemplateId == ArcheryRules.Arrows).Quantity);

        var last = InventoryRules.ShootArrow(items);
        Assert.Null(last.Problem);
        Assert.NotNull(last.Emptied);                                  // a pilha acabou: sai do inventário
        Assert.DoesNotContain(items, i => i.TemplateId == ArcheryRules.Arrows);

        Assert.Equal(ArcheryRules.NoArrows, InventoryRules.ShootArrow(items).Problem);
    }

    [Fact]
    public void MeleeWeapons_DoNotUseArrows()
    {
        var sword = new List<Item> { Worn(1, EquipmentSlot.WeaponRight) };
        Assert.Equal((null, false, null), InventoryRules.ShootArrow(sword));
        var staff = new List<Item> { Worn(7, EquipmentSlot.WeaponRight), Worn(ArcheryRules.Arrows, EquipmentSlot.WeaponLeft, 5) };
        Assert.False(InventoryRules.ShootArrow(staff).IsBow);
        Assert.Equal(5, staff[1].Quantity);
        Assert.True(ArcheryRules.BowReach > PlayerReach.Melee);
    }

    [Fact]
    public void Arrows_StackTo100_AndRefillTheEquippedQuiverFirst()
    {
        Assert.Equal(ArcheryRules.ArrowStack, ConsumableCatalog.MaxStackOf(ArcheryRules.Arrows));
        Assert.Equal(ConsumableCatalog.MaxStack, ConsumableCatalog.MaxStackOf(31));
        Assert.Equal(1, ConsumableCatalog.MaxStackOf(1));
        Assert.Equal((1, 2), ItemCatalog.SizeOf(ItemCatalog.Templates[ArcheryRules.Arrows]));
        Assert.Equal((2, 3), ItemCatalog.SizeOf(ItemCatalog.Templates[8]));

        var quiver = Worn(ArcheryRules.Arrows, EquipmentSlot.WeaponLeft, 70);
        var plan = InventoryRules.PlanAdd(new List<Item> { quiver }, ArcheryRules.Arrows, 50)!.Value;
        Assert.Equal((quiver.Id, 30), plan.FillStacks.Single());
        Assert.Equal(20, plan.NewStacks.Single().Quantity);
    }

    [Fact]
    public void Shops_SellTheNewWeaponsAndArrows()
    {
        // Ajustes do Diretor (2026-12-09): o arco só em Noria (Eo); as flechas no Eo e no bar de Lorencia (Lumen); o cajado só
        // com a Pasi, em Lorencia (era também o Hanzo).
        Assert.Equal([2], ShopCatalog.Npcs.Values.Where(n => n.MapId == 1 && n.Stock.Contains(ArcheryRules.Arrows)).Select(n => n.NpcId));
        Assert.DoesNotContain(ShopCatalog.Npcs.Values, n => n.MapId == 1 && n.Stock.Contains(8));
        Assert.Contains(7, ShopCatalog.Npcs[9].Stock); // Pasi, Lorencia
        Assert.Contains(ArcheryRules.Arrows, ShopCatalog.Npcs[6].Stock); // Eo, Noria
        Assert.Contains(8, ShopCatalog.Npcs[6].Stock);
        Assert.Equal(3, ShopCatalog.PriceOf(ArcheryRules.Arrows));
        Assert.Equal(10, ConsumableCatalog.BuyBundle(ArcheryRules.Arrows));
    }
}
