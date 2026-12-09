using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>
/// Duas armas na mão (Diretor, 2026-12-09: "Coloca as duas espadas como. O original"; levantamento em
/// Documentation/Reports/2026-12-09_duas_armas/LEVANTAMENTO.md): quem pode, o que vai na esquerda, as trocas, o dano
/// (média das duas × 1,1), as opções Excelentes pela média, o desgaste sorteado e o golpe das duas mãos.
/// </summary>
public class DualWieldTests
{
    private static Character Hero(CharacterClass c, int level = 400, int strength = 2000, int energy = 30) =>
        new() { Id = Guid.NewGuid(), Name = "Teste", Class = c, Level = level, Strength = strength, Agility = 300, Vitality = 100, Energy = energy };

    private static Character Knight(int level = 400, int strength = 2000) => Hero(CharacterClass.DarkKnight, level, strength);

    private static Item Worn(int templateId, EquipmentSlot slot, int upgrade = 0, int options = 0) =>
        new() { Id = Guid.NewGuid(), TemplateId = templateId, EquippedSlot = slot, UpgradeLevel = upgrade, Options = options };

    private static Item Bag(int templateId, int x = 0, int y = 0) => new() { Id = Guid.NewGuid(), TemplateId = templateId, GridX = x, GridY = y };

    /// <summary>Sorteio com os inteiros dados, em ordem (o dano de cada arma).</summary>
    private sealed class Sequence(params int[] ints) : Random
    {
        private int _i;
        public override int Next(int minValue, int maxValue) => ints[_i++ % ints.Length];
        public override double NextDouble() => 0;
    }

    private static ItemTemplate T(int id) => ItemCatalog.Templates[id];

    // --- quem pode e o que vai na esquerda --------------------------------------------------

    [Fact]
    public void OnlyDarkKnightAndMagicGladiator_PutAOneHandedSwordInTheLeftHand()
    {
        foreach (var c in Enum.GetValues<CharacterClass>())
        {
            var expected = c is CharacterClass.DarkKnight or CharacterClass.MagicGladiator;
            Assert.Equal(expected, DualWieldRules.CanGoInLeftHand(T(903), c));
        }

        foreach (var id in new[] { 1, 901, 902, 903, 1201, 1202, 1203, 1204 })
        {
            Assert.True(DualWieldRules.CanGoInLeftHand(T(id), CharacterClass.DarkKnight), $"{id} no DK");
            Assert.True(DualWieldRules.CanGoInLeftHand(T(id), CharacterClass.MagicGladiator), $"{id} no MG");
        }
    }

    [Fact]
    public void TwoHandedSpearsBowsStavesScepters_TheChaosAxe_AndShields_NeverGoAsALeftWeapon()
    {
        foreach (var id in new[] { 904, 25, 26, 27, 8, 1101, 1104, 46, 45, 7, 1001, 47, 10, 1301, 101, 1501 })
            Assert.False(DualWieldRules.CanGoInLeftHand(T(id), CharacterClass.DarkKnight), $"{id} não vai na esquerda");
        Assert.False(DualWieldRules.CanGoInLeftHand(T(3013), CharacterClass.DarkKnight)); // escudo vai pela regra de sempre
        Assert.True(DualWieldRules.FitsSlot(T(3013), EquipmentSlot.WeaponLeft, CharacterClass.DarkKnight));
        Assert.False(DualWieldRules.FitsSlot(T(903), EquipmentSlot.WeaponLeft, CharacterClass.DarkWizard));
        Assert.True(DualWieldRules.FitsSlot(T(903), EquipmentSlot.WeaponRight, CharacterClass.DarkWizard)); // a direita, como antes
    }

