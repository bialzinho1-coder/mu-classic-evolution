using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #110: frutas de atributo, senha do baú e pilhas no baú.</summary>
public sealed class FruitVaultTradeTests110
{
    [Fact]
    public void FruitMix_IsCreationPlusChaos_At90Percent_ForThreeMillion()
    {
        var plan = ChaosMixRules.Evaluate([new MixInput(FruitRules.Creation), new MixInput(ChaosMixRules.Chaos)]);
        Assert.True(plan.Valid);
        Assert.Equal(ChaosRecipe.Fruit, plan.Recipe);
        Assert.Equal(90, plan.ChancePercent);
        Assert.Equal(3_000_000, plan.Zen);
        Assert.False(ChaosMixRules.Evaluate([new MixInput(FruitRules.Creation)]).Valid);
        Assert.False(ChaosMixRules.Evaluate([new MixInput(FruitRules.Creation), new MixInput(ChaosMixRules.Chaos), new MixInput(JewelRules.Bless)]).Valid);
        Assert.Contains(ChaosMixRules.ResultTemplate(ChaosRecipe.Fruit, new Random(3)), FruitRules.All);
        // A joia e as frutas não caem no drop comum (a Criação cai como joia; as frutas só da máquina).
        Assert.True(ItemCatalog.IsSpecialOrCrafted(FruitRules.Creation));
        Assert.True(FruitRules.All.All(ItemCatalog.IsSpecialOrCrafted));
        Assert.Contains(ItemCatalog.SpecialDrops, d => d.TemplateId == FruitRules.Creation);
        // As frutas não empilham (como no original) e são "usáveis".
        Assert.True(FruitRules.All.All(f => !ConsumableCatalog.IsStackable(f) && ConsumableCatalog.Definitions[f].Effect == ConsumableEffect.StatFruit));
    }

    [Fact]
    public void Fruit_Rules_FollowTheOriginal()
    {
        Assert.Equal(127, FruitRules.MaxPoints(CharacterClass.DarkKnight, 400));
        Assert.Equal(115, FruitRules.MaxPoints(CharacterClass.DarkLord, 400));
        Assert.Equal(1.0, FruitRules.SuccessChance(10, 127));
        Assert.Equal(0.9, FruitRules.SuccessChance(15, 127));
        Assert.Equal(0.5, FruitRules.SuccessChance(120, 127));
        Assert.Equal(1, FruitRules.RollPoints(0.5));
        Assert.Equal(2, FruitRules.RollPoints(0.8));
        Assert.Equal(3, FruitRules.RollPoints(0.97));

        Assert.NotNull(FruitRules.Problem(CharacterClass.DarkKnight, 9, 0, FruitRules.Strength, false)); // nível 10
        Assert.NotNull(FruitRules.Problem(CharacterClass.DarkKnight, 50, 0, FruitRules.Command, false)); // só DL
        Assert.NotNull(FruitRules.Problem(CharacterClass.DarkKnight, 50, 0, FruitRules.Strength, true)); // nada equipado
        Assert.NotNull(FruitRules.Problem(CharacterClass.DarkKnight, 50, FruitRules.MaxPoints(CharacterClass.DarkKnight, 50), FruitRules.Strength, false));
        Assert.Null(FruitRules.Problem(CharacterClass.DarkLord, 50, 0, FruitRules.Command, false));
    }

    [Fact]
    public void Eating_AddsToTheStat_UpToTheCap_AndCanFail()
    {
        var dk = new Character { Name = "Fruta", Class = CharacterClass.DarkKnight, Level = 40, Strength = 28 };
        var max = FruitRules.MaxPoints(dk.Class, dk.Level); // 13
        Assert.Equal(3, FruitRules.Eat(dk, FruitRules.Strength, new FixedRandom(0.97))); // acertou (100% até 10) e deu +3
        Assert.Equal(31, dk.Strength);
        Assert.Equal(3, dk.UsedFruitPoints);
        dk.UsedFruitPoints = 12;
        Assert.Equal(1, FruitRules.Eat(dk, FruitRules.Strength, new FixedRandom(0.5))); // 80% de chance; só falta 1 pro teto
        Assert.Equal(max, dk.UsedFruitPoints);
        dk.UsedFruitPoints = 11; // 90% de chance: sorteio de 0,95 falha
        Assert.Equal(0, FruitRules.Eat(dk, FruitRules.Vitality, new FixedRandom(0.95)));
        Assert.Equal(11, dk.UsedFruitPoints);
    }

    [Fact]
    public void VaultPin_IsFourDigits_AndUnlockLastsUntilLockOrRelog()
    {
        Assert.Null(VaultRules.PinProblem("1234"));
        Assert.NotNull(VaultRules.PinProblem("123"));
        Assert.NotNull(VaultRules.PinProblem("12a4"));
        var locks = new VaultLockRegistry();
        var account = Guid.NewGuid();
        Assert.False(locks.IsUnlocked(account));
        locks.Unlock(account);
        Assert.True(locks.IsUnlocked(account));
        locks.Lock(account); // entrar no jogo de novo tranca
        Assert.False(locks.IsUnlocked(account));
    }
}
