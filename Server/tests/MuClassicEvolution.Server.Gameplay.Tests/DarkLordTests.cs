using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #82: o Dark Lord como no original — corvo, cavalo, Treinador, habilidades, Comando e guilda.</summary>
public class DarkLordTests
{
    private static Character Lord(int level = 300, int command = 400, long zen = 10_000_000) =>
        new() { Id = Guid.NewGuid(), Name = "Lord", Class = CharacterClass.DarkLord, Level = level, Strength = 300, Agility = 100, Vitality = 100, Energy = 100, Command = command, Zen = zen };

    private static Item Bag(int templateId, int x, int y) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y, Quantity = 1 };

    [Fact]
    public void Raven_NeedsCommandForItsLevel_AndGetsStrongerWithCommand()
    {
        Assert.Equal(195, PetRules.RavenCommandRequired(1));
        Assert.Equal(885, PetRules.RavenCommandRequired(70));
        Assert.NotNull(PetRules.RavenProblem(CharacterClass.DarkKnight, 999, 1, 255));   // só o DL
        Assert.Contains("195", PetRules.RavenProblem(CharacterClass.DarkLord, 194, 1, 255));
        Assert.Contains("Treinador", PetRules.RavenProblem(CharacterClass.DarkLord, 999, 1, 0)); // sem vida
        Assert.Null(PetRules.RavenProblem(CharacterClass.DarkLord, 195, 1, 255));

        var weak = PetRules.RavenDamage(1, 200);
        var strong = PetRules.RavenDamage(1, 800);
        Assert.True(strong.Min > weak.Min && strong.Max > weak.Max);
        Assert.True(PetRules.RavenAttackIntervalMs(800) < PetRules.RavenAttackIntervalMs(200));
        Assert.True(PetRules.RavenExcellentChance(10, 800) > PetRules.RavenExcellentChance(1, 200));
    }

    [Fact]
    public void Pets_LevelUp_RavenStopsWhereCommandEnds_AndLoseExperienceWhenLifeEnds()
    {
        // Comando 205 dá até o nível 2 (215 pro nível 3): a experiência para no limite do nível 2.
        var (level, exp, up) = PetRules.GainExperience(PetRules.Raven, 1, 0, 1_000_000, 205);
        Assert.True(up);
        Assert.Equal(2, level);
        Assert.Equal(PetRules.ExpNeeded(2), exp);

        var horse = PetRules.GainExperience(PetRules.Horse, 1, 0, PetRules.ExpNeeded(1) + PetRules.ExpNeeded(2), 0); // cavalo não depende do Comando
        Assert.Equal(3, horse.Level);

        var (life, xp, died) = PetRules.Wear(1, 5, 30_000);
        Assert.Equal((0, 30_000 - PetRules.ExpNeeded(5) / 10, true), (life, xp, died));
        Assert.Equal(99, PetRules.Wear(100, 5, 0).Life);
    }

    [Fact]
    public void Trainer_CraftsFromTheSpirit_KeepsItOnFailure_AndHeals()
    {
        var lord = Lord();
        List<Item> Kit() =>
        [
            Bag(PetRules.SpiritRaven, 0, 0),
            Bag(JewelRules.Bless, 1, 0), Bag(JewelRules.Bless, 2, 0), Bag(JewelRules.Soul, 3, 0), Bag(JewelRules.Soul, 4, 0), Bag(ChaosMixRules.Chaos, 5, 0),
        ];

        var items = Kit();
        var ok = InventoryRules.CraftPet(lord, items, PetRules.RavenRecipe, new FixedRandom(0.1));
        Assert.True(ok.Success);
        Assert.Equal(PetRules.Raven, ok.Created!.TemplateId);
        Assert.Equal((1, PetRules.MaxLife, 0, 0), (ok.Created.PetLevel, ok.Created.PetLife, ok.Created.GridX!.Value, ok.Created.GridY!.Value));
        Assert.Single(items); // só o corvo sobrou
        Assert.Equal(9_000_000, lord.Zen);

        var lord2 = Lord();
        var items2 = Kit();
        var fail = InventoryRules.CraftPet(lord2, items2, PetRules.RavenRecipe, new FixedRandom(0.9));
        Assert.Null(fail.Created);
        Assert.Contains(items2, i => i.TemplateId == PetRules.SpiritRaven); // espírito fica
        Assert.Single(items2);

        var noJewels = InventoryRules.CraftPet(Lord(), [Bag(PetRules.SpiritHorse, 0, 0)], PetRules.HorseRecipe, new FixedRandom(0.1));
        Assert.False(noJewels.Success);

        var hurt = new Item { Id = Guid.NewGuid(), TemplateId = PetRules.Raven, PetLevel = 3, PetLife = 200, EquippedSlot = EquipmentSlot.WeaponLeft };
        var healer = Lord(zen: 1_000_000);
        var (healed, _) = InventoryRules.HealPets(healer, [hurt]);
        Assert.True(healed);
        Assert.Equal(PetRules.MaxLife, hurt.PetLife);
        Assert.Equal(1_000_000 - PetRules.HealCost(3, 200), healer.Zen);
    }

    [Fact]
    public void Pets_AreDarkLordOnly_HorseNeedsLevel220_RavenNeedsCommand()
    {
        var raven = ItemCatalog.Templates[PetRules.Raven];
        var horse = ItemCatalog.Templates[PetRules.Horse];
        Assert.Equal((EquipmentSlot.WeaponLeft, CharacterClass.DarkLord), (raven.Slot, raven.RequiredClass));
        Assert.Equal((EquipmentSlot.Pet, CharacterClass.DarkLord, 220), (horse.Slot, horse.RequiredClass, horse.LevelRequirement));

        var knight = new Character { Name = "K", Class = CharacterClass.DarkKnight, Level = 300, Strength = 300 };
        Assert.NotNull(InventoryRules.RequirementError(knight, horse));
        Assert.NotNull(InventoryRules.RequirementError(Lord(level: 219), horse));

        var weakLord = Lord(command: 100);
        var ravenItem = Bag(PetRules.Raven, 0, 0);
        ravenItem.PetLevel = 1;
        var (equipped, message) = InventoryRules.Equip(weakLord, [ravenItem], ravenItem.Id, EquipmentSlot.WeaponLeft);
        Assert.False(equipped);
        Assert.Contains("195", message);
        Assert.True(InventoryRules.Equip(Lord(command: 195), [ravenItem], ravenItem.Id, EquipmentSlot.WeaponLeft).Success);
    }

    [Fact]
    public void Skills_AreTheOriginalOnes_LearnedWithScrolls_EarthquakeComesWithTheHorse()
    {
        Assert.Equal("Força", SkillCatalog.Templates[DarkLordSkills.Force].Name);
        Assert.Equal("Explosão de Fogo", SkillCatalog.Templates[DarkLordSkills.FireBurst].Name);
        Assert.Equal("Convocar", SkillCatalog.Templates[DarkLordSkills.Summon].Name);
        Assert.Equal("Terremoto", SkillCatalog.Templates[DarkLordSkills.Earthquake].Name);
        Assert.Equal(new[] { 1301 }, SkillLearningRules.StarterSkills(CharacterClass.DarkLord));
        Assert.True(SkillLearningRules.Knows(CharacterClass.DarkLord, [], DarkLordSkills.Earthquake));
        Assert.False(SkillLearningRules.Knows(CharacterClass.DarkLord, [], DarkLordSkills.FireBurst));
        Assert.Equal(DarkLordSkills.FireBurst, SkillLearningRules.SkillTaughtBy(81));
        Assert.Equal(DarkLordSkills.ElectricSpike, SkillLearningRules.SkillTaughtBy(84));
        Assert.Equal(84, SkillLearningRules.ItemTeaching(DarkLordSkills.ElectricSpike));
        Assert.Null(SkillLearningRules.ItemTeaching(DarkLordSkills.Earthquake));
        Assert.True(DarkLordSkills.IsArea(DarkLordSkills.Earthquake, SkillType.Advanced));
        Assert.Contains(83, ShopCatalog.Npcs[PetRules.TrainerNpcId].Stock);
        Assert.Equal(BuffEffectType.CriticalDamagePercent, BuffEffectCatalog.Definitions[DarkLordSkills.CriticalDamage].EffectType);
    }

    [Fact]
    public void Command_StrengthensPartyBuffs_AndTheGuild()
    {
        Assert.True(DarkLordSkills.CriticalDamageBonus(800, 100) > DarkLordSkills.CriticalDamageBonus(100, 100));
        Assert.Equal(0.60, DarkLordSkills.CriticalDamageBonus(5000, 5000));
        Assert.True(DarkLordSkills.CriticalDamageSeconds(500) > DarkLordSkills.CriticalDamageSeconds(0));
        Assert.Equal(1.30, DarkLordSkills.ElectricSpikeMultiplier(2, 0), 3);
        Assert.Equal(200, CombatFormulas.ApplyCriticalBonus(100, true, 1.0));
        Assert.Equal(100, CombatFormulas.ApplyCriticalBonus(100, false, 1.0));

        Assert.Equal(30, GuildRules.MaxMembers(300, CharacterClass.DarkKnight, 0));
        Assert.Equal(60, GuildRules.MaxMembers(300, CharacterClass.DarkLord, 300));
        Assert.Equal(GuildRules.MaxMembersCap, GuildRules.MaxMembers(400, CharacterClass.DarkLord, 2000));
        Assert.Equal(GuildRules.MinMembers, GuildRules.MaxMembers(50, CharacterClass.DarkWizard, 0));
    }

    [Fact]
    public void Messages_CarryPetData_AndTheSummonTeleport()
    {
        var pet = new InventoryItemInfo(Guid.NewGuid(), PetRules.Raven, "Corvo Sombrio", 0, false, 8, PetLevel: 7, PetExperience: 1234, PetLife: 200);
        var plain = new InventoryItemInfo(Guid.NewGuid(), 1, "Espada", 0, false, 7);
        var (_, _, inventory) = GetInventoryResponseMessage.Read(GetInventoryResponseMessage.Write(true, "ok", new InventorySnapshot(5, [plain, pet])));
        Assert.Equal((7, 1234L, 200), (inventory.Items[1].PetLevel, inventory.Items[1].PetExperience, inventory.Items[1].PetLife));
        Assert.Equal(0, inventory.Items[0].PetLevel);

        var snapshot = new MonstersSnapshot([], [], null, Teleport: new RespawnInfo(2, 300, 400));
        var (_, _, read, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "ok", snapshot, 10, 10));
        Assert.Equal(new RespawnInfo(2, 300, 400), read.Teleport);
    }
}
