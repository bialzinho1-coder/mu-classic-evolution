using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Peça de um set de armadura: de que classe, de que tier (0 = inicial) e qual parte do corpo.</summary>
public readonly record struct ArmorPiece(CharacterClass Class, int Tier, EquipmentSlot Slot);

/// <summary>
/// Sets de armadura por classe (decisão #80, Era 7c), com os nomes do MU original: Dark Knight
/// Couro → Bronze → Escamas, Dark Wizard Pad → Osso → Esfinge, Fairy Elf Vinha → Seda → Vento.
/// Cinco peças cada (elmo, armadura, calça, luvas, botas), níveis 1 / 20 / 120 (os mesmos das armas),
/// travadas pela classe. O cliente troca a roupa peça por peça conforme o que está equipado.
/// Arquivo compartilhado com o cliente.
/// </summary>
public static class ArmorSetRules
{
    public static readonly EquipmentSlot[] Pieces = [EquipmentSlot.Helm, EquipmentSlot.Armor, EquipmentSlot.Pants, EquipmentSlot.Gloves, EquipmentSlot.Boots];

    public static readonly int[] TierLevels = [1, 20, 120];

    /// <summary>Requisito de atributo por tier (o mesmo das armas: 24 no nível 20, 187 no 120).</summary>
    private static readonly int[] TierAttribute = [0, 24, 187];

    public static readonly Dictionary<CharacterClass, string[]> SetNames = new()
    {
        [CharacterClass.DarkKnight] = ["de Couro", "de Bronze", "de Escamas"],
        [CharacterClass.DarkWizard] = ["Pad", "de Osso", "da Esfinge"],
        [CharacterClass.FairyElf] = ["de Vinha", "de Seda", "do Vento"],
        // Decisão #81 (Era 7d): os sets próprios do Magic Gladiator (sem elmo) e do Dark Lord no original.
        [CharacterClass.MagicGladiator] = ["do Gladiador", "do Corvo da Tempestade", "do Falcão do Trovão"],
        [CharacterClass.DarkLord] = ["do Lorde", "de Placa Leve", "de Adamantina"],
    };

    /// <summary>O Magic Gladiator não usa elmo, como no original (decisão #81).</summary>
    public static bool UsesHelm(CharacterClass c) => c != CharacterClass.MagicGladiator;

    /// <summary>Peças que o set da classe tem (o MG não tem elmo).</summary>
    public static IEnumerable<EquipmentSlot> PiecesFor(CharacterClass c) => Pieces.Where(s => s != EquipmentSlot.Helm || UsesHelm(c));

    /// <summary>Quanto da defesa do cavaleiro cada classe tem (mago de pano, elfa de couro leve).</summary>
    private static double DefenseFactor(CharacterClass c) => c switch
    {
        CharacterClass.DarkWizard => 0.7,
        CharacterClass.FairyElf => 0.85,
        CharacterClass.MagicGladiator or CharacterClass.DarkLord => 0.95,
        _ => 1.0,
    };

    // Defesa de cada peça por tier (cavaleiro); o conjunto de couro antigo (itens 2-5) tinha 10/5/3/3.
    private static int BaseDefense(EquipmentSlot slot, int tier) => slot switch
    {
        EquipmentSlot.Helm => new[] { 5, 12, 30 }[tier],
        EquipmentSlot.Armor => new[] { 10, 22, 55 }[tier],
        EquipmentSlot.Pants => new[] { 7, 16, 40 }[tier],
        EquipmentSlot.Gloves => new[] { 3, 8, 20 }[tier],
        _ => new[] { 3, 8, 20 }[tier],
    };

    private static string PieceName(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.Helm => "Elmo",
        EquipmentSlot.Armor => "Armadura",
        EquipmentSlot.Pants => "Calça",
        EquipmentSlot.Gloves => "Luvas",
        _ => "Botas",
    };

    private static int ClassDigit(CharacterClass c) => c switch
    {
        CharacterClass.DarkKnight => 1,
        CharacterClass.DarkWizard => 2,
        CharacterClass.FairyElf => 3,
        CharacterClass.MagicGladiator => 4,
        _ => 5,
    };

