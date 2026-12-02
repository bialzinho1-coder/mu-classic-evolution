using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #84 (Era 8b): as magias do mago e as habilidades da elfa como no original.</summary>
public class ClassicSkillsTests
{
    [Fact]
    public void Wizard_HasTheOriginalSpells_WithEnergyManaAndDamageOfTheOriginal()
    {
        var spells = SkillCatalog.Templates.Values.Where(s => s.Class == CharacterClass.DarkWizard).OrderBy(s => s.SkillId).ToList();
        Assert.Equal(["Bola de Energia", "Bola de Fogo", "Relâmpago", "Teleporte", "Gelo", "Chama", "Tornado", "Espírito Maligno", "Fogo Infernal", "Barreira de Alma",
            "Veneno", "Meteoro", "Onda de Poder", "Raio Aquático", "Cometa", "Inferno"], // #113
            spells.Select(s => s.Name));
        var hellfire = SkillCatalog.Templates[ClassicSkills.Hellfire];
        Assert.Equal((260, 160, 120), (hellfire.RequiredAttributeAmount, hellfire.ManaCost, hellfire.SkillDamage));
        Assert.Equal(160, hellfire.ManaCostFor(9999));                     // MP fixo, não fração
        Assert.Equal((int)(120 * ClassFormulas.DamageScale), hellfire.BonusDamage);
        Assert.Equal(44, SkillCatalog.Templates[101].ManaCostFor(880));    // as classes modernas seguem com fração (5%)
        Assert.All(spells, s => Assert.Equal(1, s.UnlockLevel));           // no original as magias só pedem Energia
    }

    [Fact]
    public void Shapes_HitAroundTheCaster_AroundTheTarget_InALine_AndInACone()
    {
        Assert.Equal(SkillShape.AroundCaster, ClassicSkills.ShapeOf(ClassicSkills.Hellfire, SkillType.Aoe));
        Assert.Equal(SkillShape.AtTarget, ClassicSkills.ShapeOf(ClassicSkills.Flame, SkillType.Aoe));
        Assert.Equal(SkillShape.Line, ClassicSkills.ShapeOf(ClassicSkills.Twister, SkillType.Aoe));
        Assert.Equal(SkillShape.Cone, ClassicSkills.ShapeOf(ClassicSkills.TripleShot, SkillType.Basic));
        Assert.Equal(SkillShape.Single, ClassicSkills.ShapeOf(ClassicSkills.Lightning, SkillType.Basic));
        Assert.Equal(SkillShape.AroundCaster, ClassicSkills.ShapeOf(DarkLordSkills.Earthquake, SkillType.Advanced));

        // Quem lança em (0,0) mirando (50,0).
        bool Hit(SkillShape s, float x, float y) => ClassicSkills.InShape(s, 0, 0, 50, 0, x, y, 60);
        Assert.True(Hit(SkillShape.AtTarget, 60, 10));     // perto do alvo
        Assert.False(Hit(SkillShape.AtTarget, 0, 10));     // perto de quem lançou, longe do alvo
        Assert.True(Hit(SkillShape.Line, 70, 5));          // atrás do alvo, na mesma linha (atravessa)
        Assert.False(Hit(SkillShape.Line, 30, 30));        // fora da faixa
        Assert.False(Hit(SkillShape.Line, -30, 0));        // pra trás
        Assert.True(Hit(SkillShape.Cone, 40, 15));         // dentro do leque
        Assert.False(Hit(SkillShape.Cone, 10, 40));        // de lado
        Assert.True(Hit(SkillShape.AroundCaster, -30, 30));
    }

    [Fact]
    public void Ice_SlowsTheMonster_AndIceArrow_FreezesIt()
    {
        var template = new MonsterTemplate(1, "Teste", 5, 100, 100);
        var slow = MonsterState.FromTemplate(template);
        var frozen = MonsterState.FromTemplate(template);
        var free = MonsterState.FromTemplate(template);
        var target = new BrainTarget(Guid.NewGuid(), 140, 100);
        MonsterBrain.Chill(slow, ClassicSkills.IceSlowSeconds, freeze: false);
        MonsterBrain.Chill(frozen, ClassicSkills.IceArrowFreezeSeconds, freeze: true);
        foreach (var m in new[] { slow, frozen, free }) m.Target = target.Id;

        var attacks = new List<MonsterAttackIntent>();
        foreach (var m in new[] { slow, frozen, free }) MonsterBrain.Step(m, 0.5, [target], new Random(1), attacks);

        Assert.Equal(100, frozen.X);                                // congelado não sai do lugar
        Assert.True(slow.X > 100 && slow.X < free.X);               // lento anda menos
        Assert.Equal((free.X - 100) / 2, slow.X - 100, 2);           // metade
    }

