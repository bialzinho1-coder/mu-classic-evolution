using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #114: anéis, colares e as poções que faltavam.</summary>
public sealed class JewelryPotionTests114
{
    [Fact]
    public void Jewelry_GivesResistance_TheStrongestPieceCounts()
    {
        var gear = ItemOptions.Gear([
            new GearPiece(JewelryRules.RingOfIce, 0, false, false, 3),
            new GearPiece(JewelryRules.RingOfIce, 0, false, false, 1),
            new GearPiece(JewelryRules.PendantOfFire, ItemOptions.WithLife(0, 2), false, false, 0),
        ]);
        Assert.Equal(4, gear.IceResist);            // +3 → 1 + 3 (a maior das duas)
        Assert.Equal(1, gear.FireResist);
        Assert.Equal(0, gear.PoisonResist);
        Assert.Equal(0.02, gear.HpRecovery, 6);      // Joia da Vida no colar: recuperação de HP +2%
        Assert.Equal(OptionGroup.Defense, ItemOptions.GroupOf(JewelryRules.RingOfPoison));
        Assert.Equal(OptionGroup.Weapon, ItemOptions.GroupOf(JewelryRules.PendantOfLightning));
        // Sem defesa por nível (antes uma peça sem defesa ganhava defesa ao subir).
        Assert.Equal(0, ItemCatalog.EffectiveDefense(ItemCatalog.Templates[JewelryRules.RingOfIce], 4));
        Assert.Contains("Resistência a gelo +4", ItemOptions.ExtraLines(JewelryRules.RingOfIce, 0, 3));
    }

    [Fact]
    public void Jewelry_DropsWithoutLuck_AndJewelsStopAtTheOriginalCaps()
    {
        for (var seed = 0; seed < 50; seed++)
            Assert.False(ItemOptions.HasLuck(ItemOptions.RollDrop(JewelryRules.RingOfIce, false, new Random(seed))));
        var ring = ItemCatalog.Templates[JewelryRules.RingOfIce];
        Assert.NotNull(JewelRules.Problem(JewelRules.Bless, ring, 4));
        Assert.Null(JewelRules.Problem(JewelRules.Bless, ring, 3));
        Assert.NotNull(JewelRules.Problem(JewelRules.Life, ring, 0, lifeLevel: 3));
        Assert.Null(JewelRules.Problem(JewelRules.Life, ring, 0, lifeLevel: 2));
        Assert.True(ItemCatalog.Templates[JewelryRules.PendantOfFire].LevelRequirement == 13);
    }

    [Fact]
    public void Potions_AreSold_AndDoWhatTheOriginalDoes()
    {
        Assert.Equal(ConsumableEffect.HealHpPercent, ConsumableCatalog.Definitions[125].Effect);
        Assert.Equal(ConsumableEffect.Antidote, ConsumableCatalog.Definitions[127].Effect);
        Assert.Equal(ConsumableEffect.Ale, ConsumableCatalog.Definitions[128].Effect);
        Assert.Contains(128, ShopCatalog.Npcs[2].Stock); // a Lumen vende a Cerveja, como no original
        Assert.Contains(127, ShopCatalog.Npcs[5].Stock); // a Elf Lala, o Antídoto
        Assert.DoesNotContain(128, ShopCatalog.Npcs[5].Stock);
    }

    [Fact]
    public void RingOfPoison_ResistsPoison_AndTheAntidoteCures()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.6));
        var target = Guid.NewGuid();
        world.UpdatePresence(target, 1, 500, 575);
        world.UpdateIdentity(target, "Alvo", 1);
        world.UpdateStats(target, new DefenderStats(50, 20, 25, 0, PoisonResist: 1)); // chance 1/2: sorteio 0,6 resiste
        Assert.False(world.PoisonPlayer(target));
        world.UpdateStats(target, new DefenderStats(50, 20, 25, 0));
        Assert.True(world.PoisonPlayer(target));
        Assert.True(world.CurePoison(target));
        Assert.False(world.CurePoison(target));

        var controls = new ActiveControlRegistry();
        var id = Guid.NewGuid();
        Assert.False(controls.ClearIce(id));
        controls.TryApplyControl(id, ControlType.Slow, 0.5);
        Assert.True(controls.ClearIce(id));
        Assert.Null(controls.GetMagnitude(id, ControlType.Slow));
    }
}
