using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>O que uma opção de set Ancient faz.</summary>
public enum AncientEffect
{
    Strength, Agility, Vitality, Energy, Command,
    SkillDamage,      // dano das habilidades +N
    FinalDamage,      // dano +N em todo golpe
    MaxPhysical,      // dano físico máximo +N (aqui: metade disso no golpe)
    WizardryPercent,  // dano mágico ×(1 + N)
    Defense,          // defesa +N
    ShieldDefense,    // defesa +N% com escudo equipado
    MaxHp, MaxMp,     // HP/MP máximos +N
    CriticalChance, ExcellentChance, DoubleDamage, IgnoreDefense, // chances (fração)
    CriticalDamage, ExcellentDamage, // dano +N nos golpes críticos/Excelentes
    // Do original; valem desde a decisão #107 (AG máximo, recuperação de AG, taxa de ataque, arma de duas mãos).
    MaxAbility, AbilityRecovery, AttackRate, TwoHanded,
}

public readonly record struct AncientOption(AncientEffect Effect, double Value);

/// <summary>Um set Ancient: nome, sufixo no nome do item, as peças e as opções (na ordem em que vão ligando).</summary>
public sealed record AncientSet(int Id, string Name, int[] Items, AncientOption[] Options);

/// <summary>
/// Itens Ancient (decisão #93, Era 10e), como no original (referência: OpenMU, licença MIT): certas peças dos sets de
/// armadura (e alguns escudos) podem cair como Ancient de um set com nome próprio. Cada item Ancient dá +5 ou +10 de
/// Vitalidade, e o set liga opções conforme as peças <b>diferentes</b> equipadas: com 2 peças a 1ª opção, com 3 as duas
/// primeiras, e assim por diante; com o set completo, todas. Os anéis, colares e armas que o original tem em alguns
/// sets ainda não existem aqui, então o set completo é com as peças que temos. O item guarda o set em
/// <see cref="Item.Options"/> (bits 12–17 = número do set, bit 18 = +10). Arquivo compartilhado com o cliente.
/// </summary>
public static class AncientRules
{
    private const int SetShift = 12;
    private const int SetMask = 0x3F << SetShift;
    private const int HighBonusBit = 1 << 18;

    /// <summary>Drop (próprio): peça que pode ser Ancient cai assim em 0,5% das vezes (nunca junto com Excelente); +10 em 30%.</summary>
    public const double DropChance = 0.005;
    public const double HighBonusChance = 0.3;

    public static int SetOf(int options) => (options & SetMask) >> SetShift;
    public static bool IsAncient(int options) => SetOf(options) != 0;
    public static int Bonus(int options) => !IsAncient(options) ? 0 : (options & HighBonusBit) != 0 ? 10 : 5;
    public static int With(int options, int setId, bool high) => (options & ~SetMask & ~HighBonusBit) | (setId << SetShift) | (high ? HighBonusBit : 0);

    private static AncientOption O(AncientEffect e, double v) => new(e, v);
    private static int I(CharacterClass c, int tier, EquipmentSlot s) => ArmorSetRules.ItemId(c, tier, s);

    private const CharacterClass DK = CharacterClass.DarkKnight, DW = CharacterClass.DarkWizard, FE = CharacterClass.FairyElf,
        MG = CharacterClass.MagicGladiator, DL = CharacterClass.DarkLord;
    private const EquipmentSlot H = EquipmentSlot.Helm, A = EquipmentSlot.Armor, P = EquipmentSlot.Pants, G = EquipmentSlot.Gloves, B = EquipmentSlot.Boots;
    private const AncientEffect Str = AncientEffect.Strength, Agi = AncientEffect.Agility, Vit = AncientEffect.Vitality, Ene = AncientEffect.Energy,
        Cmd = AncientEffect.Command, Skill = AncientEffect.SkillDamage, Final = AncientEffect.FinalDamage, MaxPhys = AncientEffect.MaxPhysical,
        Wiz = AncientEffect.WizardryPercent, Def = AncientEffect.Defense, ShieldDef = AncientEffect.ShieldDefense, Hp = AncientEffect.MaxHp,
        Mp = AncientEffect.MaxMp, Crit = AncientEffect.CriticalChance, Exc = AncientEffect.ExcellentChance, Dbl = AncientEffect.DoubleDamage,
        Ign = AncientEffect.IgnoreDefense, CritDmg = AncientEffect.CriticalDamage, ExcDmg = AncientEffect.ExcellentDamage,
        Ag = AncientEffect.MaxAbility, AgRec = AncientEffect.AbilityRecovery, Rate = AncientEffect.AttackRate, TwoH = AncientEffect.TwoHanded;

