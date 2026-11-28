namespace MuClassicEvolution.Server.Persistence;

public readonly record struct SkillTemplate(
    int SkillId, string Name, SkillType Type, CharacterClass Class, int UnlockLevel,
    AttributeType RequiredAttribute, int RequiredAttributeAmount,
    double ManaCostFraction, double DamageMultiplier, double PvpDamageReduction,
    int CooldownBaseMs, double AgCostFraction = 0);

/// <summary>
/// Catálogo das 48 habilidades das 8 classes modernas (decisões #36/#37/#39,
/// Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md). Etapa 4b: só dados — nenhuma habilidade é
/// usável em combate ainda (falta o opcode/SkillService da Etapa 4e). Requisito de atributo
/// (decisão #37) é sempre o atributo principal da própria classe, igual nas 6 habilidades.
/// </summary>
public static class SkillCatalog
{
    public static readonly Dictionary<int, SkillTemplate> Templates = BuildCatalog();

    private static SkillTemplate Basic(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Basic, cls, 1, attr, 1, ManaCostFraction: 0.05, DamageMultiplier: 1.0, PvpDamageReduction: 0, CooldownBaseMs: 1000);

    private static SkillTemplate Aoe(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Aoe, cls, 60, attr, 60, ManaCostFraction: 0.12, DamageMultiplier: 0.7, PvpDamageReduction: 0, CooldownBaseMs: 6000);

    private static SkillTemplate Mobility(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Mobility, cls, 120, attr, 120, ManaCostFraction: 0.10, DamageMultiplier: 0.5, PvpDamageReduction: 0, CooldownBaseMs: 10000);

    private static SkillTemplate Buff(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Buff, cls, 180, attr, 180, ManaCostFraction: 0.15, DamageMultiplier: 0, PvpDamageReduction: 0, CooldownBaseMs: 20000);

    private static SkillTemplate Advanced(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Advanced, cls, 250, attr, 250, ManaCostFraction: 0.18, DamageMultiplier: 1.1, PvpDamageReduction: 0.40, CooldownBaseMs: 15000, AgCostFraction: 0.30);

    private static SkillTemplate Signature(int id, string name, CharacterClass cls, AttributeType attr) =>
        new(id, name, SkillType.Signature, cls, 350, attr, 350, ManaCostFraction: 0.30, DamageMultiplier: 1.15, PvpDamageReduction: 0.50, CooldownBaseMs: 45000, AgCostFraction: 0.60);

