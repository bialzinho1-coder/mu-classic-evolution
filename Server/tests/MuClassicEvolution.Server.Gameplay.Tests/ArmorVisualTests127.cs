using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #127: o Dark Knight novo tem corpo sem armadura e cinco peças independentes.</summary>
public class ArmorVisualTests127
{
    private const int Body = ArmorSetRules.NoTier;

    [Fact]
    public void NothingEquipped_ShowsTheBody()
    {
        Assert.Equal(Body, ArmorSetRules.ShownTier(ArmorSetRules.NoTier, [1], hasBody: true));
        Assert.Equal(Body, ArmorSetRules.ShownTier(ArmorSetRules.NoTier, [0, 1, 2], hasBody: true));
    }

    [Fact]
    public void EquippedPiece_ShowsItsOwnTier()
    {
        Assert.Equal(1, ArmorSetRules.ShownTier(1, [1], hasBody: true));
        Assert.Equal(2, ArmorSetRules.ShownTier(2, [0, 1, 2], hasBody: true));
    }

    [Fact]
    public void TierTheModelLacks_FallsToTheNearestBelow_OrTheBody()
    {
        Assert.Equal(1, ArmorSetRules.ShownTier(2, [1], hasBody: true));     // Escamas ainda sem modelo: aparece o Bronze
        Assert.Equal(Body, ArmorSetRules.ShownTier(0, [1], hasBody: true));  // Couro ainda sem modelo: aparece o corpo
        Assert.Equal(0, ArmorSetRules.ShownTier(1, [0, 2], hasBody: true));
    }

    [Fact]
    public void OldModelWithoutBody_KeepsShowingTheStarterSet()
    {
        Assert.Equal(0, ArmorSetRules.ShownTier(ArmorSetRules.NoTier, [0, 1, 2], hasBody: false)); // nada equipado ou elmo oculto
        Assert.Equal(2, ArmorSetRules.ShownTier(2, [0, 1, 2], hasBody: false));
        Assert.Equal(0, ArmorSetRules.ShownTier(1, [0, 2], hasBody: false));  // o MG não tem elmo de tier 1
        Assert.Equal(Body, ArmorSetRules.ShownTier(1, [], hasBody: false));   // parte que o modelo não tem
    }

    [Fact]
    public void EachSlot_IsIndependent()
    {
        // Elmo de Bronze, sem armadura, calça de Couro (sem modelo): cada parte decide sozinha.
        int[] model = [1];
        Assert.Equal(1, ArmorSetRules.ShownTier(ArmorSetRules.VisualTier(ArmorSetRules.ItemId(CharacterClass.DarkKnight, 1, EquipmentSlot.Helm), CharacterClass.DarkKnight), model, true));
        Assert.Equal(Body, ArmorSetRules.ShownTier(ArmorSetRules.NoTier, model, true));
        Assert.Equal(Body, ArmorSetRules.ShownTier(ArmorSetRules.VisualTier(ArmorSetRules.ItemId(CharacterClass.DarkKnight, 0, EquipmentSlot.Pants), CharacterClass.DarkKnight), model, true));
    }
}
