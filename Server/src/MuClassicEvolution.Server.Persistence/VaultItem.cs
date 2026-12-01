namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Item guardado no baú (decisão #69). O baú é da conta: todos os personagens dela veem os
/// mesmos itens. Ao guardar, o item sai da tabela de itens do personagem e vem pra cá com o
/// mesmo Id (e volta com o mesmo Id ao ser retirado).
/// </summary>
public sealed class VaultItem
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Account? Account { get; set; }

    public int TemplateId { get; set; }

    public int UpgradeLevel { get; set; }

    public bool IsExcellent { get; set; }

    /// <summary>Decisão #90: opções e durabilidade vão junto pro baú (antes o baú "consertava" o item).</summary>
    public int Options { get; set; }

    public int Durability { get; set; } = DurabilityRules.Full;

    /// <summary>Coluna/linha do canto superior esquerdo na grade 8×15 do baú.</summary>
    public int GridX { get; set; }

    public int GridY { get; set; }

    public int Quantity { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }
}
