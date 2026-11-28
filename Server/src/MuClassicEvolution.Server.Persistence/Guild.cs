namespace MuClassicEvolution.Server.Persistence;

public enum GuildRank
{
    Member = 0,
    Master = 1,
}

/// <summary>
/// Guilda (decisão #18, ver Documentation/GUILDS.md). Esqueleto: sem Guild Alliance nem Guild
/// War ainda (dependem de Castle Siege, não implementado) — pendências registradas.
/// </summary>
public sealed class Guild
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string Notice { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
