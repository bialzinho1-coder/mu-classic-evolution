using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #89 (Era 10a): durabilidade e conserto dos itens, como no original.</summary>
public class DurabilityTests
{
    private static Item Worn(int templateId, EquipmentSlot slot, int upgrade = 0, int durability = DurabilityRules.Full) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, UpgradeLevel = upgrade, Durability = durability };

    [Fact]
    public void MaxDurability_GrowsWithTheUpgradeLevel_AndExcellent()
    {
        var plain = DurabilityRules.Max(901, 0, false);
        Assert.True(plain > 20);
        Assert.Equal(plain + 17, DurabilityRules.Max(901, 10, false)); // tabela do original: +10 → +17
        Assert.Equal(plain + 47 + 15, DurabilityRules.Max(901, 15, true));
        Assert.Equal(0, DurabilityRules.Max(ArcheryRules.Arrows, 0, false)); // flechas não gastam
        Assert.Equal(0, DurabilityRules.Max(PetRules.Raven, 0, false));      // nem o corvo (tem vida própria)
        Assert.Equal(0, DurabilityRules.Max(31, 0, false));                  // nem poção
        var full = Worn(901, EquipmentSlot.WeaponRight);
        Assert.Equal(plain, DurabilityRules.Current(full)); // 255 guardado = cheio
    }

    [Fact]
    public void LowDurability_WeakensTheItem_AndBrokenGivesNothing()
    {
        Assert.Equal(1.0, DurabilityRules.Factor(50, 100));
        Assert.Equal(0.8, DurabilityRules.Factor(49, 100));
        Assert.Equal(0.7, DurabilityRules.Factor(29, 100));
        Assert.Equal(0.5, DurabilityRules.Factor(19, 100));
        Assert.Equal(0.0, DurabilityRules.Factor(0, 100));

        var armor = Worn(2, EquipmentSlot.Armor);
        var full = InventoryRules.EquippedArmorDefense([armor]);
        armor.Durability = 0;
        Assert.Equal(0, InventoryRules.EquippedArmorDefense([armor]));
        Assert.True(full > 0);
        var sword = Worn(901, EquipmentSlot.WeaponRight, durability: 0);
        Assert.Equal(0, DurabilityRules.WeaponDamage(ItemCatalog.Templates[901], sword, new Random(1)));
    }

    [Fact]
    public void Weapon_WearsWhenHitting_ArmorWhenBeingHit()
    {
        var sword = Worn(901, EquipmentSlot.WeaponRight);
        var max = DurabilityRules.Max(sword);
        Assert.Null(DurabilityRules.WearWeapon([sword], new FixedRandom(0.5)));          // não caiu no sorteio
        Assert.Same(sword, DurabilityRules.WearWeapon([sword], new FixedRandom(0.0)));   // caiu: gasta 1
        Assert.Equal(max - 1, DurabilityRules.Current(sword));

        var helm = Worn(3, EquipmentSlot.Helm, durability: 1);
        var ring = Worn(PetRules.Raven, EquipmentSlot.WeaponLeft); // o corvo (equipado) não gasta durabilidade
        Assert.Same(helm, DurabilityRules.WearRandomArmor([helm, ring, sword], new FixedRandom(0.0)));
        Assert.Equal(0, DurabilityRules.Current(helm));
        Assert.Null(DurabilityRules.WearRandomArmor([helm, ring], new FixedRandom(0.0))); // quebrado não gasta mais (e o corvo não gasta)

        // Monstro batendo: às vezes marca uma peça pra gastar.
        var resolver = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.0));
        Assert.True(resolver.Resolve(Guid.NewGuid(), new DefenderStats(10, 0, 50, 0), 10).ArmorWorn);
    }

    [Fact]
    public void Repair_CostsByValueAndMissingDurability_MoreIfBroken_EvenMoreFromTheBag()
    {
        var max = DurabilityRules.Max(902, 5, false);
        Assert.Equal(0, DurabilityRules.RepairPrice(902, 5, false, max, atNpc: true));
        var half = DurabilityRules.RepairPrice(902, 5, false, max / 2, atNpc: true);
        var broken = DurabilityRules.RepairPrice(902, 5, false, 0, atNpc: true);
        var fromBag = DurabilityRules.RepairPrice(902, 5, false, max / 2, atNpc: false);
        Assert.True(half > 0 && broken > half * 1.9 && fromBag > half * 2.3);
        Assert.Contains(1, DurabilityRules.RepairNpcs);  // Hanzo
        Assert.DoesNotContain(2, DurabilityRules.RepairNpcs); // Lumen (poções) não conserta
    }

    [Fact]
    public void Inventory_CarriesTheDurability()
    {
        var sword = new InventoryItemInfo(Guid.NewGuid(), 901, "Lâmina", 0, false, 7, Durability: 12, MaxDurability: 25);
        var potion = new InventoryItemInfo(Guid.NewGuid(), 31, "Poção", 0, false, 0);
        var (_, _, read) = GetInventoryResponseMessage.Read(GetInventoryResponseMessage.Write(true, "ok", new InventorySnapshot(10, [potion, sword])));
        Assert.Equal((12, 25), (read.Items[1].Durability, read.Items[1].MaxDurability));
        Assert.Equal(0, read.Items[0].MaxDurability);
        Assert.Equal((Guid.Empty, 1), (RepairRequestMessage.Read(RepairRequestMessage.Write(1, Guid.Empty)).ItemId, RepairRequestMessage.Read(RepairRequestMessage.Write(1, Guid.Empty)).NpcId));
    }
}
