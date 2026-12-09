using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #81 (Era 7d): Magic Gladiator e Dark Lord — liberação, kit, sets e o MG sem elmo.</summary>
public class NewClassesTests
{
    [Fact]
    public void MagicGladiatorAndDarkLord_UnlockWithAHighLevelCharacterInTheAccount()
    {
        Assert.Equal(220, ClassUnlockRules.RequiredLevel(CharacterClass.MagicGladiator));
        Assert.Equal(250, ClassUnlockRules.RequiredLevel(CharacterClass.DarkLord));
        Assert.Null(ClassUnlockRules.RequiredLevel(CharacterClass.DarkWizard));

        Assert.Contains("nível 220", ClassUnlockRules.Problem(CharacterClass.MagicGladiator, 219));
        Assert.Null(ClassUnlockRules.Problem(CharacterClass.MagicGladiator, 220));
        Assert.NotNull(ClassUnlockRules.Problem(CharacterClass.DarkLord, 249));
        Assert.Null(ClassUnlockRules.Problem(CharacterClass.DarkLord, 380));
        Assert.Null(ClassUnlockRules.Problem(CharacterClass.FairyElf, 1));
    }

    [Fact]
    public void Sets_GladiatorHasNoHelm_LordHasFivePieces()
    {
        for (var tier = 0; tier < 3; tier++)
        {
            Assert.False(ItemCatalog.Templates.ContainsKey(ArmorSetRules.ItemId(CharacterClass.MagicGladiator, tier, EquipmentSlot.Helm)));
            foreach (var slot in ArmorSetRules.PiecesFor(CharacterClass.MagicGladiator))
                Assert.Equal(CharacterClass.MagicGladiator, ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.MagicGladiator, tier, slot)].RequiredClass);
            foreach (var slot in ArmorSetRules.Pieces)
                Assert.Equal(CharacterClass.DarkLord, ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkLord, tier, slot)].RequiredClass);
        }
        Assert.Equal(4, ArmorSetRules.PiecesFor(CharacterClass.MagicGladiator).Count());
        Assert.Equal("Armadura do Corvo da Tempestade", ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.MagicGladiator, 1, EquipmentSlot.Armor)].Name);
        Assert.Equal("Elmo de Adamantina", ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkLord, 2, EquipmentSlot.Helm)].Name);
    }

    [Fact]
    public void Gladiator_CannotWearAnyHelm()
    {
        var mg = new Character { Name = "MG", Class = CharacterClass.MagicGladiator, Level = 300, Strength = 500 };
        Assert.Equal("O Magic Gladiator não usa elmo.", InventoryRules.RequirementError(mg, ItemCatalog.Templates[3]));
        Assert.Null(InventoryRules.RequirementError(mg, ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.MagicGladiator, 1, EquipmentSlot.Armor)]));
        var dl = new Character { Name = "DL", Class = CharacterClass.DarkLord, Level = 300, Strength = 500 };
        Assert.Null(InventoryRules.RequirementError(dl, ItemCatalog.Templates[ArmorSetRules.ItemId(CharacterClass.DarkLord, 1, EquipmentSlot.Helm)]));
    }

    [Fact]
    public void StarterKits_SwordForTheGladiator_ScepterForTheLord()
    {
        var mg = CharacterService.StarterKitFor(CharacterClass.MagicGladiator);
        Assert.Contains((1, EquipmentSlot.WeaponRight, 1), mg);
        Assert.DoesNotContain(mg, k => k.Slot == EquipmentSlot.Helm);
        Assert.Equal(5, mg.Length); // espada + 4 peças

        var dl = CharacterService.StarterKitFor(CharacterClass.DarkLord);
        Assert.Contains((10, EquipmentSlot.WeaponRight, 1), dl);
        Assert.Equal(6, dl.Length); // cetro + 5 peças
        Assert.All(dl.Where(k => k.Slot != EquipmentSlot.WeaponRight), k => Assert.Equal(CharacterClass.DarkLord, ArmorSetRules.PieceOf(k.TemplateId)!.Value.Class));
        Assert.Contains(10, ShopCatalog.Npcs[ShopCatalog.ArmorerNpcId].Stock); // o Armeiro de Lorencia vende o cetro (era o Hanzo até 2026-12-09)
    }
}
