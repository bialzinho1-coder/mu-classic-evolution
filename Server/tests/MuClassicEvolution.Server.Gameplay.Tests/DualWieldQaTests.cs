using MuClassicEvolution.Server.Persistence;
using Xunit.Abstractions;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Revisão de QA (2026-12-09) das duas armas e do Armeiro — Documentation/Reports/2026-12-09_duas_armas/REVISAO_QA.md.
/// Complementa DualWieldTests: (1) nenhuma sequência de pedidos de equipar/mover chega a um estado proibido;
/// (2) a matriz classe × arma na mão esquerda; (3) uma arma dá exatamente o dano de antes, sorteio a sorteio;
/// (4) os FATOS levados ao Diretor (arma fraca na esquerda ainda dá o × 1,1; a quebrada, pela decisão dele de 2026-12-09,
/// não conta mais: nem no × 1,1, nem no desgaste, nem na média das opções);
/// (5) o Armeiro (NPC 14) não fecha passagem na grade de Lorencia.
/// </summary>
public class DualWieldQaTests(ITestOutputHelper output)
{
    private static Character Hero(CharacterClass c, int level = 400, int strength = 3000, int agility = 3000, int energy = 3000) =>
        new() { Id = Guid.NewGuid(), Name = "Qa", Class = c, Level = level, Strength = strength, Agility = agility, Vitality = 100, Energy = energy, Command = 3000 };

    private static Item Worn(int templateId, EquipmentSlot slot, int upgrade = 0, int options = 0, int? durability = null)
    {
        var item = new Item { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, UpgradeLevel = upgrade, Options = options };
        if (durability is { } d) item.Durability = d;
        return item;
    }

