using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #113: as magias do mago que faltavam e o veneno.</summary>
public sealed class WizardPoisonTests113
{
    [Fact]
    public void NewSpells_AreLearnedWithScrolls_AndPasiSellsTheOriginalOnes()
    {
        foreach (var (scroll, skill, energy) in new[] { (115, 1011, 140), (116, 1012, 104), (117, 1013, 56), (118, 1014, 345), (119, 1015, 436), (120, 1016, 578) })
        {
            Assert.Equal(skill, (int)ConsumableCatalog.Definitions[scroll].Amount);
            Assert.Equal(energy, SkillCatalog.Templates[skill].RequiredAttributeAmount);
            Assert.True(ShopCatalog.PriceOf(scroll) > 0);
        }
        var pasi = ShopCatalog.Npcs[9];
        Assert.Contains(115, pasi.Stock);
        Assert.Contains(116, pasi.Stock);
        Assert.Contains(117, pasi.Stock);
        Assert.DoesNotContain(118, pasi.Stock); // Raio Aquático, Cometa e Inferno só caem dos monstros
        Assert.Equal(SkillShape.Line, ClassicSkills.ShapeOf(ClassicSkills.AquaBeam, SkillType.Aoe));
        Assert.Equal(SkillShape.AtTarget, ClassicSkills.ShapeOf(ClassicSkills.Cometfall, SkillType.Aoe));
        Assert.Equal(SkillShape.AroundCaster, ClassicSkills.ShapeOf(ClassicSkills.Inferno, SkillType.Aoe));
        Assert.True(ClassicSkills.UsableBy(SkillCatalog.Templates[ClassicSkills.Poison], CharacterClass.MagicGladiator));
        Assert.False(ClassicSkills.UsableBy(SkillCatalog.Templates[ClassicSkills.Teleport], CharacterClass.MagicGladiator));
    }

    [Fact]
    public void Bar_ShowsLearnedSpellsFirst()
    {
        Assert.Equal(10, ClassicSkills.Bar(CharacterClass.DarkWizard, null).Count);
        var bar = ClassicSkills.Bar(CharacterClass.DarkWizard, null, learned: [1001, 1011, 1016]);
        Assert.Equal([1001, 1011, 1016], bar.Take(3).Select(id => id!.Value));
        var mg = ClassicSkills.Bar(CharacterClass.MagicGladiator, 1201, learned: [ClassicSkills.AquaBeam]);
        Assert.Equal(ClassicSkills.AquaBeam, mg[3]);
        Assert.True(mg.Count <= 10);
    }

    [Fact]
    public void Resistance_GivesOneIn_ResistancePlusOne()
    {
        Assert.True(ClassicSkills.ResistRoll(0, 0.99));
        Assert.True(ClassicSkills.ResistRoll(3, 0.24));
        Assert.False(ClassicSkills.ResistRoll(3, 0.26));
        Assert.False(ClassicSkills.ResistRoll(255, 0.0));
    }

    [Fact]
    public void Poison_TakesThreePercentEveryThreeSeconds_AndTheKillGoesToThePoisoner()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.0));
        var wizard = Guid.NewGuid();
        var spider = MonsterCatalog.SpawnsByMap[1].First(s => s.Name == "Spider");
        Assert.True(world.Poison(1, spider.SpawnId, wizard));
        Assert.False(world.Poison(1, spider.SpawnId, wizard)); // já envenenado
        for (var i = 0; i < 31; i++) world.Tick(0.1);            // 3,1 s: um tique
        Assert.Equal(30 - 1, world.Get(1, spider.SpawnId)!.Value.Hp); // 3% de 30 = 0,9 → mínimo 1

        world.Hit(1, spider.SpawnId, 28, wizard);                 // sobra 1 de HP
        for (var i = 0; i < 31; i++) world.Tick(0.1);
        var kill = Assert.Single(world.TakeSummonKills());
        Assert.Equal((wizard, MonsterWorld.PoisonKill), (kill.Owner, kill.SummonName));
    }

    [Fact]
    public void PoisonedPlayer_LosesHp_ButNeverDiesFromIt()
    {
        var health = new PlayerHealthRegistry();
        var world = new MonsterWorld(new MonsterAttackResolver(health, new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var target = Guid.NewGuid();
        world.UpdatePresence(target, 1, MapCatalog.LorenciaSpawn.X, MapCatalog.LorenciaSpawn.Y); // na cidade (#118)
        world.UpdateIdentity(target, "Alvo", 1);
        var stats = new DefenderStats(50, 20, 25, 0);
        world.UpdateStats(target, stats);
        health.ApplyDamage(target, stats.MaxHp, stats.MaxHp - 2); // 2 de HP
        Assert.True(world.PoisonPlayer(target));
        for (var i = 0; i < 200; i++) world.Tick(0.1);           // 20 s
        Assert.Equal(1, health.GetCurrentHp(target, stats.MaxHp));
    }
}
