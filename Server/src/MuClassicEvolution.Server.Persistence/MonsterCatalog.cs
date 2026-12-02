using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Spawn de monstro. <see cref="HomeX"/>/<see cref="HomeY"/> (unidades lógicas 0-999) é a "casa"
/// do monstro desde a decisão #65 (Era 4a): ele passeia em volta dela, persegue quem chega perto
/// e volta pra ela. Sem casa (-1, chefes de evento) o monstro fica parado e não ataca sozinho.
/// </summary>
public readonly record struct MonsterTemplate(int SpawnId, string Name, int Level, int HomeX = -1, int HomeY = -1,
    bool Passive = false, bool NoRespawn = false, int Hp = 0, bool StartsDormant = false, // decisão #100: portão/estátua e monstros de evento
    bool Guard = false) // decisão #108: guarda da cidade — só ataca PK, ninguém ataca ele
{
    public bool HasHome => HomeX >= 0 && HomeY >= 0;
}

/// <summary>
/// Spawns de monstros por mapa (decisão #24, ver Documentation/WORLD_CONTENT.md, Tier 1).
/// Só o Lorencia (mapa #1) está populado por ora — os demais mapas ficam como pendência,
/// já que todo personagem novo começa lá (ver Character.MapId). Desde a decisão #65 são 8
/// monstros no campo ao sul da cidade, em três grupos (o mesmo arquivo é compilado no cliente
/// pro modo offline).
/// </summary>
public static class MonsterCatalog
{
    /// <summary>Decisão #100: os 7 Blood Castles (mapas 110–116) com os monstros de cada fase, adormecidos até o evento.</summary>
    static MonsterCatalog()
    {
        for (var tier = 1; tier <= BloodCastleRules.Tiers; tier++) SpawnsByMap[BloodCastleRules.MapId(tier)] = BloodCastleRules.Spawns(tier);
        for (var square = 1; square <= DevilSquareRules.Squares; square++) SpawnsByMap[DevilSquareRules.MapId(square)] = DevilSquareRules.Spawns(square); // decisão #101
        for (var castle = 1; castle <= ChaosCastleRules.Castles; castle++) SpawnsByMap[ChaosCastleRules.MapId(castle)] = ChaosCastleRules.Spawns(castle); // decisão #102
        SpawnsByMap[CastleSiegeRules.MapId] = CastleSiegeRules.Spawns(); // decisão #103: portões e estátuas do castelo
        // Decisão #108: guardas nas quatro saídas de Lorencia, Noria e Devias (logo fora da zona segura).
        foreach (var town in new[] { 1, 2, 3 }) SpawnsByMap[town].AddRange(TownGuards(town));
        foreach (var town in InvasionRules.Maps) SpawnsByMap[town].AddRange(InvasionRules.Spawns(town)); // decisão #115: invasões (adormecidas)
    }

    /// <summary>Guardas da cidade (OpenMU: nível 90, 10 mil de HP): atacam só PK de 1º/2º estágio fora da zona segura; invencíveis (próprio).</summary>
    public static readonly int GuardLevel = 90, GuardHp = 10_000;
    public static IEnumerable<MonsterTemplate> TownGuards(int mapId)
    {
        var (_, x, y) = MapCatalog.RespawnPoint(mapId);
        var r = PkRules.SafeRadius + 45; // na estrada, logo depois da muralha
        (int X, int Y)[] dirs = [(0, -1), (0, 1), (-1, 0), (1, 0)];
        for (var i = 0; i < dirs.Length; i++)
        {
            // Decisão #109: se o ponto cai numa parede ou casa, anda mais pra fora até achar chão livre.
            var (gx, gy) = (x + dirs[i].X * r, y + dirs[i].Y * r);
            for (var k = 0; k < 12 && MapObstacles.IsBlocked(mapId, gx, gy); k++) (gx, gy) = (gx + dirs[i].X * 5, gy + dirs[i].Y * 5);
            yield return new(9001 + i, "Guarda da Cidade", GuardLevel, gx, gy, Hp: GuardHp, Guard: true);
        }
    }

