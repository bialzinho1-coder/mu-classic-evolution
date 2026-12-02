using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Spawn de monstro. <see cref="HomeX"/>/<see cref="HomeY"/> (unidades lógicas 0-999) é a "casa"
/// do monstro desde a decisão #65 (Era 4a): ele passeia em volta dela, persegue quem chega perto
/// e volta pra ela. Sem casa (-1, chefes de evento) o monstro fica parado e não ataca sozinho.
/// </summary>
public readonly record struct MonsterTemplate(int SpawnId, string Name, int Level, int HomeX = -1, int HomeY = -1,
    bool Passive = false, bool NoRespawn = false, int Hp = 0, bool StartsDormant = false) // decisão #100: portão/estátua e monstros de evento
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
    }

    public static readonly Dictionary<int, List<MonsterTemplate>> SpawnsByMap = new()
    {
        [1] = new List<MonsterTemplate>
        {
            new(0, "Bull Fighter", 5, 433, 883),
            new(1, "Hound", 8, 575, 917),
            new(2, "Spider", 10, 500, 967),
            new(3, "Bull Fighter", 5, 410, 905),
            new(4, "Bull Fighter", 5, 455, 925),
            new(5, "Hound", 8, 600, 890),
            new(6, "Hound", 8, 560, 945),
            new(7, "Spider", 10, 530, 975),
        },

        // Noria (decisão #76, Era 6e): como no original, monstros na floresta em volta da vila
        // élfica — por ora os três primeiros (Goblin, Chain Scorpion, Beetle Monster); Hunter,
        // Forest Monster, Agon e Stone Golem ficam pra depois.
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
        },

        // Devias (decisão #77, Era 6f): campo de neve ao norte de Lorencia. Como no original, os
        // Worms aparecem logo na entrada (sul); Ice Monsters e Hommerds mais ao norte. Assassin,
        // Yeti, Elite Yeti e a Ice Queen ficam pra depois.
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
