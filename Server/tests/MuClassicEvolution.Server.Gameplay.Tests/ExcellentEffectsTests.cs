using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #91 (Era 10c): o efeito de cada opção Excelente.</summary>
public class ExcellentEffectsTests
{
    private static Item Equipped(int templateId, EquipmentSlot slot, int excellentMask, bool luck = false, int durability = DurabilityRules.Full) => new()
    {
        Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, IsExcellent = excellentMask != 0, Durability = durability,
        Options = ItemOptions.WithLuck(ItemOptions.WithExcellent(0, excellentMask), luck),
    };

    [Fact]
    public void WeaponOptions_AddUp()
    {
        var g = PlayerGear.Of([Equipped(901, EquipmentSlot.WeaponRight, 0b111111, luck: true)]);
        Assert.Equal(0.10, g.ExcellentChance, 6);
        Assert.Equal(1, g.DamagePerLevel);
        Assert.Equal(0.02, g.DamagePercent, 6);
        Assert.Equal(ItemOptions.SpeedMsPerOption, g.SpeedMs);
        Assert.True(g.HpOnKill && g.MpOnKill);
        Assert.Equal(0.05, g.CriticalBonus, 6);
        Assert.Equal(0, g.HpPercent); // opção de arma não vira opção de defesa

        // Nível 100: +5 de dano do original (× 9,6 da escala) e depois +2%.
        Assert.Equal((int)((1000 + 48) * 1.02), ItemOptions.ApplyDamage(1000, g, 100));
        Assert.Equal(1000, ItemOptions.ApplyDamage(1000, default, 100));
    }

    [Fact]
    public void DefenseOptions_AddUpAcrossPieces_AndBrokenPiecesDontCount()
    {
        var g = PlayerGear.Of([
            Equipped(2, EquipmentSlot.Armor, 0b000101),   // HP +4%, dano recebido −4%
            Equipped(2, EquipmentSlot.Pants, 0b111000),   // reflete, esquiva, Zen
            Equipped(2, EquipmentSlot.Helm, 0b000011, durability: 0), // quebrada: não conta
        ]);
        Assert.Equal(0.04, g.HpPercent, 6);
        Assert.Equal(0, g.MpPercent);
        Assert.Equal(0.04, g.DamageReduction, 6);
        Assert.Equal(0.05, g.Reflect, 6);
        Assert.Equal(0.10, g.EvasionBonus, 6);
        Assert.Equal(140L, ItemOptions.ApplyZen(100, g));
    }

    [Fact]
    public void ExcellentDamage_OnlyComesFromTheWeaponOption()
    {
        // Sorteio 0,05: sem a opção não sai Excelente; com ela (10%), sai.
        Assert.False(CombatFormulas.ComputeDamage(400, 100, 0, new FixedRandom(0.05)).WasExcellent);
        Assert.True(CombatFormulas.ComputeDamage(400, 100, 0, new FixedRandom(0.05), excellentChance: 0.10).WasExcellent);
    }

    [Fact]
    public void ArmorOptions_ReduceAndReflectMonsterDamage_AndRaiseMaxHpMp()
    {
        var resolver = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.99));
        var plain = new DefenderStats(50, 0, 50, 0, Class: CharacterClass.DarkKnight, Energy: 100);
        var geared = plain with { HpBonus = 0.04, MpBonus = 0.04, DamageReduction = 0.04, Reflect = 0.05 };

        var a = resolver.Resolve(Guid.NewGuid(), plain, 60);
        var b = resolver.Resolve(Guid.NewGuid(), geared, 60);
        Assert.Equal(Math.Max(1, (int)(a.Damage * 0.96)), b.Damage);
        Assert.Equal(0, a.Reflected);
        Assert.Equal(Math.Max(1, (int)(b.Damage * 0.05)), b.Reflected);
        Assert.Equal(ClassicSkills.WithHpBonus(plain.MaxHp, 0.04), geared.MaxHp);
        Assert.Equal((int)(plain.MaxMp * 1.04), geared.MaxMp);

        // Esquiva +10% (#109: aumenta a taxa de defesa): Agi 600 → defesa 200 contra ataque 300 do monstro nível 60 = 33% de acerto;
        // com a opção, 220 → 26,7% — um sorteio de 0,70 passa a errar.
        var agile = new DefenderStats(50, 600, 50, 0);
        var r = new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry(), new FixedRandom(0.70));
        Assert.False(r.Resolve(Guid.NewGuid(), agile, 60).Missed);
        Assert.True(r.Resolve(Guid.NewGuid(), agile with { EvasionBonus = 0.10 }, 60).Missed);
    }
}
