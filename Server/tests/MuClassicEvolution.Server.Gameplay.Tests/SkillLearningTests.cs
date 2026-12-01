using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #79 (Era 7b): pergaminhos do mago, orbes da elfa, a maga Pasi e as flechas nas habilidades.</summary>
public class SkillLearningTests
{
    [Fact]
    public void ScrollsAndOrbs_TeachTheirSkill_AndDoNotStack()
    {
        for (var i = 0; i < 6; i++)
        {
            Assert.Equal(1001 + i, SkillLearningRules.SkillTaughtBy(SkillLearningRules.FirstScroll + i));
            Assert.Equal(1101 + i, SkillLearningRules.SkillTaughtBy(SkillLearningRules.FirstOrb + i));
            Assert.Equal(SkillLearningRules.FirstScroll + i, SkillLearningRules.ItemTeaching(1001 + i));
            var scroll = ItemCatalog.Templates[SkillLearningRules.FirstScroll + i];
            Assert.Equal(EquipmentSlot.Consumable, scroll.Slot);
            Assert.Equal(CharacterClass.DarkWizard, scroll.RequiredClass);
            Assert.Equal(CharacterClass.FairyElf, ItemCatalog.Templates[SkillLearningRules.FirstOrb + i].RequiredClass);
            Assert.False(ConsumableCatalog.IsStackable(scroll.TemplateId));
            Assert.Equal(1, ConsumableCatalog.MaxStackOf(scroll.TemplateId));
        }
        Assert.Null(SkillLearningRules.SkillTaughtBy(35));    // pergaminho de retorno não ensina nada
        Assert.Null(SkillLearningRules.ItemTeaching(901));    // cavaleiro: por nível
        Assert.True(ConsumableCatalog.IsStackable(31));       // poções continuam empilhando
    }

    [Fact]
    public void OnlyWizardAndElf_LearnByItem_AndTheWizardStartsWithEnergyBall()
    {
        Assert.Equal(new[] { 1001 }, SkillLearningRules.StarterSkills(CharacterClass.DarkWizard));
        Assert.Empty(SkillLearningRules.StarterSkills(CharacterClass.FairyElf));
        Assert.True(SkillLearningRules.Knows(CharacterClass.DarkKnight, [], 901));     // cavaleiro não precisa
        Assert.False(SkillLearningRules.Knows(CharacterClass.FairyElf, [], 1101));
        Assert.True(SkillLearningRules.Knows(CharacterClass.FairyElf, [1101], 1101));
    }

    [Fact]
    public void Learning_ChecksClassLevelAttributeAndRepeats()
    {
        string? Problem(CharacterClass c, int level, int str, int ene, int[] learned, int skill) =>
            SkillLearningRules.LearnProblem(c, level, str, 20, 20, ene, learned, skill);

        Assert.Null(Problem(CharacterClass.FairyElf, 1, 22, 5, [], 1101));
        Assert.Contains("já sabe", Problem(CharacterClass.DarkWizard, 1, 18, 30, [1001], 1001));
        Assert.Contains("Fairy Elf", Problem(CharacterClass.DarkWizard, 80, 18, 300, [1001], 1101));
        Assert.Contains("nível 60", Problem(CharacterClass.DarkWizard, 59, 18, 300, [1001], 1002));
        Assert.Contains("Energia", Problem(CharacterClass.DarkWizard, 60, 18, 59, [1001], 1002));
        Assert.Null(Problem(CharacterClass.DarkWizard, 60, 18, 60, [1001], 1002));
    }

    [Fact]
    public void Pasi_SellsScrollsInLorencia_AndElfLalaSellsOrbs()
    {
        var pasi = ShopCatalog.Npcs.Values.Single(n => n.Name == "Pasi");
        Assert.Equal((1, NpcKind.Shop), (pasi.MapId, pasi.Kind));
        for (var i = 0; i < 6; i++) Assert.Contains(SkillLearningRules.FirstScroll + i, pasi.Stock);
        Assert.Contains(7, pasi.Stock); // cajado
        var lala = ShopCatalog.Npcs.Values.Single(n => n.Name == "Elf Lala");
        for (var i = 0; i < 6; i++) Assert.Contains(SkillLearningRules.FirstOrb + i, lala.Stock);

        Assert.Equal(3_000, ShopCatalog.PriceOf(SkillLearningRules.FirstScroll));      // Bola de Energia
        Assert.Equal(300_000, ShopCatalog.PriceOf(SkillLearningRules.FirstOrb + 5));   // Tempestade de Flechas
        Assert.True(ShopCatalog.PriceOf(SkillLearningRules.FirstOrb + 1) < ShopCatalog.PriceOf(SkillLearningRules.FirstOrb + 4));
    }

    [Fact]
    public void Stats_CarryTheLearnedSkills()
    {
        var stats = new CharacterStats(5, 10, 100, 18, 18, 15, 30, 0, 0, 100, 100, 50, 50, 0, 10, LearnedSkills: "1001,1002");
        var (_, _, read) = CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(true, "OK", stats));
        Assert.Equal("1001,1002", read!.Value.LearnedSkills);
        Assert.Equal(new List<int> { 1001, 1002 }, SkillLearningRules.Parse(read.Value.LearnedSkills));
        Assert.Empty(SkillLearningRules.Parse(""));
        Assert.Equal("1001,1102", SkillLearningRules.Format([1102, 1001]));
    }
}