    private static Item Bag(int templateId, int x, int y) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y };

    // --- (1) nenhum estado proibido é alcançável -------------------------------------------

    /// <summary>Os estados que a regra proíbe, conferidos depois de cada pedido aceito ou recusado.</summary>
    private static string? Violation(Character c, List<Item> items)
    {
        foreach (var group in items.Where(i => i.EquippedSlot is not null).GroupBy(i => i.EquippedSlot))
            if (group.Count() > 1) return $"dois itens em {group.Key}";
        foreach (var i in items.Where(i => i.EquippedSlot is not null))
        {
            if (!DualWieldRules.FitsSlot(ItemCatalog.Templates[i.TemplateId], i.EquippedSlot!.Value, c.Class)) return $"{i.TemplateId} não cabe em {i.EquippedSlot}";
            if (i.GridX is not null) return $"{i.TemplateId} equipado e na mochila";
        }
        var right = items.Find(i => i.EquippedSlot == EquipmentSlot.WeaponRight);
        var left = items.Find(i => i.EquippedSlot == EquipmentSlot.WeaponLeft);
        if (right is not null && ItemCatalog.IsTwoHanded(right.TemplateId) && left is not null
            && (ShieldRules.IsShield(left.TemplateId) || DualWieldRules.IsWeapon(left.TemplateId)))
            return $"duas mãos ({right.TemplateId}) com {left.TemplateId} na esquerda";
        if (left is not null && DualWieldRules.IsWeapon(left.TemplateId))
        {
            if (!DualWieldRules.CanDualWield(c.Class)) return $"{c.Class} com arma na esquerda";
            if (!DualWieldRules.IsPairableWeapon(left.TemplateId)) return $"{left.TemplateId} na esquerda não faz par";
            if (right is not null && !DualWieldRules.IsPairableWeapon(right.TemplateId)) return $"{right.TemplateId} na direita com arma na esquerda";
        }
        return null;
    }

    [Theory]
    [InlineData(CharacterClass.DarkKnight, 1)]
    [InlineData(CharacterClass.DarkKnight, 2)]
    [InlineData(CharacterClass.MagicGladiator, 3)]
    [InlineData(CharacterClass.DarkWizard, 4)]
    [InlineData(CharacterClass.DarkLord, 5)]
    [InlineData(CharacterClass.FairyElf, 6)]
    public void NoSequenceOfEquipAndMoveRequests_ReachesAForbiddenHandState(CharacterClass characterClass, int seed)
    {
        // Espadas que fazem par, espadão, lança, machado 45, arco, cajado, cetro, escudos (um com a Defesa), flechas, corvo, elmo.
        int[] pool = [1, 901, 902, 903, 903, 904, 27, 45, 1203, 1101, 1001, 10, 3013, 15, ArcheryRules.Arrows, PetRules.Raven, 3];
        EquipmentSlot[] slots = [EquipmentSlot.WeaponRight, EquipmentSlot.WeaponLeft, EquipmentSlot.WeaponLeft, EquipmentSlot.WeaponRight, EquipmentSlot.Helm, EquipmentSlot.Pet];
        var character = Hero(characterClass);
        var items = new List<Item>();
        for (var k = 0; k < pool.Length; k++)
        {
            var (w, h) = ItemCatalog.SizeOf(ItemCatalog.Templates[pool[k]]);
            var spot = InventoryGrid.FindFreeSpot(InventoryRules.BagItems(items).ToList(), w, h) ?? throw new InvalidOperationException("mochila cheia no teste");
            items.Add(Bag(pool[k], spot.X, spot.Y));
        }

        var random = new Random(seed);
        var accepted = 0;
        for (var step = 0; step < 20_000; step++)
        {
            var item = items[random.Next(items.Count)];
            var ok = random.Next(4) == 0
                ? InventoryRules.MoveToGrid(items, item.Id, random.Next(0, 8), random.Next(0, 8)).Success
                : InventoryRules.Equip(character, items, item.Id, slots[random.Next(slots.Length)]).Success;
            if (ok) accepted++;
            Assert.True(Violation(character, items) is null, $"passo {step}: {Violation(character, items)}");
        }
        Assert.True(accepted > 1000, $"só {accepted} pedidos aceitos — o teste não exercitou as mãos");
    }

    // --- (2) matriz: o que vai na mão esquerda (slot 8 do 1124) -----------------------------

    [Fact]
    public void LeftHandMatrix_EveryClassTimesEveryWeapon_OnlyDkAndMgWithAPairableWeapon()
    {
        var weapons = ItemCatalog.Templates.Values.Where(t => t.Slot == EquipmentSlot.WeaponRight).ToList();
        Assert.True(weapons.Count > 40);
        foreach (var c in Enum.GetValues<CharacterClass>())
            foreach (var t in weapons)
            {
                var item = Bag(t.TemplateId, 0, 0);
                var (ok, why) = InventoryRules.Equip(Hero(c), [item], item.Id, EquipmentSlot.WeaponLeft);
                var expected = DualWieldRules.CanDualWield(c) && DualWieldRules.IsPairableWeapon(t.TemplateId)
                               && InventoryRules.RequirementError(Hero(c), t) is null;
                Assert.True(expected == ok, $"{c} + {t.TemplateId} {t.Name}: {ok} ({why})");
                if (!ok) Assert.Null(item.EquippedSlot);
            }
        // Nenhuma arma de duas mãos é "que faz par" (senão a esquerda aceitaria espadão).
        Assert.DoesNotContain(weapons, t => ItemCatalog.IsTwoHanded(t.TemplateId) && DualWieldRules.IsPairableWeapon(t.TemplateId));
    }

    [Fact]
    public void Swaps_ThatTheClientShowsAsAllowed_AreRefusedByTheServer_WithoutChangingAnything()
    {
        // Arma da direita arrastada para a esquerda, onde há escudo: o escudo teria de ir para a direita → recusa, nada muda.
        var knight = Hero(CharacterClass.DarkKnight);
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var shield = Worn(3013, EquipmentSlot.WeaponLeft);
        var items = new List<Item> { right, shield };
        var (ok, why) = InventoryRules.Equip(knight, items, right.Id, EquipmentSlot.WeaponLeft);
        Assert.False(ok);
        Assert.Contains("Desequipe", why);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponRight, right.EquippedSlot);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, shield.EquippedSlot);
    }

    // --- (3) uma arma: exatamente o dano de antes -------------------------------------------

    [Fact]
    public void OneWeapon_SameDamageAsTheOldCode_DrawByDraw_WithUpgradeLifeAndWear()
    {
        foreach (var c in new[] { CharacterClass.DarkKnight, CharacterClass.MagicGladiator, CharacterClass.FairyElf, CharacterClass.DarkWizard })
            foreach (var id in new[] { 1, 903, 904, 27, 45, 1101, 1001, 1204 })
                for (var seed = 0; seed < 40; seed++)
                {
                    var hero = Hero(c, strength: 900 + seed * 7, agility: 400, energy: 200);
                    var weapon = Worn(id, EquipmentSlot.WeaponRight, upgrade: seed % 16, options: ItemOptions.WithLife(0, seed % 5),
                        durability: seed % 3 == 0 ? seed % 7 : null);
                    var extra = new[] { Worn(3, EquipmentSlot.Helm), Worn(ArcheryRules.Arrows, EquipmentSlot.WeaponLeft) };
                    var template = ItemCatalog.Templates[id];
                    // O código de antes (CombatService/WorldPvpService/SkillService até 2026-12-08).
                    var before = CombatFormulas.PhysicalAttack(c, hero.TotalStrength, hero.TotalAgility, hero.TotalEnergy,
                        DurabilityRules.WeaponDamage(template, weapon, new Random(seed)), ArcheryRules.IsBow(id));
                    var hands = DualWieldRules.WeaponHands([weapon, .. extra], c, new Random(seed));
                    Assert.Equal(before, DualWieldRules.PhysicalAttack(hero, hands));
                    Assert.Equal(1.0, hands.Multiplier);
                    var magicBefore = CombatFormulas.MagicAttack(c, hero.TotalEnergy, DurabilityRules.WeaponDamage(template, weapon, new Random(seed)));
                    Assert.Equal(magicBefore, DualWieldRules.MagicAttack(hero, DualWieldRules.WeaponHands([weapon], c, new Random(seed))));
                }
        // Sem arma: o mesmo valor fixo de antes.
        var bare = Hero(CharacterClass.DarkKnight, strength: 1100);
        Assert.Equal(CombatFormulas.PhysicalAttack(bare.Class, 1100, 3000, 3000), DualWieldRules.PhysicalAttack(bare, DualWieldRules.WeaponHands([], bare.Class, new Random(1))));
    }

    // --- (4) fatos para o Diretor -------------------------------------------------------------

    /// <summary>Dano físico médio (sem o sorteio da arma: o dano médio de cada uma), DK nível 380 com a Força dada.</summary>
    private static int Average(int strength, params Item[] items)
    {
        var knight = Hero(CharacterClass.DarkKnight, level: 380, strength: strength, agility: 300, energy: 30);
        // Decisão do Diretor (2026-12-09): arma quebrada não conta como segunda arma — pela regra (CountingWeapons).
        var damages = DualWieldRules.CountingWeapons(items, CharacterClass.DarkKnight)
            .Select(w => (ItemCatalog.Templates[w.TemplateId].MinDamage + ItemCatalog.Templates[w.TemplateId].MaxDamage) / 2.0
                         * DurabilityRules.Factor(w)).ToList();
        var weaponDamage = damages.Count == 0 ? CombatFormulas.PlaceholderWeaponDamage : (int)(damages.Sum() / damages.Count);
        var hands = new DualWieldRules.Hands(weaponDamage, damages.Count > 1 ? DualWieldRules.DualMultiplier : 1, false, damages.Count);
        return DualWieldRules.PhysicalAttack(knight, hands);
    }

    [Fact]
    public void Fact_AWeakLeftWeapon_StillGivesTheTenPercent_ButABrokenOneNoLongerCounts()
    {
        var strong = Worn(903, EquipmentSlot.WeaponRight);
        var shortSword = Worn(1, EquipmentSlot.WeaponLeft);
        var broken = Worn(902, EquipmentSlot.WeaponLeft, durability: 0);
        Assert.Equal(0, DurabilityRules.Current(broken));

        // Força 1100 (o levantamento): só a 903 = 2290; 903 + Espada Curta = 2477 (+8,2%). A decisão do Diretor (2026-12-09,
        // "Se a arma tiver quebrada não conta na conta de bônus") mudou a regra: 903 + quebrada era 2469 e agora é 2290, igual à 903 sozinha.
        var alone = Average(1100, strong);
        var withShort = Average(1100, strong, shortSword);
        var withBroken = Average(1100, strong, broken);
        output.WriteLine($"Força 1100: 903 só {alone}; 903 + Espada Curta {withShort}; 903 + 902 quebrada {withBroken}; 904 {Average(1100, Worn(904, EquipmentSlot.WeaponRight))}");
        Assert.Equal(2290, alone);
        Assert.Equal(2477, withShort);
        Assert.Equal(2290, withBroken);
        Assert.True(withShort > alone);

        // Início de jogo (Força 200, Espada Longa 902 + Espada Curta): também ganha.
        var early = Average(200, Worn(902, EquipmentSlot.WeaponRight));
        var earlyPair = Average(200, Worn(902, EquipmentSlot.WeaponRight), Worn(1, EquipmentSlot.WeaponLeft));
        output.WriteLine($"Força 200: 902 só {early}; 902 + Espada Curta {earlyPair}");
        Assert.True(earlyPair > early);

        // Ponto de virada: a arma fraca (d) só não compensa quando 0,1 × parte da Força < 0,45 × forte − 0,55 × d.
    }

    [Fact]
    public void Fact_ABrokenLeftWeapon_NoLongerHalvesTheWearOfTheRightOne()
    {
        // Golpes até a 903 (máx. 58 pontos) chegar a zero: sozinha ≈ 58 × 40. Antes, com uma quebrada na esquerda, era ≈ o dobro;
        // a decisão do Diretor (2026-12-09) tirou a quebrada do sorteio: todo o desgaste vai para a inteira, golpe a golpe igual a sozinha.
        static int HitsUntilBroken(Item right, Item? left, int seed)
        {
            var random = new Random(seed);
            var hits = 0;
            while (DurabilityRules.Current(right) > 0 && hits < 1_000_000)
            {
                DurabilityRules.WearWeapon(left is null ? [right] : [right, left], random);
                hits++;
            }
            return hits;
        }
        long alone = 0, withBroken = 0;
        for (var seed = 0; seed < 20; seed++)
        {
            alone += HitsUntilBroken(Worn(903, EquipmentSlot.WeaponRight), null, seed);
            var broken = Worn(902, EquipmentSlot.WeaponLeft, durability: 0);
            withBroken += HitsUntilBroken(Worn(903, EquipmentSlot.WeaponRight), broken, seed);
            Assert.Equal(0, DurabilityRules.Current(broken));
        }
        output.WriteLine($"golpes (média de 20) até a 903 quebrar: sozinha {alone / 20}; com a 902 quebrada na esquerda {withBroken / 20}");
        Assert.Equal(alone, withBroken);
    }

    [Fact]
    public void Fact_ABrokenWeapon_NoLongerCountsInTheExcellentAverage()
    {
        const int damagePlus2 = 1 << 2;
        var gear = ItemOptions.Gear([new GearPiece(903, damagePlus2, false), new GearPiece(902, damagePlus2, false, Broken: true)]);
        Assert.Equal(0.02, gear.DamagePercent, 6); // decisão do Diretor (2026-12-09): a quebrada sai da divisão (antes 0,01)
    }

    // --- (5) o Armeiro não fecha passagem ------------------------------------------------------

    [Fact]
    public void Armorer_DoesNotCloseAPassage_OnTheLorenciaGrid()
    {
        var npc = ShopCatalog.Npcs[ShopCatalog.ArmorerNpcId];
        var (cx, cy) = (npc.X / MapCatalog.UnitsPerTile, npc.Y / MapCatalog.UnitsPerTile);
        const int r = 12;
        bool Free(int tx, int ty) => !MapObstacles.IsBlocked(1, MapCatalog.FromTile(tx), MapCatalog.FromTile(ty));

        var lines = new List<string>();
        for (var ty = cy - r; ty <= cy + r; ty++)
            lines.Add(new string(Enumerable.Range(cx - r, 2 * r + 1)
                .Select(tx => (tx, ty) == (cx, cy) ? 'A' : ShopCatalog.Npcs.Values.Any(n => n.MapId == 1 && n.X / 8 == tx && n.Y / 8 == ty) ? 'N' : Free(tx, ty) ? '.' : '#').ToArray()));
        output.WriteLine($"Lorencia, tiles ({cx - r}..{cx + r}, {cy - r}..{cy + r}); A = Armeiro, N = outro NPC, # = parede");
        foreach (var l in lines) output.WriteLine(l);

        // Componentes de chão livre na janela, com e sem o tile do Armeiro (o corpo dele ocupa ~1 tile no cliente).
        int Components(bool npcBlocks)
        {
            var seen = new HashSet<(int, int)>();
            var count = 0;
            for (var x = cx - r; x <= cx + r; x++)
                for (var y = cy - r; y <= cy + r; y++)
                {
                    if (!Free(x, y) || (npcBlocks && (x, y) == (cx, cy)) || !seen.Add((x, y))) continue;
                    count++;
                    var queue = new Queue<(int X, int Y)>([(x, y)]);
                    while (queue.Count > 0)
                    {
                        var (qx, qy) = queue.Dequeue();
                        foreach (var (nx, ny) in new[] { (qx + 1, qy), (qx - 1, qy), (qx, qy + 1), (qx, qy - 1) })
                            if (Math.Abs(nx - cx) <= r && Math.Abs(ny - cy) <= r && Free(nx, ny) && !(npcBlocks && (nx, ny) == (cx, cy)) && seen.Add((nx, ny)))
                                queue.Enqueue((nx, ny));
                    }
                }
            return count;
        }
        Assert.Equal(Components(false), Components(true));

        // A rua tem folga dos dois lados do Armeiro (o herói contorna sem raspar): 2 tiles livres a norte e a sul, ou a leste e a oeste.
        var northSouth = Free(cx, cy - 1) && Free(cx, cy - 2) && Free(cx, cy + 1) && Free(cx, cy + 2);
        var eastWest = Free(cx - 1, cy) && Free(cx - 2, cy) && Free(cx + 1, cy) && Free(cx + 2, cy);
        Assert.True(northSouth && eastWest);
    }
}
