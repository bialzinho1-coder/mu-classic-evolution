using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

public enum ChaosRecipe
{
    None = 0,
    ItemUpgrade = 1,
    ChaosWeapon = 2,
    Wings = 3,
    DevilInvitation = 4,
    SecondWings = 5, // decisão #92
    CapeOfLord = 6,
    InvisibilityCloak = 7, // decisão #100: entrada do Blood Castle
    Fruit = 8, // decisão #110: frutas de atributo
}

/// <summary>Um item colocado na máquina.</summary>
public readonly record struct MixInput(int TemplateId, int UpgradeLevel = 0, bool IsExcellent = false);

/// <summary>O que a máquina reconheceu: receita, chance (0-100), custo em Zen e, se não dá, o porquê.</summary>
public readonly record struct MixPlan(ChaosRecipe Recipe, int ChancePercent, long Zen, string Name, string? Error, int ResultLevel = 0)
{
    public bool Valid => Error is null && Recipe != ChaosRecipe.None;
}

/// <summary>
/// Máquina do Caos (decisão #71, Era 5d), no espírito do Chaos Goblin do MU original: os itens são
/// colocados juntos na máquina, ela reconhece a combinação, mostra chance e custo, e na hora de
/// combinar o Zen é sempre cobrado. Errar destrói tudo o que foi colocado — inclusive o item de
/// +10 a +15, como no original (escolha do usuário). Arquivo puro, compartilhado com o cliente.
/// </summary>
public static class ChaosMixRules
{
    public const int Chaos = 42;
    public const int DevilEye = 43;
    public const int DevilKey = 44;
    public const int DevilInvitation = 6;

    /// <summary>Armas do Caos (machado, arco, cajado) — só saem da máquina.</summary>
    public static readonly int[] ChaosWeapons = [45, 46, 47];

    /// <summary>Asas nível 1 (Satã, Céu, Elfa) — só saem da máquina.</summary>
    public static readonly int[] Wings = [48, 49, 50];

    /// <summary>Grade da máquina, como no original.</summary>
    public const int Columns = 8;
    public const int Rows = 4;

    /// <summary>Chance de +10 a +15 (índice = nível atual − 9): 60% caindo 5 por nível.</summary>
    public static readonly int[] UpgradeChance = [60, 55, 50, 45, 40, 35];
    public const long UpgradeZenPerStep = 2_000_000;

    public const int ChaosWeaponMinLevel = 4;
    public const int ChaosWeaponValuePerPercent = 1_000;
    public const long ChaosWeaponZenPerPercent = 10_000;

    public const int WingsValuePerPercent = 5_000;
    public const int WingsMaxChance = 90;
    public const long WingsZenPerPercent = 20_000;

    /// <summary>Decisão #92: asas de 2º nível / Capa do Lorde — chance pelo valor (as asas de 1º nível sozinhas dão ~22%), até 90%.</summary>
    public const int SecondWingsValuePerPercent = 20_000;
    public const long SecondWingsZenPerPercent = 50_000;

    public const int InvitationChance = 80;
    public const long InvitationZen = 100_000;

    public static bool IsIngredient(int templateId) => templateId is Chaos or DevilEye or DevilKey or WingRules.LochFeather or WingRules.MonarchCrest
        or BloodCastleRules.BloodBone or BloodCastleRules.ArchangelScroll or FruitRules.Creation;
    public static bool IsCraftedOnly(int templateId) => ChaosWeapons.Contains(templateId) || Wings.Contains(templateId)
        || WingRules.SecondLevel.Contains(templateId) || templateId == WingRules.CapeOfLord;

    private static bool IsEquipment(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) && t.Slot != EquipmentSlot.Consumable;

    /// <summary>
    /// Valor de um equipamento pra chance da Arma do Caos e das Asas: preço × (nível + 1), dobrado se
    /// Excelente — no original a chance também crescia com o valor do que se colocava na máquina.
    /// </summary>
    public static long ValueOf(MixInput item)
    {
        var value = ShopCatalog.PriceOf(item.TemplateId) * (item.UpgradeLevel + 1);
        return item.IsExcellent ? value * 2 : value;
    }

