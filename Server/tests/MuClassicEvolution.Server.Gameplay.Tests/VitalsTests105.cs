using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #105: SD e AG como no original.</summary>
public class ShieldAndAbilityTests
{
    [Fact]
    public void MaxSd_UsesStatsDefenseAndLevel()
    {
        // 1,2 × (950 + 380 + 400 + 300) + 200 + 380²/30
        Assert.Equal((int)(1.2 * 2030 + 200 + 380.0 * 380 / 30), VitalsRules.MaxSd(CharacterClass.DarkKnight, 380, 950, 380, 400, 300, 0, 200));
        // O Comando só conta no Dark Lord.
        Assert.Equal(VitalsRules.MaxSd(CharacterClass.DarkKnight, 100, 10, 10, 10, 10, 0, 0), VitalsRules.MaxSd(CharacterClass.DarkKnight, 100, 10, 10, 10, 10, 500, 0));
        Assert.True(VitalsRules.MaxSd(CharacterClass.DarkLord, 100, 10, 10, 10, 10, 500, 0) > VitalsRules.MaxSd(CharacterClass.DarkKnight, 100, 10, 10, 10, 10, 500, 0));
    }

    [Fact]
    public void MaxAg_FollowsEachClass()
    {
        Assert.Equal((int)(300 + 400 * 0.3 + 380 * 0.2 + 950 * 0.15), VitalsRules.MaxAg(CharacterClass.DarkKnight, 950, 380, 400, 300, 0));
        Assert.Equal((int)(100 * 0.2 + 30 * 0.3 + 200 * 0.4 + 20 * 0.2), VitalsRules.MaxAg(CharacterClass.DarkWizard, 20, 200, 30, 100, 0));
        Assert.Equal((int)(20 * 0.15 + 30 * 0.1 + 40 * 0.2 + 50 * 0.3 + 100 * 0.3), VitalsRules.MaxAg(CharacterClass.DarkLord, 50, 40, 30, 20, 100));
        Assert.Equal(20 + 2, VitalsRules.AgPerTick(CharacterClass.DarkKnight, 400, inSafeZone: false)); // 5%
        Assert.Equal(12 + 2 + 3, VitalsRules.AgPerTick(CharacterClass.DarkWizard, 400, inSafeZone: true)); // 3%, +3 na cidade
    }

    [Fact]
    public void ClassicSkills_CostTheOriginalAg()
    {
        int Cost(int id) => SkillCatalog.Templates[id].AgCostFor(500);
        Assert.Equal((10, 20, 12, 24), (Cost(906), Cost(907), Cost(908), Cost(909)));
        Assert.Equal((22, 9, 12, 20), (Cost(1010), Cost(1105), Cost(1106), Cost(1202)));
        Assert.Equal((30, 50, 50, 100), (Cost(1303), Cost(1304), Cost(1305), Cost(1306)));
        Assert.Equal(0, Cost(1001)); // Bola de Energia: só mana
    }

    [Fact]
    public void ShieldPotions_AreSoldAndHeal()
    {
        Assert.Equal((ConsumableEffect.HealSdPercent, 0.20), (ConsumableCatalog.Definitions[VitalsRules.SmallShieldPotion].Effect, ConsumableCatalog.Definitions[VitalsRules.SmallShieldPotion].Amount));
        Assert.Contains(VitalsRules.SmallShieldPotion, ShopCatalog.Npcs[2].Stock);
        var stats = new CharacterStats(380, 0, 0, 1, 1, 1, 1, 0, 0, CurrentSd: 900, MaxSd: 1000);
        Assert.Equal(stats, CharacterStatsResponseMessageRoundTrip(stats));
    }

    private static CharacterStats CharacterStatsResponseMessageRoundTrip(CharacterStats s) =>
        CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(true, "", s)).Stats!.Value;
}
