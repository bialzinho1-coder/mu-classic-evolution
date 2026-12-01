using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #86 (Era 8d): invocações da elfa — orbes, a mais forte que ela sabe, seguir, lutar, morrer e dar XP.</summary>
public class SummonTests
{
    [Fact]
    public void Invoke_CallsTheStrongestLearned_ThatHerEnergyAllows()
    {
        Assert.Equal("Bali", SummonRules.Best([1111, 1116], energy: 300)!.Value.Name);
        Assert.Equal("Goblin", SummonRules.Best([1111, 1116], energy: 200)!.Value.Name);   // Bali pede 260
        Assert.Null(SummonRules.Best([], energy: 999));
        Assert.Null(SummonRules.Best([1112], energy: 100));                                // Golem pede 170

        Assert.True(SkillLearningRules.Knows(CharacterClass.FairyElf, [1111], SummonRules.SummonSkill));
        Assert.False(SkillLearningRules.Knows(CharacterClass.FairyElf, [], SummonRules.SummonSkill));
    }

    [Fact]
    public void Orbs_TeachEachSummon_WithTheOriginalEnergy_SoldByElfLala()
    {
        Assert.Equal(1116, SkillLearningRules.SkillTaughtBy(85));
        Assert.Equal(67, SkillLearningRules.ItemTeaching(1111));
        Assert.Equal("Orbe: Invocar Yeti de Elite", ItemCatalog.Templates[79].Name);
        Assert.Contains("260 de Energia", SkillLearningRules.LearnProblem(CharacterClass.FairyElf, 200, 50, 300, 50, 250, [], 1116));
        Assert.Contains("Fairy Elf", SkillLearningRules.LearnProblem(CharacterClass.DarkWizard, 200, 50, 50, 50, 999, [], 1111));
        Assert.Null(SkillLearningRules.LearnProblem(CharacterClass.FairyElf, 200, 50, 300, 50, 260, [], 1116));
        Assert.Equal("Invocar Bali", SkillLearningRules.SkillName(1116));
        var lala = ShopCatalog.Npcs.Values.Single(n => n.Name == "Elf Lala");
        foreach (var kind in SummonRules.Kinds) Assert.Contains(kind.OrbItem, lala.Stock);
    }

    [Fact]
    public void Summon_FollowsHerOwner_AndAttacksWhoIsAfterHer()
    {
        var owner = Guid.NewGuid();
        var s = SummonRules.Create(owner, SummonRules.Kinds[5], 0, 0);
        var hits = new List<(SummonState, MonsterState)>();

        SummonRules.Step(s, 100, 0, [], 1.0, hits);
        Assert.True(s.X > 0 && s.Moving);                       // anda atrás da elfa

        var far = MonsterState.FromTemplate(new MonsterTemplate(1, "Longe", 5, 300, 300));
        var attacker = MonsterState.FromTemplate(new MonsterTemplate(2, "Atacante", 5, 110, 10));
        attacker.Target = owner;
        s.X = 100; s.Y = 5;
        SummonRules.Step(s, 100, 0, [far, attacker], 0.1, hits);
        Assert.Equal(2, s.Target);                              // defende a elfa
        Assert.Single(hits);
        Assert.Equal(30 + 52 * 6 - 5 * 2, SummonRules.Damage(52, 5));
    }

    [Fact]
    public void World_RunsTheSummon_ItKillsForTheOwner_AndDisappearsWhenSheFalls()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99)),
            random: new Random(3));
        var elf = Guid.NewGuid();
        world.UpdatePresence(elf, 1, 433, 870);                 // perto do Bull Fighter de Lorencia (433, 883)
        world.UpdateIdentity(elf, "Elfa", (byte)CharacterClass.FairyElf);
        world.UpdateStats(elf, new DefenderStats(200, 300, 100, 500, Class: CharacterClass.FairyElf));
        Assert.Null(world.Summon(elf, SummonRules.Kinds[5]));

        for (var i = 0; i < 100 && world.TakeSummonKills() is { Count: 0 }; i++)
        {
            world.UpdatePresence(elf, 1, 433, 870);
            world.Tick(0.1);
        }
        Assert.NotNull(world.SummonOf(elf));
        var view = world.Poll(elf).Summons!.Single();
        Assert.Equal(("Bali", "Elfa", true), (view.Name, view.OwnerName, view.Mine));

        world.Dismiss(elf);
        Assert.Null(world.SummonOf(elf));
        Assert.Null(new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry())).SummonOf(elf));
    }

    [Fact]
    public void World_KillsReachTheOwner()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99)),
            random: new Random(3));
        var elf = Guid.NewGuid();
        world.UpdatePresence(elf, 1, 433, 870);
        world.UpdateStats(elf, new DefenderStats(200, 300, 100, 500, Class: CharacterClass.FairyElf));
        world.Summon(elf, SummonRules.Kinds[5]);
        var kills = new List<SummonKill>();
        for (var i = 0; i < 200 && kills.Count == 0; i++)
        {
            world.UpdatePresence(elf, 1, 433, 870);
            world.Tick(0.1);
            kills.AddRange(world.TakeSummonKills());
        }
        var kill = Assert.Single(kills);
        Assert.Equal((elf, "Bali"), (kill.Owner, kill.SummonName));
    }

    [Fact]
    public void Snapshot_CarriesTheSummons()
    {
        var summon = new SummonView(Guid.NewGuid(), "Elfa", "Bali", 52, 10, 20, 1000, 1660, true, false);
        var (_, _, read, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "ok", new MonstersSnapshot([], [], null, Summons: [summon]), 1, 1));
        Assert.Equal(summon, read.Summons!.Single());
    }
}
