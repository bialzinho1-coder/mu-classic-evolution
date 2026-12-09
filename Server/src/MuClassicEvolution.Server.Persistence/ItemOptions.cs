using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Grupo de opções de um item: arma (inclui cajado, arco e cetro) ou defesa (peças de armadura e escudo).</summary>
public enum OptionGroup
{
    None,
    Weapon,
    Defense,
}

/// <summary>
/// Opções dos itens (decisão #90, Era 10b), como no original: <b>Sorte</b> (+5% de crítico por item com sorte;
/// +25% na chance da Joia da Alma naquele item), <b>opção adicional</b> da Joia da Vida (+4 de dano na arma ou +4
/// de defesa na peça por nível, até +16 como no 0.97) e as <b>opções Excelentes</b> (6 de arma e 6 de defesa; o
/// efeito de cada uma entra na etapa 10c). Tudo num número só no item (<see cref="Item.Options"/>): bits 0–5 =
/// opções Excelentes, bit 6 = Sorte, bits 8–10 = nível da Joia da Vida. Arquivo compartilhado com o cliente.
/// </summary>
public static class ItemOptions
{
    private const int ExcellentMask = 0x3F;
    private const int LuckBit = 1 << 6;
    /// <summary>Decisão #107: bit 7 ligado = a arma/escudo veio SEM a opção Skill (não dá o golpe). Itens antigos têm Skill.</summary>
    private const int NoSkillBit = 1 << 7;
    /// <summary>Decisão #107: asas de 2º nível — a opção extra (bits 19–20: 1 +HP, 2 +MP, 3 ignora defesa; na Capa do Lorde, 1 = +Comando)
    /// e o tipo da opção da Joia da Vida (bit 21).</summary>
    private const int WingExtraShift = 19;
    private const int WingExtraMask = 0x3 << WingExtraShift;
    private const int WingAltBit = 1 << 21;
    /// <summary>Drop: metade das armas/escudos comuns vem sem Skill (OpenMU); Excelentes e Ancient sempre com.</summary>
    public const double SkillDropChance = 0.5;
    private const int LifeShift = 8;
    private const int LifeMask = 0x7 << LifeShift;

    /// <summary>Joia da Vida: +4 por nível, até 4 níveis (+16, como no 0.97); 50% de chance; errar tira a opção.</summary>
    public const int LifeStep = 4;
    public const int LifeMaxLevel = 4;
    public const double LifeChance = 0.5;

    /// <summary>Sorte: +5% de crítico por item; +25% na Joia da Alma.</summary>
    public const double LuckCritical = 0.05;
    public const double LuckSoulBonus = 0.25;

    /// <summary>Drop: chance de vir com Sorte (próprio); Excelente vem com 1 opção (75%) ou 2 (25%).</summary>
    public const double LuckDropChance = 0.2;

    public static int Excellent(int options) => options & ExcellentMask;
    public static bool HasLuck(int options) => (options & LuckBit) != 0;
    public static int Life(int options) => (options & LifeMask) >> LifeShift;

    public static int WithLuck(int options, bool luck) => luck ? options | LuckBit : options & ~LuckBit;
    public static int WithLife(int options, int level) => (options & ~LifeMask) | (Math.Clamp(level, 0, 7) << LifeShift);
    public static bool HasSkill(int options) => (options & NoSkillBit) == 0;
    public static int WithSkill(int options, bool skill) => skill ? options & ~NoSkillBit : options | NoSkillBit;
    public static int WingExtra(int options) => (options & WingExtraMask) >> WingExtraShift;
    public static int WithWingExtra(int options, int extra) => (options & ~WingExtraMask) | (Math.Clamp(extra, 0, 3) << WingExtraShift);
    public static bool WingAlt(int options) => (options & WingAltBit) != 0;
    public static int WithWingAlt(int options, bool alt) => alt ? options | WingAltBit : options & ~WingAltBit;

    /// <summary>Decisão #107: arma que dá golpe ou escudo que dá a Defesa — esses podem vir com ou sem a opção Skill.</summary>
    public static bool CanHaveSkill(int templateId) => ClassicSkills.WeaponSkill(templateId) is not null || ShieldRules.GivesDefense(templateId);

