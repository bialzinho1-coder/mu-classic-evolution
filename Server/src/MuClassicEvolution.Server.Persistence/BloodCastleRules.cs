using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Recompensa de um nível do Blood Castle (OpenMU): XP do portão, da estátua e da vitória, XP por segundo que sobrou e Zen.</summary>
public readonly record struct BloodCastleReward(long GateXp, long StatueXp, long SuccessXp, long XpPerSecondLeft, long WinnerZen, long LoserZen);

/// <summary>
/// Blood Castle (decisão #100, Era 14a), como no original (referência: OpenMU, licença MIT): 7 níveis por faixa de nível do
/// personagem (o MG e o DL entram antes), entrada com a <b>Capa da Invisibilidade</b> do nível certo, até 10 jogadores, 5
/// minutos pra entrar e 20 de jogo. Fases: matar 40 monstros por jogador abre o portão; quebrado o portão, 2 Feiticeiros
/// Espirituais por jogador; aí aparece a Estátua do Santo, que deixa cair a <b>Arma do Arcanjo</b> — entregue ao Arcanjo,
/// é vitória. Abre a cada 2 horas (horário fixo). A capa sai da máquina do Caos: Osso de Sangue + Pergaminho do Arcanjo do
/// mesmo nível + Joia do Caos. Arquivo compartilhado com o cliente.
/// </summary>
public static class BloodCastleRules
{
    public const int Tiers = 7;
    public const int Cloak = 93, BloodBone = 94, ArchangelScroll = 95, ArchangelWeapon = 96;
    public const int MessengerNpcId = 30;           // Mensageiro do Arcanjo, em Devias
    public const int ArchangelNpcIdBase = 31;       // Arcanjo dentro de cada castelo (31..37)
    public const int MaxPlayers = 10;
    public const int KillsPerPlayerBeforeGate = 40;
    public const int SorcerersPerPlayerAfterGate = 2;
    public static readonly TimeSpan EntryDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan GameDuration = TimeSpan.FromMinutes(20);
    public static readonly TimeSpan ExitDuration = TimeSpan.FromMinutes(1);
    public const int IntervalHours = 2;

    /// <summary>Máquina do Caos: chance da capa (próprio, perto do original) e o Zen por nível.</summary>
    public const int CloakChance = 80;
    public static readonly long[] CloakZen = [0, 50_000, 80_000, 150_000, 250_000, 400_000, 600_000, 850_000];

    /// <summary>Faixas de nível (OpenMU): normal e a das classes especiais (MG e DL).</summary>
    private static readonly (int Min, int Max, int SpecialMin, int SpecialMax)[] Levels =
    [
        default, (15, 80, 10, 60), (81, 130, 61, 110), (131, 180, 111, 160), (181, 230, 161, 210), (231, 280, 211, 260), (281, 330, 261, 310), (331, 400, 311, 400),
    ];

    public static readonly BloodCastleReward[] Rewards =
    [
        default,
        new(20000, 20000, 5000, 160, 20000, 10000), new(50000, 50000, 10000, 180, 50000, 25000), new(80000, 80000, 15000, 200, 100000, 50000),
        new(90000, 90000, 20000, 220, 150000, 80000), new(100000, 100000, 25000, 240, 200000, 100000), new(110000, 110000, 30000, 260, 250000, 120000),
        new(120000, 120000, 35000, 280, 250000, 120000),
    ];

    public static bool IsSpecialClass(CharacterClass c) => c is CharacterClass.MagicGladiator or CharacterClass.DarkLord;

    /// <summary>Nível do Blood Castle desse personagem (0 = nível baixo demais).</summary>
    public static int TierFor(CharacterClass c, int level)
    {
        for (var t = 1; t <= Tiers; t++)
        {
            var (min, max, smin, smax) = Levels[t];
            if (IsSpecialClass(c) ? level >= smin && level <= smax : level >= min && level <= max) return t;
        }
        return 0;
    }

