using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

public enum InvasionKind : byte { Golden = 1, RedDragon = 2 }

/// <summary>
/// Invasões (decisão #115), como no original (referência: OpenMU, licença MIT): a <b>invasão dourada</b> às 00:30 e a cada
/// 4 horas, e a do <b>Dragão Vermelho</b> às 01:30 e a cada 4 horas, 30 minutos cada. Na dourada aparecem 20 Golden Budge
/// Dragons em Lorencia, 20 Golden Goblins em Noria, 20 Golden Soldiers e 10 Golden Titans em Devias e 10 Golden Dragons num dos
/// três mapas (sorteado e anunciado); na do Dragão, 5 Red Dragons num mapa sorteado. Os monstros não renascem e somem no fim.
/// As posições são sorteadas no chão livre do mapa, fora da cidade. Arquivo compartilhado com o cliente.
/// </summary>
public static class InvasionRules
{
    public static readonly TimeSpan Every = TimeSpan.FromHours(4), Duration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan GoldenFirst = new(0, 30, 0), RedDragonFirst = new(1, 30, 0);
    public static readonly int[] Maps = [1, 2, 3];

    // Ids dos monstros das invasões em cada mapa (8000+).
    public const int GoldenBase = 8000, GoldenDragonBase = 8020, RedDragonBase = 8030, GoldenTitanBase = 8040;

    public static bool IsInvasionSpawn(int spawnId) => spawnId >= GoldenBase && spawnId < 8100;

    /// <summary>A próxima vez que a invasão começa (hora local do servidor) a partir de <paramref name="now"/>.</summary>
    public static DateTimeOffset NextStart(InvasionKind kind, DateTimeOffset now)
    {
        var first = now.Date + (kind == InvasionKind.Golden ? GoldenFirst : RedDragonFirst);
        var start = new DateTimeOffset(first, now.Offset);
        while (start + Duration <= now) start += Every;
        return start;
    }

    /// <summary>Os monstros de invasão de cada mapa (adormecidos até a invasão).</summary>
    public static IEnumerable<MonsterTemplate> Spawns(int mapId)
    {
        var random = new Random(mapId * 977); // posições fixas por mapa (o cenário é o mesmo)
        (string Name, int Level, int Base, int Count)[] groups = mapId switch
        {
            1 => [("Golden Budge Dragon", 15, GoldenBase, 20)],
            2 => [("Golden Goblin", 20, GoldenBase, 20)],
            3 => [("Golden Soldier", 46, GoldenBase, 20), ("Golden Titan", 53, GoldenTitanBase, 10)],
            _ => [],
        };
        groups = [.. groups, ("Golden Dragon", 80, GoldenDragonBase, 10), ("Red Dragon", 60, RedDragonBase, 5)];
        foreach (var (name, level, start, count) in groups)
            for (var i = 0; i < count; i++)
            {
                var (x, y) = FreeSpot(mapId, random);
                yield return new MonsterTemplate(start + i, name, level, x, y, NoRespawn: true, StartsDormant: true);
            }
    }

    private static (int X, int Y) FreeSpot(int mapId, Random random)
    {
        for (var tries = 0; tries < 200; tries++)
        {
            var size = MapCatalog.SizeOf(mapId); // decisão #118: cada mapa tem o seu tamanho
            var (x, y) = (random.Next(80, size - 80), random.Next(80, size - 80));
            if (!MapObstacles.IsBlocked(mapId, x, y) && !PkRules.IsSafe(mapId, x, y)
                && !MapTravelRules.Gates.Any(g => g.FromMap == mapId && g.Contains(x, y, 40)))
                return (x, y);
        }
        return (150, 150);
    }

