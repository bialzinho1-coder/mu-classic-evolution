using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Decisão #112: como o monstro ataca (o visual e o efeito saem daqui).</summary>
public enum MonsterAttackKind : byte
{
    Melee = 0,
    Arrow = 1,       // Hunter
    EnergyBall = 2,  // Yeti
    Meteorite = 3,   // Lich
    Ice = 4,         // Ice Monster: deixa lento
    PowerWave = 5,   // Ice Queen
}

/// <summary>
/// Ficha de um monstro (decisão #112), como no original: nível, HP, dano mínimo-máximo, defesa, taxas de ataque/defesa,
/// alcance do ataque e da visão (em "casas" do original), intervalo entre ataques, tempo pra renascer e resistências.
/// </summary>
public readonly record struct MonsterStats(int Level, int Hp, int MinDamage, int MaxDamage, int Defense, int AttackRate, int DefenseRate,
    int AttackRangeTiles = 1, int ViewTiles = 5, int AttackDelayMs = 1600, int RespawnSeconds = 10, MonsterAttackKind Attack = MonsterAttackKind.Melee,
    int IceResist = 0, int PoisonResist = 0, int LightningResist = 0, int FireResist = 0)
{
    /// <summary>Alcance do ataque em unidades do mapa: corpo a corpo = 14 (1,7 m, o de antes); 2 casas = 22; 4 ou mais = 50 (6 m, à distância).</summary>
    public float AttackRange => AttackRangeTiles switch { <= 1 => 14f, 2 => 22f, 3 => 32f, _ => 50f };

    /// <summary>Até onde enxerga quem chega (antes era 50 pra todos = 5 casas).</summary>
    public float ViewRange => ViewTiles * 10f;

    public bool Ranged => AttackRangeTiles >= 3;
}

/// <summary>
/// Tabela dos monstros de Lorencia, Noria e Devias (decisão #112), com os números do original (referência: OpenMU, licença
/// MIT, Version075). Quem não está na tabela (monstros de evento, castelo, guardas) usa as fórmulas por nível de antes.
/// </summary>
public static class MonsterStatsCatalog
{
    public static readonly Dictionary<string, MonsterStats> ByName = new()
    {
        // Lorencia
        ["Spider"] = new(2, 30, 4, 7, 1, 8, 1, 1, 5, 1800),
        ["Budge Dragon"] = new(4, 60, 10, 13, 3, 18, 3, 1, 4, 2000),
        ["Bull Fighter"] = new(6, 100, 16, 20, 6, 28, 6, 1, 5, 1600),
        ["Hound"] = new(9, 140, 22, 27, 9, 39, 9, 1, 5, 1600),
        ["Elite Bull Fighter"] = new(12, 190, 31, 36, 12, 50, 12, 1, 4, 1400),
        ["Lich"] = new(14, 255, 41, 46, 14, 62, 14, 4, 7, 2000, Attack: MonsterAttackKind.Meteorite, FireResist: 1),
        ["Giant"] = new(17, 400, 57, 62, 18, 80, 18, 2, 3, 2200),
        ["Skeleton Warrior"] = new(19, 525, 68, 74, 22, 93, 22, 1, 4, 1400),
        // Noria
        ["Goblin"] = new(3, 45, 7, 10, 2, 13, 2, 1, 4, 1800),
        ["Chain Scorpion"] = new(5, 80, 13, 17, 4, 23, 4, 1, 4, 1800),
        ["Elite Goblin"] = new(8, 120, 19, 23, 8, 33, 8, 1, 5, 1600),
        ["Beetle Monster"] = new(10, 165, 26, 31, 10, 44, 10, 1, 5, 1600),
        ["Hunter"] = new(13, 220, 36, 41, 13, 56, 13, 4, 4, 1600, Attack: MonsterAttackKind.Arrow),
        ["Forest Monster"] = new(15, 295, 46, 51, 15, 68, 15, 1, 4, 1600),
        ["Agon"] = new(16, 340, 51, 57, 16, 74, 16, 1, 4, 1400),
        ["Stone Golem"] = new(18, 465, 62, 68, 20, 86, 20, 2, 3, 2200),
        // Devias
        ["Worm"] = new(20, 600, 75, 80, 25, 100, 25, 1, 4, 1600, PoisonResist: 2),
        ["Ice Monster"] = new(22, 650, 80, 85, 27, 110, 27, 1, 5, 2000, Attack: MonsterAttackKind.Ice, PoisonResist: 3),
        ["Hommerd"] = new(24, 700, 85, 90, 29, 120, 29, 1, 5, 1600, PoisonResist: 3),
        ["Assassin"] = new(26, 800, 95, 100, 33, 130, 33, 1, 7, 2000),
        ["Yeti"] = new(30, 900, 105, 110, 37, 150, 37, 4, 6, 2000, Attack: MonsterAttackKind.EnergyBall, PoisonResist: 3),
        ["Elite Yeti"] = new(36, 1200, 120, 125, 50, 180, 43, 1, 6, 1400, IceResist: 1, PoisonResist: 4, LightningResist: 1, FireResist: 1),
        ["Ice Queen"] = new(52, 4000, 155, 165, 90, 260, 76, 4, 7, 1400, 50, MonsterAttackKind.PowerWave, 4, 5, 4, 4),
        // Invasões (decisão #115; OpenMU 0.95d e Season 6). Não renascem: somem no fim da invasão.
        ["Golden Budge Dragon"] = new(15, 2200, 120, 125, 45, 75, 30, 1, 7, 1600, 600, IceResist: 2, PoisonResist: 2, LightningResist: 2, FireResist: 2),
        ["Golden Goblin"] = new(20, 3100, 125, 130, 50, 100, 30, 1, 7, 1600, 600),
        ["Golden Soldier"] = new(46, 3500, 140, 150, 75, 230, 64, 5, 7, 1600, 20, MonsterAttackKind.Arrow, 3, 3, 3, 3),
        ["Golden Titan"] = new(53, 8000, 170, 180, 105, 265, 77, 3, 7, 1800, 20, IceResist: 5, PoisonResist: 5, LightningResist: 5, FireResist: 5),
        ["Golden Dragon"] = new(80, 23000, 300, 350, 230, 400, 90, 2, 7, 1600, 5),
        ["Red Dragon"] = new(60, 15000, 190, 210, 120, 300, 88, 2, 7, 1600, 100, IceResist: 9, PoisonResist: 7, LightningResist: 9, FireResist: 9),
    };

    /// <summary>A ficha do monstro (pelo nome) ou, fora da tabela, a das fórmulas por nível de antes.</summary>
    public static MonsterStats For(string name, int level) => ByName.TryGetValue(name, out var s) ? s : FromLevel(level);

    /// <summary>
    /// As fórmulas de antes (decisões #24, #64, #65, #109): HP 50 + 15/nível, ataque 30 + 6/nível, defesa 2/nível,
    /// taxas 5 e 1,2 por nível, corpo a corpo, 1,6 s entre ataques e 5 s pra renascer.
    /// </summary>
    public static MonsterStats FromLevel(int level) =>
        new(level, 50 + level * 15, 30 + level * 6, 30 + level * 6, level * 2, level * 5, level * 6 / 5, 1, 5, 1600, 5);
}
