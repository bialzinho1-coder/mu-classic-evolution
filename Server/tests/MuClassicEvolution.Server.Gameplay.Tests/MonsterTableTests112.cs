using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #112: curva de XP, XP por monstro e a ficha dos monstros do original.</summary>
public sealed class MonsterTableTests112
{
    [Fact]
    public void ExperienceCurve_IsTheOriginal()
    {
        Assert.Equal(0, CombatFormulas.TotalExperience(1));
        Assert.Equal(100, CombatFormulas.TotalExperience(2));
        Assert.Equal(14_580, CombatFormulas.TotalExperience(10));
        Assert.Equal(10_585_080, CombatFormulas.TotalExperience(100));
        Assert.Equal(100, CombatFormulas.ExpNeeded(1));
        Assert.Equal(CombatFormulas.TotalExperience(301) - CombatFormulas.TotalExperience(300), CombatFormulas.ExpNeeded(300));
        Assert.True(CombatFormulas.TotalExperience(400) > CombatFormulas.TotalExperience(399));
    }

    [Fact]
    public void MonsterExperience_IsTheOriginal_AndDropsForMuchStrongerKillers()
    {
        // Monstro nível 10: (35 × 10 / 3) × 1,25 = 145,8.
        Assert.Equal(145.83, CombatFormulas.BaseMonsterExperience(10, 5), 2);
        // Quem está mais de 10 níveis acima ganha × (10 + 10) / 40.
        Assert.Equal(145.83 * 20 / 40, CombatFormulas.BaseMonsterExperience(10, 40), 2);
        // Do nível 65 em diante, soma (nível − 64) × (nível / 4).
        Assert.Equal(((70 + 25) * 70 / 3.0 + 6 * 17) * 1.25, CombatFormulas.BaseMonsterExperience(70, 70), 2);
        // O sorteio fica entre 80% e 120%.
        Assert.InRange(CombatFormulas.MonsterXpReward(10, 5, new FixedRandom(0.0)), 116, 117);
        Assert.InRange(CombatFormulas.MonsterXpReward(10, 5, new FixedRandom(0.999)), 174, 175);
    }

    [Fact]
    public void Monsters_UseTheOriginalSheet()
    {
        var lich = MonsterState.FromTemplate(new MonsterTemplate(1, "Lich", 14, 500, 500));
        Assert.Equal(255, lich.MaxHp);
        Assert.Equal(MonsterAttackKind.Meteorite, lich.Sheet.Attack);
        Assert.True(lich.Sheet.Ranged);
        var queen = MonsterStatsCatalog.ByName["Ice Queen"];
        Assert.Equal((52, 4000, 50), (queen.Level, queen.Hp, queen.RespawnSeconds));
        // Fora da tabela (evento, castelo, guarda), as fórmulas por nível de antes continuam valendo.
        var legacy = MonsterState.FromTemplate(new MonsterTemplate(1, "Monstro de Evento", 10, 500, 500));
        Assert.Equal(MonsterBrain.MonsterHp(10), legacy.MaxHp);
        Assert.Equal(1600, legacy.Sheet.AttackDelayMs);
        // Os mapas usam os níveis do original e todos os monstros da tabela aparecem em algum mapa.
        var spawned = MonsterCatalog.SpawnsByMap.Where(kv => kv.Key is 1 or 2 or 3).SelectMany(kv => kv.Value).Where(s => !s.Guard).ToList();
        foreach (var s in spawned) Assert.Equal(MonsterStatsCatalog.ByName[s.Name].Level, s.Level);
        Assert.Equal(MonsterStatsCatalog.ByName.Keys.ToHashSet(), spawned.Select(s => s.Name).ToHashSet());
        foreach (var (map, list) in MonsterCatalog.SpawnsByMap.Where(kv => kv.Key is 1 or 2 or 3))
            foreach (var s in list.Where(s => !s.Guard))
                Assert.False(PkRules.IsSafe(map, s.HomeX, s.HomeY), $"{s.Name} nasce dentro da cidade em {map}");
    }

    [Fact]
    public void RangedMonster_AttacksFromAfar_AndKeepsItsOwnRhythm()
    {
        var hunter = MonsterState.FromTemplate(new MonsterTemplate(1, "Hunter", 13, 500, 500));
        var target = new BrainTarget(Guid.NewGuid(), 500, 540); // 40 unidades: longe pro corpo a corpo, perto pro arco
        var attacks = new List<MonsterAttackIntent>();
        MonsterBrain.Step(hunter, 0.1, [target], new FixedRandom(0.5), attacks);
        Assert.Single(attacks);
        Assert.Equal(MonsterAttackKind.Arrow, attacks[0].Sheet.Attack);
        Assert.Equal(1.6, hunter.AttackIn, 2);

        var spider = MonsterState.FromTemplate(new MonsterTemplate(2, "Spider", 2, 500, 500));
        attacks.Clear();
        MonsterBrain.Step(spider, 0.1, [target], new FixedRandom(0.5), attacks);
        Assert.Empty(attacks); // a aranha precisa chegar perto
    }

    [Fact]
    public void MonsterHit_UsesTheSheetDamageAndRate()
    {
        var resolver = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99));
        var dk = new DefenderStats(Level: 1, Agility: 0, Vitality: 25, EquippedArmorDefense: 0);
        var hit = resolver.Resolve(Guid.NewGuid(), dk, MonsterStatsCatalog.ByName["Hound"]);
        Assert.False(hit.Missed);
        Assert.InRange(hit.Damage, 22, 27); // dano 22-27 menos a defesa 0
    }
}