    /// <summary>Os sets do original que têm peças aqui (os nomes próprios ficam como no original; Warrior, Anonymous, Mist e Apollo traduzidos).</summary>
    public static readonly AncientSet[] Sets =
    [
        // Dark Knight — couro, bronze e escamas.
        new(1, "do Guerreiro", [I(DK, 0, B), I(DK, 0, G), I(DK, 0, H), I(DK, 0, P), I(DK, 0, A)],
            [O(Str, 10), O(Skill, 10), O(Ag, 20), O(AgRec, 5), O(Def, 20), O(Agi, 10), O(Crit, 0.05), O(Exc, 0.05), O(Str, 25)]),
        new(2, "do Anônimo", [I(DK, 0, B), I(DK, 0, H), I(DK, 0, P), 3000], [O(Hp, 50), O(Agi, 50), O(ShieldDef, 0.25), O(Final, 30)]),
        new(3, "Hyperion", [I(DK, 1, B), I(DK, 1, P), I(DK, 1, A)], [O(Ene, 15), O(Agi, 15), O(Skill, 20), O(Mp, 30)]),
        new(4, "da Névoa", [I(DK, 1, G), I(DK, 1, P), I(DK, 1, H)], [O(Vit, 20), O(Skill, 30), O(Dbl, 0.10), O(Agi, 20)]),
        new(5, "Eplete", [I(DK, 2, P), I(DK, 2, A), I(DK, 2, H), 3009],
            [O(Skill, 15), O(Rate, 50), O(Wiz, 0.05), O(Hp, 50), O(Ag, 30), O(Crit, 0.10), O(Exc, 0.10)]),
        new(6, "Berserker", [I(DK, 2, P), I(DK, 2, A), I(DK, 2, H), I(DK, 2, G), I(DK, 2, B)],
            [O(MaxPhys, 10), O(MaxPhys, 20), O(MaxPhys, 30), O(MaxPhys, 40), O(Skill, 50), O(Str, 40)]),
        // Dark Wizard — pad, osso e esfinge.
        new(7, "de Apolo", [I(DW, 0, H), I(DW, 0, A), I(DW, 0, P), I(DW, 0, G)],
            [O(Ene, 10), O(Wiz, 0.05), O(Skill, 10), O(Mp, 30), O(Hp, 30), O(Ag, 20), O(Crit, 0.10), O(Exc, 0.10), O(Ene, 30)]),
        new(8, "Barnake", [I(DW, 0, H), I(DW, 0, P), I(DW, 0, B)], [O(Wiz, 0.10), O(Ene, 20), O(Skill, 30), O(Mp, 100)]),
        new(9, "Evis", [I(DW, 1, A), I(DW, 1, P), I(DW, 1, B)], [O(Skill, 15), O(Vit, 20), O(Wiz, 0.10), O(Dbl, 0.05), O(Rate, 50), O(AgRec, 5)]),
        new(10, "Sylion", [I(DW, 1, A), I(DW, 1, G), I(DW, 1, B), I(DW, 1, H)],
            [O(Dbl, 0.05), O(Crit, 0.05), O(Def, 20), O(Str, 50), O(Agi, 50), O(Vit, 50), O(Ene, 50)]),
        new(11, "Heras", [3006, I(DW, 2, P), I(DW, 2, A), I(DW, 2, H), I(DW, 2, G), I(DW, 2, B)],
            [O(Str, 15), O(Wiz, 0.10), O(ShieldDef, 0.05), O(Ene, 15), O(Rate, 50), O(Crit, 0.10), O(Exc, 0.10), O(Hp, 50), O(Mp, 50)]),
        new(12, "Minet", [I(DW, 2, P), I(DW, 2, A), I(DW, 2, B)], [O(Ene, 30), O(Def, 30), O(Mp, 100), O(Skill, 15)]),
        // Fairy Elf — vinha, seda e vento.
        new(13, "Ceto", [I(FE, 0, B), I(FE, 0, G), I(FE, 0, H), I(FE, 0, P)],
            [O(Agi, 10), O(Hp, 50), O(Def, 20), O(ShieldDef, 0.05), O(Ene, 10), O(Hp, 50), O(Str, 20)]),
        new(14, "Drake", [I(FE, 0, B), I(FE, 0, A), I(FE, 0, H), I(FE, 0, P)], [O(Agi, 20), O(Final, 25), O(Dbl, 0.20), O(Def, 40), O(Crit, 0.10)]),
        new(15, "Gaia", [I(FE, 1, A), I(FE, 1, G), I(FE, 1, H), I(FE, 1, P)],
            [O(Skill, 10), O(Mp, 25), O(Str, 10), O(Dbl, 0.05), O(Agi, 30), O(Exc, 0.10), O(ExcDmg, 10)]),
        new(16, "Fase", [I(FE, 1, G), I(FE, 1, P), I(FE, 1, B)], [O(Hp, 100), O(Mp, 100), O(Def, 100)]),
        new(17, "Odin", [I(FE, 2, A), I(FE, 2, G), I(FE, 2, H), I(FE, 2, P), I(FE, 2, B)],
            [O(Ene, 15), O(Hp, 50), O(Rate, 50), O(Agi, 30), O(Mp, 50), O(Ign, 0.05), O(Ag, 50)]),
        new(18, "Elvian", [I(FE, 2, P), I(FE, 2, B)], [O(Agi, 30), O(Ign, 0.05)]),
        // Magic Gladiator — Corvo da Tempestade.
        new(19, "Gaion", [I(MG, 1, B), I(MG, 1, P), I(MG, 1, A)],
            [O(Ign, 0.05), O(Dbl, 0.15), O(Skill, 15), O(Exc, 0.15), O(ExcDmg, 30), O(Wiz, 0.10), O(Str, 30)]),
        new(20, "Muren", [I(MG, 1, G), I(MG, 1, P), I(MG, 1, A)],
            [O(Skill, 10), O(Wiz, 0.10), O(Dbl, 0.10), O(Crit, 0.15), O(Exc, 0.15), O(Def, 25), O(TwoH, 0.20)]),
        // Dark Lord — Adamantina.
        new(21, "Agnis", [I(DL, 2, A), I(DL, 2, P), I(DL, 2, H)],
            [O(Dbl, 0.10), O(Def, 40), O(Skill, 20), O(Crit, 0.15), O(Exc, 0.15), O(CritDmg, 20), O(ExcDmg, 20)]),
        new(22, "Broy", [I(DL, 2, P), I(DL, 2, G), I(DL, 2, B)],
            [O(Final, 20), O(Skill, 20), O(Ene, 30), O(Crit, 0.15), O(Exc, 0.15), O(Ign, 0.05), O(Cmd, 30)]),
    ];

