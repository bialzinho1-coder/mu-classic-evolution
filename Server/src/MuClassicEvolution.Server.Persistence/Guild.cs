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

    /// <summary>Decisão #97: emblema 8×8 de 16 cores (64 dígitos hex, <see cref="GuildEmblemRules"/>).</summary>
    public string Emblem { get; set; } = "";

    /// <summary>Guild Alliance (decisão #18, até 4 guildas) — nulo se a guilda não está em nenhuma.</summary>
    public Guid? AllianceId { get; set; }

    /// <summary>Pontuação de guilda para o Castle Siege (decisão #19): +100 vitória, +50 defesa, +10/abate.</summary>
    public long Score { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>
/// Decisão #111: hostilidade entre alianças, como no original — os membros dos dois lados podem se atacar sem virar PK.
/// O "lado" é a aliança (<see cref="Guild.AllianceId"/>) ou, sem aliança, a própria guilda.
/// </summary>
public sealed class GuildHostility
{
    public Guid Id { get; set; }
    public Guid SideA { get; set; }
    public Guid SideB { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
