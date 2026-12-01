using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Arco e flechas da Fairy Elf (decisão #78, Era 7a), como no MU original: o arco atira de longe e
/// cada tiro gasta uma flecha da pilha equipada na mão esquerda; sem flechas, o arco não atira.
/// Arquivo compartilhado com o cliente (o modo offline segue a mesma regra).
/// </summary>
public static class ArcheryRules
{
    /// <summary>Item "Flechas" (empilha até <see cref="ArrowStack"/>, vai na mão esquerda).</summary>
    public const int Arrows = 9;

    /// <summary>Quantas flechas cabem numa pilha (as poções empilham 20).</summary>
    public const int ArrowStack = 100;

    /// <summary>Alcance do tiro do arco em unidades lógicas: 70 = 8,4 m (o golpe corpo a corpo é 35).</summary>
    public const float BowReach = 70f;

    public const string NoArrows = "Sem flechas — equipe flechas na mão esquerda.";

    private static readonly HashSet<int> Bows = [8, 1101, 1102, 1103, 1104, 46];

    public static bool IsBow(int templateId) => Bows.Contains(templateId);
}
