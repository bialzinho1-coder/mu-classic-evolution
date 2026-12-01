using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Roupa peça por peça (decisão #80, Era 7c). O modelo de cada classe traz todas as peças dos sets
/// presas ao mesmo esqueleto, com nomes "Set{tier}_{Peça}" (Helm, Armor, Pants, Gloves, Boots).
/// Pra cada parte do corpo aparece a peça do set que está equipada; sem nada equipado (ou elmo
/// oculto), a do set inicial da classe. Peça de outra classe também mostra a inicial.
/// </summary>
public partial class Game
{
    private static readonly Regex ArmorNode = new(@"^Set(\d)_(Helm|Armor|Pants|Gloves|Boots)");

    private readonly Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> _armorPieces = new();

    /// <summary>Acha as peças dos sets no modelo (nós "Set{tier}_{Peça}…").</summary>
    private static Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> CollectArmorPieces(Node root)
    {
        var found = new Dictionary<(int, EquipmentSlot), List<Node3D>>();
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var child in node.GetChildren()) stack.Push(child);
            if (node is not Node3D n3 || ArmorNode.Match(node.Name) is not { Success: true } m) continue;
            var key = (int.Parse(m.Groups[1].Value), System.Enum.Parse<EquipmentSlot>(m.Groups[2].Value));
            if (!found.TryGetValue(key, out var list)) found[key] = list = new List<Node3D>();
            list.Add(n3);
        }
        return found;
    }

    /// <summary>Mostra, em cada parte do corpo, só a peça do tier pedido (cai pra inicial se o modelo não tiver).</summary>
    private static void ShowArmorTiers(Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> pieces, System.Func<EquipmentSlot, int> tierOf)
    {
        foreach (var slot in ArmorSetRules.Pieces)
        {
            var tier = tierOf(slot);
            if (!pieces.ContainsKey((tier, slot))) tier = 0;
            foreach (var ((t, s), nodes) in pieces)
                if (s == slot)
                    foreach (var node in nodes) node.Visible = t == tier;
        }
    }

    private void ApplyArmorVisuals()
    {
        if (_armorPieces.Count == 0) return;
        var wearer = (CharacterClass)GameSession.ActiveCharacterClass;
        ShowArmorTiers(_armorPieces, slot =>
        {
            if (slot == EquipmentSlot.Helm && _helmetHidden) return 0;
            return _inventoryWindow.EquippedIn((int)slot) is { } item ? ArmorSetRules.VisualTier(item.TemplateId, wearer) : 0;
        });
    }
}
