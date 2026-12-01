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
    public void Retaliation_HitsWithCooldown_AndAgilityCanDodge()
    {
        var clock = new Clock();
        var health = new PlayerHealthRegistry(() => clock.Now);
        var character = DarkKnight();
        var hits = new MonsterRetaliation(health, new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.99));

        var first = hits.Retaliate(character, monsterLevel: 5, spawnId: 0, equippedArmorDefense: 21);
        Assert.NotNull(first);
        Assert.False(first.Value.Missed);
        Assert.Equal(19, first.Value.Damage);
        Assert.Equal(177 - 19, first.Value.PlayerHp);

        Assert.Null(hits.Retaliate(character, 5, 0, 21));        // cooldown de 1,6 s
        Assert.NotNull(hits.Retaliate(character, 5, 1, 21));     // outro monstro pode
        clock.Advance(1.7);
        Assert.NotNull(hits.Retaliate(character, 5, 0, 21));

        var dodges = new MonsterRetaliation(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.0));
        var miss = dodges.Retaliate(DarkKnight(), 5, 0, 21);
        Assert.True(miss!.Value.Missed);
        Assert.Equal(0, miss.Value.Damage);
    }

    [Fact]
    public void Retaliation_Death_SendsCharacterToTown_WithFullHpAndMp()
    {
        var health = new PlayerHealthRegistry();
        var mana = new ManaRegistry();
        var character = DarkKnight();
        mana.TryConsume(character.Id, 81, 80);
        health.ApplyDamage(character.Id, 177, 170);
        var retaliation = new MonsterRetaliation(health, mana, new AbilityGaugeRegistry(), new FixedRandom(nextDouble: 0.99));

        var counter = retaliation.Retaliate(character, monsterLevel: 10, spawnId: 2, equippedArmorDefense: 0)!.Value;

        Assert.True(counter.PlayerDied);
        var (mapId, x, y) = MapCatalog.RespawnPoint(1);
        Assert.Equal((mapId, x, y), (character.MapId, character.PositionX, character.PositionY));
        Assert.Equal((x, y), (counter.RespawnX, counter.RespawnY));
        Assert.Equal(177, health.GetCurrentHp(character.Id, 177));
        Assert.Equal(81, mana.GetCurrentMana(character.Id, 81));
    }

    [Fact]
    public void Retaliation_DoesNotHappenInEventMaps()
    {
        var character = DarkKnight();
        character.MapId = EventMapIds.BloodCastle;
        var retaliation = new MonsterRetaliation(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99));

        Assert.Null(retaliation.Retaliate(character, 50, 0, 0));
    }

    [Fact]
    public void EquippedArmorDefense_IgnoresWeaponsAndShield()
    {
        var items = new List<Item>
        {
            new() { Id = Guid.NewGuid(), TemplateId = 2, EquippedSlot = EquipmentSlot.Armor },        // 10
            new() { Id = Guid.NewGuid(), TemplateId = 3, EquippedSlot = EquipmentSlot.Helm, UpgradeLevel = 2 }, // 5 + 6
            new() { Id = Guid.NewGuid(), TemplateId = 15, EquippedSlot = EquipmentSlot.WeaponLeft },  // escudo: fora
            new() { Id = Guid.NewGuid(), TemplateId = 1, EquippedSlot = EquipmentSlot.WeaponRight },   // arma: fora
            new() { Id = Guid.NewGuid(), TemplateId = 4, GridX = 0, GridY = 0 },                       // na mochila: fora
        };

        Assert.Equal(21, InventoryRules.EquippedArmorDefense(items));
    }
}
