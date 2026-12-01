namespace MuClassicEvolution.Server.Persistence;

/// <summary>Instância de item pertencente a um personagem. Sem sockets ainda (pendência).</summary>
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

    /// <summary>Coluna/linha do canto superior esquerdo na mochila 8×8 (decisão #63). Nulo quando equipado (ou item antigo ainda sem lugar, colocado na próxima leitura do inventário).</summary>
    public int? GridX { get; set; }

    public int? GridY { get; set; }

    /// <summary>Quantidade empilhada (decisão #68): poções e pergaminhos até <see cref="ConsumableCatalog.MaxStack"/>; equipamento é sempre 1.</summary>
    public int Quantity { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }
}