    /// <summary>Linhas a mais da dica do item (decisão #107): a opção Skill e as opções das asas.</summary>
    public static IEnumerable<string> ExtraLines(int templateId, int options, int level)
    {
        if (CanHaveSkill(templateId))
            yield return HasSkill(options)
                ? $"Skill: {(ShieldRules.GivesDefense(templateId) ? "Defesa" : SkillCatalog.Templates.TryGetValue(ClassicSkills.WeaponSkill(templateId) ?? 0, out var s) ? s.Name : "golpe")}"
                : "Sem a opção Skill (não dá o golpe)";
        if (JewelryRules.IsJewelry(templateId)) // decisão #114
        {
            yield return $"Resistência a {JewelryRules.ElementName(JewelryRules.ElementOf(templateId))} +{JewelryRules.Resistance(level)}";
            if (Life(options) > 0) yield return $"Recuperação de HP +{Life(options)}%";
            yield break;
        }
        if (!WingRules.IsWing(templateId)) yield break;
        if (Life(options) > 0)
            yield return WingRules.LifeType(templateId, WingAlt(options)) switch
            {
                WingLife.Wizardry => $"Dano mágico adicional +{LifeBonus(options)}",
                WingLife.HpRecovery => $"Recuperação de HP +{Life(options)}%",
                _ => $"Dano adicional +{LifeBonus(options)}",
            };
        if (WingExtra(options) is var extra and > 0)
            yield return templateId == WingRules.CapeOfLord ? $"Comando +{WingRules.ExtraCommand(level)}"
                : extra switch { 1 => $"HP máximo +{WingRules.ExtraHpMp(level)}", 2 => $"MP máximo +{WingRules.ExtraHpMp(level)}", _ => "Ignora a defesa 3%" };
    }
    public static int WithExcellent(int options, int mask) => (options & ~ExcellentMask) | (mask & ExcellentMask);

    public static OptionGroup GroupOf(ItemTemplate t) =>
        t.TemplateId == ArcheryRules.Arrows || PetRules.IsPet(t.TemplateId) ? OptionGroup.None
        : t.Slot is EquipmentSlot.RingLeft or EquipmentSlot.RingRight ? OptionGroup.Defense // #114: anéis — opções de defesa, como no original
        : t.Slot == EquipmentSlot.Pendant ? OptionGroup.Weapon                               // colares — opções de ataque
        : t.Slot == EquipmentSlot.WeaponRight ? OptionGroup.Weapon
        : t.Slot is EquipmentSlot.WeaponLeft or EquipmentSlot.Helm or EquipmentSlot.Armor or EquipmentSlot.Pants or EquipmentSlot.Gloves or EquipmentSlot.Boots
            ? OptionGroup.Defense
            : OptionGroup.None;

    public static OptionGroup GroupOf(int templateId) => ItemCatalog.Templates.TryGetValue(templateId, out var t) ? GroupOf(t) : OptionGroup.None;

    /// <summary>As 6 opções Excelentes de arma e de defesa do original (bit 0 a 5).</summary>
    public static readonly string[] WeaponExcellent =
    [
        "Chance de dano Excelente +10%", "Dano +nível/20", "Dano +2%", "Velocidade de ataque +7", "Recupera HP ao matar (+1/8)", "Recupera MP ao matar (+1/8)",
    ];

    public static readonly string[] DefenseExcellent =
    [
        "HP máximo +4%", "MP máximo +4%", "Dano recebido −4%", "Reflete 5% do dano", "Esquiva +10%", "Zen dos monstros +40%",
    ];

    /// <summary>Nomes das opções Excelentes do item.</summary>
    public static IEnumerable<string> ExcellentNames(int templateId, int options)
    {
        var names = GroupOf(templateId) == OptionGroup.Weapon ? WeaponExcellent : DefenseExcellent;
        for (var bit = 0; bit < 6; bit++)
            if ((Excellent(options) & (1 << bit)) != 0) yield return names[bit];
    }

    /// <summary>Opções de um item que caiu de monstro: Sorte às vezes; Excelente com 1 ou 2 opções do grupo dele.</summary>
    public static int RollDrop(int templateId, bool excellent, Random random)
    {
        if (GroupOf(templateId) == OptionGroup.None) return 0;
        if (JewelryRules.IsJewelry(templateId)) // decisão #114: anel/colar — sem Sorte; às vezes a opção de HP (25%, como no original)
        {
            var jewel = random.NextDouble() < 0.25 ? WithLife(0, 1) : 0;
            if (!excellent) return jewel;
            var n = random.NextDouble() < 0.75 ? 1 : 2;
            var bits = 0;
            while (BitCount(bits) < n) bits |= 1 << random.Next(0, 6);
            return WithExcellent(jewel, bits);
        }
        var options = WithLuck(0, random.NextDouble() < LuckDropChance);
        if (!excellent)
        {
            options = AncientRules.RollDrop(templateId, excellent, options, random); // decisão #93: às vezes Ancient
            // Decisão #107: comum (nem Excelente nem Ancient) pode vir sem a opção Skill.
            return !AncientRules.IsAncient(options) && CanHaveSkill(templateId) && random.NextDouble() >= SkillDropChance ? WithSkill(options, false) : options;
        }
        var count = random.NextDouble() < 0.75 ? 1 : 2;
        var mask = 0;
        while (BitCount(mask) < count) mask |= 1 << random.Next(0, 6);
        return WithExcellent(options, mask);
    }

