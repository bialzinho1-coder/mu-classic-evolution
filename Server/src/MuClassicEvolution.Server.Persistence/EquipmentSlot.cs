namespace MuClassicEvolution.Server.Persistence;

/// <summary>12 slots de equipamento aprovados (decisão #25, ver Documentation/COMBAT_AND_ITEMS.md). "Pet" fica reservado, sem sistema de pet ainda.</summary>
public enum EquipmentSlot
{
    Helm = 1,
    Armor = 2,
    Pants = 3,
    Gloves = 4,
    Boots = 5,
    Wings = 6,
    WeaponRight = 7,
    WeaponLeft = 8,
    Pendant = 9,
    RingLeft = 10,
    RingRight = 11,
    Pet = 12,

    /// <summary>Item consumível (ex.: ticket de evento) — não é um slot de equipamento de verdade, reaproveita a infraestrutura de Item para evitar um sistema paralelo (simplificação).</summary>
    Consumable = 13,
}
