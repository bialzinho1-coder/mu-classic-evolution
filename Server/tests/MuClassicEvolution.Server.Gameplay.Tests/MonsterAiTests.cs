using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #65 (Era 4a): monstros vivos — passear, enxergar, perseguir, atacar, desistir, renascer.</summary>
public class MonsterAiTests
{
    private static MonsterState Bull() => MonsterState.FromTemplate(new MonsterTemplate(0, "Bull Fighter", 5, 500, 500));

    private static void Run(MonsterState m, double seconds, List<BrainTarget> players, List<MonsterAttackIntent> attacks)
    {
        for (var t = 0.0; t < seconds; t += 0.1) MonsterBrain.Step(m, 0.1, players, new FixedRandom(0.5), attacks);
    }

    [Fact]
    public void Brain_ConstantsMatchCombatFormulas()
    {
        Assert.Equal(CombatFormulas.MonsterAttackCooldownMs / 1000.0, MonsterBrain.AttackCooldownSeconds);
        Assert.Equal(CombatFormulas.MonsterHp(10), MonsterBrain.MonsterHp(10));
    }

    [Fact]
    public void Monster_OnTopOfItsTarget_StepsBack_AndKeepsAttacking() // decisão #132
    {
        var m = Bull();
        var hero = Guid.NewGuid();
        var attacks = new List<MonsterAttackIntent>();
        var onTop = new List<BrainTarget> { new(hero, 500, 500) };   // o herói parado no ponto onde o monstro nasce

        Run(m, 2, onTop, attacks);

        var d = MonsterBrain.Distance(m.X, m.Y, 500, 500);
        Assert.InRange(d, MonsterBrain.StandOff - 0.05f, MonsterBrain.AttackRange);
        Assert.NotEmpty(attacks);

        var (x, y) = (m.X, m.Y);
        Run(m, 2, onTop, attacks);                                    // na distância certa, não fica se mexendo
        Assert.Equal(x, m.X, 3);
        Assert.Equal(y, m.Y, 3);
    }

    [Fact]
    public void Monster_IgnoresFarPlayers_ChasesNearOnes_AndAttacksOnCooldown()
    {
        var m = Bull();
        var hero = Guid.NewGuid();
        var attacks = new List<MonsterAttackIntent>();

        Run(m, 1, [new BrainTarget(hero, 500, 600)], attacks);       // 100 de distância: não enxerga
        Assert.Null(m.Target);

        var near = new List<BrainTarget> { new(hero, 500, 540) };     // 40: dentro dos 50
        Run(m, 0.1, near, attacks);
        Assert.Equal(hero, m.Target);

        Run(m, 3, near, attacks);                                     // chega perto e ataca
        Assert.True(MonsterBrain.Distance(m.X, m.Y, 500, 540) <= MonsterBrain.AttackRange);
        Assert.NotEmpty(attacks);
        Assert.All(attacks, a => Assert.Equal(hero, a.TargetId));

        attacks.Clear();
        Run(m, 3.2, near, attacks);                                   // 1 ataque a cada 1,6 s
        Assert.InRange(attacks.Count, 2, 3);
    }

    [Fact]
    public void Monster_GivesUpWhenPulledFarFromHome_GoesBackAndHeals()
    {
        var m = Bull();
        var hero = Guid.NewGuid();
        var attacks = new List<MonsterAttackIntent>();
        MonsterBrain.ApplyDamage(m, 50, hero);
        Assert.Equal(hero, m.Target);
        m.Y = 500 + 100;                                              // foi puxado pra longe de casa

        Run(m, 1, [new BrainTarget(hero, 500, 500 + MonsterBrain.LeashRadius + 20)], attacks);
        Assert.Null(m.Target);
        Assert.True(m.Returning);

        Run(m, 10, [], attacks);
        Assert.False(m.Returning);
        Assert.Equal(m.MaxHp, m.Hp);
    }

    [Fact]
    public void Monster_Dies_StaysDead_ThenRespawnsAtHome()
    {
        var m = Bull();
        var hero = Guid.NewGuid();
        m.X = 520;
        Assert.True(MonsterBrain.ApplyDamage(m, 999, hero));
        Assert.False(m.Alive);
        Assert.False(MonsterBrain.ApplyDamage(m, 10, hero));          // morto não toma dano

        var attacks = new List<MonsterAttackIntent>();
        Run(m, m.Sheet.RespawnSeconds - 0.5, [], attacks); // #112: 10 s, como no original
        Assert.False(m.Alive);
        Run(m, 1, [], attacks);
        Assert.True(m.Alive);
        Assert.Equal((500f, 500f, m.MaxHp), (m.X, m.Y, m.Hp));
    }

    [Fact]
    public void Separate_PushesOverlappingMonstersApart_IgnoresDeadOnes()
    {
        var a = Bull();
        var b = MonsterState.FromTemplate(new MonsterTemplate(1, "Bull Fighter", 5, 500, 500));
        var dead = MonsterState.FromTemplate(new MonsterTemplate(2, "Spider", 10, 500, 500));
        dead.Alive = false;
        var all = new List<MonsterState> { a, b, dead };

        for (var i = 0; i < 30; i++) MonsterBrain.Separate(all, 0.1);

        Assert.True(MonsterBrain.Distance(a.X, a.Y, b.X, b.Y) >= MonsterBrain.PersonalSpace - 0.5f);
        Assert.Equal((500f, 500f), (dead.X, dead.Y));
    }

