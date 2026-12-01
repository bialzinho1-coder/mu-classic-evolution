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
}

/// <summary>Um item colocado na máquina.</summary>
public readonly record struct MixInput(int TemplateId, int UpgradeLevel = 0, bool IsExcellent = false);

/// <summary>O que a máquina reconheceu: receita, chance (0-100), custo em Zen e, se não dá, o porquê.</summary>
public readonly record struct MixPlan(ChaosRecipe Recipe, int ChancePercent, long Zen, string Name, string? Error)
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

    public const int InvitationChance = 80;
    public const long InvitationZen = 100_000;

    public static bool IsIngredient(int templateId) => templateId is Chaos or DevilEye or DevilKey;
    public static bool IsCraftedOnly(int templateId) => ChaosWeapons.Contains(templateId) || Wings.Contains(templateId);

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
        var equipment = items.Where(i => IsEquipment(i.TemplateId)).ToList();
        var others = items.Count - chaos - bless - soul - eye - key - equipment.Count;

        if (others > 0) return Invalid("Esse item não entra em nenhuma combinação.");
        if (chaos != 1) return Invalid(chaos == 0 ? "Toda combinação precisa de uma Joia do Caos." : "Use só uma Joia do Caos.");

        // Convite do Devil Square: Olho + Chave + Caos.
        if (eye > 0 || key > 0)
        {
            if (eye != 1 || key != 1 || bless + soul > 0 || equipment.Count > 0)
                return Invalid("Convite do Devil Square: um Olho do Diabo, uma Chave do Diabo e uma Joia do Caos.");
            return new(ChaosRecipe.DevilInvitation, InvitationChance, InvitationZen, "Convite do Devil Square", null);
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
        ChaosRecipe.DevilInvitation => DevilInvitation,
        _ => 0,
    };

    /// <summary>Maior item que pode sair da receita (pra conferir espaço na mochila antes de combinar).</summary>
    public static (int Width, int Height) LargestResult(ChaosRecipe recipe) => recipe switch
    {
        ChaosRecipe.ChaosWeapon => ChaosWeapons.Select(id => ItemCatalog.SizeOf(ItemCatalog.Templates[id])).OrderByDescending(s => s.Width * s.Height).First(),
        ChaosRecipe.Wings => ItemCatalog.SizeOf(ItemCatalog.Templates[Wings[0]]),
        _ => (1, 1),
    };
}
