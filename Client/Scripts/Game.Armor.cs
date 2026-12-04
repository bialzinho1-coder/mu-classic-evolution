using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Roupa peça por peça (decisão #80, Era 7c). O modelo de cada classe traz todas as peças dos sets
/// presas ao mesmo esqueleto, com nomes "Set{tier}_{Peça}" (Helm, Armor, Pants, Gloves, Boots).
/// Pra cada parte do corpo aparece a peça do set que está equipada.
/// Decisão #127: o Dark Knight novo traz também o corpo sem armadura, em cinco regiões "Body_{Peça}".
/// Sem peça equipada (ou com o elmo oculto) aparece a região do corpo; com peça, a região some e a
/// peça aparece no lugar. Os modelos antigos, sem corpo, continuam mostrando o set inicial.
/// </summary>
public partial class Game
{
    private static readonly Regex ArmorNode = new(@"^(?:Set(\d)|Body)_(Helm|Armor|Pants|Gloves|Boots)");

    /// <summary>Peças do modelo por (tier, parte); o tier <see cref="ArmorSetRules.NoTier"/> é o corpo sem armadura.</summary>
    private readonly Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> _armorPieces = new();

    /// <summary>Acha as peças dos sets e as regiões do corpo no modelo (nós "Set{tier}_{Peça}…" e "Body_{Peça}…").</summary>
    internal static Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> CollectArmorPieces(Node root)
    {
        var found = new Dictionary<(int, EquipmentSlot), List<Node3D>>();
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var child in node.GetChildren()) stack.Push(child);
            if (node is not Node3D n3 || ArmorNode.Match(node.Name) is not { Success: true } m) continue;
            var tier = m.Groups[1].Success ? int.Parse(m.Groups[1].Value) : ArmorSetRules.NoTier;
            var key = (tier, System.Enum.Parse<EquipmentSlot>(m.Groups[2].Value));
            if (!found.TryGetValue(key, out var list)) found[key] = list = new List<Node3D>();
            list.Add(n3);
        }
        return found;
    }

    /// <summary>Mostra, em cada parte do corpo, só a peça que a regra escolhe (<see cref="ArmorSetRules.ShownTier"/>).</summary>
    internal static void ShowArmorTiers(Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> pieces, System.Func<EquipmentSlot, int> tierOf)
    {
        foreach (var slot in ArmorSetRules.Pieces)
        {
            var tiers = pieces.Keys.Where(k => k.Slot == slot && k.Tier != ArmorSetRules.NoTier).Select(k => k.Tier).ToList();
            var shown = ArmorSetRules.ShownTier(tierOf(slot), tiers, pieces.ContainsKey((ArmorSetRules.NoTier, slot)));
            foreach (var ((t, s), nodes) in pieces)
                if (s == slot)
                    foreach (var node in nodes) node.Visible = t == shown;
        }
    }

    private void ApplyArmorVisuals()
    {
        if (_armorPieces.Count == 0) return;
        var wearer = (CharacterClass)GameSession.ActiveCharacterClass;
        ShowArmorTiers(_armorPieces, slot =>
        {
            if (slot == EquipmentSlot.Helm && _helmetHidden) return ArmorSetRules.NoTier;
            return _inventoryWindow.EquippedIn((int)slot) is { } item ? ArmorSetRules.VisualTier(item.TemplateId, wearer) : ArmorSetRules.NoTier;
        });
    }
}
