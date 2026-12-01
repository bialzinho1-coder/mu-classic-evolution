using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #93 (Era 10e): itens e sets Ancient, como no original.</summary>
public class AncientTests
{
    private static int Id(CharacterClass c, int tier, EquipmentSlot s) => ArmorSetRules.ItemId(c, tier, s);

    private static GearPiece Piece(int templateId, int setId, bool high = false, bool broken = false) =>
        new(templateId, AncientRules.With(0, setId, high), false, broken);

    [Fact]
    public void Item_KeepsSetAndBonus_WithTheOtherOptions()
    {
        var o = AncientRules.With(ItemOptions.WithLuck(0, true), 6, high: true);
        Assert.Equal((6, 10), (AncientRules.SetOf(o), AncientRules.Bonus(o)));
        Assert.True(ItemOptions.HasLuck(o));
        Assert.Equal(5, AncientRules.Bonus(AncientRules.With(0, 1, high: false)));
        Assert.Equal(0, AncientRules.Bonus(ItemOptions.WithLuck(0, true)));
        Assert.Equal("Elmo de Couro do Guerreiro", AncientRules.Name("Elmo de Couro", AncientRules.With(0, 1, false)));
        Assert.Equal(22, AncientRules.Sets.Length);
        Assert.All(AncientRules.Sets.SelectMany(s => s.Items), id => Assert.True(ItemCatalog.Templates.ContainsKey(id), $"item {id}"));
    }

    [Fact]
    public void SetOptions_TurnOnWithThePieces_AndTheFullSetTurnsOnAll()
    {
        int[] berserker = [Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Pants), Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Armor),
            Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Helm), Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Gloves), Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Boots)];

        var one = ItemOptions.Gear([Piece(berserker[0], 6)]);
        Assert.Equal((5, 0), (one.Vitality, one.FinalDamage)); // 1 peça: só o +5 de Vitalidade

        var two = ItemOptions.Gear([Piece(berserker[0], 6), Piece(berserker[1], 6, high: true)]);
        Assert.Equal((15, 5), (two.Vitality, two.FinalDamage)); // 2 peças: 1ª opção (dano físico máximo +10 → +5 no golpe)

        var full = ItemOptions.Gear(berserker.Select(id => Piece(id, 6)));
        Assert.Equal(25, full.Vitality);
        Assert.Equal(5 + 10 + 15 + 20, full.FinalDamage);
        Assert.Equal((50, 40), (full.SkillDamage, full.Strength));

        // Peça quebrada não conta; peça de outro set também não soma neste.
        var broken = ItemOptions.Gear([Piece(berserker[0], 6), Piece(berserker[1], 6, broken: true)]);
        Assert.Equal(0, broken.FinalDamage);
        var mixed = ItemOptions.Gear([Piece(berserker[0], 6), Piece(berserker[1], 5)]);
        Assert.Equal(0, mixed.FinalDamage);
    }

    [Fact]
    public void Warrior_FullSet_GivesItsNineOptions()
    {
        int[] warrior = [3, 2, 2102, 5, 4]; // couro do cavaleiro
        var g = ItemOptions.Gear(warrior.Select(id => Piece(id, 1)));
        Assert.Equal((35, 10, 20), (g.Strength, g.Agility, g.Defense));
        Assert.Equal(0.05, g.CriticalBonus, 6);
        Assert.Equal(0.05, g.ExcellentChance, 6);
        Assert.Equal(10, g.SkillDamage);

        var hero = new Character { Name = "T", Class = CharacterClass.DarkKnight, Level = 100, Strength = 100, Vitality = 50, Gear = g };
        Assert.Equal(135, hero.TotalStrength);
        Assert.Equal(75, hero.TotalVitality);
        Assert.Equal(CombatFormulas.CharacterMaxHp(CharacterClass.DarkKnight, 100, 75), PlayerGear.MaxHp(hero, g, new ActiveBuffRegistry()));
    }

    [Fact]
    public void Hits_CanIgnoreDefense_DoubleAndGetCriticalExcellentDamage()
    {
        var g = new GearBonuses(IgnoreDefense: 0.05, DoubleDamage: 0.10, CriticalDamage: 20, ExcellentDamage: 10);
        Assert.Equal(0, ItemOptions.TargetDefense(300, g, new FixedRandom(0.01)));
        Assert.Equal(300, ItemOptions.TargetDefense(300, g, new FixedRandom(0.5)));
        Assert.Equal((1000 + 192) * 2, ItemOptions.AfterHit(1000, critical: true, excellent: false, g, new FixedRandom(0.05)));
        Assert.Equal(1000 + 96, ItemOptions.AfterHit(1000, critical: false, excellent: true, g, new FixedRandom(0.5)));
        Assert.Equal(1000, ItemOptions.AfterHit(1000, false, false, default, new FixedRandom(0.0))); // sem set, nada muda
        Assert.Equal((int)((100 + 96) * 1.10), ItemOptions.ApplySkill(100, new GearBonuses(SkillDamage: 10, WizardryPercent: 0.10), magic: true));
    }

    [Fact]
    public void Drops_AreSometimesAncient_NeverWithExcellent()
    {
        var helm = Id(CharacterClass.DarkKnight, 2, EquipmentSlot.Helm); // Eplete (5) ou Berserker (6)
        var o = ItemOptions.RollDrop(helm, false, new FixedRandom(0.001, 1));
        Assert.Equal((6, 10), (AncientRules.SetOf(o), AncientRules.Bonus(o)));
        Assert.False(AncientRules.IsAncient(ItemOptions.RollDrop(helm, false, new FixedRandom(0.5))));
        Assert.False(AncientRules.IsAncient(ItemOptions.RollDrop(helm, true, new FixedRandom(0.001, 1))));
        Assert.False(AncientRules.IsAncient(ItemOptions.RollDrop(901, false, new FixedRandom(0.001)))); // espada: não é de set
    }
}