    /// <summary>Item Excelente antigo (de antes da decisão #90, sem opção guardada) passa a ter a 1ª opção do grupo.</summary>
    public static int Effective(int options, bool isExcellent) => isExcellent && Excellent(options) == 0 ? options | 1 : options;

    /// <summary>Dano (na arma) ou defesa (na peça) a mais da Joia da Vida.</summary>
    public static int LifeBonus(int options) => Life(options) * LifeStep;

    /// <summary>Quantos itens equipados têm Sorte → +5% de crítico cada.</summary>
    public static double CriticalBonus(IEnumerable<int> equippedOptions) => equippedOptions.Count(HasLuck) * LuckCritical;

    private static int BitCount(int v) { var c = 0; while (v != 0) { c += v & 1; v >>= 1; } return c; }

    // --- efeitos das opções Excelentes (decisão #91, Era 10c) -----------------------------------

    /// <summary>Arma (em qualquer mão): o catálogo guarda toda arma como da mão direita; escudo, flechas e corvo são da esquerda.</summary>
    private static bool IsWeaponTemplate(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) && t.Slot == EquipmentSlot.WeaponRight;

    /// <summary>Velocidade de ataque +7 do original ≈ 150 ms a menos no intervalo de ataque aqui (próprio).</summary>
    public const int SpeedMsPerOption = 150;