    [Fact]
    public void Equip_SwordInTheLeftHand_WorksForTheKnight_AndIsRefusedWithAReason()
    {
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var second = Bag(902);
        var items = new List<Item> { right, second };
        var (ok, message) = InventoryRules.Equip(Knight(), items, second.Id, EquipmentSlot.WeaponLeft);
        Assert.True(ok, message);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, second.EquippedSlot);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponRight, right.EquippedSlot);

        var gladiator = Bag(1202);
        Assert.True(InventoryRules.Equip(Hero(CharacterClass.MagicGladiator), [Worn(1203, EquipmentSlot.WeaponRight), gladiator], gladiator.Id, EquipmentSlot.WeaponLeft).Success);

        var wizardSword = Bag(903);
        var refused = InventoryRules.Equip(Hero(CharacterClass.DarkWizard), [wizardSword], wizardSword.Id, EquipmentSlot.WeaponLeft);
        Assert.False(refused.Success);
        Assert.Contains("classe", refused.Message);
        Assert.Null(wizardSword.EquippedSlot);

        foreach (var (id, text) in new[] { (904, "duas mãos"), (27, "duas mãos"), (1101, "duas mãos"), (45, "não vai na mão esquerda"), (1001, "não vai na mão esquerda") })
        {
            var weapon = Bag(id);
            var (bad, why) = InventoryRules.Equip(Knight(), [weapon], weapon.Id, EquipmentSlot.WeaponLeft);
            Assert.False(bad, $"{id} na esquerda");
            Assert.Contains(text, why);
        }
    }

    [Fact]
    public void Equip_LeftWeapon_ChecksItsOwnRequirements()
    {
        var right = Worn(901, EquipmentSlot.WeaponRight);
        var strong = Bag(903); // nível 220, Força 422
        var (ok, message) = InventoryRules.Equip(Knight(level: 100, strength: 1000), [right, strong], strong.Id, EquipmentSlot.WeaponLeft);
        Assert.False(ok);
        Assert.Contains("nível 220", message);
        (ok, message) = InventoryRules.Equip(Knight(level: 300, strength: 100), [right, strong], strong.Id, EquipmentSlot.WeaponLeft);
        Assert.False(ok);
        Assert.Contains("422", message);
    }

    [Fact]
    public void Equip_LeftWeaponWithTheRightHandEmpty_IsAllowed_AsInTheReference()
    {
        var sword = Bag(903);
        Assert.True(InventoryRules.Equip(Knight(), [sword], sword.Id, EquipmentSlot.WeaponLeft).Success);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, sword.EquippedSlot);
    }

    [Fact]
    public void Equip_WeaponOverAShieldInTheLeft_SendsTheShieldToTheBag_AndViceVersa()
    {
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var shield = Worn(3013, EquipmentSlot.WeaponLeft);
        var sword = Bag(902, 4, 0);
        var items = new List<Item> { right, shield, sword };
        Assert.True(InventoryRules.Equip(Knight(), items, sword.Id, EquipmentSlot.WeaponLeft).Success);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, sword.EquippedSlot);
        Assert.Null(shield.EquippedSlot);
        Assert.NotNull(shield.GridX);

        // E o escudo de volta: a arma da esquerda vai para a mochila; a da direita fica.
        Assert.True(InventoryRules.Equip(Knight(), items, shield.Id, EquipmentSlot.WeaponLeft).Success);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, shield.EquippedSlot);
        Assert.Null(sword.EquippedSlot);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponRight, right.EquippedSlot);
    }

    [Fact]
    public void TwoHandedAndTheChaosAxe_DoNotPairWithAnotherWeapon()
    {
        // Duas mãos na direita com arma na esquerda: recusado (nada sai sozinho).
        var left = Worn(902, EquipmentSlot.WeaponLeft);
        var giant = Bag(904);
        var (ok, message) = InventoryRules.Equip(Knight(), [left, giant], giant.Id, EquipmentSlot.WeaponRight);
        Assert.False(ok);
        Assert.Contains("tire a arma da mão esquerda", message);
        var spear = Bag(27);
        Assert.False(InventoryRules.Equip(Knight(), [left, spear], spear.Id, EquipmentSlot.WeaponRight).Success);

        // Arma na esquerda com duas mãos na direita.
        var sword = Bag(903);
        Assert.False(InventoryRules.Equip(Knight(), [Worn(904, EquipmentSlot.WeaponRight), sword], sword.Id, EquipmentSlot.WeaponLeft).Success);
        Assert.False(InventoryRules.Equip(Knight(), [Worn(26, EquipmentSlot.WeaponRight), sword], sword.Id, EquipmentSlot.WeaponLeft).Success);

        // Machado do Dragão do Caos: nem par na direita, nem com arma na esquerda; com escudo, como antes.
        var (axeOk, axeWhy) = InventoryRules.Equip(Knight(), [Worn(45, EquipmentSlot.WeaponRight), sword], sword.Id, EquipmentSlot.WeaponLeft);
        Assert.False(axeOk);
        Assert.Contains("não faz par", axeWhy);
        var axe = Bag(45);
        Assert.False(InventoryRules.Equip(Knight(), [left, axe], axe.Id, EquipmentSlot.WeaponRight).Success);
        var shield = Bag(3013);
        Assert.True(InventoryRules.Equip(Knight(), [Worn(45, EquipmentSlot.WeaponRight), shield], shield.Id, EquipmentSlot.WeaponLeft).Success);

        // Arma que não faz par na direita (o DK pode segurar um cajado) também não aceita arma na esquerda.
        Assert.False(InventoryRules.Equip(Knight(), [Worn(1001, EquipmentSlot.WeaponRight), sword], sword.Id, EquipmentSlot.WeaponLeft).Success);
        var staff = Bag(1001);
        Assert.False(InventoryRules.Equip(Knight(), [left, staff], staff.Id, EquipmentSlot.WeaponRight).Success);

        // A regra de sempre (#107): duas mãos × escudo.
        var newShield = Bag(3013);
        Assert.False(InventoryRules.Equip(Knight(), [Worn(904, EquipmentSlot.WeaponRight), newShield], newShield.Id, EquipmentSlot.WeaponLeft).Success);
    }

    [Fact]
    public void Equip_ShieldWithTwoSwords_TakesTheLeftSwordOff_AndHandsCanSwap()
    {
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var left = Worn(902, EquipmentSlot.WeaponLeft);
        var items = new List<Item> { right, left };

        // Trocar de mão: a da esquerda vai para a direita e a da direita para a esquerda.
        Assert.True(InventoryRules.Equip(Knight(), items, left.Id, EquipmentSlot.WeaponRight).Success);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponRight, left.EquippedSlot);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, right.EquippedSlot);

        var shield = Bag(3013, 0, 0);
        items.Add(shield);
        Assert.True(InventoryRules.Equip(Knight(), items, shield.Id, EquipmentSlot.WeaponLeft).Success);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponLeft, shield.EquippedSlot);
        Assert.Null(right.EquippedSlot);
        Assert.Equal((EquipmentSlot?)EquipmentSlot.WeaponRight, left.EquippedSlot);
    }

    [Fact]
    public void Use_WithoutASlot_PicksTheHand()
    {
        var c = CharacterClass.DarkKnight;
        var sword = Bag(903);
        Assert.Equal(EquipmentSlot.WeaponRight, InventoryRules.DefaultSlotFor(sword, T(903), [sword], c)); // direita vazia
        var right = Worn(902, EquipmentSlot.WeaponRight);
        Assert.Equal(EquipmentSlot.WeaponLeft, InventoryRules.DefaultSlotFor(sword, T(903), [right, sword], c)); // par
        Assert.Equal(EquipmentSlot.WeaponRight, InventoryRules.DefaultSlotFor(sword, T(903), [right, Worn(3013, EquipmentSlot.WeaponLeft), sword], c)); // esquerda ocupada: troca a da direita
        Assert.Equal(EquipmentSlot.WeaponRight, InventoryRules.DefaultSlotFor(sword, T(903), [Worn(904, EquipmentSlot.WeaponRight), sword], c)); // duas mãos: troca
        Assert.Equal(EquipmentSlot.WeaponRight, InventoryRules.DefaultSlotFor(sword, T(903), [right, sword], CharacterClass.DarkWizard)); // classe que não pode
        var giant = Bag(904);
        Assert.Equal(EquipmentSlot.WeaponRight, InventoryRules.DefaultSlotFor(giant, T(904), [right, giant], c)); // espadão: sempre a direita
        var worn = Worn(901, EquipmentSlot.WeaponLeft);
        Assert.Equal(EquipmentSlot.WeaponLeft, InventoryRules.DefaultSlotFor(worn, T(901), [right, worn], c)); // já equipada: fica
        var ring = Bag(JewelryRules.RingOfIce);
        Assert.Equal(EquipmentSlot.RingLeft, InventoryRules.DefaultSlotFor(ring, T(JewelryRules.RingOfIce), [ring], c)); // o resto, como antes

        // "Usar" duas vezes: a primeira vai para a direita, a segunda para a esquerda.
        var a = Bag(903, 0, 0);
        var b = Bag(902, 1, 0);
        var items = new List<Item> { a, b };
        Assert.True(InventoryRules.Equip(Knight(), items, a.Id, InventoryRules.DefaultSlotFor(a, T(903), items, c)).Success);
        Assert.True(InventoryRules.Equip(Knight(), items, b.Id, InventoryRules.DefaultSlotFor(b, T(902), items, c)).Success);
        Assert.Equal((EquipmentSlot.WeaponRight, EquipmentSlot.WeaponLeft), (a.EquippedSlot!.Value, b.EquippedSlot!.Value));
    }

    // --- dano -------------------------------------------------------------------------------

    [Fact]
    public void OneWeapon_InEitherHand_IsExactlyAsBefore()
    {
        var knight = Knight(level: 380, strength: 1100);
        foreach (var slot in new[] { EquipmentSlot.WeaponRight, EquipmentSlot.WeaponLeft })
        {
            var sword = Worn(903, slot, upgrade: 3);
            var hands = DualWieldRules.WeaponHands([sword], knight.Class, new FixedRandom(0));
            Assert.Equal((1.0, 1, false), (hands.Multiplier, hands.WeaponCount, hands.IsBow));
            Assert.Equal(70 + 3 * ItemCatalog.DamageBonusPerUpgrade, hands.WeaponDamage);
            // Antes: CombatFormulas.PhysicalAttack com o dano da arma da direita.
            Assert.Equal(CombatFormulas.PhysicalAttack(knight.Class, 1100, 300, 30, 76), DualWieldRules.PhysicalAttack(knight, hands));
            Assert.Equal(2276, DualWieldRules.PhysicalAttack(knight, hands)); // 1100 × 2 + 76
        }

        var none = DualWieldRules.WeaponHands([Worn(3013, EquipmentSlot.WeaponLeft)], knight.Class, new FixedRandom(0));
        Assert.Equal((CombatFormulas.PlaceholderWeaponDamage, 1.0), (none.WeaponDamage, none.Multiplier)); // escudo não é arma

        var bow = DualWieldRules.WeaponHands([Worn(1101, EquipmentSlot.WeaponRight), Worn(ArcheryRules.Arrows, EquipmentSlot.WeaponLeft)], CharacterClass.FairyElf, new FixedRandom(0));
        Assert.Equal((8, 1.0, true, 1), (bow.WeaponDamage, bow.Multiplier, bow.IsBow, bow.WeaponCount)); // flechas não são arma
    }

    [Fact]
    public void TwoWeapons_AverageTheirDamage_AndTheWholePhysicalAttackGets10Percent()
    {
        // Levantamento: DK nível 380, Força 1100, itens +0, dano médio de cada arma.
        var knight = Knight(level: 380, strength: 1100);
        int Attack(Random random, params Item[] items) => DualWieldRules.PhysicalAttack(knight, DualWieldRules.WeaponHands(items, knight.Class, random));

        Assert.Equal(2350, Attack(new Sequence(150), Worn(904, EquipmentSlot.WeaponRight)));                                        // 904: 2200 + 150
        Assert.Equal(2290, Attack(new Sequence(90), Worn(903, EquipmentSlot.WeaponRight), Worn(3013, EquipmentSlot.WeaponLeft)));  // 903 + escudo
        Assert.Equal(2519, Attack(new Sequence(70, 110), Worn(903, EquipmentSlot.WeaponRight), Worn(903, EquipmentSlot.WeaponLeft))); // (2200 + 90) × 1,1

        // Cada arma com o seu aprimoramento e a sua Joia da Vida, dentro da média.
        var plus = Worn(903, EquipmentSlot.WeaponRight, upgrade: 5);                       // 70 + 10
        var life = Worn(902, EquipmentSlot.WeaponLeft, options: ItemOptions.WithLife(0, 2)); // 35 + 8
        var hands = DualWieldRules.WeaponHands([plus, life], knight.Class, new Sequence(70, 35));
        Assert.Equal((61, 1.1, 2), (hands.WeaponDamage, hands.Multiplier, hands.WeaponCount)); // (80 + 43) / 2
        Assert.Equal((int)((2200 + 61) * 1.1), DualWieldRules.PhysicalAttack(knight, hands));
    }

    [Fact]
    public void TwoWeapons_MagicGetsTheAverageButNotTheBonus_AndOtherClassesNeverDualWield()
    {
        var gladiator = Hero(CharacterClass.MagicGladiator, strength: 500, energy: 800);
        var hands = DualWieldRules.WeaponHands([Worn(1203, EquipmentSlot.WeaponRight), Worn(1202, EquipmentSlot.WeaponLeft)], gladiator.Class, new Sequence(100, 50));
        Assert.Equal((75, 1.1), (hands.WeaponDamage, hands.Multiplier));
        Assert.Equal(CombatFormulas.MagicAttack(gladiator.Class, 800, 75), DualWieldRules.MagicAttack(gladiator, hands));

        // Dado estranho (duas armas num mago): vale só a da direita, sem bônus.
        var wizard = DualWieldRules.WeaponHands([Worn(1001, EquipmentSlot.WeaponRight), Worn(903, EquipmentSlot.WeaponLeft)], CharacterClass.DarkWizard, new Sequence(10, 90));
        Assert.Equal((10, 1.0, 1), (wizard.WeaponDamage, wizard.Multiplier, wizard.WeaponCount));
    }

    // --- opções -----------------------------------------------------------------------------

    private static GearBonuses Gear(params (int Id, int Options)[] pieces) =>
        ItemOptions.Gear(pieces.Select(p => new GearPiece(p.Id, p.Options, false)));

    private const int DamagePlus2 = 1 << 2, Speed = 1 << 3, ExcellentChance = 1 << 0, PerLevel = 1 << 1;

    [Fact]
    public void ExcellentDamagePlus2_IsAveragedOverTwoWeapons_NotSummed()
    {
        Assert.Equal(0.02, Gear((903, DamagePlus2)).DamagePercent, 6);                                 // uma arma: igual a antes
        Assert.Equal(0.02, Gear((903, DamagePlus2), (902, DamagePlus2)).DamagePercent, 6);             // duas com: a média, não 4%
        Assert.Equal(0.01, Gear((903, DamagePlus2), (902, 0)).DamagePercent, 6);                        // uma das duas
        Assert.Equal(0.04, Gear((903, DamagePlus2), (902, DamagePlus2), (JewelryRules.PendantOfFire, DamagePlus2)).DamagePercent, 6); // o colar soma por fora
    }

    [Fact]
    public void ExcellentSpeed_IsAveragedOverTwoWeapons_OtherWeaponOptionsStillAdd()
    {
        Assert.Equal(150, Gear((903, Speed)).SpeedMs);                  // uma arma: −150 ms, como antes
        Assert.Equal(150, Gear((903, Speed), (902, Speed)).SpeedMs);    // duas com: −150 ms (antes seriam −300)
        Assert.Equal(75, Gear((903, Speed), (902, 0)).SpeedMs);         // uma das duas: −75 ms

        var both = Gear((903, ExcellentChance | PerLevel), (902, ExcellentChance | PerLevel));
        Assert.Equal(0.20, both.ExcellentChance, 6); // somam, como antes
        Assert.Equal(2, both.DamagePerLevel);
    }

    // --- desgaste ---------------------------------------------------------------------------

    [Fact]
    public void Wear_PicksOneOfTheTwoWeapons_AtRandom()
    {
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var left = Worn(902, EquipmentSlot.WeaponLeft);
        var weapons = DualWieldRules.EquippedWeapons([left, Worn(3, EquipmentSlot.Helm), right]);
        Assert.Equal(new[] { right, left }, weapons);

        var random = new Random(20261209);
        int r = 0, l = 0;
        for (var hit = 0; hit < 1000; hit++)
        {
            var picked = DualWieldRules.PickWeaponToWear(weapons, random);
            if (picked == right) r++;
            else if (picked == left) l++;
        }
        Assert.Equal(1000, r + l);
        Assert.InRange(r, 400, 600);
        Assert.InRange(l, 400, 600);

        // Pelo WearWeapon: caiu no sorteio de gastar (0,0) e o sorteio da arma deu a segunda (a esquerda).
        var leftMax = DurabilityRules.Max(left);
        Assert.Same(left, DurabilityRules.WearWeapon([right, left], new FixedRandom(0.0, 1)));
        Assert.Equal(leftMax - 1, DurabilityRules.Current(left));
        Assert.Null(DurabilityRules.WearWeapon([right, left], new FixedRandom(0.5, 1))); // não caiu no sorteio de gastar

        // Muitos golpes com semente fixa: as duas gastam e a soma é o número de pontos gastos.
        var a = Worn(903, EquipmentSlot.WeaponRight);
        var b = Worn(903, EquipmentSlot.WeaponLeft);
        var seeded = new Random(7);
        var worn = 0;
        for (var hit = 0; hit < 1200; hit++)
            if (DurabilityRules.WearWeapon([a, b], seeded) is not null) worn++;
        var lostA = DurabilityRules.Max(a) - DurabilityRules.Current(a);
        var lostB = DurabilityRules.Max(b) - DurabilityRules.Current(b);
        Assert.True(lostA > 0 && lostB > 0, $"{lostA} e {lostB}");
        Assert.Equal(worn, lostA + lostB);
    }

    [Fact]
    public void LeftWeapon_HasWeaponDurability_IsNotArmor_AndGivesNoDefense()
    {
        Assert.Equal(DurabilityRules.Max(903, 0, false), DurabilityRules.Max(Worn(903, EquipmentSlot.WeaponLeft)));
        Assert.Equal(22 + 220 / 6, DurabilityRules.BaseDurability(T(903)));

        var left = Worn(903, EquipmentSlot.WeaponLeft, upgrade: 15, options: ItemOptions.WithLife(0, 4));
        Assert.Equal(0, InventoryRules.EquippedArmorDefense([left, Worn(904, EquipmentSlot.WeaponRight)]));
        for (var i = 0; i < 20; i++)
            Assert.Null(DurabilityRules.WearRandomArmor([left], new Random(i))); // apanhar não gasta a arma da esquerda
        var helm = Worn(3, EquipmentSlot.Helm);
        Assert.Same(helm, DurabilityRules.WearRandomArmor([left, helm], new FixedRandom(0)));

        var gear = ItemOptions.Gear([new GearPiece(903, 0, false), new GearPiece(902, 0, false)]);
        Assert.False(gear.HasShield);
        Assert.Equal(0, gear.ShieldBlock);
    }

    // --- arma quebrada não conta como segunda arma (Diretor, 2026-12-09) ---------------------

    private static Item Broken(int templateId, EquipmentSlot slot, int options = 0)
    {
        var item = Worn(templateId, slot, options: options);
        item.Durability = 0;
        return item;
    }

    [Fact]
    public void BrokenSecondWeapon_IsExactlyOneWeapon_DrawByDraw_InEitherHand()
    {
        var knight = Knight(level: 380, strength: 1100);
        for (var seed = 0; seed < 50; seed++)
        {
            var intact = Worn(903, EquipmentSlot.WeaponRight, upgrade: seed % 16);
            var alone = DualWieldRules.WeaponHands([intact], knight.Class, new Random(seed));
            var withBrokenLeft = DualWieldRules.WeaponHands([intact, Broken(902, EquipmentSlot.WeaponLeft)], knight.Class, new Random(seed));
            Assert.Equal(alone, withBrokenLeft);
            Assert.Equal((1.0, 1), (withBrokenLeft.Multiplier, withBrokenLeft.WeaponCount));

            var leftIntact = Worn(903, EquipmentSlot.WeaponLeft, upgrade: seed % 16);
            var brokenRight = DualWieldRules.WeaponHands([Broken(902, EquipmentSlot.WeaponRight), leftIntact], knight.Class, new Random(seed));
            Assert.Equal(alone, brokenRight); // quebrada na direita: só a esquerda conta
        }

        // Os números do levantamento (dano médio de cada arma).
        int Attack(Random random, params Item[] items) => DualWieldRules.PhysicalAttack(knight, DualWieldRules.WeaponHands(items, knight.Class, random));
        Assert.Equal(2290, Attack(new Sequence(90), Worn(903, EquipmentSlot.WeaponRight)));
        Assert.Equal(2290, Attack(new Sequence(90), Worn(903, EquipmentSlot.WeaponRight), Broken(902, EquipmentSlot.WeaponLeft)));
        Assert.Equal(2290, Attack(new Sequence(90), Broken(902, EquipmentSlot.WeaponRight), Worn(903, EquipmentSlot.WeaponLeft)));
        Assert.Equal(2519, Attack(new Sequence(70, 110), Worn(903, EquipmentSlot.WeaponRight), Worn(903, EquipmentSlot.WeaponLeft)));
        // As duas quebradas: como uma arma quebrada sozinha hoje (0 de dano de arma, sem bônus).
        var bothBroken = DualWieldRules.WeaponHands([Broken(903, EquipmentSlot.WeaponRight), Broken(902, EquipmentSlot.WeaponLeft)], knight.Class, new Sequence(90));
        Assert.Equal((0, 1.0, 1), (bothBroken.WeaponDamage, bothBroken.Multiplier, bothBroken.WeaponCount));
        Assert.Equal(2200, DualWieldRules.PhysicalAttack(knight, bothBroken));
        Assert.Equal(DualWieldRules.WeaponHands([Broken(903, EquipmentSlot.WeaponRight)], knight.Class, new Sequence(90)), bothBroken);
    }

    [Fact]
    public void BrokenSecondWeapon_AllWearGoesToTheIntactOne()
    {
        var intact = Worn(903, EquipmentSlot.WeaponRight);
        var broken = Broken(902, EquipmentSlot.WeaponLeft);
        var random = new Random(3);
        var worn = 0;
        for (var hit = 0; hit < 1200; hit++)
            if (DurabilityRules.WearWeapon([intact, broken], random) is { } w) { Assert.Same(intact, w); worn++; }
        Assert.True(worn > 0);
        Assert.Equal(worn, DurabilityRules.Max(intact) - DurabilityRules.Current(intact));
        Assert.Equal(0, broken.Durability);
        // Mesmo com o sorteio da arma apontando a quebrada (índice 1), gasta a inteira.
        var left = Worn(903, EquipmentSlot.WeaponLeft);
        Assert.Same(left, DurabilityRules.WearWeapon([Broken(902, EquipmentSlot.WeaponRight), left], new FixedRandom(0.0, 1)));
    }

    [Fact]
    public void BrokenSecondWeapon_ExcellentOptionsComeOnlyFromTheIntactOne()
    {
        var all = DamagePlus2 | Speed | ExcellentChance | PerLevel;
        var g = ItemOptions.Gear([new GearPiece(903, DamagePlus2 | Speed, false), new GearPiece(902, all, false, Broken: true)]);
        Assert.Equal(0.02, g.DamagePercent, 6);
        Assert.Equal(150, g.SpeedMs);
        Assert.Equal(0, g.ExcellentChance, 6);
        Assert.Equal(0, g.DamagePerLevel);
        var none = ItemOptions.Gear([new GearPiece(903, 0, false), new GearPiece(902, all, false, Broken: true)]);
        Assert.Equal((0.0, 0), (none.DamagePercent, none.SpeedMs));
    }

    [Fact]
    public void RepairingTheBrokenWeapon_BringsThePairBack()
    {
        var knight = Knight(level: 380, strength: 1100);
        var right = Worn(903, EquipmentSlot.WeaponRight);
        var left = Broken(903, EquipmentSlot.WeaponLeft);
        Assert.Equal(1.0, DualWieldRules.WeaponHands([right, left], knight.Class, new Sequence(90)).Multiplier);
        left.Durability = DurabilityRules.Full; // consertou
        var hands = DualWieldRules.WeaponHands([right, left], knight.Class, new Sequence(70, 110));
        Assert.Equal((90, 1.1, 2), (hands.WeaponDamage, hands.Multiplier, hands.WeaponCount));
        Assert.Equal(2519, DualWieldRules.PhysicalAttack(knight, hands));

        // Equipar a quebrada continua permitido.
        var brokenInBag = Bag(902);
        brokenInBag.Durability = 0;
        Assert.True(InventoryRules.Equip(knight, [Worn(903, EquipmentSlot.WeaponRight), brokenInBag], brokenInBag.Id, EquipmentSlot.WeaponLeft).Success);

        // O golpe de arma segue a regra de item quebrado de hoje: a arma quebrada ainda dá o golpe (só o dano dela cai a 0).
        Assert.Equal(DualWieldRules.WeaponSkillCheck.Ok, DualWieldRules.CheckWeaponSkill([right, Broken(902, EquipmentSlot.WeaponLeft)], ClassicSkills.Lunge));
    }

    // --- golpe da arma e Defesa -------------------------------------------------------------

    [Fact]
    public void WeaponSkill_ComesFromEitherHand_AndBothShowUp()
    {
        var right = Worn(903, EquipmentSlot.WeaponRight); // Ciclone
        var left = Worn(902, EquipmentSlot.WeaponLeft);   // Estocada
        Assert.Equal(DualWieldRules.WeaponSkillCheck.Ok, DualWieldRules.CheckWeaponSkill([right, left], ClassicSkills.Cyclone));
        Assert.Equal(DualWieldRules.WeaponSkillCheck.Ok, DualWieldRules.CheckWeaponSkill([right, left], ClassicSkills.Lunge));
        Assert.Equal(DualWieldRules.WeaponSkillCheck.NoWeapon, DualWieldRules.CheckWeaponSkill([right, left], ClassicSkills.Uppercut));
        Assert.Equal(DualWieldRules.WeaponSkillCheck.Ok, DualWieldRules.CheckWeaponSkill([left], ClassicSkills.Lunge)); // só a esquerda
        var noSkill = Worn(902, EquipmentSlot.WeaponLeft, options: ItemOptions.WithSkill(0, false));
        Assert.Equal(DualWieldRules.WeaponSkillCheck.NoSkillOption, DualWieldRules.CheckWeaponSkill([right, noSkill], ClassicSkills.Lunge));
        Assert.Equal(DualWieldRules.WeaponSkillCheck.Ok, DualWieldRules.CheckWeaponSkill([Worn(902, EquipmentSlot.WeaponRight), noSkill], ClassicSkills.Lunge)); // a outra tem

        var dk = CharacterClass.DarkKnight;
        Assert.Equal(ClassicSkills.Bar(dk, 903), ClassicSkills.Bar(dk, 903, leftWeaponTemplateId: null)); // sem a esquerda, igual a antes
        Assert.Equal(new int?[] { ClassicSkills.Cyclone, ClassicSkills.Lunge, ClassicSkills.TwistingSlash }, ClassicSkills.Bar(dk, 903, leftWeaponTemplateId: 902).Take(3));
        Assert.Equal(ClassicSkills.Bar(dk, 903), ClassicSkills.Bar(dk, 903, leftWeaponTemplateId: 903)); // mesmo golpe: uma vez
        Assert.Equal((int?)ClassicSkills.Lunge, ClassicSkills.Bar(dk, null, leftWeaponTemplateId: 902)[0]);   // só a esquerda
        Assert.Equal(ClassicSkills.Bar(dk, 903), ClassicSkills.Bar(dk, 903, leftWeaponTemplateId: 902, leftWeaponHasSkill: false));

        var mg = ClassicSkills.Bar(CharacterClass.MagicGladiator, 1203, leftWeaponTemplateId: 903);
        Assert.Equal(10, mg.Count);
        Assert.Equal(new int?[] { ClassicSkills.PowerSlash, ClassicSkills.Cyclone, ClassicSkills.TwistingSlash, ClassicSkills.FireSlash }, mg.Take(4));
        Assert.Equal(10, ClassicSkills.Bar(CharacterClass.MagicGladiator, 1203).Count);

        var candidates = ClassicSkills.BarCandidates(dk, 903, leftWeaponTemplateId: 902);
        Assert.Equal(new[] { ClassicSkills.Cyclone, ClassicSkills.Lunge }, candidates.Take(2));
        Assert.Equal(ClassicSkills.BarCandidates(dk, 903), ClassicSkills.BarCandidates(dk, 903, leftWeaponTemplateId: null));
    }

    [Fact]
    public void DefenseSkill_NeedsARealShield_NotALeftWeapon()
    {
        Assert.False(DualWieldRules.ShieldGivesDefense([Worn(903, EquipmentSlot.WeaponRight), Worn(902, EquipmentSlot.WeaponLeft)]));
        Assert.False(DualWieldRules.ShieldGivesDefense([Worn(903, EquipmentSlot.WeaponRight)]));
        Assert.True(DualWieldRules.ShieldGivesDefense([Worn(903, EquipmentSlot.WeaponRight), Worn(3013, EquipmentSlot.WeaponLeft)]));
        Assert.False(DualWieldRules.ShieldGivesDefense([Worn(3013, EquipmentSlot.WeaponLeft, options: ItemOptions.WithSkill(0, false))]));
        Assert.False(DualWieldRules.ShieldGivesDefense([Worn(15, EquipmentSlot.WeaponLeft)])); // escudo sem a Defesa
    }
}
