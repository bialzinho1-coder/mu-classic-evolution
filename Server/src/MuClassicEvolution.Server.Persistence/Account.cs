namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Conta de jogador. Esqueleto da Etapa 4 — autenticação/hashing de senha e sessões
/// ainda não foram especificados (ver pendências em Documentation/DECISIONS.md).
/// </summary>
public sealed class Account
{
    public Guid Id { get; set; }

    public required string Username { get; set; }

    public required string PasswordHash { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastLoginAt { get; set; }

    public List<Character> Characters { get; set; } = [];

    /// <summary>Zen guardado no baú (decisão #69) — da conta, não do personagem.</summary>
    public long VaultZen { get; set; }
}