    /// <summary>Soma das opções dos itens equipados (itens quebrados não contam).</summary>
    public static GearBonuses Gear(IEnumerable<GearPiece> equipped)
    {
        var g = new GearBonuses();
        var pieces = equipped as IReadOnlyCollection<GearPiece> ?? equipped.ToList();
        // Duas armas (Diretor, 2026-12-09, como no original — OpenMU ItemPowerUpFactory): o "Dano +2%" das armas entra pela
        // média; a "Velocidade de ataque +7" também (pedido do Diretor: duas armas não dão o dobro). Com uma arma, igual a antes.
        // Arma = modelo de arma do catálogo (Slot WeaponRight), em qualquer mão; o colar não entra.
        // Diretor, 2026-12-09: arma quebrada não conta como segunda arma — não dá opção nem entra na divisão.
        var weaponCount = pieces.Count(p => IsWeaponTemplate(p.TemplateId) && !p.Broken);
        var weaponDivisor = Math.Max(1, weaponCount);
        double weaponDamagePercent = 0;
        var weaponSpeedMs = 0;
        foreach (var p in pieces)
        {
            if (p.Broken) continue;
            var options = Effective(p.Options, p.IsExcellent);
            if (HasLuck(options)) g = g with { CriticalBonus = g.CriticalBonus + LuckCritical };
            var group = GroupOf(p.TemplateId);
            var isWeapon = IsWeaponTemplate(p.TemplateId);
            for (var bit = 0; bit < 6; bit++)
            {
                if ((Excellent(options) & (1 << bit)) == 0) continue;
                if (isWeapon && bit == 2) { weaponDamagePercent += 0.02; continue; }
                if (isWeapon && bit == 3) { weaponSpeedMs += SpeedMsPerOption; continue; }
                g = (group, bit) switch
                {
                    (OptionGroup.Weapon, 0) => g with { ExcellentChance = g.ExcellentChance + 0.10 },
                    (OptionGroup.Weapon, 1) => g with { DamagePerLevel = g.DamagePerLevel + 1 },
                    (OptionGroup.Weapon, 2) => g with { DamagePercent = g.DamagePercent + 0.02 },
                    (OptionGroup.Weapon, 3) => g with { SpeedMs = g.SpeedMs + SpeedMsPerOption },
                    (OptionGroup.Weapon, 4) => g with { HpOnKill = true },
                    (OptionGroup.Weapon, 5) => g with { MpOnKill = true },
                    (OptionGroup.Defense, 0) => g with { HpPercent = g.HpPercent + 0.04 },
                    (OptionGroup.Defense, 1) => g with { MpPercent = g.MpPercent + 0.04 },
                    (OptionGroup.Defense, 2) => g with { DamageReduction = Math.Min(0.4, g.DamageReduction + 0.04) },
                    (OptionGroup.Defense, 3) => g with { Reflect = g.Reflect + 0.05 },
                    (OptionGroup.Defense, 4) => g with { EvasionBonus = g.EvasionBonus + 0.10 },
                    (OptionGroup.Defense, 5) => g with { ZenPercent = g.ZenPercent + 0.40 },
                    _ => g,
                };
            }
            // Decisão #92: asas (dano a mais e absorção) e escudo (bloqueio), pelo nível do item.
            if (WingRules.IsWing(p.TemplateId))
                g = g with { WingDamage = g.WingDamage + WingRules.Damage(p.TemplateId, p.Level), WingAbsorb = g.WingAbsorb + WingRules.Absorb(p.TemplateId, p.Level) };
            if (ShieldRules.IsShield(p.TemplateId)) g = g with { ShieldBlock = g.ShieldBlock + ShieldRules.Block(p.TemplateId, p.Level), HasShield = true };
            // Decisão #107: arma de duas mãos (vale o bônus Ancient) e as opções das asas.
            if (ItemCatalog.IsTwoHanded(p.TemplateId)) g = g with { TwoHandedEquipped = true };
            if (WingRules.IsWing(p.TemplateId))
            {
                var life = Life(options);
                if (life > 0)
                    g = WingRules.LifeType(p.TemplateId, WingAlt(options)) switch
                    {
                        WingLife.Wizardry => g with { WizardryDamage = g.WizardryDamage + life * LifeStep },
                        WingLife.HpRecovery => g with { HpRecovery = g.HpRecovery + life * 0.01 },
                        _ => g with { FinalDamage = g.FinalDamage + life * LifeStep },
                    };
                g = (WingExtra(options), p.TemplateId == WingRules.CapeOfLord) switch
                {
                    (1, true) => g with { Command = g.Command + WingRules.ExtraCommand(p.Level) },
                    (1, false) => g with { HpFlat = g.HpFlat + WingRules.ExtraHpMp(p.Level) },
                    (2, _) => g with { MpFlat = g.MpFlat + WingRules.ExtraHpMp(p.Level) },
                    (3, _) => g with { IgnoreDefense = g.IgnoreDefense + WingRules.ExtraIgnoreDefense },
                    _ => g,
                };
            }
            // Decisão #114: anel/colar — resistência (a maior entre as peças) e a Joia da Vida dá recuperação de HP.
            if (JewelryRules.IsJewelry(p.TemplateId))
            {
                var r = JewelryRules.Resistance(p.Level);
                g = JewelryRules.ElementOf(p.TemplateId) switch
                {
                    Element.Ice => g with { IceResist = Math.Max(g.IceResist, r) },
                    Element.Poison => g with { PoisonResist = Math.Max(g.PoisonResist, r) },
                    Element.Lightning => g with { LightningResist = Math.Max(g.LightningResist, r) },
                    _ => g with { FireResist = Math.Max(g.FireResist, r) },
                };
                g = g with { HpRecovery = g.HpRecovery + Life(options) * 0.01 };
            }
            // Decisão #93: cada item Ancient dá +5 ou +10 de Vitalidade.
            if (AncientRules.IsAncient(p.Options)) g = g with { Vitality = g.Vitality + AncientRules.Bonus(p.Options) };
        }
        g = g with { DamagePercent = g.DamagePercent + weaponDamagePercent / weaponDivisor, SpeedMs = g.SpeedMs + weaponSpeedMs / weaponDivisor };
        // Decisão #93: as opções dos sets Ancient, conforme as peças diferentes equipadas.
        foreach (var (setId, count) in AncientRules.PiecesBySet(pieces))
        {
            var set = AncientRules.ById[setId];
            foreach (var option in set.Options.Take(AncientRules.ActiveOptions(set, count))) g = AncientRules.Apply(g, option);
        }
        return g;
    }

    /// <summary>Decisão #93: "ignora a defesa" do set Ancient — às vezes o golpe passa por cima da defesa do monstro.</summary>
    public static int TargetDefense(int defense, GearBonuses g, Random random) =>
        g.IgnoreDefense > 0 && random.NextDouble() < g.IgnoreDefense ? 0 : defense;

