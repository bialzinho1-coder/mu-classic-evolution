using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Fase da semana do Castle Siege (decisão #103).</summary>
public enum SiegePhase : byte
{
    Rest = 0,         // sábado 23h → domingo 0h: acabou o cerco
    Registration = 1, // domingo 0h → terça 0h: os mestres inscrevem a guilda no Guarda do Cerco
    Marks = 2,        // terça 0h → quarta 0h: os membros entregam as Marcas do Lorde
    Waiting = 3,      // quarta 0h → quinta 12h: contagem
    Announced = 4,    // quinta 12h → sábado 21h: as escolhidas são anunciadas (preparação)
    Battle = 5,       // sábado 21h → 23h: o cerco
}

/// <summary>Lado de um personagem no cerco.</summary>
public enum SiegeSide : byte
{
    None = 0,
    Attacker = 1,
    Defender = 2,
}

/// <summary>
/// Castle Siege (decisão #103, Era 14d), como no original (referência: guia oficial da Webzen; OpenMU, licença MIT). Um castelo
/// só, no <b>Vale de Loren</b> (saída oeste de Lorencia). Ciclo semanal: inscrição (domingo e segunda), entrega das
/// <b>Marcas do Lorde</b> (terça), anúncio (quinta 12h) e o cerco no <b>sábado das 21h às 23h</b>. Só entram as 3 guildas mais bem
/// colocadas (marcas × 5 + membros + nível do mestre ÷ 4) e as alianças delas; a aliança dona defende. Os atacantes quebram um dos
/// 3 portões, derrubam as 4 estátuas guardiãs (o escudo da torre cai) e o mestre registra o selo do lorde no pedestal por 30 s,
/// enquanto dois aliados seguram os dois interruptores. Quem registra passa a defender; quem estiver com o selo no fim fica com o
/// castelo. Arquivo compartilhado com o cliente.
/// </summary>
public static class CastleSiegeRules
{
    public const int MapId = 30;
    public const int SignOfLord = 98;
    public const int GuardsmanNpcId = 42;
    public const int MaxSignStack = 255;
    /// <summary>Chance de a Marca do Lorde cair de um monstro (próprio — no original cai de qualquer monstro, taxa não publicada).</summary>
    public const double SignOfLordChance = 0.002;

    // --- decisão #104 (Era 14e): o dono do castelo ---------------------------------------------------------------------
    /// <summary>O Ancião do Castelo, na Torre do Dragão: o lorde (mestre da guilda dona) ajusta as taxas, saca o cofre e faz o Lord Mix.</summary>
    public const int SeniorNpcId = 43;
    public static readonly (int X, int Y) Senior = (535, 225);
    /// <summary>Taxa máxima (lojas e máquina do Caos), somada ao preço; o que entra vai pro cofre do castelo.</summary>
    public const int MaxTaxPercent = 3;
    /// <summary>Saque máximo do cofre por vez (guia oficial: 50 milhões).</summary>
    public const long MaxWithdraw = 50_000_000;
    /// <summary>Lord Mix, uma vez por dia (o guia não publica a tabela — próprio): 3 joias sorteadas entre Caos, Bênção, Alma e Vida.</summary>
    public const int LordMixJewelCount = 3;
    public static readonly int[] LordMixJewels = [ChaosMixRules.Chaos, JewelRules.Bless, JewelRules.Soul, JewelRules.Life];

    /// <summary>Quanto de taxa sai sobre um preço.</summary>
    public static long Tax(long price, int percent) => price * Math.Clamp(percent, 0, MaxTaxPercent) / 100;
    public static long WithTax(long price, int percent) => price + Tax(price, percent);

    public const int MasterMinLevel = 200;
    public const int MinMembers = 20;
    public const int SelectedGuilds = 3;
    public static readonly TimeSpan SealDuration = TimeSpan.FromSeconds(30);

    /// <summary>Pontuação pra escolher as guildas (guia oficial): marcas × 5 + membros + nível do mestre ÷ 4.</summary>
    public static int RankScore(int marks, int members, int masterLevel) => marks * 5 + members + masterLevel / 4;

    // --- calendário (hora local do servidor) ------------------------------------------------------------------------------

    /// <summary>Começo do ciclo: o último domingo à 0h.</summary>
    public static DateTimeOffset CycleStart(DateTimeOffset now)
    {
        var day = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);
        return day.AddDays(-(int)now.DayOfWeek);
    }

    /// <summary>A fase em que o calendário está e quando ela termina.</summary>
    public static (SiegePhase Phase, DateTimeOffset Ends) PhaseAt(DateTimeOffset now)
    {
        var start = CycleStart(now);
        var marks = start.AddDays(2);
        var waiting = start.AddDays(3);
        var announced = start.AddDays(4).AddHours(12);
        var battle = start.AddDays(6).AddHours(21);
        var rest = battle.AddHours(2);
        if (now < marks) return (SiegePhase.Registration, marks);
        if (now < waiting) return (SiegePhase.Marks, waiting);
        if (now < announced) return (SiegePhase.Waiting, announced);
        if (now < battle) return (SiegePhase.Announced, battle);
        if (now < rest) return (SiegePhase.Battle, rest);
        return (SiegePhase.Rest, start.AddDays(7));
    }

    /// <summary>Início do próximo cerco (sábado 21h).</summary>
    public static DateTimeOffset NextBattle(DateTimeOffset now)
    {
        var battle = CycleStart(now).AddDays(6).AddHours(21);
        return now < battle.AddHours(2) ? battle : battle.AddDays(7);
    }

    public static string PhaseName(SiegePhase phase) => phase switch
    {
        SiegePhase.Registration => "Inscrição",
        SiegePhase.Marks => "Entrega das Marcas do Lorde",
        SiegePhase.Waiting => "Contagem",
        SiegePhase.Announced => "Guildas anunciadas — preparação",
        SiegePhase.Battle => "CERCO EM ANDAMENTO",
        _ => "Cerco encerrado",
    };

    // --- o mapa (unidades lógicas 0–999) -----------------------------------------------------------------------------------

    /// <summary>Muralha do castelo: frente em y=600, laterais em x=250/750, fundo em y=200.</summary>
    public const int WallFront = 600, WallBack = 200, WallLeft = 250, WallRight = 750;
    /// <summary>Torre do Dragão (onde fica o selo): x 420–580, y 200–340; a entrada (com o escudo) é em y=340, x 470–530.</summary>
    public const int TowerLeft = 420, TowerRight = 580, TowerFront = 340, TowerDoorLeft = 470, TowerDoorRight = 530;
    public const int GateHalfWidth = 25;

    public static readonly (int X, int Y) Arrival = (500, 950);
    public static readonly (int X, int Y) AttackerCamp = (500, 860);
    public static readonly (int X, int Y) DefenderSpawn = (500, 470);
    public static readonly (int X, int Y) Seal = (500, 240);
    public static readonly (int X, int Y)[] Switches = [(450, 290), (550, 290)];
    public const int SealRadius = 20, SwitchRadius = 15;

    /// <summary>Portões (spawn 1–3) e estátuas guardiãs (4–7).</summary>
    public static readonly (int SpawnId, string Name, int X, int Y)[] Structures =
    [
        (1, "Portão Oeste", 330, WallFront), (2, "Portão Central", 500, WallFront), (3, "Portão Leste", 670, WallFront),
        (4, "Estátua Guardiã", 330, 500), (5, "Estátua Guardiã", 670, 500), (6, "Estátua Guardiã", 400, 400), (7, "Estátua Guardiã", 600, 400),
    ];

    public static bool IsGate(int spawnId) => spawnId is >= 1 and <= 3;
    public static bool IsStatue(int spawnId) => spawnId is >= 4 and <= 7;
    public static bool IsStructure(int mapId, int spawnId) => mapId == MapId && (IsGate(spawnId) || IsStatue(spawnId));

    /// <summary>HP e defesa básicos do original (portão 500 mil/100, estátua 400 mil/80). Em teste (MU_EVENTS_DEBUG=1), 1/50 do HP.</summary>
    public static int StructureHp(int spawnId) => (IsGate(spawnId) ? 500_000 : 400_000) / DebugHpDivisor;
    public static int StructureDefense(int spawnId) => IsGate(spawnId) ? 100 : 80;
    public static int DebugHpDivisor => Environment.GetEnvironmentVariable("MU_EVENTS_DEBUG") == "1" ? 50 : 1;

    public static List<MonsterTemplate> Spawns()
    {
        var list = new List<MonsterTemplate>();
        foreach (var (id, name, x, y) in Structures)
            list.Add(new(id, name, 100, x, y, Passive: true, NoRespawn: true, Hp: StructureHp(id), StartsDormant: true));
        return list;
    }

    public static bool InCastle(float x, float y) => x > WallLeft && x < WallRight && y > WallBack && y < WallFront;
    public static bool AtSeal(float x, float y) => Near(x, y, Seal, SealRadius);
    public static bool OnSwitch(int index, float x, float y) => Near(x, y, Switches[index], SwitchRadius);
    private static bool Near(float x, float y, (int X, int Y) p, int r) => (x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y) <= r * r;

    /// <summary>Por que o selo não pode começar (nulo = pode).</summary>
    public static string? SealProblem(bool battle, bool attacker, bool isMaster, bool atSeal, bool statuesDown, bool switch0, bool switch1)
    {
        if (!battle) return "O selo só vale durante o cerco.";
        if (!attacker) return "Só quem ataca registra o selo.";
        if (!isMaster) return "Só o mestre da guilda registra o selo.";
        if (!statuesDown) return "O escudo da torre ainda está de pé — derrubem as 4 estátuas guardiãs.";
        if (!atSeal) return "Fique em cima do pedestal do selo.";
        if (!switch0 || !switch1) return "Dois aliados precisam segurar os dois interruptores.";
        return null;
    }
}