    public static readonly Dictionary<int, List<MonsterTemplate>> SpawnsByMap = new()
    {
        // Decisão #112: os níveis e a ficha de cada monstro são os do original (MonsterStatsCatalog); entraram os que faltavam
        // em cada mapa. A posição ainda é própria (o cenário é nosso) — a distribuição de verdade vem com os mapas em tamanho real.
        [1] = new List<MonsterTemplate>
        {
            new(0, "Bull Fighter", 6, 433, 883),
            new(1, "Hound", 9, 575, 917),
            new(2, "Spider", 2, 500, 967),
            new(3, "Bull Fighter", 6, 410, 905),
            new(4, "Bull Fighter", 6, 455, 925),
            new(5, "Hound", 9, 600, 890),
            new(6, "Hound", 9, 560, 945),
            new(7, "Spider", 2, 530, 975),
            new(8, "Budge Dragon", 4, 150, 450),
            new(9, "Budge Dragon", 4, 180, 520),
            new(10, "Budge Dragon", 4, 130, 580),
            new(11, "Elite Bull Fighter", 12, 850, 150),
            new(12, "Elite Bull Fighter", 12, 900, 210),
            new(13, "Elite Bull Fighter", 12, 820, 230),
            new(14, "Lich", 14, 150, 150),
            new(15, "Lich", 14, 210, 120),
            new(16, "Giant", 17, 880, 820),
            new(17, "Giant", 17, 930, 880),
            new(18, "Skeleton Warrior", 19, 120, 860),
            new(19, "Skeleton Warrior", 19, 180, 920),
        },

        // Noria (decisão #76, Era 6e): como no original, monstros na floresta em volta da vila élfica (os outros entraram na #112).
        [2] = new List<MonsterTemplate>
        {
            new(0, "Goblin", 3, 320, 330),
            new(1, "Goblin", 3, 355, 300),
            new(2, "Goblin", 3, 295, 365),
            new(3, "Chain Scorpion", 5, 690, 720),
            new(4, "Chain Scorpion", 5, 725, 690),
            new(5, "Chain Scorpion", 5, 735, 745),
            new(6, "Beetle Monster", 10, 800, 440),
            new(7, "Beetle Monster", 10, 815, 505),
            new(8, "Elite Goblin", 8, 380, 250),
            new(9, "Elite Goblin", 8, 250, 300),
            new(10, "Hunter", 13, 820, 250),
            new(11, "Hunter", 13, 870, 300),
            new(12, "Forest Monster", 15, 200, 700),
            new(13, "Forest Monster", 15, 250, 760),
            new(14, "Agon", 16, 650, 880),
            new(15, "Agon", 16, 720, 900),
            new(16, "Stone Golem", 18, 880, 800),
            new(17, "Stone Golem", 18, 900, 860),
        },

        // Devias (decisão #77, Era 6f): campo de neve ao norte de Lorencia. Como no original, os Worms aparecem logo na
        // entrada (sul); Ice Monsters e Hommerds mais ao norte; os outros (e a Ice Queen) entraram na #112.
        [3] = new List<MonsterTemplate>
        {
            new(0, "Worm", 20, 400, 830),
            new(1, "Worm", 20, 600, 840),
            new(2, "Worm", 20, 430, 760),
            new(3, "Ice Monster", 22, 300, 250),
            new(4, "Ice Monster", 22, 260, 310),
            new(5, "Ice Monster", 22, 335, 320),
            new(6, "Hommerd", 24, 700, 250),
            new(7, "Hommerd", 24, 745, 305),
            new(8, "Assassin", 26, 800, 500),
            new(9, "Assassin", 26, 850, 560),
            new(10, "Yeti", 30, 200, 150),
            new(11, "Yeti", 30, 260, 120),
            new(12, "Elite Yeti", 36, 700, 100),
            new(13, "Elite Yeti", 36, 740, 170),
            new(14, "Ice Queen", 52, 500, 120),
        },

        // Mapas de evento: o Blood Castle (decisão #100) e o Devil Square (#101) entram no construtor estático.
    };
}

/// <summary>IDs de mapa reservados para eventos (fora do range 1-12 dos mapas normais de WORLD_CONTENT.md).</summary>
public static class EventMapIds
{
    public const int BloodCastle = 101;
    public const int DevilSquare = 102;
    public const int ChaosCastle = 103;
    public const int CastleSiege = 104;
}
