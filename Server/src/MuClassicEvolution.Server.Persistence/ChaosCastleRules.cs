using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Chaos Castle (decisão #102, Era 14c), como no original (referência: OpenMU, licença MIT): todos contra todos. 6 castelos por
/// faixa de nível (o de classe mestre fica de fora), entrada com a <b>Armadura do Guardião</b> + a taxa em Zen do castelo, 10
/// minutos. Monstros que não renascem; conforme os vivos (jogadores + monstros) caem abaixo de 40%, 30% e 20% do começo, a área
/// encolhe e quem fica de fora cai. 2 pontos por monstro e 1 por jogador; vence o último de pé (ou, no fim do tempo, os vivos
/// primeiro e depois os pontos). Lá dentro não há PK nem penalidade de morte. Abre a cada 2 horas, às :30 das horas pares
/// (próprio — fora dos horários do Blood Castle e do Devil Square). Arquivo compartilhado com o cliente.
/// </summary>
public static class ChaosCastleRules
{
    public const int Castles = 6;
    public const int GuardsmanArmor = 97;
    public const int NpcId = 41;
    public const int MaxPlayers = 70;
    public const int MonsterKillPoints = 2, PlayerKillPoints = 1;
    public static readonly TimeSpan EntryDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan GameDuration = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ExitDuration = TimeSpan.FromMinutes(1);
    /// <summary>Aviso antes de a borda desmoronar (próprio): dá tempo de correr pro centro.</summary>
    public static readonly TimeSpan CollapseWarning = TimeSpan.FromSeconds(10);
    public static readonly long[] Fee = [0, 25_000, 80_000, 150_000, 250_000, 400_000, 650_000];

    private static readonly (int Min, int Max, int SpecialMin, int SpecialMax)[] Levels =
    [
        default, (15, 49, 15, 29), (50, 119, 30, 99), (120, 179, 100, 159), (180, 239, 160, 219), (240, 299, 220, 279), (300, 400, 280, 400),
    ];

    /// <summary>Joias que os monstros derrubam (OpenMU): Bênção e Alma por castelo.</summary>
    public static readonly (int Bless, int Soul)[] MonsterJewels = [default, (0, 2), (1, 1), (1, 2), (1, 2), (2, 1), (2, 2)];

    /// <summary>Quem vence leva uma joia (OpenMU: 90%, entre Caos, Bênção, Alma, Criação e Vida — aqui sem a Criação, que não existe).</summary>
    public const double WinnerJewelChance = 0.9;
    public static readonly int[] WinnerJewels = [ChaosMixRules.Chaos, JewelRules.Bless, JewelRules.Soul, JewelRules.Life];

    /// <summary>XP e Zen do vencedor (próprio — a tabela do original não está no OpenMU): 50 mil XP × castelo e o dobro da taxa.</summary>
    public static (long Xp, long Zen) WinnerReward(int castle) => (50_000L * castle, Fee[castle] * 2);

    public static int CastleFor(CharacterClass c, int level)
    {
        for (var s = 1; s <= Castles; s++)
        {
            var (min, max, smin, smax) = Levels[s];
            if (BloodCastleRules.IsSpecialClass(c) ? level >= smin && level <= smax : level >= min && level <= max) return s;
        }
        return 0;
    }

    public static string LevelRange(int castle) => $"{Levels[castle].Min}–{Levels[castle].Max} (MG/DL {Levels[castle].SpecialMin}–{Levels[castle].SpecialMax})";

    public static int MapId(int castle) => 129 + castle;
    public static bool IsChaosCastle(int mapId) => mapId is >= 130 and <= 135;
    public static int CastleOfMap(int mapId) => IsChaosCastle(mapId) ? mapId - 129 : 0;

    /// <summary>Área segura em cada estágio (unidades lógicas): começa x/y 300–700 e fecha 50 de cada lado por estágio.</summary>
    public static (int X0, int Y0, int X1, int Y1) SafeArea(int stage) => (300 + 50 * stage, 300 + 50 * stage, 700 - 50 * stage, 700 - 50 * stage);

    public static bool InSafeArea(int stage, float x, float y)
    {
        var (x0, y0, x1, y1) = SafeArea(stage);
        return x >= x0 && x <= x1 && y >= y0 && y <= y1;
    }

    /// <summary>Estágio pela fração de vivos (OpenMU: menos de 40, 30 e 20 de 100).</summary>
    public static int StageFor(int alive, int initial)
    {
        if (initial <= 0) return 0;
        var pct = alive * 100.0 / initial;
        return pct < 20 ? 3 : pct < 30 ? 2 : pct < 40 ? 1 : 0;
    }

    public const int MonsterCount = 30;
    public static readonly (int X, int Y) Entrance = (500, 500);

    public static int MonsterLevel(int castle) => castle switch { 1 => 25, 2 => 60, 3 => 110, 4 => 150, 5 => 180, _ => 210 };

    private static readonly string[] Names = ["Soldado do Caos", "Guerreiro do Caos", "Arqueiro do Caos"];

    /// <summary>30 monstros espalhados pela área — acordam no começo e não renascem.</summary>
    public static List<MonsterTemplate> Spawns(int castle)
    {
        var level = MonsterLevel(castle);
        var list = new List<MonsterTemplate>();
        for (var i = 0; i < MonsterCount; i++)
            list.Add(new(i, Names[i % 3], level + i % 3 * 3, 330 + i % 6 * 68, 330 + i / 6 * 85, StartsDormant: true));
        return list;
    }

    /// <summary>Próximo início: horas pares às :30.</summary>
    public static DateTimeOffset NextStart(DateTimeOffset now)
    {
        var t = BloodCastleRules.NextStart(now.AddMinutes(-30)).AddMinutes(30);
        return t > now ? t : t.AddHours(BloodCastleRules.IntervalHours);
    }
}
