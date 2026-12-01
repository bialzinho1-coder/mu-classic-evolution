namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Garante que os catálogos de dados (classes, habilidades, efeitos, armas) continuam coerentes
/// entre si — o tipo de erro que antes só era pego testando ao vivo (ex.: Lemuria faltando em
/// <see cref="ClassBaseStatsTable"/>, achado na decisão #40).
/// </summary>
public class CatalogIntegrityTests
{
    public static TheoryData<CharacterClass> AllClasses()
    {
        var data = new TheoryData<CharacterClass>();
        foreach (var cls in Enum.GetValues<CharacterClass>())
            data.Add(cls);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllClasses))]
    public void EveryClass_HasBaseStats(CharacterClass cls) =>
        Assert.True(ClassBaseStatsTable.Values.ContainsKey(cls), $"{cls} sem atributos base");

    [Fact]
    public void OnlyDarkLord_HasCommand()
    {
        foreach (var (cls, stats) in ClassBaseStatsTable.Values)
            Assert.Equal(cls == CharacterClass.DarkLord, stats.Command > 0);
    }

    [Theory]
    [InlineData(CharacterClass.GrowLancer)]
    [InlineData(CharacterClass.RuneMage)]
    [InlineData(CharacterClass.Slayer)]
    [InlineData(CharacterClass.GunCrusher)]
    [InlineData(CharacterClass.WhiteWizard)]
    [InlineData(CharacterClass.IllusionKnight)]
    [InlineData(CharacterClass.Alchemist)]
    [InlineData(CharacterClass.Lemuria)]
    public void ModernClasses_ShareThe2077PointPoolAtLevel400(CharacterClass cls)
    {
        // Decisão #34/#35: as 8 classes modernas somam o mesmo total de atributos no nível 400.
        var s = ClassBaseStatsTable.Values[cls];
        var total = s.Strength + s.Agility + s.Vitality + s.Energy + s.Command + 399 * s.PointsPerLevel;
        Assert.Equal(2_077, total);
    }

    [Fact]
    public void SkillCatalog_KeysMatchIds() =>
        Assert.All(SkillCatalog.Templates, kv => Assert.Equal(kv.Key, kv.Value.SkillId));

    [Theory]
    [MemberData(nameof(AllClasses))]
    public void EveryClass_HasExactlyOneSkillPerTier(CharacterClass cls)
    {
        // Decisão #84: o mago e a elfa usam a lista do original, não os 6 tiers.
        if (cls is CharacterClass.DarkWizard or CharacterClass.FairyElf or CharacterClass.DarkKnight or CharacterClass.MagicGladiator) return; // #85: DK e MG também
        var tiers = SkillCatalog.Templates.Values.Where(s => s.Class == cls).Select(s => s.Type).OrderBy(t => t).ToList();
        Assert.Equal(Enum.GetValues<SkillType>().OrderBy(t => t), tiers);
    }

    [Fact]
    public void OnlyAdvancedAndSignature_CostAbilityGauge()
    {
        foreach (var s in SkillCatalog.Templates.Values)
        {
            var shouldCostAg = s.Type is SkillType.Advanced or SkillType.Signature;
            Assert.Equal(shouldCostAg, s.AgCostFraction > 0);
        }
    }

    [Fact]
    public void BuffEffects_PointToBuffSkills()
    {
        foreach (var skillId in BuffEffectCatalog.Definitions.Keys)
        {
            Assert.True(SkillCatalog.Templates.TryGetValue(skillId, out var skill), $"Buff {skillId} sem habilidade");
            Assert.Equal(SkillType.Buff, skill.Type);
        }
    }

    [Fact]
    public void EveryBuffSkill_HasAnEffect()
    {
        // Decisão #86: "Invocar" não é efeito com duração — chama a invocação (SummonRules).
        foreach (var skill in SkillCatalog.Templates.Values.Where(s => s.Type == SkillType.Buff && s.SkillId != SummonRules.SummonSkill))
            Assert.True(BuffEffectCatalog.Definitions.ContainsKey(skill.SkillId), $"{skill.Name} ({skill.SkillId}) sem efeito definido");
    }

    [Fact]
    public void ControlEffects_PointToMobilitySkills()
    {
        foreach (var (skillId, effect) in ControlEffectCatalog.Definitions)
        {
            Assert.True(SkillCatalog.Templates.TryGetValue(skillId, out var skill), $"Controle {skillId} sem habilidade");
            Assert.Equal(SkillType.Mobility, skill.Type);
            if (effect.Type == ControlType.Stun)
                Assert.Equal(0, effect.Magnitude);
        }
    }

    [Fact]
    public void ItemCatalog_KeysMatchIdsAndDamageRangesAreValid()
    {
        foreach (var (id, item) in ItemCatalog.Templates)
        {
            Assert.Equal(id, item.TemplateId);
            Assert.True(item.MinDamage <= item.MaxDamage, $"{item.Name}: dano mínimo maior que o máximo");
        }
    }

    [Fact]
    public void ClassWeapons_FollowTheApprovedFourTierCurve()
    {
        // Decisões #41/#52: mesma curva de dano/nível/requisito para as 16 classes (IDs N01-N04).
        var curve = new Dictionary<int, (int Min, int Max, int Level, int Req)>
        {
            [1] = (8, 18, 20, 24),
            [2] = (35, 65, 120, 187),
            [3] = (70, 110, 220, 422),
            [4] = (130, 170, 380, 912),
        };

        var classWeapons = ItemCatalog.Templates.Values
            .Where(i => i.Slot == EquipmentSlot.WeaponRight && i.TemplateId >= 100)
            .ToList();

        Assert.Equal(16 * 4, classWeapons.Count);

        foreach (var group in classWeapons.GroupBy(i => i.TemplateId / 100))
        {
            Assert.Equal(new[] { 1, 2, 3, 4 }, group.Select(i => i.TemplateId % 100).OrderBy(t => t));
            foreach (var weapon in group)
            {
                var expected = curve[weapon.TemplateId % 100];
                Assert.Equal(expected, (weapon.MinDamage, weapon.MaxDamage, weapon.LevelRequirement, weapon.RequiredAttributeAmount));
            }
        }
    }
}