    public static string LevelRange(int tier) => $"{Levels[tier].Min}–{Levels[tier].Max} (MG/DL {Levels[tier].SpecialMin}–{Levels[tier].SpecialMax})";

    public static int MapId(int tier) => 109 + tier;
    public static bool IsBloodCastle(int mapId) => mapId is >= 110 and <= 116;
    public static int TierOfMap(int mapId) => IsBloodCastle(mapId) ? mapId - 109 : 0;
    public static int ArchangelNpcId(int tier) => ArchangelNpcIdBase + tier - 1;

    // Arena (unidades lógicas): entrada no sul, ondas, o portão no meio, o salão com os feiticeiros, a estátua e o Arcanjo ao norte.
    public static readonly (int X, int Y) Entrance = (500, 900);
    public static readonly (int X, int Y) Gate = (500, 560);
    public static readonly (int X, int Y) Statue = (500, 260);
    public static readonly (int X, int Y) Archangel = (545, 225);

    public const int GateSpawn = 50, StatueSpawn = 51, FirstSorcerer = 40;

    /// <summary>Nível dos monstros de cada castelo (próprio, acompanhando as faixas de nível).</summary>
    public static int MonsterLevel(int tier) => tier switch { 1 => 30, 2 => 60, 3 => 90, 4 => 120, 5 => 150, 6 => 180, _ => 210 };

    private static readonly string[] WaveNames = ["Guerreiro Esqueleto Chefe", "Arqueiro Esqueleto Chefe", "Soldado Caveira Sombria", "Ogro Gigante", "Cavaleiro Esqueleto Vermelho"];

    /// <summary>Monstros de um castelo: 15 das ondas (renascem), 4 Feiticeiros Espirituais, o portão e a estátua — todos adormecidos até a fase deles.</summary>
    public static List<MonsterTemplate> Spawns(int tier)
    {
        var level = MonsterLevel(tier);
        var list = new List<MonsterTemplate>();
        for (var i = 0; i < 15; i++)
            list.Add(new(i, WaveNames[i % WaveNames.Length], level + i % 5 * 2, 440 + i % 5 * 30, 640 + i / 5 * 80, StartsDormant: true));
        for (var i = 0; i < 4; i++)
            list.Add(new(FirstSorcerer + i, "Feiticeiro Espiritual", level + 12, 450 + i * 33, 380 + i % 2 * 50, StartsDormant: true));
        list.Add(new(GateSpawn, "Portão do Castelo", level + 5, Gate.X, Gate.Y, Passive: true, NoRespawn: true, Hp: 4000 + 2500 * tier, StartsDormant: true));
        list.Add(new(StatueSpawn, "Estátua do Santo", level + 10, Statue.X, Statue.Y, Passive: true, NoRespawn: true, Hp: 6000 + 3500 * tier, StartsDormant: true));
        return list;
    }

    public static bool IsWave(int spawnId) => spawnId < FirstSorcerer;
    public static bool IsSorcerer(int spawnId) => spawnId is >= FirstSorcerer and < GateSpawn;

    // --- horário -------------------------------------------------------------------------------

    /// <summary>Próximo início (a cada 2 h, nas horas pares) a partir de agora (horário do servidor).</summary>
    public static DateTimeOffset NextStart(DateTimeOffset now)
    {
        var hour = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, now.Offset);
        var next = hour.AddHours(now.Hour % IntervalHours == 0 && now.Minute == 0 && now.Second == 0 ? 0 : IntervalHours - now.Hour % IntervalHours);
        return next <= now ? next.AddHours(IntervalHours) : next;
    }

    // --- itens ---------------------------------------------------------------------------------

    /// <summary>Drop dos ingredientes da capa (próprio): cada um 0,2% por monstro; o nível vem do nível do monstro.</summary>
    public const double IngredientChance = 0.002;

    public static int IngredientTier(int monsterLevel) => Math.Clamp(1 + (monsterLevel - 5) / 25, 1, Tiers);
}
