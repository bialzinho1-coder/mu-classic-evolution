using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

public readonly record struct SkillTemplate(
    int SkillId, string Name, SkillType Type, CharacterClass Class, int UnlockLevel,
    AttributeType RequiredAttribute, int RequiredAttributeAmount,
    double ManaCostFraction, double DamageMultiplier, double PvpDamageReduction,
    int CooldownBaseMs, double AgCostFraction = 0, int SkillDamage = 0, int ManaCost = 0, int AgCost = 0)
{
    /// <summary>AG que a habilidade gasta (decisão #105): o valor fixo do original ou, nas classes modernas, a fração do máximo.</summary>
    public int AgCostFor(int maxAg) => AgCost > 0 ? AgCost : (int)(maxAg * AgCostFraction);

    /// <summary>MP gasto: o valor fixo do original (mago e elfa, decisão #84) ou a fração do MP máximo (as outras).</summary>
    public int ManaCostFor(int maxMp) => ManaCost > 0 ? ManaCost : (int)(maxMp * ManaCostFraction);

    /// <summary>Dano próprio da magia/tiro do original, somado ao ataque — na escala de dano do jogo (decisão #84).</summary>
    public int BonusDamage => (int)(SkillDamage * ClassFormulas.DamageScale);
}

/// <summary>
/// Catálogo das 48 habilidades das 8 classes modernas (decisões #36/#37/#39,
/// Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md) + 48 habilidades das 8 classes clássicas
/// (decisão #50, Documentation/SKILLS_CLASSES_CLASSICAS_LVL400.md) — 96 no total, cobrindo as 15
/// classes "normais" do roster (Lemuria incluída nas modernas; Dark Lord usa STR nas habilidades,
/// Comando continua sendo só um atributo de distribuição de pontos, não de habilidade). Requisito
/// de atributo é sempre o atributo principal "físico ou mágico" da própria classe, igual nas 6
/// habilidades — mesma regra da decisão #37, estendida às classes clássicas.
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

    /// <summary>Golpe do Dark Knight no original (decisão #85): pede nível (o do orbe), MP fixo, dano = físico × 2 (+ dano próprio).</summary>
    private static SkillTemplate Melee(int id, string name, SkillType type, int level, int mana, int damage, int cooldownMs = 800) =>
        new(id, name, type, CharacterClass.DarkKnight, level, AttributeType.Strength, 0, 0, 2.0, 0, cooldownMs, SkillDamage: damage, ManaCost: mana);

    /// <summary>Magia do mago no original (decisão #84): pede só Energia (nível 1), MP fixo, dano próprio somado ao ataque mágico.</summary>
    private static SkillTemplate Spell(int id, string name, SkillType type, int energy, int mana, int damage, int cooldownMs) =>
        new(id, name, type, CharacterClass.DarkWizard, 1, AttributeType.Energy, energy, 0, 1.0, 0, cooldownMs, SkillDamage: damage, ManaCost: mana);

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

            // Dark Knight — decisão #85: os golpes do original. 901–905 vêm com a arma equipada (ClassicSkills.WeaponSkill);
            // 906–909 se aprendem com orbe (Armeiro de Lorencia). Golpe = ataque físico × 2 (+ Energia/1000), como o multiplicador do
            // original; MP e dano próprio do original. Fortaleza Maior: o original não está na referência — valores próprios.
            Melee(901, "Golpe Descendente", SkillType.Basic, level: 1, mana: 9, damage: 0),
            Melee(902, "Estocada", SkillType.Basic, level: 1, mana: 9, damage: 0),
            Melee(903, "Golpe Ascendente", SkillType.Basic, level: 1, mana: 8, damage: 0),
            Melee(904, "Ciclone", SkillType.Basic, level: 1, mana: 9, damage: 0),
            Melee(905, "Corte", SkillType.Basic, level: 1, mana: 10, damage: 0),
            Melee(906, "Golpe Giratório", SkillType.Aoe, level: 80, mana: 10, damage: 0, cooldownMs: 1000) with { AgCost = 10 },     // em volta; #105: AG do original
            Melee(907, "Golpe Furioso", SkillType.Aoe, level: 170, mana: 20, damage: 60, cooldownMs: 1500) with { AgCost = 20 },     // em volta
            Melee(908, "Golpe Mortal", SkillType.Basic, level: 160, mana: 12, damage: 70, cooldownMs: 1000) with { AgCost = 12 },
            new(909, "Fortaleza Maior", SkillType.Buff, CharacterClass.DarkKnight, 120, AttributeType.Strength, 0, 0, 0, 0, 3000, ManaCost: 22, AgCost: 24), // party
            // Decisão #107 (OpenMU): Empalar — golpe das lanças (nível 28, MP 8, dano 15); Defesa — do escudo, 50% menos dano por 4 s (MP 30).
            Melee(910, "Empalar", SkillType.Basic, level: 28, mana: 8, damage: 15, cooldownMs: 1000),
            new(911, "Defesa", SkillType.Buff, CharacterClass.DarkKnight, 1, AttributeType.Strength, 0, 0, 0, 0, 4000, ManaCost: 30),

            // Dark Wizard — decisão #84: as magias do original (Energia pedida, MP e dano próprio do original;
            // a Barreira de Alma não existe nas versões clássicas da referência: Energia e MP próprios).
            Spell(1001, "Bola de Energia", SkillType.Basic, energy: 0, mana: 1, damage: 3, cooldownMs: 800),
            Spell(1002, "Bola de Fogo", SkillType.Basic, energy: 40, mana: 3, damage: 8, cooldownMs: 800),
            Spell(1003, "Relâmpago", SkillType.Basic, energy: 72, mana: 15, damage: 17, cooldownMs: 800),
            Spell(1004, "Teleporte", SkillType.Mobility, energy: 88, mana: 30, damage: 0, cooldownMs: 1500),
            Spell(1005, "Gelo", SkillType.Basic, energy: 120, mana: 38, damage: 10, cooldownMs: 1000),            // deixa o monstro lento
            Spell(1006, "Chama", SkillType.Aoe, energy: 160, mana: 50, damage: 25, cooldownMs: 1200),             // em volta do alvo
            Spell(1007, "Tornado", SkillType.Aoe, energy: 180, mana: 60, damage: 35, cooldownMs: 1200),           // em linha
            Spell(1008, "Espírito Maligno", SkillType.Aoe, energy: 220, mana: 90, damage: 45, cooldownMs: 1500),  // em volta
            Spell(1009, "Fogo Infernal", SkillType.Aoe, energy: 260, mana: 160, damage: 120, cooldownMs: 2000),   // em volta
            Spell(1010, "Barreira de Alma", SkillType.Buff, energy: 408, mana: 70, damage: 0, cooldownMs: 3000) with { AgCost = 22 },  // party
            // Decisão #113: as magias que faltavam (Energia, MP e dano do original; Cometa e Inferno do Season 1).
            Spell(1011, "Veneno", SkillType.Basic, energy: 140, mana: 42, damage: 12, cooldownMs: 1000),           // envenena
            Spell(1012, "Meteoro", SkillType.Basic, energy: 104, mana: 12, damage: 21, cooldownMs: 900),
            Spell(1013, "Onda de Poder", SkillType.Basic, energy: 56, mana: 5, damage: 14, cooldownMs: 800),
            Spell(1014, "Raio Aquático", SkillType.Aoe, energy: 345, mana: 140, damage: 80, cooldownMs: 1800),  // em linha
            Spell(1015, "Cometa", SkillType.Aoe, energy: 436, mana: 150, damage: 70, cooldownMs: 1800),         // na área do alvo
            Spell(1016, "Inferno", SkillType.Aoe, energy: 578, mana: 200, damage: 100, cooldownMs: 2200),       // em volta

            // Fairy Elf — decisão #84: cura e buffs do original (Energia e MP do original) e os tiros.
            // Penetração e Flecha de Gelo não existem nas versões clássicas da referência: nível, MP e dano próprios.
            new(1101, "Cura", SkillType.Buff, CharacterClass.FairyElf, 1, AttributeType.Energy, 52, 0, 0, 0, 1000, ManaCost: 20),
            new(1102, "Defesa Maior", SkillType.Buff, CharacterClass.FairyElf, 1, AttributeType.Energy, 72, 0, 0, 0, 1000, ManaCost: 30),
            new(1103, "Dano Maior", SkillType.Buff, CharacterClass.FairyElf, 1, AttributeType.Energy, 92, 0, 0, 0, 1000, ManaCost: 40),
            new(1104, "Tiro Triplo", SkillType.Basic, CharacterClass.FairyElf, 1, AttributeType.Agility, 0, 0, 1.0, 0, 800, ManaCost: 5),
            new(1105, "Penetração", SkillType.Basic, CharacterClass.FairyElf, 130, AttributeType.Agility, 0, 0, 1.0, 0, 1000, SkillDamage: 70, ManaCost: 9, AgCost: 9),
            new(1106, "Flecha de Gelo", SkillType.Basic, CharacterClass.FairyElf, 160, AttributeType.Agility, 0, 0, 1.0, 0, 1500, SkillDamage: 50, ManaCost: 10, AgCost: 12),
            // Decisão #86: um atalho só pras invocações — chama a mais forte que ela aprendeu (o MP é o da invocação, SummonRules).
            new(1107, "Invocar", SkillType.Buff, CharacterClass.FairyElf, 1, AttributeType.Energy, 0, 0, 0, 0, 3000),
            // Decisão #87: Flecha Infinita — a Muse Elf ganha no Status de Herói (Marlon); MP próprio.
            new(1108, "Flecha Infinita", SkillType.Buff, CharacterClass.FairyElf, 220, AttributeType.Energy, 0, 0, 0, 0, 3000, ManaCost: 50),

            // Magic Gladiator — decisão #85: o Golpe de Poder vem com as espadas do MG; o Golpe Flamejante com orbe (nível,
            // MP e dano próprios: não está na referência clássica). O MG também usa os golpes da arma e o Golpe Giratório do
            // DK e as magias do mago (ClassicSkills.UsableBy) — menos Teleporte e Barreira de Alma, como no original.
            new(1201, "Golpe de Poder", SkillType.Basic, CharacterClass.MagicGladiator, 1, AttributeType.Strength, 0, 0, 2.0, 0, 1000, ManaCost: 15),     // em linha
            new(1202, "Golpe Flamejante", SkillType.Basic, CharacterClass.MagicGladiator, 150, AttributeType.Strength, 0, 0, 2.0, 0, 1200, SkillDamage: 80, ManaCost: 20, AgCost: 20), // em volta do alvo

            // Dark Lord (STR — Comando continua separado, ver nota) — decisão #50
            // Decisão #82: as habilidades do Dark Lord no original (DarkLordSkills) — Força nasce sabendo,
            // Terremoto vem com o Cavalo Sombrio, as outras com pergaminho (Treinador, em Lorencia).
            Basic(1301, "Força", CharacterClass.DarkLord, AttributeType.Strength),
            Aoe(1302, "Explosão de Fogo", CharacterClass.DarkLord, AttributeType.Strength),
            Mobility(1303, "Convocar", CharacterClass.DarkLord, AttributeType.Strength) with { AgCost = 30 }, // #105: AG do original
            Buff(1304, "Aumentar Dano Crítico", CharacterClass.DarkLord, AttributeType.Strength) with { AgCost = 50 },
            Advanced(1305, "Terremoto", CharacterClass.DarkLord, AttributeType.Strength) with { AgCost = 50 },
            Signature(1306, "Lança Elétrica", CharacterClass.DarkLord, AttributeType.Strength) with { AgCost = 100 },

            // Summoner (ENE) — decisão #50
            Basic(1401, "Toque Sombrio", CharacterClass.Summoner, AttributeType.Energy),
            Aoe(1402, "Correntes Amaldiçoadas", CharacterClass.Summoner, AttributeType.Energy),
            Mobility(1403, "Sono Amaldiçoado", CharacterClass.Summoner, AttributeType.Energy), // CC: atordoamento
            Buff(1404, "Pacto Sombrio", CharacterClass.Summoner, AttributeType.Energy),
            Advanced(1405, "Lança de Espíritos", CharacterClass.Summoner, AttributeType.Energy),
            Signature(1406, "Invocação Final", CharacterClass.Summoner, AttributeType.Energy),

            // Rage Fighter (STR) — decisão #50
            Basic(1501, "Golpe de Punho", CharacterClass.RageFighter, AttributeType.Strength),
            Aoe(1502, "Giro Marcial", CharacterClass.RageFighter, AttributeType.Strength),
            Mobility(1503, "Avanço Implacável", CharacterClass.RageFighter, AttributeType.Strength), // CC: atordoamento
            Buff(1504, "Fúria Interior", CharacterClass.RageFighter, AttributeType.Strength),
            Advanced(1505, "Golpe Devastador", CharacterClass.RageFighter, AttributeType.Strength),
            Signature(1506, "Fúria do Dragão", CharacterClass.RageFighter, AttributeType.Strength),

            // Crusader (STR — VIT continua sendo o atributo de sobrevivência, ver nota) — decisão #50
            Basic(1601, "Golpe de Martelo", CharacterClass.Crusader, AttributeType.Strength),
            Aoe(1602, "Onda de Impacto", CharacterClass.Crusader, AttributeType.Strength),
            Mobility(1603, "Avanço do Paladino", CharacterClass.Crusader, AttributeType.Strength),
            Buff(1604, "Vida Crescente", CharacterClass.Crusader, AttributeType.Strength),
            Advanced(1605, "Golpe Sísmico", CharacterClass.Crusader, AttributeType.Strength),
            Signature(1606, "Julgamento do Cruzado", CharacterClass.Crusader, AttributeType.Strength),
        };

        return skills.ToDictionary(s => s.SkillId);
    }
}