    public static readonly Dictionary<int, AncientSet> ById = Sets.ToDictionary(s => s.Id);

    /// <summary>Sets de que esse item pode ser (vazio = não pode ser Ancient).</summary>
    public static IEnumerable<AncientSet> SetsOf(int templateId) => Sets.Where(s => s.Items.Contains(templateId));

    public static bool CanBeAncient(int templateId) => Sets.Any(s => s.Items.Contains(templateId));

    /// <summary>Nome do item Ancient: "Elmo de Couro do Guerreiro".</summary>
    public static string Name(string itemName, int options) => ById.TryGetValue(SetOf(options), out var set) ? $"{itemName} {set.Name}" : itemName;

    /// <summary>Drop: talvez Ancient (só peça que pode ser, e nunca Excelente).</summary>
    public static int RollDrop(int templateId, bool excellent, int options, Random random)
    {
        if (excellent || random.NextDouble() >= DropChance) return options;
        var sets = SetsOf(templateId).ToArray();
        if (sets.Length == 0) return options;
        return With(options, sets[random.Next(0, sets.Length)].Id, random.NextDouble() < HighBonusChance);
    }

    /// <summary>Quantas peças diferentes de cada set estão equipadas (peça quebrada não conta).</summary>
    public static Dictionary<int, int> PiecesBySet(IEnumerable<GearPiece> equipped) => equipped
        .Where(p => !p.Broken && IsAncient(p.Options) && ById.TryGetValue(SetOf(p.Options), out var s) && s.Items.Contains(p.TemplateId))
        .GroupBy(p => SetOf(p.Options))
        .ToDictionary(g => g.Key, g => g.Select(p => p.TemplateId).Distinct().Count());

    /// <summary>Quantas opções do set estão ligadas com tantas peças: 2 peças → 1, 3 → 2…; set completo → todas.</summary>
    public static int ActiveOptions(AncientSet set, int pieces) =>
        pieces >= set.Items.Length ? set.Options.Length : Math.Clamp(pieces - 1, 0, set.Options.Length);

