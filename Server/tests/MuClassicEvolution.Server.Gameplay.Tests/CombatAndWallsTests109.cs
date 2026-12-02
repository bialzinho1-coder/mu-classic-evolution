using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #109: taxa de ataque/defesa como no original e monstros que não atravessam paredes.</summary>
public sealed class CombatAndWallsTests109
{
    [Fact]
    public void Rates_FollowTheOriginalFormulas()
    {
        Assert.Equal(5 * 50 + 150 + 25, ClassFormulas.AttackRatePvm(CharacterClass.DarkKnight, 50, 100, 100, 0));
        Assert.Equal((int)(5 * 50 + 250 + 100 / 6.0 + 10), ClassFormulas.AttackRatePvm(CharacterClass.DarkLord, 50, 100, 100, 100));
        Assert.Equal(100, ClassFormulas.DefenseRatePvm(CharacterClass.DarkKnight, 300));
        Assert.Equal(75, ClassFormulas.DefenseRatePvm(CharacterClass.FairyElf, 300));
        Assert.Equal(3 * 10 + 60, ClassFormulas.AttackRatePvp(CharacterClass.FairyElf, 10, 100));
        Assert.Equal(2 * 10 + 10, ClassFormulas.DefenseRatePvp(CharacterClass.FairyElf, 10, 100));
        Assert.Equal(0.75, ClassFormulas.HitChance(400, 100), precision: 10);
        Assert.Equal(ClassFormulas.MinHitChance, ClassFormulas.HitChance(100, 400));
    }

    [Fact]
    public void Monster_RarelyHitsAnAgileCharacter_AndOnlyForAThirdOfTheDamage()
    {
        // Monstro nível 10 (taxa de ataque 50) contra DK com Agi 600 (taxa de defesa 200): só 3% de acerto e 30% do dano.
        var (hit, factor) = CombatFormulas.RollMonsterHit(10, CharacterClass.DarkKnight, 600, 0, new FixedRandom(0.98));
        Assert.True(hit);
        Assert.Equal(ClassFormulas.OverratedDamageFactor, factor);
        Assert.False(CombatFormulas.RollMonsterHit(10, CharacterClass.DarkKnight, 600, 0, new FixedRandom(0.96)).Hit);
        // A Esquiva +10% Excelente aumenta a taxa de defesa: 50 contra 33 → 34%, com ela 50 contra 36,3 → 27,4%.
        Assert.True(CombatFormulas.RollMonsterHit(10, CharacterClass.DarkKnight, 100, 0, new FixedRandom(0.70)).Hit);
        Assert.False(CombatFormulas.RollMonsterHit(10, CharacterClass.DarkKnight, 100, 0.10, new FixedRandom(0.70)).Hit);
    }

    [Fact]
    public void Player_CanMissAMonster()
    {
        // DK nível 1, Força 28, Agi 20 → taxa 5 + 30 + 7 = 42; monstro nível 20 → defesa 24: acerto 1 − 24/42 ≈ 43%.
        Assert.True(CombatFormulas.RollPvmHit(CharacterClass.DarkKnight, 1, 28, 20, 0, 24, 0, 0, new FixedRandom(0.60)).Hit);
        Assert.False(CombatFormulas.RollPvmHit(CharacterClass.DarkKnight, 1, 28, 20, 0, 24, 0, 0, new FixedRandom(0.55)).Hit);
        // A "taxa de ataque +N" do Ancient soma direto.
        Assert.True(CombatFormulas.RollPvmHit(CharacterClass.DarkKnight, 1, 28, 20, 0, 24, 0, 100, new FixedRandom(0.55)).Hit);
    }

    [Fact]
    public void Obstacles_CoverTheTownBuildings_ButNotTheSpawns()
    {
        Assert.True(MapObstacles.HasGrid(1) && MapObstacles.HasGrid(2) && MapObstacles.HasGrid(3)); // #119: a de Lorencia vem do cenário novo
        Assert.False(MapObstacles.HasGrid(30)); // arenas e mapas novos: sem grade
        foreach (var map in new[] { 1, 2, 3 })
        {
            var blocked = 0;
            var size = MapCatalog.SizeOf(map);
            for (var x = 2; x < size; x += 4)
            for (var y = 2; y < size; y += 4)
                if (MapObstacles.IsBlocked(map, x, y)) blocked++;
            Assert.InRange(blocked, 500, 20_000); // tem prédio, mas a maior parte é chão livre
            foreach (var s in MonsterCatalog.SpawnsByMap[map])
                Assert.False(MapObstacles.IsBlocked(map, s.HomeX, s.HomeY), $"{s.Name} ({s.SpawnId}) nasce dentro de uma parede em {map}");
            var (_, rx, ry) = MapCatalog.RespawnPoint(map);
            Assert.False(MapObstacles.IsBlocked(map, rx, ry));
        }
    }

    [Fact]
    public void Monster_DoesNotWalkThroughAWall_AndGivesUpWhenStuck()
    {
        // Parede vertical em x = 100..110; o alvo está do outro lado, na mesma linha.
        bool Wall(float x, float y) => x >= 100 && x <= 110;
        var m = MonsterState.FromTemplate(new MonsterTemplate(1, "Teste", 5, 80, 200));
        var target = new BrainTarget(Guid.NewGuid(), 125, 200);
        var attacks = new List<MonsterAttackIntent>();
        for (var i = 0; i < 25; i++) MonsterBrain.Step(m, 0.1, [target], new FixedRandom(0.5), attacks, Wall);
        Assert.True(m.X < 100, "o monstro atravessou a parede");
        Assert.Empty(attacks);
        for (var i = 0; i < 40; i++) MonsterBrain.Step(m, 0.1, [target], new FixedRandom(0.5), attacks, Wall);
        Assert.Null(m.Target); // preso mais de 3 s: desistiu, voltou pra casa e não fica indo e voltando atrás do mesmo
        Assert.True(m.X < 100);
    }

    [Fact]
    public void Monster_SlidesAlongAWall()
    {
        // Parede horizontal em y = 100..110; o alvo está na diagonal — anda pelo eixo livre (x) em vez de parar.
        bool Wall(float x, float y) => y >= 100 && y <= 110;
        var m = MonsterState.FromTemplate(new MonsterTemplate(1, "Teste", 5, 200, 95));
        var target = new BrainTarget(Guid.NewGuid(), 235, 130);
        var attacks = new List<MonsterAttackIntent>();
        for (var i = 0; i < 5; i++) MonsterBrain.Step(m, 0.1, [target], new FixedRandom(0.5), attacks, Wall);
        Assert.True(m.Y < 100);
        Assert.True(m.X > 205, "deveria escorregar pela parede");
    }
}
