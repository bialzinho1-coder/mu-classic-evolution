namespace MuClassicEvolution.Server.Persistence;

/// <summary>Atributo exigido para equipar um item (decisão #34, CLASSES_MODERNAS_LVL400.md §5).</summary>
public enum AttributeType
{
    None = 0,
    Strength = 1,
    Agility = 2,
    Vitality = 3,
    Energy = 4,

    /// <summary>Só existe no Dark Lord (decisão #23); nenhum item exige Comando.</summary>
    Command = 5,
}