    /// <summary>Soma o que o set dá nos bônus do equipamento.</summary>
    public static GearBonuses Apply(GearBonuses g, AncientOption o) => o.Effect switch
    {
        AncientEffect.Strength => g with { Strength = g.Strength + (int)o.Value },
        AncientEffect.Agility => g with { Agility = g.Agility + (int)o.Value },
        AncientEffect.Vitality => g with { Vitality = g.Vitality + (int)o.Value },
        AncientEffect.Energy => g with { Energy = g.Energy + (int)o.Value },
        AncientEffect.Command => g with { Command = g.Command + (int)o.Value },
        AncientEffect.SkillDamage => g with { SkillDamage = g.SkillDamage + (int)o.Value },
        AncientEffect.FinalDamage => g with { FinalDamage = g.FinalDamage + (int)o.Value },
        AncientEffect.MaxPhysical => g with { FinalDamage = g.FinalDamage + (int)o.Value / 2 },
        AncientEffect.WizardryPercent => g with { WizardryPercent = g.WizardryPercent + o.Value },
        AncientEffect.Defense => g with { Defense = g.Defense + (int)o.Value },
        AncientEffect.ShieldDefense => g with { ShieldDefensePercent = g.ShieldDefensePercent + o.Value },
        AncientEffect.MaxHp => g with { HpFlat = g.HpFlat + (int)o.Value },
        AncientEffect.MaxMp => g with { MpFlat = g.MpFlat + (int)o.Value },
        AncientEffect.CriticalChance => g with { CriticalBonus = g.CriticalBonus + o.Value },
        AncientEffect.ExcellentChance => g with { ExcellentChance = g.ExcellentChance + o.Value },
        AncientEffect.DoubleDamage => g with { DoubleDamage = g.DoubleDamage + o.Value },
        AncientEffect.IgnoreDefense => g with { IgnoreDefense = g.IgnoreDefense + o.Value },
        AncientEffect.CriticalDamage => g with { CriticalDamage = g.CriticalDamage + (int)o.Value },
        AncientEffect.ExcellentDamage => g with { ExcellentDamage = g.ExcellentDamage + (int)o.Value },
        // Decisão #107: os que estavam sem efeito.
        AncientEffect.MaxAbility => g with { AgMax = g.AgMax + (int)o.Value },
        AncientEffect.AbilityRecovery => g with { AgRecovery = g.AgRecovery + (int)o.Value },
        AncientEffect.AttackRate => g with { AttackRate = g.AttackRate + (int)o.Value },
        AncientEffect.TwoHanded => g with { TwoHandedPercent = g.TwoHandedPercent + o.Value },
        _ => g,
    };

    /// <summary>Texto da opção, pra dica e ficha.</summary>
    public static string Describe(AncientOption o) => o.Effect switch
    {
        AncientEffect.Strength => $"Força +{o.Value}",
        AncientEffect.Agility => $"Agilidade +{o.Value}",
        AncientEffect.Vitality => $"Vitalidade +{o.Value}",
        AncientEffect.Energy => $"Energia +{o.Value}",
        AncientEffect.Command => $"Comando +{o.Value}",
        AncientEffect.SkillDamage => $"Dano das habilidades +{o.Value}",
        AncientEffect.FinalDamage => $"Dano +{o.Value}",
        AncientEffect.MaxPhysical => $"Dano físico máximo +{o.Value}",
        AncientEffect.WizardryPercent => $"Dano mágico +{o.Value * 100:0}%",
        AncientEffect.Defense => $"Defesa +{o.Value}",
        AncientEffect.ShieldDefense => $"Defesa +{o.Value * 100:0}% com escudo",
        AncientEffect.MaxHp => $"HP máximo +{o.Value}",
        AncientEffect.MaxMp => $"MP máximo +{o.Value}",
        AncientEffect.CriticalChance => $"Chance de crítico +{o.Value * 100:0}%",
        AncientEffect.ExcellentChance => $"Chance de dano Excelente +{o.Value * 100:0}%",
        AncientEffect.DoubleDamage => $"Chance de dano dobrado +{o.Value * 100:0}%",
        AncientEffect.IgnoreDefense => $"Chance de ignorar a defesa +{o.Value * 100:0}%",
        AncientEffect.CriticalDamage => $"Dano crítico +{o.Value}",
        AncientEffect.ExcellentDamage => $"Dano Excelente +{o.Value}",
        AncientEffect.MaxAbility => $"AG máximo +{o.Value}",
        AncientEffect.AbilityRecovery => $"Recuperação de AG +{o.Value}",
        AncientEffect.AttackRate => $"Taxa de ataque +{o.Value}",
        _ => $"Dano com arma de duas mãos +{o.Value * 100:0}%",
    };
}