    public static MixPlan Evaluate(IReadOnlyList<MixInput> items)
    {
        if (items.Count == 0) return new(ChaosRecipe.None, 0, 0, "", "Coloque os itens na máquina.");

        var chaos = items.Count(i => i.TemplateId == Chaos);
        var bless = items.Count(i => i.TemplateId == JewelRules.Bless);
        var soul = items.Count(i => i.TemplateId == JewelRules.Soul);
        var eye = items.Count(i => i.TemplateId == DevilEye);
        var key = items.Count(i => i.TemplateId == DevilKey);
        // Decisão #100: Capa da Invisibilidade = Osso de Sangue + Pergaminho do Arcanjo do mesmo nível + Caos.
        var bones = items.Where(i => i.TemplateId == BloodCastleRules.BloodBone).ToList();
        var scrolls = items.Where(i => i.TemplateId == BloodCastleRules.ArchangelScroll).ToList();
        if (bones.Count > 0 || scrolls.Count > 0)
        {
            if (bones.Count != 1 || scrolls.Count != 1 || items.Count != 3 || chaos != 1)
                return Invalid("Capa da Invisibilidade: um Osso de Sangue, um Pergaminho do Arcanjo (do mesmo nível) e uma Joia do Caos.");
            var tier = bones[0].UpgradeLevel;
            if (tier < 1 || tier > BloodCastleRules.Tiers || scrolls[0].UpgradeLevel != tier) return Invalid("O Osso e o Pergaminho precisam ser do mesmo nível (+1 a +7).");
            return new(ChaosRecipe.InvisibilityCloak, BloodCastleRules.CloakChance, BloodCastleRules.CloakZen[tier], $"Capa da Invisibilidade +{tier}", null, tier);
        }
        // Decisão #110: Fruta = Joia da Criação + Joia do Caos (+ 3.000.000 Zen), 90%, como no original.
        var creation = items.Count(i => i.TemplateId == FruitRules.Creation);
        if (creation > 0)
        {
            if (creation != 1 || chaos != 1 || items.Count != 2) return Invalid("Fruta: uma Joia da Criação e uma Joia do Caos.");
            return new(ChaosRecipe.Fruit, FruitRules.MixChance, FruitRules.MixZen, "Fruta (atributo sorteado)", null);
        }
        var feather = items.Count(i => i.TemplateId == WingRules.LochFeather);
        var crest = items.Count(i => i.TemplateId == WingRules.MonarchCrest);
        var equipment = items.Where(i => IsEquipment(i.TemplateId)).ToList();
        var others = items.Count - chaos - bless - soul - eye - key - feather - crest - equipment.Count;

        if (others > 0) return Invalid("Esse item não entra em nenhuma combinação.");
        if (chaos != 1) return Invalid(chaos == 0 ? "Toda combinação precisa de uma Joia do Caos." : "Use só uma Joia do Caos.");

        // Convite do Devil Square: Olho + Chave + Caos.
        if (eye > 0 || key > 0)
        {
            if (eye != 1 || key != 1 || bless + soul > 0 || equipment.Count > 0)
                return Invalid("Convite do Devil Square: um Olho do Diabo, uma Chave do Diabo (do mesmo nível) e uma Joia do Caos.");
            // Decisão #101: o convite sai do nível do Olho e da Chave (+1 a +6 = a praça; os antigos, sem nível, contam como +1).
            var eyeLevel = Math.Max(1, items.First(i => i.TemplateId == DevilEye).UpgradeLevel);
            var keyLevel = Math.Max(1, items.First(i => i.TemplateId == DevilKey).UpgradeLevel);
            if (eyeLevel != keyLevel) return Invalid("O Olho e a Chave do Diabo precisam ser do mesmo nível.");
            return new(ChaosRecipe.DevilInvitation, DevilSquareRules.InvitationChance, DevilSquareRules.InvitationZen[Math.Min(eyeLevel, DevilSquareRules.Squares)],
                $"Convite do Diabo +{eyeLevel}", null, eyeLevel);
        }

        // Decisão #92: asas de 1º nível + Pena de Loch (asas de 2º nível) ou Brasão do Monarca (Capa do Lorde) + Caos,
        // como no original; outros equipamentos sobem a chance. Qual asa de 2º nível sai é sorteado, como no original.
        if (feather > 0 || crest > 0)
        {
            if (feather + crest != 1 || bless + soul > 0)
                return Invalid("Asas de 2º nível: umas asas de 1º nível, uma Pena de Loch (ou um Brasão do Monarca, pra Capa do Lorde) e uma Joia do Caos.");
            var wings = equipment.Count(i => Wings.Contains(i.TemplateId));
            if (wings != 1) return Invalid("Coloque umas asas de 1º nível (Satã, Céu ou Elfa) — só uma.");
            if (equipment.Any(i => ChaosWeapons.Contains(i.TemplateId) || WingRules.IsWing(i.TemplateId) && !Wings.Contains(i.TemplateId)))
                return Invalid("Asas de 2º nível: além das asas de 1º nível, só outros equipamentos pra subir a chance.");
            var chance = (int)Math.Min(WingsMaxChance, equipment.Sum(ValueOf) / SecondWingsValuePerPercent);
            return crest == 1
                ? Chanced(ChaosRecipe.CapeOfLord, chance, chance * SecondWingsZenPerPercent, "Capa do Lorde")
                : Chanced(ChaosRecipe.SecondWings, chance, chance * SecondWingsZenPerPercent, "Asas de 2º nível");
        }

        // +10 a +15: o item +9..+14 + N Bênçãos + N Almas + Caos (N = 1 no +10, 2 no +11 ...).
        if (bless + soul > 0)
        {
            if (equipment.Count != 1) return Invalid("Upgrade +10 a +15: coloque um só equipamento, de +9 a +14.");
            var level = equipment[0].UpgradeLevel;
            if (level < JewelRules.SoulCap) return Invalid($"A máquina só leva de +{JewelRules.SoulCap} pra cima — antes use as joias direto no item.");
            if (level >= JewelRules.MaxUpgrade) return Invalid($"O item já está no máximo (+{JewelRules.MaxUpgrade}).");
            var need = level - JewelRules.SoulCap + 1;
            if (bless != need || soul != need)
                return Invalid($"Pra +{level + 1}: {need} Joia(s) da Bênção, {need} Joia(s) da Alma e uma Joia do Caos.");
            return new(ChaosRecipe.ItemUpgrade, UpgradeChance[level - JewelRules.SoulCap], UpgradeZenPerStep * need, $"Item +{level + 1}", null);
        }

        // Asas: uma Arma do Caos + Caos (+ outros equipamentos pra subir a chance).
        var chaosWeapons = equipment.Count(i => ChaosWeapons.Contains(i.TemplateId));
        if (chaosWeapons > 0)
        {
            if (chaosWeapons > 1) return Invalid("Asas: use só uma Arma do Caos.");
            var chance = (int)Math.Min(WingsMaxChance, equipment.Sum(ValueOf) / WingsValuePerPercent);
            return Chanced(ChaosRecipe.Wings, chance, chance * WingsZenPerPercent, "Asas");
        }

        // Arma do Caos: Caos + equipamentos de +4 ou mais.
        if (equipment.Count == 0) return Invalid("Coloque os itens da combinação junto com a Joia do Caos.");
        if (equipment.Any(i => i.UpgradeLevel < ChaosWeaponMinLevel))
            return Invalid($"Arma do Caos: os equipamentos precisam ser +{ChaosWeaponMinLevel} ou mais.");
        var weaponChance = (int)Math.Min(100, equipment.Sum(ValueOf) / ChaosWeaponValuePerPercent);
        return Chanced(ChaosRecipe.ChaosWeapon, weaponChance, weaponChance * ChaosWeaponZenPerPercent, "Arma do Caos");
    }