    private static Dictionary<int, SkillTemplate> BuildCatalog()
    {
        var skills = new List<SkillTemplate>
        {
            // Grow Lancer (STR)
            Basic(101, "Golpe Rápido", CharacterClass.GrowLancer, AttributeType.Strength),
            Aoe(102, "Giro de Lâminas", CharacterClass.GrowLancer, AttributeType.Strength),
            Mobility(103, "Investida Ágil", CharacterClass.GrowLancer, AttributeType.Strength),
            Buff(104, "Postura Defensiva", CharacterClass.GrowLancer, AttributeType.Strength),
            Advanced(105, "Combo de Três Golpes", CharacterClass.GrowLancer, AttributeType.Strength),
            Signature(106, "Dança das Lâminas", CharacterClass.GrowLancer, AttributeType.Strength),

            // Rune Mage (ENE)
            Basic(201, "Impacto Rúnico", CharacterClass.RuneMage, AttributeType.Energy),
            Aoe(202, "Explosão de Runas", CharacterClass.RuneMage, AttributeType.Energy),
            Mobility(203, "Passo Arcano", CharacterClass.RuneMage, AttributeType.Energy),
            Buff(204, "Escudo Rúnico", CharacterClass.RuneMage, AttributeType.Energy),
            Advanced(205, "Maça Imbuída", CharacterClass.RuneMage, AttributeType.Energy),
            Signature(206, "Fúria das Runas", CharacterClass.RuneMage, AttributeType.Energy),

            // Slayer (STR)
            Basic(301, "Corte Veloz", CharacterClass.Slayer, AttributeType.Strength),
            Aoe(302, "Lâmina Giratória", CharacterClass.Slayer, AttributeType.Strength),
            Mobility(303, "Avanço Fulminante", CharacterClass.Slayer, AttributeType.Strength),
            Buff(304, "Fúria de Combate", CharacterClass.Slayer, AttributeType.Strength),
            Advanced(305, "Sequência Mortal", CharacterClass.Slayer, AttributeType.Strength),
            Signature(306, "Execução do Caçador", CharacterClass.Slayer, AttributeType.Strength),

            // Gun Crusher (ENE)
            Basic(401, "Tiro Certeiro", CharacterClass.GunCrusher, AttributeType.Energy),
            Aoe(402, "Rajada Explosiva", CharacterClass.GunCrusher, AttributeType.Energy),
            Mobility(403, "Salto Tático", CharacterClass.GunCrusher, AttributeType.Energy),
            Buff(404, "Mira Calibrada", CharacterClass.GunCrusher, AttributeType.Energy),
            Advanced(405, "Tiro Perfurante", CharacterClass.GunCrusher, AttributeType.Energy),
            Signature(406, "Chuva de Plasma", CharacterClass.GunCrusher, AttributeType.Energy),

            // White Wizard (ENE)
            Basic(501, "Raio de Luz", CharacterClass.WhiteWizard, AttributeType.Energy),
            Aoe(502, "Pilar Sagrado", CharacterClass.WhiteWizard, AttributeType.Energy),
            Mobility(503, "Passo Celestial", CharacterClass.WhiteWizard, AttributeType.Energy),
            Buff(504, "Bênção da Luz", CharacterClass.WhiteWizard, AttributeType.Energy),
            Advanced(505, "Lança de Luz", CharacterClass.WhiteWizard, AttributeType.Energy),
            Signature(506, "Juízo Divino", CharacterClass.WhiteWizard, AttributeType.Energy),

            // Illusion Knight (STR)
            Basic(601, "Corte Ilusório", CharacterClass.IllusionKnight, AttributeType.Strength),
            Aoe(602, "Névoa Cortante", CharacterClass.IllusionKnight, AttributeType.Strength),
            Mobility(603, "Clone Evasivo", CharacterClass.IllusionKnight, AttributeType.Strength),
            Buff(604, "Máscara da Ilusão", CharacterClass.IllusionKnight, AttributeType.Strength),
            Advanced(605, "Golpe Espelhado", CharacterClass.IllusionKnight, AttributeType.Strength),
            Signature(606, "Dança dos Espelhos", CharacterClass.IllusionKnight, AttributeType.Strength),

            // Alchemist (ENE)
            Basic(701, "Arremesso de Elixir", CharacterClass.Alchemist, AttributeType.Energy),
            Aoe(702, "Nuvem Tóxica", CharacterClass.Alchemist, AttributeType.Energy),
            Mobility(703, "Fuga Alquímica", CharacterClass.Alchemist, AttributeType.Energy),
            Buff(704, "Elixir de Potência", CharacterClass.Alchemist, AttributeType.Energy),
            Advanced(705, "Explosão Instável", CharacterClass.Alchemist, AttributeType.Energy),
            Signature(706, "Transmutação Caótica", CharacterClass.Alchemist, AttributeType.Energy),

            // Lemuria (ENE)
            Basic(801, "Esfera Arcana", CharacterClass.Lemuria, AttributeType.Energy),
            Aoe(802, "Tempestade de Esferas", CharacterClass.Lemuria, AttributeType.Energy),
            Mobility(803, "Deslocamento Etéreo", CharacterClass.Lemuria, AttributeType.Energy),
            Buff(804, "Vínculo de Lemuria", CharacterClass.Lemuria, AttributeType.Energy),
            Advanced(805, "Orbe Perfurante", CharacterClass.Lemuria, AttributeType.Energy),
            Signature(806, "Convergência Arcana", CharacterClass.Lemuria, AttributeType.Energy),
        };

        return skills.ToDictionary(s => s.SkillId);
    }
}
