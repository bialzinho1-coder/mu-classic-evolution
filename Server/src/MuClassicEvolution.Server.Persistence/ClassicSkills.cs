using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Formato do golpe de uma habilidade (decisão #84).</summary>
public enum SkillShape
{
    /// <summary>Só o alvo.</summary>
    Single,
    /// <summary>Todos em volta de quem lançou (Espírito Maligno, Fogo Infernal, Terremoto…).</summary>
    AroundCaster,
    /// <summary>Todos em volta do alvo (Chama).</summary>
    AtTarget,
    /// <summary>Uma faixa reta de quem lançou na direção do alvo (Tornado, Penetração).</summary>
    Line,
    /// <summary>Um leque estreito na frente, até 3 alvos (Tiro Triplo).</summary>
    Cone,
}

/// <summary>
/// Habilidades do original do mago e da elfa (decisão #84, Era 8b): ids, formato do golpe, efeitos
/// especiais (gelo, congelar, teleporte, cura, buffs em outros jogadores, Barreira de Alma) e as
/// contas de cada efeito. Os números do original vêm da referência de leitura das versões clássicas
/// do OpenMU (licença MIT); os que não existem lá estão marcados como "próprio". Arquivo
/// compartilhado com o cliente.
/// </summary>
public static class ClassicSkills
{
    // Dark Wizard (pergaminhos 51..60 com a Pasi)
    public const int EnergyBall = 1001, FireBall = 1002, Lightning = 1003, Teleport = 1004, Ice = 1005,
        Flame = 1006, Twister = 1007, EvilSpirit = 1008, Hellfire = 1009, SoulBarrier = 1010,
        // Decisão #113: as que faltavam (OpenMU Version075; Cometa e Inferno do Season 1).
        Poison = 1011, Meteorite = 1012, PowerWave = 1013, AquaBeam = 1014, Cometfall = 1015, Inferno = 1016;

    /// <summary>Decisão #113: veneno do original — 3% do HP atual a cada 3 s, por 20 s (6 vezes).</summary>
    public const double PoisonFraction = 0.03, PoisonTickSeconds = 3, PoisonSeconds = 20;

    /// <summary>Decisão #113: chance de envenenar/gelar, como no original — 1 / (resistência + 1).</summary>
    public static bool ResistRoll(int resistance, double roll) => resistance < 255 && roll < 1.0 / (resistance + 1);

    // Fairy Elf (orbes 61..66 com a Elf Lala)
    public const int Heal = 1101, GreaterDefense = 1102, GreaterDamage = 1103, TripleShot = 1104, Penetration = 1105, IceArrow = 1106;

    // Dark Knight (decisão #85): 901..905 golpes da arma; 906..909 orbes. Magic Gladiator: 1201 (arma), 1202 (orbe).
    public const int FallingSlash = 901, Lunge = 902, Uppercut = 903, Cyclone = 904, Slash = 905,
        TwistingSlash = 906, RagefulBlow = 907, DeathStab = 908, GreaterFortitude = 909, PowerSlash = 1201, FireSlash = 1202,
        Impale = 910, Defense = 911; // decisão #107: Empalar (lanças) e Defesa (escudo)

    /// <summary>Uma casa do original: 10 unidades do mapa, 1,2 m.</summary>
    public const float TileUnits = 10f, TileMeters = 1.2f;

    /// <summary>
    /// Golpes de alvo escolhido do Dark Knight (os de arma e o Golpe Mortal): alcance do original, em casas (ficha das habilidades; OpenMU
    /// <c>SkillsInitializer</c>). O herói vai até o alvo antes de soltar o golpe. As outras habilidades devolvem nulo.
    /// </summary>
    public static int? WeaponStrikeTiles(int skillId) => skillId switch
    {
        FallingSlash or Impale => 3,
        Lunge or Uppercut or Cyclone or Slash or DeathStab => 2,
        _ => null,
    };

    /// <summary>Alcances em unidades do mapa (≈ 8,3 por metro).</summary>
    public const float AtTargetRadius = 25f, LineHalfWidth = 10f, LineLength = 75f, ConeLength = 70f, ConeHalfAngleDegrees = 30f;

    /// <summary>Teleporte: até 50 unidades (6 m), o mesmo que o original e que um passo de movimento no servidor.</summary>
    public const float TeleportRange = 50f;

    /// <summary>Cura e buffs da elfa: alcance até o outro jogador (8,4 m, o mesmo das habilidades).</summary>
    public const float AllyRange = 70f;

    public const int TripleShotTargets = 3;

    /// <summary>Formato do golpe. As habilidades em área de antes (tipo Área e o Terremoto) continuam "em volta".</summary>
    public static SkillShape ShapeOf(int skillId, SkillType type) => skillId switch
    {
        Flame or Cometfall => SkillShape.AtTarget, // #113: o Cometa cai na área do alvo
        Twister or Penetration or PowerSlash or AquaBeam => SkillShape.Line, // #113: o Raio Aquático vai em linha
        FireSlash => SkillShape.AtTarget,
        TripleShot => SkillShape.Cone,
        _ => type == SkillType.Aoe || skillId == DarkLordSkills.Earthquake ? SkillShape.AroundCaster : SkillShape.Single,
    };

    /// <summary>Atinge vários (tudo que não é alvo único)?</summary>
    public static bool HitsMany(int skillId, SkillType type) => ShapeOf(skillId, type) != SkillShape.Single;

    /// <summary>Precisa de um monstro como alvo/direção (alvo único, na área do alvo, em linha ou em leque)?</summary>
    public static bool NeedsTarget(int skillId, SkillType type) => ShapeOf(skillId, type) != SkillShape.AroundCaster;

    /// <summary>
    /// Pedido do Diretor (2026-12-09): a habilidade "em volta de quem lança" sai no ar mesmo sem ninguém na área, como no
    /// original — toca, gasta MP/AG e entra em recarga, mas não acerta nada. As que precisam de alvo continuam pedindo alvo.
    /// </summary>
    public static bool CastsIntoAir(int skillId, SkillType type, int monstersInArea, int playersInArea) =>
        !NeedsTarget(skillId, type) && monstersInArea == 0 && playersInArea == 0;

    /// <summary>
    /// O que o golpe faz além do dano. No ar (<see cref="CastsIntoAir"/>) não acertou nada: não conta no Combo (#87), não gasta
    /// a arma (#89) nem a flecha (#79). Custo e recarga valem sempre.
    /// </summary>
    public readonly record struct CastSideEffects(bool CountsForCombo, bool WearsWeapon, bool SpendsArrow);

    public static CastSideEffects SideEffects(bool intoAir) => intoAir ? new(false, false, false) : new(true, true, true);

    /// <summary>Recusa do golpe no ar dentro da cidade (Diretor, 2026-12-09: "Só fora").</summary>
    public const string TownAirCastRefusal = "Não dá pra atacar dentro da cidade.";

    /// <summary>
    /// Diretor, 2026-12-09: o golpe no ar (<see cref="CastsIntoAir"/>) só sai fora da cidade. Na zona segura
    /// (<see cref="PkRules.IsSafe"/>) ele é recusado antes de cobrar MP/AG e recarga. Com alguém na área nada muda: quem está
    /// na borda da cidade segue acertando o monstro de fora, como antes. Mapas sem cidade (eventos, Chaos Castle, cerco) nunca recusam.
    /// </summary>
    public static string? AirCastProblem(bool intoAir, int mapId, float x, float y) =>
        intoAir && PkRules.IsSafe(mapId, x, y) ? TownAirCastRefusal : null;

    /// <summary>
    /// O monstro em (mx, my) é atingido? (cx, cy) = quem lançou, (tx, ty) = o alvo escolhido.
    /// <paramref name="areaRadius"/> é o raio do "em volta de quem lançou".
    /// </summary>
    public static bool InShape(SkillShape shape, float cx, float cy, float tx, float ty, float mx, float my, float areaRadius)
    {
        switch (shape)
        {
            case SkillShape.AroundCaster:
                return Dist(cx, cy, mx, my) <= areaRadius;
            case SkillShape.AtTarget:
                return Dist(tx, ty, mx, my) <= AtTargetRadius;
            case SkillShape.Line:
            case SkillShape.Cone:
            {
                var (dx, dy) = (tx - cx, ty - cy);
                var length = MathF.Sqrt(dx * dx + dy * dy);
                if (length < 0.01f) return Dist(cx, cy, mx, my) <= LineHalfWidth;
                (dx, dy) = (dx / length, dy / length);
                var (rx, ry) = (mx - cx, my - cy);
                var along = rx * dx + ry * dy;
                if (along < -2f) return false;
                if (shape == SkillShape.Line)
                    return along <= LineLength && MathF.Abs(rx * dy - ry * dx) <= LineHalfWidth;
                var distance = MathF.Sqrt(rx * rx + ry * ry);
                if (distance > ConeLength) return false;
                if (distance < 6f) return true;
                return along / distance >= MathF.Cos(ConeHalfAngleDegrees * MathF.PI / 180f);
            }
            default:
                return false;
        }
    }

    private static float Dist(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    // --- efeitos especiais --------------------------------------------------------------------

    /// <summary>Gelo: o monstro anda pela metade por 10 s (original: 10 s).</summary>
    public const double IceSlowSeconds = 10;
    public const float IceSlowFactor = 0.5f;

    /// <summary>Flecha de Gelo: o monstro fica parado (nem anda nem ataca) por 7 s (original: 7 s).</summary>
    public const double IceArrowFreezeSeconds = 7;

    /// <summary>Habilidades que se usam num jogador (o que está sob o mouse) ou em si mesmo.</summary>
    public static bool TargetsAlly(int skillId) => skillId is Heal or GreaterDefense or GreaterDamage;

    /// <summary>Cura do original: 5 + Energia/5 de HP.</summary>
    public static int HealAmount(int energy) => 5 + energy / 5;

    /// <summary>
    /// Defesa Maior do original: +(2 + Energia/8) na defesa, por 60 s. Aqui a defesa da Agilidade é 6 vezes a
    /// do original (o DK do original tem Agilidade/6; aqui, a Agilidade inteira), então o bônus também.
    /// </summary>
    public static int GreaterDefenseBonus(int energy) => (int)((2 + energy / 8.0) * 6);

    /// <summary>Dano Maior do original: +(3 + Energia/7) de dano, por 60 s — na escala de dano do jogo (× 9,6).</summary>
    public static int GreaterDamageBonus(int energy) => (int)((3 + energy / 7.0) * ClassFormulas.DamageScale);

    public const int ElfBuffSeconds = 60;

    /// <summary>Barreira de Alma do original: tira 10% + Agilidade/50% + Energia/200% do dano (até 90%).</summary>
    public static double SoulBarrierReduction(int energy, int agility) => Math.Min(0.9, 0.10 + agility / 5000.0 + energy / 20000.0);

    /// <summary>Barreira de Alma: dura 60 s + Energia/40 s.</summary>
    public static int SoulBarrierSeconds(int energy) => 60 + energy / 40;

    /// <summary>Barreira de Alma: cada golpe segurado custa 2% do MP máximo (sem MP, não segura).</summary>
    public const double SoulBarrierManaToll = 0.02;

    /// <summary>Dano que passa pela Barreira e o MP que ela gasta (sem MP suficiente, não protege).</summary>
    public static (int Damage, int ManaSpent) ApplySoulBarrier(int damage, double reduction, int currentMana, int maxMana)
    {
        if (reduction <= 0) return (damage, 0);
        var toll = Math.Max(1, (int)(maxMana * SoulBarrierManaToll));
        if (currentMana < toll) return (damage, 0);
        return (Math.Max(1, (int)Math.Round(damage * (1 - reduction))), toll);
    }

    /// <summary>Destino do Teleporte (nulo = longe demais).</summary>
    public static string? TeleportProblem(int fromX, int fromY, int toX, int toY) =>
        Dist(fromX, fromY, toX, toY) > TeleportRange + 0.5f ? "Longe demais pro Teleporte." : null;

    // --- Dark Knight e Magic Gladiator (decisão #85) ------------------------------------------

    /// <summary>
    /// Golpe que a arma dá (como no original, cada arma traz o seu). As armas de hoje são de teste: a lâmina inicial do DK
    /// sem golpe (a Espada Curta do original também não tinha), as espadas do DK por tier, o machado e as espadas do MG.
    /// </summary>
    public static int? WeaponSkill(int weaponTemplateId) => weaponTemplateId switch
    {
        45 => FallingSlash,            // Machado do Dragão do Caos — machados dão o Golpe Descendente
        901 => Uppercut,               // Lâmina do Recruta (como a Espada do Assassino)
        902 => Lunge,                  // Espada Longa Temperada (como o Gládio)
        903 => Cyclone,                // Lâmina do Cavaleiro Negro (como a Lâmina)
        904 => Slash,                  // Espada Soberana das Trevas (como a Espada Gigante)
        >= 1201 and <= 1204 => PowerSlash, // espadas do MG
        >= 25 and <= 27 => Impale,   // decisão #107: lanças dão o Empalar
        _ => null,
    };

    public static bool IsWeaponSkill(int skillId) => skillId is >= FallingSlash and <= Slash or PowerSlash or Impale;

    /// <summary>Armas que dão o golpe (pra dica "vem com…").</summary>
    public static string WeaponSkillSource(int skillId) => skillId switch
    {
        FallingSlash => "machados",
        Uppercut => "a Lâmina do Recruta",
        Lunge => "a Espada Longa Temperada",
        Cyclone => "a Lâmina do Cavaleiro Negro",
        Slash => "a Espada Soberana das Trevas",
        PowerSlash => "as espadas do Magic Gladiator",
        Impale => "as lanças",
        Defense => "o escudo (do Broquel ao Escudo do Dragão, com a opção Skill)",
        _ => "uma arma",
    };

    /// <summary>O que o Magic Gladiator pega emprestado: golpes da arma e o Golpe Giratório do DK, e as magias do mago (sem Teleporte nem Barreira).</summary>
    private static readonly HashSet<int> GladiatorBorrows =
        [FallingSlash, Lunge, Uppercut, Cyclone, Slash, Impale, TwistingSlash, FireBall, Lightning, Ice, Flame, Twister, EvilSpirit, Hellfire,
         Poison, Meteorite, PowerWave, AquaBeam, Cometfall, Inferno]; // #113

    /// <summary>Decisão #113: as magias que o MG pode pôr na barra (em ordem).</summary>
    private static readonly int[] GladiatorSpells = [FireBall, Lightning, Ice, Flame, Twister, EvilSpirit, Hellfire, Poison, Meteorite, PowerWave, AquaBeam, Cometfall, Inferno];

    /// <summary>Decisão #113: com mais habilidades que atalhos, as aprendidas vêm primeiro (na ordem), depois as que faltam aprender.</summary>
    private static IEnumerable<int> LearnedFirst(IEnumerable<int> ids, IReadOnlyCollection<int>? learned) =>
        learned is null ? ids : ids.OrderBy(id => learned.Contains(id) ? 0 : 1);

    /// <summary>A classe pode usar a habilidade?</summary>
    public static bool UsableBy(SkillTemplate skill, CharacterClass characterClass) =>
        skill.Class == characterClass || (characterClass == CharacterClass.MagicGladiator && GladiatorBorrows.Contains(skill.SkillId));

    /// <summary>
    /// Atalhos da barra (até 10). DK e MG: o 1º é o golpe da arma equipada (nulo = a arma não dá golpe), depois os
    /// de orbe/pergaminho. As outras classes: as habilidades da classe em ordem.
    /// </summary>
    /// <param name="leftWeaponTemplateId">Duas armas (Diretor, 2026-12-09): a arma da mão esquerda. Se ela dá um golpe diferente
    /// do da direita, ele entra logo depois (com a direita vazia, ele é o primeiro). Nulo = como antes.</param>
    public static List<int?> Bar(CharacterClass characterClass, int? weaponTemplateId, bool weaponHasSkill = true, bool shieldGivesDefense = false,
        IReadOnlyCollection<int>? learned = null, int? leftWeaponTemplateId = null, bool leftWeaponHasSkill = true)
    {
        var weapons = HandSkills(weaponTemplateId, weaponHasSkill, leftWeaponTemplateId, leftWeaponHasSkill); // decisão #107: arma sem a opção Skill não dá golpe
        return characterClass switch
        {
            CharacterClass.DarkKnight => shieldGivesDefense ? [.. weapons, TwistingSlash, GreaterFortitude, DeathStab, RagefulBlow, Defense]
                : [.. weapons, TwistingSlash, GreaterFortitude, DeathStab, RagefulBlow],
            CharacterClass.MagicGladiator => [.. weapons, TwistingSlash, FireSlash, .. LearnedFirst(GladiatorSpells, learned).Take(8 - weapons.Count).Select(id => (int?)id)],
            _ => LearnedFirst(SkillCatalog.Templates.Values.Where(s => s.Class == characterClass).OrderBy(s => s.SkillId).Select(s => s.SkillId), learned)
                .Take(10).Select(id => (int?)id).ToList(),
        };
    }

    /// <summary>
    /// Decisão #113: tudo que essa classe pode pôr na barra (pra escolher no atalho, como no original): o golpe da arma, as
    /// habilidades da classe e, no MG, as emprestadas — as aprendidas primeiro.
    /// </summary>
    public static List<int> BarCandidates(CharacterClass characterClass, int? weaponTemplateId, bool weaponHasSkill = true, bool shieldGivesDefense = false,
        IReadOnlyCollection<int>? learned = null, int? leftWeaponTemplateId = null, bool leftWeaponHasSkill = true)
    {
        var weapons = HandSkills(weaponTemplateId, weaponHasSkill, leftWeaponTemplateId, leftWeaponHasSkill).OfType<int>().ToList();
        IEnumerable<int> all = characterClass switch
        {
            CharacterClass.DarkKnight => shieldGivesDefense ? [TwistingSlash, GreaterFortitude, DeathStab, RagefulBlow, Defense] : [TwistingSlash, GreaterFortitude, DeathStab, RagefulBlow],
            CharacterClass.MagicGladiator => [TwistingSlash, FireSlash, .. GladiatorSpells],
            _ => SkillCatalog.Templates.Values.Where(s => s.Class == characterClass).OrderBy(s => s.SkillId).Select(s => s.SkillId),
        };
        var list = LearnedFirst(all, learned).ToList();
        list.InsertRange(0, weapons);
        return list;
    }

    /// <summary>
    /// Golpes das mãos (decisões #85/#107; duas armas, Diretor 2026-12-09): o da direita (ou nulo, que guarda o lugar como
    /// antes) e, se a esquerda dá um golpe diferente, ele também. Com a direita sem golpe e a esquerda com, fica só o da esquerda.
    /// </summary>
    public static List<int?> HandSkills(int? rightTemplateId, bool rightHasSkill, int? leftTemplateId, bool leftHasSkill)
    {
        var right = rightTemplateId is { } r && rightHasSkill ? WeaponSkill(r) : null;
        var left = leftTemplateId is { } l && leftHasSkill ? WeaponSkill(l) : null;
        if (left is null || left == right) return [right];
        return right is null ? [left] : [right, left];
    }

    /// <summary>Multiplicador do golpe: o do catálogo e, no Dark Knight, + Energia/1000 (como no original).</summary>
    public static double Multiplier(SkillTemplate skill, CharacterClass characterClass, int energy) =>
        skill.DamageMultiplier + (characterClass == CharacterClass.DarkKnight && skill.Class == CharacterClass.DarkKnight ? energy / 1000.0 : 0);

    /// <summary>Fortaleza Maior (valor próprio): +12% de HP + Vitalidade/100% + Energia/20% (até 60%), pra você e a party perto.</summary>
    public static double GreaterFortitudeBonus(int vitality, int energy) => Math.Min(0.6, 0.12 + vitality / 10000.0 + energy / 2000.0);

    /// <summary>Fortaleza Maior: dura 60 s + Energia/10 s.</summary>
    public static int GreaterFortitudeSeconds(int energy) => 60 + energy / 10;

    /// <summary>HP máximo com a Fortaleza Maior.</summary>
    public static int WithHpBonus(int maxHp, double bonus) => (int)(maxHp * (1 + Math.Max(0, bonus)));

    /// <summary>Preço do pergaminho/orbe: cresce com a Energia (ou o nível) que a habilidade pede.</summary>
    public static long Price(SkillTemplate s)
    {
        var need = Math.Max(s.RequiredAttributeAmount, s.UnlockLevel);
        return Math.Max(3_000, (long)need * need * 3);
    }
}
