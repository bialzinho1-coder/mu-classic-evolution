using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #80 (Era 7c): sets de armadura por classe e tier, com 5 peças cada.</summary>
public class ArmorSetTests
{
    private static readonly CharacterClass[] Classes = [CharacterClass.DarkKnight, CharacterClass.DarkWizard, CharacterClass.FairyElf];

    [Fact]
    public void EachClass_HasThreeSetsOfFivePieces_InTheCatalog()
    {
        foreach (var c in Classes)
        for (var tier = 0; tier < 3; tier++)
        foreach (var slot in ArmorSetRules.Pieces)
        {
            var id = ArmorSetRules.ItemId(c, tier, slot);
            Assert.True(ItemCatalog.Templates.TryGetValue(id, out var t), $"falta {c} tier {tier} {slot}");
            Assert.Equal(slot, t.Slot);
            Assert.Equal(ArmorSetRules.TierLevels[tier], t.LevelRequirement);
            Assert.Equal(new ArmorPiece(c, tier, slot), ArmorSetRules.PieceOf(id));
            Assert.True(t.BaseDefense > 0);
        }
        Assert.Equal("Calça de Couro", ItemCatalog.Templates[2102].Name);
        Assert.Equal("Elmo da Esfinge", ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkWizard, 2, EquipmentSlot.Helm)].Name);
        Assert.Equal("Armadura do Vento", ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.FairyElf, 2, EquipmentSlot.Armor)].Name);
    }

    [Fact]
    public void HigherSets_AreLockedToTheClass_AndGetStronger()
    {
        var bronze = ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkKnight, 1, EquipmentSlot.Armor)];
        Assert.Equal(CharacterClass.DarkKnight, bronze.RequiredClass);
        Assert.Equal((AttributeType.Strength, 24), (bronze.RequiredAttribute, bronze.RequiredAttributeAmount));
        var bone = ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkWizard, 1, EquipmentSlot.Armor)];
        Assert.Equal(AttributeType.Energy, bone.RequiredAttribute);
        Assert.True(bone.BaseDefense < bronze.BaseDefense);           // mago de pano
        var scale = ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkKnight, 2, EquipmentSlot.Armor)];
        Assert.True(scale.BaseDefense > bronze.BaseDefense);

        var knight = new Character { Name = "K", Class = CharacterClass.DarkKnight, Level = 30, Strength = 60 };
        var wizard = new Character { Name = "W", Class = CharacterClass.DarkWizard, Level = 30, Strength = 60, Energy = 60 };
        Assert.Null(InventoryRules.RequirementError(knight, bronze));
        Assert.NotNull(InventoryRules.RequirementError(wizard, bronze));
    }

    [Fact]
    public void NewCharacters_WearTheirClassStarterSet()
    {
        Assert.Equal(new[] { 3, 2, 2102, 5, 4 }, ArmorSetRules.StarterSet(CharacterClass.DarkKnight).Select(p => p.TemplateId));
        foreach (var c in Classes)
        {
            var kit = CharacterService.StarterKitFor(c);
            foreach (var slot in ArmorSetRules.Pieces)
                Assert.Contains(kit, k => k.Slot == slot && ArmorSetRules.PieceOf(k.TemplateId) is { Tier: 0 } p && (p.Class == c));
        }
    }

    [Fact]
    public void Visuals_ShowTheTierOnlyForTheOwnClass()
    {
        var bone = ArmorSetRules.ItemId(CharacterClass.DarkWizard, 1, EquipmentSlot.Helm);
        Assert.Equal(1, ArmorSetRules.VisualTier(bone, CharacterClass.DarkWizard));
        Assert.Equal(0, ArmorSetRules.VisualTier(bone, CharacterClass.FairyElf));
        Assert.Equal(0, ArmorSetRules.VisualTier(2, CharacterClass.FairyElf));     // couro antigo: roupa inicial
        Assert.Equal(0, ArmorSetRules.VisualTier(1, CharacterClass.DarkKnight));   // não é armadura
    }

    [Fact]
    public void Shops_SellTheFirstTwoSets_AndTheThirdOnlyDrops()
    {
        bool Sold(int id) => ShopCatalog.Npcs.Values.Any(n => n.Stock.Contains(id));
        foreach (var c in Classes)
        foreach (var slot in ArmorSetRules.Pieces)
        {
            Assert.True(Sold(ArmorSetRules.ItemId(c, 0, slot)));
            Assert.True(Sold(ArmorSetRules.ItemId(c, 1, slot)));
            Assert.False(Sold(ArmorSetRules.ItemId(c, 2, slot)));
        }
        Assert.Contains(ArmorSetRules.ItemId(CharacterClass.DarkWizard, 1, EquipmentSlot.Armor), ShopCatalog.Npcs[9].Stock); // Pasi
    }
}
