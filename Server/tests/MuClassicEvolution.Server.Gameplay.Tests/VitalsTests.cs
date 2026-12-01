using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #64 (Era 3): HP do personagem, regeneração, revide de monstro, morte e renascimento.</summary>
public class VitalsTests
{
    private sealed class Clock
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public void Advance(double seconds) => Now += TimeSpan.FromSeconds(seconds);
    }

    private static Character DarkKnight() => new()
    {
        Id = Guid.NewGuid(), Name = "Teste", Class = CharacterClass.DarkKnight, Level = 1,
        Strength = 28, Agility = 20, Vitality = 25, Energy = 10, MapId = 1, PositionX = 450, PositionY = 860,
    };

    [Fact]
    public void Hp_StartsFull_RegeneratesOnlyAfterTheDelay_AndNeverPassesMax()
    {
        var clock = new Clock();
        var hp = new PlayerHealthRegistry(() => clock.Now);
        var id = Guid.NewGuid();

        Assert.Equal(200, hp.GetCurrentHp(id, 200));
        Assert.Equal((150, false), hp.ApplyDamage(id, 200, 50));

        clock.Advance(4);                    // ainda dentro dos 5 s sem regenerar
        Assert.Equal(150, hp.GetCurrentHp(id, 200));
        clock.Advance(1 + 10);               // 10 s regenerando a 1%/s de 200 = +20
        Assert.Equal(170, hp.GetCurrentHp(id, 200));
        clock.Advance(1000);
        Assert.Equal(200, hp.GetCurrentHp(id, 200));
    }

    [Fact]
    public void Hp_LethalDamage_ReportsDeath_AndComesBackFull()
    {
        var hp = new PlayerHealthRegistry();
        var id = Guid.NewGuid();

        Assert.Equal((0, true), hp.ApplyDamage(id, 177, 500));
        Assert.Equal(177, hp.GetCurrentHp(id, 177));
    }

    [Fact]
    public void Mana_RegeneratesTwoPercentPerSecond()
    {
        var clock = new Clock();
        var mana = new ManaRegistry(() => clock.Now);
        var id = Guid.NewGuid();

        Assert.True(mana.TryConsume(id, 100, 60));
        Assert.Equal(40, mana.GetCurrentMana(id, 100));
        clock.Advance(10);                   // +2/s
        Assert.Equal(60, mana.GetCurrentMana(id, 100));
        mana.Refill(id);
        Assert.Equal(100, mana.GetCurrentMana(id, 100));
    }

    [Fact]
    public void MonsterDamage_SubtractsDefense_ButAlwaysScratches()
    {
        Assert.Equal(60, CombatFormulas.MonsterAttack(5));
        Assert.Equal(19, CombatFormulas.MonsterDamage(5, characterDefense: 41)); // Bull Fighter contra DK com couro
        Assert.Equal(1, CombatFormulas.MonsterDamage(5, characterDefense: 500));
    }

    [Fact]
    public void MonsterHit_DamageMinusDefense_AgilityCanDodge()
    {
        var dk = new DefenderStats(Level: 1, Agility: 20, Vitality: 25, EquippedArmorDefense: 21);
        var hits = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.99));

        Assert.Equal(new MonsterHitResult(19, false, 177 - 19, 177, false), hits.Resolve(Guid.NewGuid(), dk, monsterLevel: 5));

        var dodges = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.0));
        var miss = dodges.Resolve(Guid.NewGuid(), dk, 5);
        Assert.True(miss.Missed);
        Assert.Equal(0, miss.Damage);
    }

    [Fact]
    public void MonsterHit_Lethal_RefillsHpAndMp()
    {
        var health = new PlayerHealthRegistry();
        var mana = new ManaRegistry();
        var id = Guid.NewGuid();
        mana.TryConsume(id, 81, 80);
        health.ApplyDamage(id, 177, 170);
        var resolver = new MonsterAttackResolver(health, mana, new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.99));

        var hit = resolver.Resolve(id, new DefenderStats(1, 20, 25, 0), monsterLevel: 10);

        Assert.True(hit.Died);
        Assert.Equal(177, health.GetCurrentHp(id, 177));
        Assert.Equal(81, mana.GetCurrentMana(id, 81));
    }

    [Fact]
    public void EquippedArmorDefense_IgnoresWeapons_ButCountsTheShield()
    {
        var items = new List<Item>
        {
            new() { Id = Guid.NewGuid(), TemplateId = 2, EquippedSlot = EquipmentSlot.Armor },        // 10
            new() { Id = Guid.NewGuid(), TemplateId = 3, EquippedSlot = EquipmentSlot.Helm, UpgradeLevel = 2 }, // 5 + 6
            new() { Id = Guid.NewGuid(), TemplateId = 15, EquippedSlot = EquipmentSlot.WeaponLeft, UpgradeLevel = 2 },  // escudo: 10 + 2 (decisão #92)
            new() { Id = Guid.NewGuid(), TemplateId = 1, EquippedSlot = EquipmentSlot.WeaponRight },   // arma: fora
            new() { Id = Guid.NewGuid(), TemplateId = 4, GridX = 0, GridY = 0 },                       // na mochila: fora
        };

        Assert.Equal(33, InventoryRules.EquippedArmorDefense(items));
    }
}
