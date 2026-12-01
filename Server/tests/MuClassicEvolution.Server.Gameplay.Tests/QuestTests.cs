using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #87 (Era 8e): missões de classe do original (Sebina e Marlon), 2ª classe, Status de Herói e o Combo.</summary>
public class QuestTests
{
    [Fact]
    public void Quests_FollowTheOriginalOrder_NpcLevelAndZen()
    {
        const int dk = 0;
        Assert.Equal("Pergaminho do Imperador", QuestRules.Next(CharacterClass.DarkKnight, dk)!.Value.Name);
        Assert.Contains("nível 150", QuestRules.AcceptProblem(CharacterClass.DarkKnight, 149, 9_999_999, dk, QuestRules.SebinaNpcId));
        Assert.Contains("1.000.000", QuestRules.AcceptProblem(CharacterClass.DarkKnight, 150, 999_999, dk, QuestRules.SebinaNpcId)!.Replace(",", "."));
        Assert.Contains("Sebina", QuestRules.AcceptProblem(CharacterClass.DarkKnight, 150, 9_999_999, dk, QuestRules.MarlonNpcId));
        Assert.Null(QuestRules.AcceptProblem(CharacterClass.DarkKnight, 150, 9_999_999, dk, QuestRules.SebinaNpcId));
        Assert.Contains("já está", QuestRules.AcceptProblem(CharacterClass.DarkKnight, 150, 9_999_999, 1, QuestRules.SebinaNpcId));

        // Depois das duas da Sebina, as do Marlon (nível 220); o Combo é só do cavaleiro.
        Assert.Equal(QuestRules.MarlonNpcId, QuestRules.Next(CharacterClass.FairyElf, 4)!.Value.NpcId);
        Assert.Null(QuestRules.Next(CharacterClass.FairyElf, 6));
        Assert.Equal("Segredo da Pedra Escura", QuestRules.Next(CharacterClass.DarkKnight, 6)!.Value.Name);
        Assert.Contains("classe", QuestRules.AcceptProblem(CharacterClass.MagicGladiator, 300, 9_999_999, 0, QuestRules.SebinaNpcId)); // MG/DL não têm
    }

    [Fact]
    public void EachClass_BringsItsOwnItem_ForTheSecondClass()
    {
        var treasures = QuestRules.Quests[1];
        Assert.Equal(QuestRules.BrokenSword, QuestRules.ItemFor(treasures, CharacterClass.DarkKnight));
        Assert.Equal(QuestRules.SoulShardOfWizard, QuestRules.ItemFor(treasures, CharacterClass.DarkWizard));
        Assert.Equal(QuestRules.TearOfElf, QuestRules.ItemFor(treasures, CharacterClass.FairyElf));
        Assert.Equal(QuestRules.ScrollOfEmperor, QuestRules.ItemFor(QuestRules.Quests[0], CharacterClass.FairyElf));
        Assert.Null(QuestRules.EvolvedName(CharacterClass.DarkKnight, 3));
        Assert.Equal("Blade Knight", QuestRules.EvolvedName(CharacterClass.DarkKnight, 4));
        Assert.Equal("Muse Elf", QuestRules.EvolvedName(CharacterClass.FairyElf, 4));
        Assert.Contains(QuestRules.BrokenSword, ShopCatalog.Npcs[QuestRules.SebinaNpcId].Stock); // à venda pra teste
        Assert.Equal(3, ShopCatalog.Npcs[QuestRules.SebinaNpcId].MapId);                        // Devias
    }

    [Fact]
    public void QuestItems_DropOnlyForWhoIsOnTheQuest_InTheOriginalLevelRange()
    {
        Assert.Null(QuestRules.RollQuestDrop(CharacterClass.DarkKnight, 0, 50, new FixedRandom(0)));               // não aceitou
        Assert.Null(QuestRules.RollQuestDrop(CharacterClass.DarkKnight, 1, 30, new FixedRandom(0)));               // monstro fraco demais
        Assert.Equal(QuestRules.ScrollOfEmperor, QuestRules.RollQuestDrop(CharacterClass.DarkKnight, 1, 50, new FixedRandom(0)));
        Assert.Null(QuestRules.RollQuestDrop(CharacterClass.DarkKnight, 1, 50, new FixedRandom(0.002)));          // 0,1%
        Assert.Equal(QuestRules.TearOfElf, QuestRules.RollQuestDrop(CharacterClass.FairyElf, 3, 70, new FixedRandom(0)));
    }

