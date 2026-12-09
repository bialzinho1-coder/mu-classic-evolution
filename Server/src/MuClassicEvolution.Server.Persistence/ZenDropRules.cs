using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>O que um monstro morto deixa no chão: os itens do sorteio de sempre e, só se não saiu item nenhum, talvez uma pilha de Zen.</summary>
public readonly record struct KillLoot(
    IReadOnlyList<(int TemplateId, int Level)> InvasionItems, int? QuestItem, (int TemplateId, bool IsExcellent, int Level)? Drop, long Zen)
{
    public bool AnyItem => InvasionItems.Count > 0 || QuestItem is not null || Drop is not null;
}

/// <summary>
/// Drop de Zen no chão (pedido do Diretor de 2026-12-09, decisões dele em
/// Documentation/Reports/2026-12-09_zen_no_chao/DECISOES_DO_DIRETOR.md): "só cai o zen ou itens como no original" e
/// "pode tirar o zen do devil". Sem divisão na party: quem pega a pilha fica com ela inteira.
/// </summary>
public static class ZenDropRules
{
    /// <summary>
    /// Um sorteio por abate. Primeiro os itens, exatamente como antes (invasão #115, missão #87, drop comum #25); se saiu
    /// QUALQUER item, não cai Zen; senão cai Zen com <see cref="ItemCatalog.ZenDropChance"/>, no valor de
    /// <see cref="CombatFormulas.ZenDrop"/> (o +40% do item, quando vale, é aplicado por quem chama). Na Devil Square os
    /// monstros não deixam Zen; os itens de lá seguem iguais.
    /// </summary>
    public static KillLoot Roll(string monsterName, int monsterLevel, CharacterClass killerClass, int killerQuestState, int mapId, Random random)
    {
        var invasion = InvasionRules.Drops(monsterName, random).ToList();
        var quest = QuestRules.RollQuestDrop(killerClass, killerQuestState, monsterLevel, random);
        var drop = ItemCatalog.RollMonsterDrop(monsterLevel, random);
        var loot = new KillLoot(invasion, quest, drop, 0);
        if (loot.AnyItem || DevilSquareRules.IsDevilSquare(mapId) || random.NextDouble() >= ItemCatalog.ZenDropChance) return loot;
        return loot with { Zen = CombatFormulas.ZenDrop(monsterLevel, random) };
    }
}
