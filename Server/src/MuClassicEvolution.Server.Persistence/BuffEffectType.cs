namespace MuClassicEvolution.Server.Persistence;

/// <summary>Efeito de um Buff (decisão #37/#47, SKILLS_CLASSES_MODERNAS_LVL400.md §4).</summary>
public enum BuffEffectType
{
    /// <summary>Grow Lancer "Postura Defensiva" — % a mais na defesa física própria.</summary>
    PhysicalDefensePercent,

    /// <summary>Slayer "Fúria de Combate" — % de redução no cooldown de ataque normal.</summary>
    AttackCooldownReductionPercent,

    /// <summary>Gun Crusher "Mira Calibrada" — % a mais de taxa de acerto. Armazenado, mas ainda
    /// sem efeito real em combate (TaxaDeAcerto/TaxaDeEsquiva não estão ligadas a ComputeDamage).</summary>
    AccuracyPercent,

    /// <summary>Illusion Knight "Máscara da Ilusão" — % a mais de evasão. Mesma pendência do acerto.</summary>
    EvasionPercent,

    /// <summary>Alchemist/Lemuria — % a mais de dano causado (próprio ou de grupo).</summary>
    DamagePercent,

    /// <summary>Rune Mage "Escudo Rúnico" — instantâneo, não tem duração (ver BuffEffectCatalog).</summary>
    ShieldDefenseRestorePercent,

    /// <summary>White Wizard "Bênção da Luz" — instantâneo, não tem duração (ver BuffEffectCatalog).</summary>
    InstantHealPercent,
}
