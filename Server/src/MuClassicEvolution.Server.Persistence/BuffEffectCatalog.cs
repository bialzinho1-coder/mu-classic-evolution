using System.Collections.Generic;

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

        // Dark Knight "Fortaleza Maior" (decisão #85): HP máximo a mais pra você e a party perto — força e duração pela
        // Vitalidade/Energia (ClassicSkills); este é o mínimo.
        [909] = new(BuffEffectType.MaxHpPercent, 0.12, 60, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),
        [911] = new(BuffEffectType.DamageTakenReduction, 0.50, 4, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false), // #107: Defesa

        // Decisão #84 — as do original. Os valores aqui são o mínimo: a força e a duração de verdade saem da
        // Energia (e Agilidade) de quem lança (ClassicSkills).
        // Dark Wizard "Barreira de Alma": segura parte do dano gastando MP — party por perto.
        [1010] = new(BuffEffectType.SoulBarrier, 0.10, 60, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),
        // Fairy Elf "Cura", "Defesa Maior" e "Dano Maior": num jogador (o que estiver sob o mouse) ou nela mesma.
        [1101] = new(BuffEffectType.InstantHealPercent, 0, 0, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: true),
        [1102] = new(BuffEffectType.DefenseFlat, 12, ClassicSkills.ElfBuffSeconds, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),
        // Decisão #87: Flecha Infinita — 10 minutos sem gastar flecha.
        [1108] = new(BuffEffectType.InfiniteArrows, 1, QuestRules.InfinityArrowSeconds, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),
        [1103] = new(BuffEffectType.DamageFlat, 28, ClassicSkills.ElfBuffSeconds, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),


        // Dark Lord "Comando de Guerra": +15% dano de todos os aliados no raio, 15s (decisão #50)
        // — mais fraco que o 20% de Lemuria, que continua sendo a especialista em buff de dano em
        // grupo (mesmo critério já usado para o Alchemist, decisão #47).
        // Decisão #82: virou "Aumentar Dano Crítico" do original — a força e a duração de verdade saem do
        // Comando e da Energia (DarkLordSkills.CriticalDamageBonus/Seconds); estes valores são o mínimo.
        [1304] = new(BuffEffectType.CriticalDamagePercent, 0.10, 60, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Summoner "Pacto Sombrio": +15% dano de todos os aliados no raio, 15s (decisão #50).
        [1404] = new(BuffEffectType.DamagePercent, 0.15, 15, IsGroupScope: true, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Rage Fighter "Fúria Interior": -20% no cooldown de ataque normal, 15s (decisão #50).
        [1504] = new(BuffEffectType.AttackCooldownReductionPercent, 0.20, 15, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: false),

        // Crusader "Vida Crescente": cura instantânea de 20% do HP máximo — só o próprio (decisão
        // #50), diferente da Bênção da Luz (White Wizard, 15% mas em grupo); mais forte por ser
        // só individual.
        [1604] = new(BuffEffectType.InstantHealPercent, 0.20, 0, IsGroupScope: false, IsInstantShieldRestore: false, IsInstantHeal: true),
    };
}
