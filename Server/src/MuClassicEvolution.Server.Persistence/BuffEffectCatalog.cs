namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Efeito de cada um dos 8 Buffs (decisão #37/#47, SKILLS_CLASSES_MODERNAS_LVL400.md §4). As
/// duas instantâneas (Escudo Rúnico, Bênção da Luz) têm <c>DurationSeconds=0</c> — não entram no
/// <see cref="BuffEffectType"/> de duração, são aplicadas uma vez e não precisam expirar.
/// </summary>
public readonly record struct BuffEffectDefinition(
    BuffEffectType EffectType, double Magnitude, int DurationSeconds, bool IsGroupScope, bool IsInstantShieldRestore, bool IsInstantHeal);

public static class BuffEffectCatalog
{
    public static readonly Dictionary<int, BuffEffectDefinition> Definitions = new()
    {
        // Grow Lancer "Postura Defensiva": +30% defesa física própria, 15s.
        [104] = new(BuffEffectType.PhysicalDefensePercent, 0.30, 15, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Rune Mage "Escudo Rúnico": +50% do Shield Defense máximo atual, instantâneo (decisão #47
        // esclarece: é uma recarga pontual de SD, não um multiplicador temporário — ver §3 do
        // catálogo de habilidades; o SD não tem mecanismo de "regenerar até um teto maior"
        // temporário, então um multiplicador que depois precisa ser "desfeito" na expiração seria
        // mais confuso e frágil do que uma recarga direta).
        [204] = new(BuffEffectType.ShieldDefenseRestorePercent, 0.50, 0, IsGroupScope: false, IsInstantShieldRestore: true, IsInstantHeal: false),

        // Slayer "Fúria de Combate": -20% no cooldown de ataque normal, 15s.
        [304] = new(BuffEffectType.AttackCooldownReductionPercent, 0.20, 15, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Gun Crusher "Mira Calibrada": +15% taxa de acerto, 15s.
        [404] = new(BuffEffectType.AccuracyPercent, 0.15, 15, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),

        // White Wizard "Bênção da Luz": cura instantânea de 15% do HP máximo de cada aliado no raio.
        [504] = new(BuffEffectType.InstantHealPercent, 0.15, 0, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: true),

        // Illusion Knight "Máscara da Ilusão": +20% chance de esquiva, 15s.
        [604] = new(BuffEffectType.EvasionPercent, 0.20, 15, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Alchemist "Elixir de Potência": +15% dano de todos os aliados no raio, 15s.
        [704] = new(BuffEffectType.DamagePercent, 0.15, 15, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Lemuria "Vínculo de Lemuria": +20% dano de todos os aliados no raio, 15s.
        [804] = new(BuffEffectType.DamagePercent, 0.20, 15, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),
    };
}
