namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Único castelo disputado no Castle Siege (decisão #19/#33) — esqueleto simplificado, sem
/// vínculo a um dos 12 mapas de WORLD_CONTENT.md ainda (usa o mapa de evento reservado 104).
/// </summary>
public sealed class Castle
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Nulo = sem dono (ninguém venceu um siege ainda).</summary>
    public Guid? OwnerAllianceId { get; set; }
}