    [Fact]
    public void World_MonsterKillsPlayer_SendsHimToTown_AndReportsHitsOnce()
    {
        var health = new PlayerHealthRegistry();
        var world = new MonsterWorld(new MonsterAttackResolver(health, new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99)), random: new FixedRandom(0.5));
        var hero = Guid.NewGuid();
        var spider = MonsterCatalog.SpawnsByMap[1].First(s => s.Name == "Spider");
        world.UpdatePresence(hero, 1, spider.HomeX, spider.HomeY + 10);
        world.UpdateStats(hero, new DefenderStats(1, 20, 25, 0));
        health.ApplyDamage(hero, 177, 176);                            // quase morto (#112: a aranha do original bate pouco)

        List<(Guid, int, int, int)> deaths = [];
        for (var i = 0; i < 40 && deaths.Count == 0; i++) deaths = world.Tick(0.1);

        Assert.Single(deaths);
        var respawn = MapCatalog.RespawnPoint(1);
        Assert.Equal((hero, respawn.MapId, respawn.X, respawn.Y), deaths[0]);
        Assert.NotNull(world.RecentDeath(hero));

        var snapshot = world.Poll(hero);
        Assert.NotEmpty(snapshot.Hits);
        Assert.Equal(new Network.RespawnInfo(respawn.MapId, respawn.X, respawn.Y), snapshot.Died);
        var again = world.Poll(hero);
        Assert.Empty(again.Hits);
        Assert.Null(again.Died);
    }

    [Fact]
    public void World_ReturnScroll_DropsAggro_AndOnlyStaleMovesAreRefused()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var hero = Guid.NewGuid();
        var spider = MonsterCatalog.SpawnsByMap[1].First(s => s.Name == "Spider");
        world.UpdatePresence(hero, 1, spider.HomeX, spider.HomeY + 10);
        world.UpdateStats(hero, new DefenderStats(1, 20, 25, 0));
        for (var i = 0; i < 10; i++) world.Tick(0.1);
        Assert.Contains(world.Poll(hero).Monsters, m => m.TargetingYou);

        var town = MapCatalog.RespawnPoint(1);
        world.Relocate(hero, town.MapId, town.X, town.Y);

        Assert.DoesNotContain(world.Poll(hero).Monsters, m => m.TargetingYou);
        Assert.Equal(town, world.RecentRelocation(hero));
        // Movimento que ainda vinha de perto da aranha: velho, recusado.
        Assert.True(MonsterWorld.IsStaleMove(town.X, town.Y, spider.HomeX, spider.HomeY + 10, 50));
        // Primeiro passo saindo da praça: vale.
        Assert.False(MonsterWorld.IsStaleMove(town.X, town.Y, town.X + 8, town.Y + 4, 50));
    }

    [Fact]
    public void World_PlayerHits_AggroAndKill_AndEventMapsAreNotLiving()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()));
        var hero = Guid.NewGuid();

        Assert.True(world.Manages(1));
        Assert.False(world.Manages(EventMapIds.BloodCastle));
        Assert.Equal(290 + 5 + 35, world.Monsters(1).Count); // #118: os 290 do original + os 5 guardas; #115: invasões (adormecidas)

        var first = world.Hit(1, 0, 60, hero)!.Value;
        Assert.Equal((40, 100, false), first); // #112: o Bull Fighter do original tem 100 de HP
        Assert.True(world.Hit(1, 0, 999, hero)!.Value.Killed);
        Assert.Null(world.Hit(1, 0, 10, hero));                        // morto: golpe não vale
        Assert.False(world.Get(1, 0)!.Value.Alive);
    }

    [Fact]
    public void World_SeesOtherPlayers_OnlySameMapAndInRange()
    {
        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        var (me, near, far, elsewhere, nameless) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var (id, name, map, x, y) in new[] { (me, "Eu", 1, 500, 575), (near, "Perto", 1, 540, 600), (far, "Longe", 1, 500, 200), (elsewhere, "Noria", 2, 500, 575) })
        {
            world.UpdatePresence(id, map, x, y);
            world.UpdateIdentity(id, name, 1);
            world.UpdateStats(id, new DefenderStats(7, 20, 25, 0));
        }
        world.UpdatePresence(nameless, 1, 505, 575); // ainda sem nome (não consultou): não aparece

        var seen = world.Poll(me).Players!;
        var only = Assert.Single(seen);
        Assert.Equal(("Perto", 7, 540f, 600f, false), (only.Name, only.Level, only.X, only.Y, only.Dead));
        Assert.DoesNotContain(world.PlayersNear(near), p => p.Name == "Longe");
        Assert.Contains(world.PlayersNear(near), p => p.Name == "Eu");
    }
}
