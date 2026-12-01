using System;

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
        Flame = 1006, Twister = 1007, EvilSpirit = 1008, Hellfire = 1009, SoulBarrier = 1010;

    // Fairy Elf (orbes 61..66 com a Elf Lala)
    public const int Heal = 1101, GreaterDefense = 1102, GreaterDamage = 1103, TripleShot = 1104, Penetration = 1105, IceArrow = 1106;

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
        Flame => SkillShape.AtTarget,
        Twister or Penetration => SkillShape.Line,
        TripleShot => SkillShape.Cone,
        _ => type == SkillType.Aoe || skillId == DarkLordSkills.Earthquake ? SkillShape.AroundCaster : SkillShape.Single,
    };

    /// <summary>Atinge vários (tudo que não é alvo único)?</summary>
    public static bool HitsMany(int skillId, SkillType type) => ShapeOf(skillId, type) != SkillShape.Single;

    /// <summary>Precisa de um monstro como alvo/direção (alvo único, na área do alvo, em linha ou em leque)?</summary>
    public static bool NeedsTarget(int skillId, SkillType type) => ShapeOf(skillId, type) != SkillShape.AroundCaster;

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

    /// <summary>Preço do pergaminho/orbe: cresce com a Energia (ou o nível) que a habilidade pede.</summary>
    public static long Price(SkillTemplate s)
    {
        var need = Math.Max(s.RequiredAttributeAmount, s.UnlockLevel);
        return Math.Max(3_000, (long)need * need * 3);
    }
}
