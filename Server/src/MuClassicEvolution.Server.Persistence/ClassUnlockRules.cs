namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Classes que se liberam com nível na conta (decisão #81, Era 7d), como no MU original: o Magic
/// Gladiator precisa de um personagem nível 220 na conta e o Dark Lord, de um nível 250.
/// Arquivo compartilhado com o cliente.
/// </summary>
public static class ClassUnlockRules
{
    /// <summary>Nível que algum personagem da conta precisa ter (nulo = livre).</summary>
    public static int? RequiredLevel(CharacterClass c) => c switch
    {
        CharacterClass.MagicGladiator => 220,
        CharacterClass.DarkLord => 250,
        _ => null,
    };

    /// <summary>Por que a conta ainda não cria a classe (nulo = pode).</summary>
    public static string? Problem(CharacterClass c, int highestLevelInAccount) =>
        RequiredLevel(c) is { } level && highestLevelInAccount < level
            ? $"{(c == CharacterClass.MagicGladiator ? "Magic Gladiator" : "Dark Lord")} se libera quando a conta tiver um personagem nível {level}."
            : null;
}