    private static MixPlan Invalid(string error) => new(ChaosRecipe.None, 0, 0, "", error);

    private static MixPlan Chanced(ChaosRecipe recipe, int chance, long zen, string name) =>
        chance < 1
            ? new(recipe, 0, 0, name, "Chance de 0% — coloque itens de mais valor (ou com mais upgrade).")
            : new(recipe, chance, zen, name, null);

    /// <summary>Deu certo? (sorteio do servidor).</summary>
    public static bool Roll(MixPlan plan, Random random) => random.NextDouble() * 100 < plan.ChancePercent;

    /// <summary>O que sai quando dá certo (o upgrade é tratado à parte: o próprio item sobe 1).</summary>
    public static int ResultTemplate(ChaosRecipe recipe, Random random) => recipe switch
    {
        ChaosRecipe.ChaosWeapon => ChaosWeapons[random.Next(0, ChaosWeapons.Length)],
        ChaosRecipe.Wings => Wings[random.Next(0, Wings.Length)],
        ChaosRecipe.SecondWings => WingRules.SecondLevel[random.Next(0, WingRules.SecondLevel.Length)],
        ChaosRecipe.CapeOfLord => WingRules.CapeOfLord,
        ChaosRecipe.InvisibilityCloak => BloodCastleRules.Cloak,
        ChaosRecipe.DevilInvitation => DevilInvitation,
        ChaosRecipe.Fruit => FruitRules.All[random.Next(0, FruitRules.All.Length)], // decisão #110: atributo sorteado
        _ => 0,
    };

    /// <summary>Maior item que pode sair da receita (pra conferir espaço na mochila antes de combinar).</summary>
    public static (int Width, int Height) LargestResult(ChaosRecipe recipe) => recipe switch
    {
        ChaosRecipe.ChaosWeapon => ChaosWeapons.Select(id => ItemCatalog.SizeOf(ItemCatalog.Templates[id])).OrderByDescending(s => s.Width * s.Height).First(),
        ChaosRecipe.Wings or ChaosRecipe.SecondWings or ChaosRecipe.CapeOfLord => ItemCatalog.SizeOf(ItemCatalog.Templates[Wings[0]]),
        _ => (1, 1),
    };
}
