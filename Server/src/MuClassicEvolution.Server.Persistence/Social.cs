namespace MuClassicEvolution.Server.Persistence;

/// <summary>Amizade (decisão #99): uma linha pra cada lado — A tem B e B tem A.</summary>
public sealed class Friendship
{
    public Guid Id { get; set; }
    public Guid CharacterId { get; set; }
    public Guid FriendId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Carta do correio (decisão #99): chega mesmo com o destinatário desconectado.</summary>
public sealed class Letter
{
    public Guid Id { get; set; }
    public Guid ToCharacterId { get; set; }
    public required string FromName { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset SentAt { get; set; }
    public bool IsRead { get; set; }
}

/// <summary>Limites da lista de amigos e do correio (decisão #99, próprios no espírito do original). Compartilhado com o cliente.</summary>
public static class SocialRules
{
    public const int MaxFriends = 50;
    public const int MaxLetters = 50;
    public const int SubjectMaxLength = 30;
    public const int BodyMaxLength = 300;
    public const int InviteSeconds = 30;

    /// <summary>Por que essa carta não pode ser mandada (nulo = pode).</summary>
    public static string? LetterProblem(string subject, string body) =>
        string.IsNullOrWhiteSpace(subject) ? "Escreva o título da carta."
        : subject.Trim().Length > SubjectMaxLength ? $"Título com até {SubjectMaxLength} letras."
        : string.IsNullOrWhiteSpace(body) ? "Escreva a carta."
        : body.Trim().Length > BodyMaxLength ? $"Carta com até {BodyMaxLength} letras."
        : null;
}