    /// <summary>Decisão #93: depois do golpe — dano a mais no crítico e no Excelente, e a chance de dano dobrado.</summary>
    public static int AfterHit(int damage, bool critical, bool excellent, GearBonuses g, Random random)
    {
        if (critical) damage += (int)(g.CriticalDamage * ClassFormulas.DamageScale);
        if (excellent) damage += (int)(g.ExcellentDamage * ClassFormulas.DamageScale);
        if (g.DoubleDamage > 0 && random.NextDouble() < g.DoubleDamage) damage *= 2;
        return damage;
    }

    /// <summary>Decisão #93: habilidade com o "dano das habilidades +N" e, se for magia, o "dano mágico +%".</summary>
    public static int ApplySkill(int skillAttack, GearBonuses g, bool magic) =>
        (int)((skillAttack + (g.SkillDamage + (magic ? g.WizardryDamage : 0)) * ClassFormulas.DamageScale) * (magic ? 1 + g.WizardryPercent : 1) * TwoHanded(g)); // #107

    /// <summary>Decisão #107: o "dano com arma de duas mãos +%" do set Ancient, se a arma equipada é de duas mãos.</summary>
    public static double TwoHanded(GearBonuses g) => g.TwoHandedEquipped ? 1 + g.TwoHandedPercent : 1;

    /// <summary>Decisão #93: defesa a mais dos sets Ancient (fixa e, com escudo, a porcentagem da defesa das peças).</summary>
    public static int ExtraDefense(int armorDefense, GearBonuses g) =>
        g.Defense + (g.HasShield ? (int)(armorDefense * g.ShieldDefensePercent) : 0);

    /// <summary>Ataque com "Dano +nível/20" (na escala de dano do jogo, × 9,6), "Dano +2%" e o dano a mais das asas (decisão #92).</summary>
    public static int ApplyDamage(int attack, GearBonuses g, int level) =>
        (int)((attack + (g.DamagePerLevel * level / 20.0 + g.FinalDamage) * ClassFormulas.DamageScale) * (1 + g.DamagePercent) * (1 + g.WingDamage) * TwoHanded(g)); // #93: + dano do set Ancient; #107: duas mãos

    /// <summary>Zen do monstro com "Zen +40%".</summary>
    public static long ApplyZen(long zen, GearBonuses g) => (long)(zen * (1 + g.ZenPercent));
}

/// <summary>Um item equipado, pras opções (quebrado não conta).</summary>
public readonly record struct GearPiece(int TemplateId, int Options, bool IsExcellent, bool Broken = false, int Level = 0);

/// <summary>
/// O que as opções dos itens equipados dão (decisão #91): arma — chance de dano Excelente, dano por nível, dano %,
/// velocidade, HP/MP ao matar; defesa — HP/MP máximos %, dano recebido −%, reflexo, esquiva, Zen %; Sorte — crítico.
/// </summary>
public readonly record struct GearBonuses(
    double ExcellentChance = 0, int DamagePerLevel = 0, double DamagePercent = 0, int SpeedMs = 0, bool HpOnKill = false, bool MpOnKill = false,
    double HpPercent = 0, double MpPercent = 0, double DamageReduction = 0, double Reflect = 0, double EvasionBonus = 0, double ZenPercent = 0,
    double CriticalBonus = 0,
    double WingDamage = 0, double WingAbsorb = 0, double ShieldBlock = 0, // decisão #92: asas e escudo
    // Decisão #93: itens e sets Ancient.
    int Strength = 0, int Agility = 0, int Vitality = 0, int Energy = 0, int Command = 0,
    int SkillDamage = 0, int FinalDamage = 0, double WizardryPercent = 0, int Defense = 0, double ShieldDefensePercent = 0, bool HasShield = false,
    int HpFlat = 0, int MpFlat = 0, double DoubleDamage = 0, double IgnoreDefense = 0, int CriticalDamage = 0, int ExcellentDamage = 0,
    // Decisão #107: os bônus Ancient que faltavam, a arma de duas mãos e as opções das asas.
    int AgMax = 0, int AgRecovery = 0, int AttackRate = 0, double TwoHandedPercent = 0, bool TwoHandedEquipped = false,
    int WizardryDamage = 0, double HpRecovery = 0,
    int IceResist = 0, int PoisonResist = 0, int LightningResist = 0, int FireResist = 0); // decisão #114: anéis e colares
