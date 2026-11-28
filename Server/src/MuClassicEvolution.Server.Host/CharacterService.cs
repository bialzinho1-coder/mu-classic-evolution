using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ICharacterService"/>. Regras de validação (nome, limite por
/// conta) são decisões de design feitas aqui, não cobertas por nenhum documento aprovado
/// ainda — ajustáveis.
/// </summary>
public sealed partial class CharacterService(IDbContextFactory<MuDbContext> dbContextFactory) : ICharacterService
{
    private const int MaxCharactersPerAccount = 5;

    [GeneratedRegex("^[A-Za-z0-9]{4,10}$")]
    private static partial Regex NamePattern();

    public async Task<(bool Success, string Message, LoginCharacterInfo? Character)> CreateCharacterAsync(
        Guid accountId, string name, byte classId, CancellationToken cancellationToken)
    {
        if (!NamePattern().IsMatch(name))
        {
            return (false, "Nome inválido: use 4 a 10 letras/números, sem espaços ou símbolos.", null);
        }

        if (!Enum.IsDefined(typeof(CharacterClass), (int)classId))
        {
            return (false, "Classe inválida.", null);
        }

        var characterClass = (CharacterClass)classId;

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var accountCharacterCount = await db.Characters.CountAsync(c => c.AccountId == accountId, cancellationToken);
        if (accountCharacterCount >= MaxCharactersPerAccount)
        {
            return (false, $"Limite de {MaxCharactersPerAccount} personagens por conta atingido.", null);
        }

        var nameTaken = await db.Characters.AnyAsync(c => c.Name == name, cancellationToken);
        if (nameTaken)
        {
            return (false, "Esse nome de personagem já está em uso.", null);
        }

        var baseStats = ClassBaseStatsTable.Values[characterClass];

        var character = new Character
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Name = name,
            Class = characterClass,
            Level = 1,
            Experience = 0,
            Strength = baseStats.Strength,
            Agility = baseStats.Agility,
            Vitality = baseStats.Vitality,
            Energy = baseStats.Energy,
            Command = baseStats.Command,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        db.Characters.Add(character);
        await db.SaveChangesAsync(cancellationToken);

        return (true, "Personagem criado com sucesso.", new LoginCharacterInfo(character.Name, classId, character.Level));
    }
}