    /// <summary>Os monstros que acordam nessa invasão, por mapa (o mapa dos Golden Dragons / Red Dragons é sorteado).</summary>
    public static Func<MonsterState, bool> Awake(InvasionKind kind, int mapId, int chosenMap) => m =>
        !IsInvasionSpawn(m.SpawnId) || kind switch
        {
            InvasionKind.Golden => m.Name != "Red Dragon" && (m.Name != "Golden Dragon" || mapId == chosenMap),
            _ => m.Name == "Red Dragon" && mapId == chosenMap,
        };

    // --- Drops (OpenMU: Caixa da Sorte, Caixas de Kundun e joias do Dragão Vermelho; a Rena é própria, pro Golden Archer) ---

    public const int Rena = 129, BoxOfLuck = 130, BoxOfKundun = 131;

    /// <summary>O que o monstro de invasão deixa cair, além do drop comum: (item, nível).</summary>
    public static IEnumerable<(int TemplateId, int Level)> Drops(string monsterName, Random random)
    {
        switch (monsterName)
        {
            case "Golden Budge Dragon": yield return (Rena, 0); yield return (BoxOfLuck, 0); break;
            case "Golden Goblin": yield return (Rena, 0); yield return (BoxOfKundun, 1); break;
            case "Golden Soldier": yield return (Rena, 0); break;
            case "Golden Titan": yield return (Rena, 0); yield return (BoxOfKundun, 2); break;
            case "Golden Dragon": yield return (Rena, 0); yield return (BoxOfKundun, 3); break;
            case "Red Dragon":
                int[] jewels = [JewelRules.Bless, JewelRules.Soul, ChaosMixRules.Chaos];
                yield return (jewels[random.Next(jewels.Length)], 0);
                break;
        }
    }

    // --- Golden Archer (próprio: o original troca as Renas, mas a regra exata não está na referência) ---

    public const int GoldenArcherNpcId = 44;
    public const int RenasPerPrize = 10;
    public static readonly int[] ArcherPrizes = [JewelRules.Bless, JewelRules.Soul, ChaosMixRules.Chaos, JewelRules.Life, FruitRules.Creation, BoxOfLuck];

    /// <summary>Quantos prêmios saem ao passar de <paramref name="before"/> pra <paramref name="after"/> Renas registradas.</summary>
    public static int PrizesFor(int before, int after) => after / RenasPerPrize - before / RenasPerPrize;

    /// <summary>
    /// O que sai da caixa (próprio — o original sorteia de uma tabela que não está na referência): a <b>Caixa da Sorte</b> dá Zen
    /// (40%), uma joia (35%) ou um equipamento comum até o nível 50 (25%); a <b>Caixa de Kundun +N</b> dá um equipamento
    /// Excelente (ou Ancient, quando o item tem set) até o nível 40 + 30 × N, e mais Zen.
    /// </summary>
    public static (long Zen, int? TemplateId, bool Excellent) OpenBox(int box, int level, Random random)
    {
        if (box == BoxOfLuck)
        {
            var roll = random.NextDouble();
            if (roll < 0.40) return (10_000 + random.Next(0, 90_001), null, false);
            if (roll < 0.75)
            {
                int[] jewels = [JewelRules.Bless, JewelRules.Soul, ChaosMixRules.Chaos, JewelRules.Life];
                return (0, jewels[random.Next(jewels.Length)], false);
            }
            return (0, RandomEquipment(50, random), false);
        }
        return (50_000L * Math.Max(1, level), RandomEquipment(40 + 30 * Math.Max(1, level), random), true);
    }

    private static int? RandomEquipment(int maxLevel, Random random)
    {
        var pool = ItemCatalog.Templates.Values
            .Where(t => t.Slot != EquipmentSlot.Consumable && t.Slot != EquipmentSlot.Pet && t.LevelRequirement <= maxLevel && !ItemCatalog.IsSpecialOrCrafted(t.TemplateId)
                        && ItemOptions.GroupOf(t) != OptionGroup.None)
            .Select(t => t.TemplateId).ToArray();
        return pool.Length == 0 ? null : pool[random.Next(pool.Length)];
    }
}
