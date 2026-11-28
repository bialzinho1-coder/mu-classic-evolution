namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// As 15 classes aprovadas do projeto (ver Documentation/CLASSES.md, decisão #13).
/// Nomes e evoluções seguem o roster oficial do MU Online, verificado via pesquisa pública.
/// </summary>
public enum CharacterClass
{
    DarkKnight = 1,
    DarkWizard = 2,
    FairyElf = 3,
    MagicGladiator = 4,
    DarkLord = 5,
    Summoner = 6,
    RageFighter = 7,
    GrowLancer = 8,
    RuneMage = 9,
    Slayer = 10,
    GunCrusher = 11,
    WhiteWizard = 12,
    IllusionKnight = 13,
    Alchemist = 14,
    Crusader = 15,

    /// <summary>16ª classe (decisão #35) — adicionada depois das outras 15, por isso fora de ordem alfabética/temática aqui.</summary>
    Lemuria = 16,
}
