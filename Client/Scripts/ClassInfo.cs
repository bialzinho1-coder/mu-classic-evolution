using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Decisão #134: nome e apresentação das classes nas telas de escolher e criar personagem. Na criação só
/// aparecem as classes que já têm boneco próprio no jogo; as outras continuam existindo no servidor.
/// </summary>
public static class ClassInfo
{
    /// <summary>Classes que a tela de criação oferece, na ordem em que aparecem.</summary>
    public static readonly (CharacterClass Class, string About)[] Creatable =
    {
        (CharacterClass.DarkKnight, "Guerreiro de espada e armadura pesada. Muita vida e golpe forte de perto."),
        (CharacterClass.DarkWizard, "Mago de cajado. Ataca de longe com magia: pouca vida, muito dano."),
        (CharacterClass.FairyElf, "Arqueira de Noria. Atira de longe com o arco e fortalece o grupo."),
        (CharacterClass.MagicGladiator, "Espada e magia no mesmo personagem. Ganha 7 pontos por nível."),
        (CharacterClass.DarkLord, "Comandante de cetro, com corvo e cavalo. Ganha 7 pontos por nível."),
    };

    public static string Name(byte classId) => (CharacterClass)classId switch
    {
        CharacterClass.DarkKnight => "Dark Knight",
        CharacterClass.DarkWizard => "Dark Wizard",
        CharacterClass.FairyElf => "Fairy Elf",
        CharacterClass.MagicGladiator => "Magic Gladiator",
        CharacterClass.DarkLord => "Dark Lord",
        CharacterClass.Summoner => "Summoner",
        CharacterClass.RageFighter => "Rage Fighter",
        CharacterClass.GrowLancer => "Grow Lancer",
        CharacterClass.RuneMage => "Rune Mage",
        CharacterClass.Slayer => "Slayer",
        CharacterClass.GunCrusher => "Gun Crusher",
        CharacterClass.WhiteWizard => "White Wizard",
        CharacterClass.IllusionKnight => "Illusion Knight",
        CharacterClass.Alchemist => "Alchemist",
        CharacterClass.Crusader => "Crusader",
        CharacterClass.Lemuria => "Lemuria",
        _ => $"Classe {classId}",
    };

    /// <summary>Onde a classe começa (como no original: a elfa em Noria, as outras em Lorencia).</summary>
    public static string StartTown(CharacterClass c) => c == CharacterClass.FairyElf ? "Noria" : "Lorencia";
}
