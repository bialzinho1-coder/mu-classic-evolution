using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Duas armas na mão, como no original (Diretor, 2026-12-09: "Coloca as duas espadas como. O original";
/// levantamento em Documentation/Reports/2026-12-09_duas_armas/LEVANTAMENTO.md). Referência de leitura, sem código
/// copiado: OpenMU (licença MIT) — quem pode (<c>ClassDarkKnight.cs</c>, <c>ClassMagicGladiator.cs</c>), que arma
/// (<c>Version095d/Items/Weapons.cs</c>: espada, machado ou maça de largura 1), o dano (<c>CharacterClassInitialization.cs</c>
/// e <c>AttackableExtensions.cs</c>: média das duas armas, × 0,55 dobrado = × 1,1) e o desgaste (<c>ItemExtensions.cs</c>:
/// uma das duas, sorteada).
/// <para>
/// A parte de cima (modelo e classe) não depende do banco e pode ser vinculada ao cliente; a de baixo usa a entidade
/// <see cref="Item"/> e só existe no servidor.
/// </para>
/// </summary>
public static class DualWieldRules
{
    /// <summary>
    /// O ataque físico inteiro (parte dos atributos + a média das duas armas) com duas armas: no original o dano base
    /// fica × 0,55 e o golpe dobra (55% + 55% = 110%). A habilidade soma o próprio dano por fora, sem o bônus.
    /// </summary>
    public const double DualMultiplier = 1.1;

    /// <summary>Machado do Dragão do Caos: duas colunas na mochila — não faz par com outra arma (Diretor, 2026-12-09).</summary>
    public const int ChaosDragonAxe = 45;

    /// <summary>
    /// Armas de uma mão do tipo espada, machado ou maça que vão na mão esquerda. O catálogo não guarda a família da
    /// arma, por isso a lista é explícita. Ficam de fora: espadão e lanças (duas mãos, <see cref="ItemCatalog.IsTwoHanded"/>),
    /// arcos, cajados, cetros, o Machado do Dragão do Caos (45) e as armas das classes que não usam duas armas.
    /// </summary>
    private static readonly HashSet<int> LeftHandWeapons =
    [
        1,                      // Espada Curta (a arma inicial)
        901, 902, 903,          // espadas de uma mão do Dark Knight (a 904 é o espadão, de duas mãos)
        1201, 1202, 1203, 1204, // espadas do Magic Gladiator
    ];

    /// <summary>
    /// Quem usa duas armas: Dark Knight e Magic Gladiator, como no clássico. As evoluções (Blade Knight, Duel Master)
    /// são a mesma <see cref="CharacterClass"/> com a missão feita (<c>QuestState</c>), então já entram aqui.
    /// </summary>
    public static bool CanDualWield(CharacterClass characterClass) =>
        characterClass is CharacterClass.DarkKnight or CharacterClass.MagicGladiator;

    /// <summary>Arma que pode fazer par (espada, machado ou maça de uma mão).</summary>
    public static bool IsPairableWeapon(int templateId) => LeftHandWeapons.Contains(templateId);

    /// <summary>A classe pode pôr essa arma na mão esquerda?</summary>
    public static bool CanGoInLeftHand(ItemTemplate template, CharacterClass characterClass) =>
        CanDualWield(characterClass) && template.Slot == EquipmentSlot.WeaponRight && IsPairableWeapon(template.TemplateId);

    /// <summary>É arma (e não escudo, flechas ou o corvo)? As armas são de <see cref="EquipmentSlot.WeaponRight"/> no catálogo, em qualquer mão que estejam.</summary>
    public static bool IsWeapon(int templateId) =>
        ItemCatalog.Templates.TryGetValue(templateId, out var t) && t.Slot == EquipmentSlot.WeaponRight;

    /// <summary>O item cabe nesse espaço, para essa classe (o espaço do catálogo, ou a mão esquerda para a arma que pode).</summary>
    public static bool FitsSlot(ItemTemplate template, EquipmentSlot slot, CharacterClass characterClass) =>
        ItemCatalog.FitsEquipmentSlot(template, slot) || (slot == EquipmentSlot.WeaponLeft && CanGoInLeftHand(template, characterClass));

    /// <summary>Por que essa arma não vai na mão esquerda (nulo = vai). Só para modelos de arma.</summary>
    public static string? LeftHandProblem(ItemTemplate template, CharacterClass characterClass) =>
        template.Slot != EquipmentSlot.WeaponRight ? null
        : !CanDualWield(characterClass) ? "Sua classe não usa arma na mão esquerda."
        : ItemCatalog.IsTwoHanded(template.TemplateId) ? $"{template.Name} usa as duas mãos."
        : !IsPairableWeapon(template.TemplateId) ? $"{template.Name} não vai na mão esquerda: só espada, machado ou maça de uma mão."
        : null;

    /// <summary>
    /// Quais das armas equipadas (direita primeiro) contam na conta (Diretor, 2026-12-09: "Se a arma tiver quebrada não conta
    /// na conta de bônus"): o par só vale com as duas inteiras. Com uma quebrada, conta só a inteira, em qualquer mão (sem
    /// o × 1,1, fora da média e do desgaste). Com as duas quebradas, fica a primeira, como uma arma quebrada sozinha hoje
    /// (dá 0 de dano de arma). Genérico para o cliente usar a mesma regra com os itens dele.
    /// </summary>
    public static List<T> CountingWeapons<T>(IReadOnlyList<T> weapons, Func<T, bool> isBroken)
    {
        if (weapons.Count <= 1) return weapons.ToList();
        var intact = weapons.Where(w => !isBroken(w)).ToList();
        if (intact.Count == weapons.Count) return weapons.ToList();
        return intact.Count > 0 ? [intact[0]] : [weapons[0]];
    }

#if !GODOT // a entidade Item e a ficha do personagem só existem no servidor

    /// <summary>Item quebrado (durabilidade 0, num item que gasta) — a mesma conta de <c>PlayerGear.Of</c>.</summary>
    public static bool IsBroken(Item item) => DurabilityRules.Max(item) > 0 && DurabilityRules.Current(item) <= 0;

    /// <summary>As armas que contam no golpe e no desgaste: a regra de classe e a de arma quebrada (<see cref="CountingWeapons{T}"/>).</summary>
    public static List<Item> CountingWeapons(IEnumerable<Item> items, CharacterClass characterClass)
    {
        var weapons = EquippedWeapons(items);
        if (weapons.Count > 1 && !CanDualWield(characterClass)) weapons = [weapons[0]];
        return CountingWeapons(weapons, IsBroken);
    }

    /// <summary>As armas equipadas (direita primeiro, depois a esquerda).</summary>
    public static List<Item> EquippedWeapons(IEnumerable<Item> items) => items
        .Where(i => i.EquippedSlot is EquipmentSlot.WeaponRight or EquipmentSlot.WeaponLeft && IsWeapon(i.TemplateId))
        .OrderBy(i => i.EquippedSlot == EquipmentSlot.WeaponRight ? 0 : 1)
        .ToList();

    /// <summary>Arco na mão direita (o tiro de longe e as flechas, decisão #78).</summary>
    public static bool HasBow(IEnumerable<Item> items) =>
        items.FirstOrDefault(i => i.EquippedSlot == EquipmentSlot.WeaponRight) is { } right && ArcheryRules.IsBow(right.TemplateId);

    /// <summary>O que as mãos dão ao golpe: o dano da arma (a média, com duas), o multiplicador do ataque físico e se é arco.</summary>
    public readonly record struct Hands(int WeaponDamage, double Multiplier, bool IsBow, int WeaponCount);

    /// <summary>
    /// Dano de arma do golpe. Sem arma: o valor de sempre (<see cref="CombatFormulas.PlaceholderWeaponDamage"/>). Com uma
    /// arma, em qualquer mão: igual a antes (um sorteio, com aprimoramento, Joia da Vida e durabilidade). Com duas, numa
    /// classe que pode: cada uma sorteia o seu dano (com o seu aprimoramento, Joia da Vida e durabilidade) e vale a média;
    /// o multiplicador é <see cref="DualMultiplier"/>. Classe que não pode (dado antigo ou estranho) usa só a primeira.
    /// Com uma das duas quebrada, é a conta de uma arma, só com a inteira (<see cref="CountingWeapons{T}"/>).
    /// </summary>
    public static Hands WeaponHands(IEnumerable<Item> items, CharacterClass characterClass, Random random)
    {
        var list = items as IReadOnlyCollection<Item> ?? items.ToList();
        var weapons = CountingWeapons(list, characterClass);
        if (weapons.Count == 0) return new Hands(CombatFormulas.PlaceholderWeaponDamage, 1, false, 0);
        var damages = weapons.Select(w => DurabilityRules.WeaponDamage(ItemCatalog.Templates[w.TemplateId], w, random)).ToList();
        return weapons.Count == 1
            ? new Hands(damages[0], 1, HasBow(list), 1)
            : new Hands(damages.Sum() / damages.Count, DualMultiplier, false, weapons.Count);
    }

    /// <summary>Ataque físico: a parte dos atributos + a arma, tudo × o multiplicador das duas armas (1 com uma arma ou nenhuma).</summary>
    public static int PhysicalAttack(Character character, Hands hands) =>
        (int)(CombatFormulas.PhysicalAttack(character.Class, character.TotalStrength, character.TotalAgility, character.TotalEnergy, hands.WeaponDamage, hands.IsBow)
              * hands.Multiplier);

    /// <summary>Ataque mágico (habilidade de Energia): a Energia + o dano de arma, sem o bônus das duas armas (no original ele é só do dano físico).</summary>
    public static int MagicAttack(Character character, Hands hands) =>
        CombatFormulas.MagicAttack(character.Class, character.TotalEnergy, hands.WeaponDamage);

    /// <summary>Qual arma gasta no golpe: a única, ou uma das duas, sorteada (como no original).</summary>
    public static Item? PickWeaponToWear(IReadOnlyList<Item> weapons, Random random) => weapons.Count switch
    {
        0 => null,
        1 => weapons[0],
        _ => weapons[random.Next(0, weapons.Count)],
    };

    public enum WeaponSkillCheck
    {
        Ok,
        NoWeapon,
        NoSkillOption,
    }

    /// <summary>
    /// Golpe da arma (decisões #85 e #107): vale se uma das armas equipadas, em qualquer mão, dá esse golpe e tem a opção
    /// Skill. Com duas armas de golpes diferentes, os dois ficam disponíveis.
    /// </summary>
    public static WeaponSkillCheck CheckWeaponSkill(IEnumerable<Item> equipped, int skillId)
    {
        var givers = EquippedWeapons(equipped).Where(w => ClassicSkills.WeaponSkill(w.TemplateId) == skillId).ToList();
        if (givers.Count == 0) return WeaponSkillCheck.NoWeapon;
        return givers.Any(w => ItemOptions.HasSkill(w.Options)) ? WeaponSkillCheck.Ok : WeaponSkillCheck.NoSkillOption;
    }

    /// <summary>A Defesa (decisão #107) vem de um escudo de verdade na mão esquerda, com a opção Skill — arma na esquerda não conta.</summary>
    public static bool ShieldGivesDefense(IEnumerable<Item> equipped) =>
        equipped.FirstOrDefault(i => i.EquippedSlot == EquipmentSlot.WeaponLeft) is { } left
        && ShieldRules.GivesDefense(left.TemplateId) && ItemOptions.HasSkill(left.Options);
#endif
}