    [Fact]
    public void ElfHealAndBuffs_FollowTheOriginalFormulas()
    {
        Assert.Equal(5 + 250 / 5, ClassicSkills.HealAmount(250));
        Assert.Equal((int)((2 + 240 / 8.0) * 6), ClassicSkills.GreaterDefenseBonus(240));
        Assert.Equal((int)((3 + 210 / 7.0) * ClassFormulas.DamageScale), ClassicSkills.GreaterDamageBonus(210));
        Assert.True(ClassicSkills.TargetsAlly(ClassicSkills.Heal) && !ClassicSkills.TargetsAlly(ClassicSkills.SoulBarrier));
    }

    [Fact]
    public void SoulBarrier_HoldsPartOfTheDamage_PayingMana()
    {
        Assert.Equal(0.10 + 200 / 5000.0 + 1000 / 20000.0, ClassicSkills.SoulBarrierReduction(1000, 200), 6);
        Assert.Equal(60 + 400 / 40, ClassicSkills.SoulBarrierSeconds(400));
        Assert.Equal((80, 20), ClassicSkills.ApplySoulBarrier(100, 0.2, currentMana: 500, maxMana: 1000));
        Assert.Equal((100, 0), ClassicSkills.ApplySoulBarrier(100, 0.2, currentMana: 10, maxMana: 1000)); // sem MP, não segura

        // Monstro batendo num mago com a barreira: menos dano e MP gasto.
        var health = new PlayerHealthRegistry();
        var mana = new ManaRegistry();
        var resolver = new MonsterAttackResolver(health, mana, new AbilityGaugeRegistry(), new FixedRandom(0.99));
        var plain = new DefenderStats(50, 0, 50, 0, Class: CharacterClass.DarkWizard, Energy: 300);
        var shielded = plain with { SoulBarrier = 0.5 };
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        var normal = resolver.Resolve(a, plain, monsterLevel: 40);
        var held = resolver.Resolve(b, shielded, monsterLevel: 40);
        Assert.True(held.Damage < normal.Damage);
        Assert.Equal(shielded.MaxMp - (int)(shielded.MaxMp * ClassicSkills.SoulBarrierManaToll), mana.GetCurrentMana(b, shielded.MaxMp));
    }

    [Fact]
    public void Teleport_GoesUpTo6Meters()
    {
        Assert.Null(ClassicSkills.TeleportProblem(100, 100, 140, 130)); // 50 unidades
        Assert.NotNull(ClassicSkills.TeleportProblem(100, 100, 160, 100));
    }

    [Fact]
    public void ScrollsAndOrbs_TeachTheNewSkills()
    {
        Assert.Equal(ClassicSkills.SoulBarrier, SkillLearningRules.SkillTaughtBy(60));
        Assert.Equal(60, SkillLearningRules.ItemTeaching(ClassicSkills.SoulBarrier));
        Assert.Equal("Pergaminho: Fogo Infernal", ItemCatalog.Templates[59].Name);
        Assert.Equal("Orbe: Tiro Triplo", ItemCatalog.Templates[64].Name);
        Assert.Contains(60, ShopCatalog.Npcs.Values.Single(n => n.Name == "Pasi").Stock);
        Assert.Equal(new ConsumableDefinition(ConsumableEffect.LearnSkill, ClassicSkills.SoulBarrier), ConsumableCatalog.Definitions[60]);
    }

    [Fact]
    public void Messages_CarryTheAllyTargetAndTheTeleportPoint()
    {
        Assert.Equal((ClassicSkills.Heal, "Lord"), UseAllySkillRequestMessage.Read(UseAllySkillRequestMessage.Write(ClassicSkills.Heal, "Lord")));
        Assert.Equal((ClassicSkills.Teleport, 300, 410), TeleportSkillRequestMessage.Read(TeleportSkillRequestMessage.Write(ClassicSkills.Teleport, 300, 410)));
    }
}
