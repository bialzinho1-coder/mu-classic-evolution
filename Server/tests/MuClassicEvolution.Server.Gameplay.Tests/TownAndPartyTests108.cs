using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #108: guardas da cidade, a 2ª classe pros outros e o bônus de party.</summary>
public class TownAndPartyTests108
{
    [Fact]
    public void Guards_StandAtTheTownExits_AndOnlyChaseOutlawsOutsideTheSafeZone()
    {
        foreach (var town in new[] { 1, 2, 3 })
        {
            var guards = MonsterCatalog.SpawnsByMap[town].Where(s => s.Guard).ToList();
            Assert.Equal(town == 1 ? 5 : 4, guards.Count); // #118: Lorencia tem os 5 guardas do original
            Assert.All(guards, g => Assert.False(PkRules.IsSafe(town, g.HomeX, g.HomeY)));
        }
        var guard = MonsterState.FromTemplate(MonsterCatalog.SpawnsByMap[1].First(s => s.Guard));
        var attacks = new List<MonsterAttackIntent>();
        var normal = new BrainTarget(Guid.NewGuid(), guard.X + 5, guard.Y);
        for (var i = 0; i < 20; i++) MonsterBrain.Step(guard, 0.1, [normal], new FixedRandom(0.5), attacks);
        Assert.Null(guard.Target);                                        // jogador comum: o guarda ignora
        var outlaw = new BrainTarget(Guid.NewGuid(), guard.X + 5, guard.Y, Outlaw: true);
        for (var i = 0; i < 20; i++) MonsterBrain.Step(guard, 0.1, [outlaw], new FixedRandom(0.5), attacks);
        Assert.Equal(outlaw.Id, guard.Target);
        Assert.NotEmpty(attacks);
    }

    [Fact]
    public void Guards_CannotBeHit()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        Assert.Null(world.Hit(1, 9001, 1_000_000, Guid.NewGuid()));
        Assert.True(world.Monsters(1).Single(m => m.SpawnId == 9001).Alive);
    }

    [Fact]
    public void SetParty_GetsTenPercentMore()
    {
        Assert.Equal(1.05 * 1.05, PartyRegistry.Multiplier(3, 2), 6);
        Assert.Equal(1.05 * 1.05 + 0.10, PartyRegistry.Multiplier(3, 3), 6);  // DK, mago e elfa
        Assert.Equal(1.0, PartyRegistry.Multiplier(1, 1));
        var ids = Enumerable.Range(0, 3).Select(_ => (Guid.NewGuid(), 10)).ToList();
        Assert.All(PartyRegistry.Shares(3_000, ids, distinctClasses: 3).Values, v => Assert.Equal(1_202, v)); // 3.000 × 1,2025 / 3
    }

    [Fact]
    public void OthersSeeTheSecondClass()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        Guid knight = Guid.NewGuid(), viewer = Guid.NewGuid();
        world.UpdatePresence(knight, 1, 500, 575);
        world.UpdateIdentity(knight, "Cavaleiro", (byte)CharacterClass.DarkKnight, questState: 8);
        world.UpdatePresence(viewer, 1, 520, 575);
        world.UpdateIdentity(viewer, "Outro", 1);
        var snapshot = new MonstersSnapshot([], [], null, Players: world.PlayersNear(viewer));
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal(8, back.Players!.Single().QuestState);
        Assert.Equal("Blade Knight", QuestRules.EvolvedName(CharacterClass.DarkKnight, back.Players!.Single().QuestState));
    }
}
