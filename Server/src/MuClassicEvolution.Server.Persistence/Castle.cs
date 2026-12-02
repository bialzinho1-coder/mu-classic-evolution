namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// O castelo do Castle Siege (decisões #33 e #103): fica no Vale de Loren e é de quem registrou o selo no último cerco.
/// </summary>
public sealed class Castle
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Nulo = sem dono. Guarda o Id da <b>guilda</b> que registrou o selo (a aliança dela é recalculada na hora).</summary>
    public Guid? OwnerAllianceId { get; set; }
}

/// <summary>Decisão #103: inscrição de uma guilda no Castle Siege da semana (o ciclo começa no domingo à 0h).</summary>
public sealed class SiegeRegistration
{
    public Guid Id { get; set; }
    public Guid GuildId { get; set; }
    public DateTimeOffset CycleStart { get; set; }
    /// <summary>Marcas do Lorde entregues pela guilda neste ciclo.</summary>
    public int Marks { get; set; }
}