    /// <summary>
    /// Id do item: 2000 + classe×100 + tier×10 + peça (0 elmo … 4 botas). O couro do cavaleiro reaproveita
    /// os itens antigos de couro (2 armadura, 3 elmo, 4 botas, 5 luvas) e ganha só a calça (2102).
    /// </summary>
    public static int ItemId(CharacterClass c, int tier, EquipmentSlot slot)
    {
        if (c == CharacterClass.DarkKnight && tier == 0)
        {
            switch (slot)
            {
                case EquipmentSlot.Armor: return 2;
                case EquipmentSlot.Helm: return 3;
                case EquipmentSlot.Boots: return 4;
                case EquipmentSlot.Gloves: return 5;
            }
        }
        return 2000 + ClassDigit(c) * 100 + tier * 10 + System.Array.IndexOf(Pieces, slot);
    }

    /// <summary>Peça de set desse item (nulo = não é peça de set). Os itens de couro antigos (2-5) são o tier 0 do cavaleiro.</summary>
    public static ArmorPiece? PieceOf(int templateId) => ById.TryGetValue(templateId, out var piece) ? piece : null;

    private static readonly Dictionary<int, ArmorPiece> ById = SetNames.Keys
        .SelectMany(c => Enumerable.Range(0, TierLevels.Length).SelectMany(t => PiecesFor(c).Select(s => (Id: ItemId(c, t, s), Piece: new ArmorPiece(c, t, s)))))
        .ToDictionary(x => x.Id, x => x.Piece);

    /// <summary>Tier que aparece no corpo pra esse item (0 = roupa inicial). Peça de outra classe mostra a inicial.</summary>
    public static int VisualTier(int templateId, CharacterClass wearer) =>
        PieceOf(templateId) is { } p && (p.Class == wearer || p.Tier == 0) ? p.Tier : 0;

    /// <summary>Marca de "nada equipado nessa parte" e de "mostra o corpo" (decisão #127).</summary>
    public const int NoTier = -1;

    /// <summary>
    /// Decisão #127: que peça o modelo mostra numa parte do corpo. <paramref name="equippedTier"/> é o tier da
    /// peça equipada (<see cref="NoTier"/> = nada, ou elmo oculto); <paramref name="modelTiers"/>, os tiers que
    /// o modelo tem pra essa parte; <paramref name="hasBody"/>, se ele tem o corpo sem armadura dessa parte.
    /// Mostra o tier equipado ou, se o modelo ainda não tem esse, o mais próximo abaixo. Sem peça que sirva,
    /// aparece o corpo (<see cref="NoTier"/>); o modelo antigo, que não tem corpo, mostra o set inicial.
    /// </summary>
    public static int ShownTier(int equippedTier, IReadOnlyCollection<int> modelTiers, bool hasBody)
    {
        var best = NoTier;
        foreach (var t in modelTiers)
            if (t <= equippedTier && t > best) best = t;
        if (best != NoTier || hasBody || modelTiers.Count == 0) return best;
        return modelTiers.Min();
    }

    /// <summary>As 5 peças do set inicial da classe (kit de quem nasce).</summary>
    public static IEnumerable<(int TemplateId, EquipmentSlot Slot)> StarterSet(CharacterClass c)
    {
        var cls = SetNames.ContainsKey(c) ? c : CharacterClass.DarkKnight;
        return PiecesFor(cls).Select(s => (ItemId(cls, 0, s), s));
    }

    /// <summary>Itens novos (o catálogo junta com os seus). Os de couro 2-5 já existem; aqui entram a calça de couro e os outros sets.</summary>
    public static IEnumerable<ItemTemplate> Templates()
    {
        foreach (var (c, names) in SetNames)
        for (var tier = 0; tier < TierLevels.Length; tier++)
        foreach (var slot in PiecesFor(c))
        {
            var id = ItemId(c, tier, slot);
            if (id < 100) continue; // couro antigo do cavaleiro
            var attribute = c == CharacterClass.DarkWizard ? AttributeType.Energy : AttributeType.Strength;
            var defense = (int)System.Math.Round(BaseDefense(slot, tier) * DefenseFactor(c));
            yield return new ItemTemplate(id, $"{PieceName(slot)} {names[tier]}", slot, 0, 0, System.Math.Max(1, defense), TierLevels[tier],
                TierAttribute[tier] > 0 ? attribute : AttributeType.None, TierAttribute[tier], c);
        }
    }
}
