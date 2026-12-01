using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Devil Square (decisão #101, Era 14b), como no original (referência: OpenMU, licença MIT): 6 praças por faixa de nível (MG e DL
/// entram antes), entrada com o <b>Convite do Diabo</b> do nível da praça pela <b>Charon</b>, em Noria, até 10 jogadores, 20 minutos.
/// Três ondas de monstros que se sobrepõem (0–7, 5–14 e 12–20 min) e os chefes nos últimos 5 minutos; cada abate dá pontos e no
/// fim os 4 primeiros (por faixa do ranking) levam XP e Zen da tabela do original. Abre a cada 2 horas, nas horas ímpares
/// (próprio — o Blood Castle fica nas pares). O convite sai da máquina do Caos (Olho + Chave do Diabo do mesmo nível + Caos).
/// Arquivo compartilhado com o cliente.
/// </summary>
public static class DevilSquareRules
{
    public const int Squares = 6;
    public const int Invitation = 6, DevilEye = 43, DevilKey = 44;
    public const int CharonNpcId = 40;
    public const int MaxPlayers = 10;
    public static readonly TimeSpan EntryDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan GameDuration = TimeSpan.FromMinutes(20);
    public static readonly TimeSpan ExitDuration = TimeSpan.FromMinutes(3);

    /// <summary>Ondas (OpenMU): início e fim em minutos; a 4ª é a dos chefes.</summary>
    public static readonly (double Start, double End)[] Waves = [(0, 7), (5, 14), (12, 20), (15, 20)];

    private static readonly (int Min, int Max, int SpecialMin, int SpecialMax)[] Levels =
    [
        default, (15, 130, 10, 110), (131, 180, 111, 160), (181, 230, 161, 210), (231, 280, 211, 260), (281, 330, 261, 310), (331, 400, 311, 400),
    ];

    /// <summary>Recompensa (OpenMU) por praça e faixa do ranking (1 a 4): XP e Zen.</summary>
    public static readonly (long Xp, long Zen)[][] Rewards =
    [
        [],
        [(6000, 30000), (4000, 25000), (2000, 20000), (1000, 15000)],
        [(8000, 40000), (6000, 35000), (4000, 30000), (2000, 25000)],
        [(10000, 50000), (8000, 45000), (6000, 40000), (4000, 35000)],
        [(20000, 60000), (10000, 55000), (8000, 50000), (6000, 45000)],
        [(22000, 70000), (20000, 65000), (10000, 60000), (8000, 55000)],
        [(24000, 80000), (22000, 75000), (20000, 70000), (10000, 65000)],
    ];

    /// <summary>Máquina do Caos: chance e Zen do convite por nível (próprio, perto do original).</summary>
    public const int InvitationChance = 80;
    public static readonly long[] InvitationZen = [0, 100_000, 200_000, 400_000, 700_000, 1_100_000, 1_600_000];

    public static int SquareFor(CharacterClass c, int level)
    {
        for (var s = 1; s <= Squares; s++)
        {
            var (min, max, smin, smax) = Levels[s];
            if (BloodCastleRules.IsSpecialClass(c) ? level >= smin && level <= smax : level >= min && level <= max) return s;
        }
        return 0;
    }

    public static string LevelRange(int square) => $"{Levels[square].Min}–{Levels[square].Max} (MG/DL {Levels[square].SpecialMin}–{Levels[square].SpecialMax})";

    public static int MapId(int square) => 119 + square;
    public static bool IsDevilSquare(int mapId) => mapId is >= 120 and <= 125;
    public static int SquareOfMap(int mapId) => IsDevilSquare(mapId) ? mapId - 119 : 0;

    /// <summary>Faixa do ranking (OpenMU): até 6 jogadores, 1º–3º e o resto no 4º; com mais, 1º, até 30%, até 50% e o resto.</summary>
    public static int RewardTier(int rank, int ranked)
    {
        if (ranked <= 6) return Math.Min(rank, 4);
        if (rank == 1) return 1;
        var pct = rank * 100 / ranked;
        return pct <= 30 ? 2 : pct <= 50 ? 3 : 4;
    }

    public static readonly (int X, int Y) Entrance = (500, 760);
    public const int WaveSize = 12, BossBase = 40;

    /// <summary>Nível base dos monstros de cada praça (próprio, acompanhando as faixas).</summary>
    public static int MonsterLevel(int square) => square switch { 1 => 40, 2 => 90, 3 => 120, 4 => 150, 5 => 180, _ => 210 };

    private static readonly string[][] WaveNames =
    [
        ["Cão do Inferno", "Goblin Demoníaco"],
        ["Lobisomem", "Guerreiro Demoníaco"],
        ["Cavaleiro das Trevas", "Mago Demoníaco"],
        ["Chefe do Diabo"],
    ];

    /// <summary>Monstros de uma praça: 3 ondas de 12 (renascem enquanto a onda dura) e 2 chefes — adormecidos até a hora deles.</summary>
    public static List<MonsterTemplate> Spawns(int square)
    {
        var level = MonsterLevel(square);
        var list = new List<MonsterTemplate>();
        for (var wave = 0; wave < 3; wave++)
        for (var i = 0; i < WaveSize; i++)
            list.Add(new(wave * WaveSize + i, WaveNames[wave][i % 2], level + wave * 15 + i % 3 * 2,
                330 + i % 4 * 110, 300 + i / 4 * 120 + wave * 25, StartsDormant: true));
        for (var i = 0; i < 2; i++)
            list.Add(new(BossBase + i, "Chefe do Diabo", level + 45, 440 + i * 120, 420, Hp: 9000 + 4000 * square, StartsDormant: true));
        return list;
    }

    /// <summary>Onda do monstro (0–2) ou 3 pro chefe.</summary>
    public static int WaveOf(int spawnId) => spawnId >= BossBase ? 3 : spawnId / WaveSize;

    /// <summary>Pontos por abate (próprio): 1, 2 e 3 nas ondas; 20 no chefe.</summary>
    public static int Points(int spawnId) => WaveOf(spawnId) switch { 3 => 20, var w => w + 1 };

    /// <summary>Olho/Chave do Diabo caem com o nível da praça pelo nível do monstro (próprio).</summary>
    public static int IngredientSquare(int monsterLevel) => Math.Clamp(1 + (monsterLevel - 5) / 35, 1, Squares);

    /// <summary>Próximo início: a cada 2 h, nas horas ímpares.</summary>
    public static DateTimeOffset NextStart(DateTimeOffset now) => BloodCastleRules.NextStart(now.AddHours(-1)).AddHours(1) is var t && t > now ? t : t.AddHours(2);
}
