namespace MuClassicEvolution.Server.Persistence;

/// <summary>Efeito de um Buff (decisão #37/#47, SKILLS_CLASSES_MODERNAS_LVL400.md §4).</summary>
public enum BuffEffectType
{
    /// <summary>Grow Lancer "Postura Defensiva" — % a mais na defesa física própria.</summary>
    PhysicalDefensePercent,

    /// <summary>Slayer "Fúria de Combate" — % de redução no cooldown de ataque normal.</summary>
    AttackCooldownReductionPercent,

    /// <summary>Gun Crusher "Mira Calibrada" — % a mais de taxa de acerto: reduz a chance de errar
    /// de quem ataca contra o alvo buffado (decisão #51, <see cref="CombatFormulas.RollsMiss"/>).</summary>
    AccuracyPercent,

    /// <summary>Illusion Knight "Máscara da Ilusão" — % a mais de evasão: aumenta a chance de quem
    /// ataca o alvo buffado errar completamente (decisão #51, <see cref="CombatFormulas.RollsMiss"/>).</summary>
    EvasionPercent,

    /// <summary>Alchemist/Lemuria — % a mais de dano causado (próprio ou de grupo).</summary>
    DamagePercent,

    /// <summary>Rune Mage "Escudo Rúnico" — instantâneo, não tem duração (ver BuffEffectCatalog).</summary>
    ShieldDefenseRestorePercent,

    /// <summary>White Wizard "Bênção da Luz" — instantâneo, não tem duração (ver BuffEffectCatalog).</summary>
    InstantHealPercent,

    /// <summary>Dark Lord "Aumentar Dano Crítico" (decisão #82) — % a mais no dano dos golpes críticos (party).</summary>
    CriticalDamagePercent,

    /// <summary>Fairy Elf "Defesa Maior" (decisão #84) — defesa a mais, valor fixo (vem da Energia da elfa).</summary>
    DefenseFlat,

    /// <summary>Fairy Elf "Dano Maior" (decisão #84) — dano a mais em cada golpe, valor fixo (vem da Energia da elfa).</summary>
    DamageFlat,

    /// <summary>Dark Wizard "Barreira de Alma" (decisão #84) — fração do dano recebido que a barreira segura, gastando MP.</summary>
    SoulBarrier,

    /// <summary>Dark Knight "Fortaleza Maior" (decisão #85) — % a mais no HP máximo (você e a party perto).</summary>
    MaxHpPercent,

    /// <summary>Fairy Elf "Flecha Infinita" (decisão #87) — os tiros não gastam flecha.</summary>
    InfiniteArrows,

    /// <summary>Dark Knight "Defesa" do escudo (decisão #107) — fração a menos de dano recebido.</summary>
    DamageTakenReduction,
}
