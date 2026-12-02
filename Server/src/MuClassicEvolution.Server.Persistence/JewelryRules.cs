namespace MuClassicEvolution.Server.Persistence;

/// <summary>Decisão #114: elemento da resistência de um anel/colar.</summary>
public enum Element : byte { None = 0, Ice = 1, Poison = 2, Lightning = 3, Fire = 4 }

/// <summary>
/// Anéis e colares do original (decisão #114; referência: OpenMU, licença MIT, Version075): cada um dá resistência ao seu
/// elemento — 1 no +0 e mais 1 por nível, até +4 (vale a maior entre as peças equipadas, como no original). A resistência
/// diminui a chance de pegar o efeito do elemento: 1 / (resistência + 1). Os anéis têm as opções Excelentes de defesa; os
/// colares, as de ataque. A Joia da Vida dá recuperação de HP (+1% por nível, até 3). Caem dos monstros (nenhum NPC vende).
/// </summary>
public static class JewelryRules
{
    public const int RingOfIce = 121, RingOfPoison = 122, PendantOfLightning = 123, PendantOfFire = 124;
    public const int MaxLevel = 4, LifeMaxLevel = 3;

    public static bool IsJewelry(int templateId) => templateId is >= RingOfIce and <= PendantOfFire;

    public static Element ElementOf(int templateId) => templateId switch
    {
        RingOfIce => Element.Ice,
        RingOfPoison => Element.Poison,
        PendantOfLightning => Element.Lightning,
        PendantOfFire => Element.Fire,
        _ => Element.None,
    };

    public static int Resistance(int level) => 1 + System.Math.Clamp(level, 0, MaxLevel);

    public static string ElementName(Element e) => e switch
    {
        Element.Ice => "gelo", Element.Poison => "veneno", Element.Lightning => "raio", Element.Fire => "fogo", _ => "",
    };
}
