using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #100 (Era 14a): Blood Castle.</summary>
public class BloodCastleTests
{
    [Fact]
    public void Tiers_FollowTheOriginalLevelRanges()
    {
        Assert.Equal(0, BloodCastleRules.TierFor(CharacterClass.DarkKnight, 14));
        Assert.Equal(1, BloodCastleRules.TierFor(CharacterClass.DarkKnight, 15));
        Assert.Equal(1, BloodCastleRules.TierFor(CharacterClass.DarkKnight, 80));
        Assert.Equal(2, BloodCastleRules.TierFor(CharacterClass.DarkKnight, 81));
        Assert.Equal(1, BloodCastleRules.TierFor(CharacterClass.MagicGladiator, 10)); // MG e DL entram antes
        Assert.Equal(2, BloodCastleRules.TierFor(CharacterClass.DarkLord, 61));
        Assert.Equal(7, BloodCastleRules.TierFor(CharacterClass.DarkWizard, 400));
        Assert.Equal((110, 116), (BloodCastleRules.MapId(1), BloodCastleRules.MapId(7)));
        Assert.Equal((3, 500, 585), MapCatalog.RespawnPoint(112)); // quem cai volta pra Devias
    }

    [Fact]
    public void Opens_EveryTwoHours()
    {
        var at = new DateTimeOffset(2026, 12, 1, 13, 30, 0, TimeSpan.Zero);
        Assert.Equal(at.Date.AddHours(14), BloodCastleRules.NextStart(at).DateTime);
        Assert.Equal(at.Date.AddHours(16), BloodCastleRules.NextStart(at.Date.AddHours(14) is var d ? new DateTimeOffset(d, TimeSpan.Zero) : at).DateTime);
        Assert.Equal(at.Date.AddHours(16), BloodCastleRules.NextStart(new DateTimeOffset(at.Date.AddHours(15).AddMinutes(59), TimeSpan.Zero)).DateTime);
    }

    [Fact]
    public void Cloak_IsMadeInTheChaosMachine_FromSameLevelIngredients()
    {
        var plan = ChaosMixRules.Evaluate([new(BloodCastleRules.BloodBone, 3), new(BloodCastleRules.ArchangelScroll, 3), new(ChaosMixRules.Chaos)]);
        Assert.True(plan.Valid, plan.Error);
        Assert.Equal((ChaosRecipe.InvisibilityCloak, 80, 3, 150_000L), (plan.Recipe, plan.ChancePercent, plan.ResultLevel, plan.Zen));
        Assert.Equal(BloodCastleRules.Cloak, ChaosMixRules.ResultTemplate(ChaosRecipe.InvisibilityCloak, new FixedRandom(0.5)));
        Assert.False(ChaosMixRules.Evaluate([new(BloodCastleRules.BloodBone, 3), new(BloodCastleRules.ArchangelScroll, 2), new(ChaosMixRules.Chaos)]).Valid);

        // O ingrediente cai com o nível do castelo pelo nível do monstro.
        Assert.Equal(4, BloodCastleRules.IngredientTier(100));
        Assert.Equal(1, BloodCastleRules.IngredientTier(5));
    }

    [Fact]
    public void Monsters_SleepUntilTheirPhase_AndKillsAreReported()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var map = BloodCastleRules.MapId(1);
        var player = Guid.NewGuid();
        world.UpdatePresence(player, map, 500, 900);
        world.UpdateIdentity(player, "Heroi", 1);
        Assert.Empty(world.Poll(player).Monsters); // tudo adormecido fora do evento

        world.SetAwake(map, m => BloodCastleRules.IsWave(m.SpawnId));
        Assert.Equal(15, world.Poll(player).Monsters.Count);
        var kills = new List<(int Map, int Spawn, Guid By)>();
        world.MonsterKilled += (m, s, by) => kills.Add((m, s, by));
        Assert.True(world.Hit(map, 0, 1_000_000, player)!.Value.Killed);
        Assert.Equal((map, 0, player), kills.Single());

        world.SetAwake(map, m => m.SpawnId == BloodCastleRules.GateSpawn || BloodCastleRules.IsWave(m.SpawnId));
        var gate = world.Poll(player).Monsters.Single(m => m.SpawnId == BloodCastleRules.GateSpawn);
        Assert.True(gate.MaxHp > MonsterBrain.MonsterHp(BloodCastleRules.MonsterLevel(1)));
        world.Hit(map, BloodCastleRules.GateSpawn, 1_000_000, player);
        world.Tick(0.1);
        Assert.DoesNotContain(world.Poll(player).Monsters, m => m.SpawnId == BloodCastleRules.GateSpawn); // quebrado, não volta

        world.SetAwake(map, _ => false);
        Assert.Empty(world.Poll(player).Monsters);
    }

    [Fact]
    public void View_RoundTrips()
    {
        var view = new BloodCastleView(2, 3, 600, "Monstros: 12/40", true, "14:00");
        var (_, _, read) = BloodCastleResponseMessage.Read(BloodCastleResponseMessage.Write(true, "", view));
        Assert.Equal(view, read);
    }
}
