namespace MuClassicEvolution.Server.Persistence;

/// <summary>Instância de item pertencente a um personagem. Esqueleto — sem posição de grade no inventário, sem sockets ainda (pendências).</summary>
public sealed class Item
{
    public Guid Id { get; set; }

    public Guid CharacterId { get; set; }

    public Character? Character { get; set; }

    public int TemplateId { get; set; }

    /// <summary>+0 a +15 (decisão #25).</summary>
    public int UpgradeLevel { get; set; }

    public bool IsExcellent { get; set; }

    /// <summary>Nulo = está na mochila, não equipado.</summary>
    public EquipmentSlot? EquippedSlot { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