    [Fact]
    public void HeroStatus_GivesOneMorePointPerLevel_After220()
    {
        var hero = new Character { Name = "H", Class = CharacterClass.DarkKnight, Level = 219, QuestState = 6 };
        LevelProgression.ApplyExperience(hero, CombatFormulas.ExpNeeded(219) + CombatFormulas.ExpNeeded(220));
        Assert.Equal(221, hero.Level);
        Assert.Equal(5 + 6, hero.FreePoints); // nível 220: 5; nível 221: 5 + 1

        var plain = new Character { Name = "P", Class = CharacterClass.DarkKnight, Level = 300, QuestState = 4 };
        LevelProgression.ApplyExperience(plain, CombatFormulas.ExpNeeded(300));
        Assert.Equal(5, plain.FreePoints);
    }

    [Fact]
    public void Combo_IsAWeaponStrike_ThenTwoDifferentOrbStrikes_In3Seconds()
    {
        var t = DateTimeOffset.UnixEpoch;
        var state = new QuestRules.ComboState();
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.Slash, t));
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.TwistingSlash, t.AddSeconds(1)));
        Assert.True(QuestRules.RegisterCombo(state, ClassicSkills.DeathStab, t.AddSeconds(2)));

        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.Slash, t.AddSeconds(5)));
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.TwistingSlash, t.AddSeconds(6)));
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.TwistingSlash, t.AddSeconds(7)));  // repetiu: recomeça

        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.Cyclone, t.AddSeconds(10)));
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.RagefulBlow, t.AddSeconds(11)));
        Assert.False(QuestRules.RegisterCombo(state, ClassicSkills.DeathStab, t.AddSeconds(14)));     // passou de 3 s

        Assert.True(QuestRules.HasCombo(CharacterClass.DarkKnight, 8));
        Assert.False(QuestRules.HasCombo(CharacterClass.DarkKnight, 6));
        Assert.Equal((int)((950 * 1.5 + 200 + 300) * ClassFormulas.DamageScale), QuestRules.ComboDamage(950, 200, 300));

        var now = t;
        var registry = new ComboRegistry(() => now);
        var id = Guid.NewGuid();
        Assert.False(registry.Register(id, ClassicSkills.Uppercut));
        now = t.AddSeconds(1);
        Assert.False(registry.Register(id, ClassicSkills.RagefulBlow));
        now = t.AddSeconds(2);
        Assert.True(registry.Register(id, ClassicSkills.TwistingSlash));
    }

    [Fact]
    public void InfinityArrow_KeepsTheArrows()
    {
        var bow = new Item { Id = Guid.NewGuid(), TemplateId = 8, EquippedSlot = EquipmentSlot.WeaponRight };
        var arrows = new Item { Id = Guid.NewGuid(), TemplateId = ArcheryRules.Arrows, EquippedSlot = EquipmentSlot.WeaponLeft, Quantity = 5 };
        var items = new List<Item> { bow, arrows };
        Assert.Null(InventoryRules.ShootArrow(items, consume: false).Problem);
        Assert.Equal(5, arrows.Quantity);
        InventoryRules.ShootArrow(items);
        Assert.Equal(4, arrows.Quantity);
        Assert.Equal(BuffEffectType.InfiniteArrows, BuffEffectCatalog.Definitions[QuestRules.InfinityArrow].EffectType);
    }

    [Fact]
    public void Messages_CarryTheQuestState()
    {
        Assert.Equal((QuestRules.MarlonNpcId, QuestRequestMessage.Complete),
            QuestRequestMessage.Read(QuestRequestMessage.Write(QuestRules.MarlonNpcId, QuestRequestMessage.Complete)));
        var stats = new CharacterStats(220, 0, 0, 1, 1, 1, 1, 0, 0, LearnedSkills: "906", QuestState: 5);
        var (_, _, read) = CharacterStatsResponseMessage.Read(CharacterStatsResponseMessage.Write(true, "ok", stats));
        Assert.Equal(5, read!.Value.QuestState);
    }
}
