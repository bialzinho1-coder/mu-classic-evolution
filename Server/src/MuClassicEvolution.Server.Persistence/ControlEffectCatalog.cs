namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Efeito de controle (CC) de uma habilidade de Mobilidade/Controle (decisão #48,
/// SKILLS_CLASSES_MODERNAS_LVL400.md §2/§4). <see cref="Magnitude"/> só é usado por
/// <see cref="ControlType.Slow"/> (fração de aumento no cooldown de ataque normal do alvo);
/// para <see cref="ControlType.Stun"/> é sempre 0 (atordoamento é só presença/ausência).
/// </summary>
public readonly record struct ControlEffectDefinition(ControlType Type, double Magnitude);

/// <summary>
/// Das 16 habilidades de Mobilidade/Controle (8 modernas + 8 clássicas, decisões #48/#50), só 6
/// têm um efeito de controle de verdade sobre o alvo no design aprovado — as outras 10 são
/// deslocamento puro (teleporte/gap-closer/recuo), sem nenhum efeito listado no catálogo (ver
/// nota de escopo: o deslocamento em si não está implementado em código, só o dano e, quando
/// existir, o CC).
/// </summary>
public static class ControlEffectCatalog
{
    public static readonly Dictionary<int, ControlEffectDefinition> Definitions = new()
    {
        [103] = new(ControlType.Stun, 0),       // Grow Lancer "Investida Ágil" — atordoa 1,5s
        [603] = new(ControlType.Stun, 0),       // Illusion Knight "Clone Evasivo" — confunde (tratado como atordoamento)
        [703] = new(ControlType.Slow, 0.50),    // Alchemist "Fuga Alquímica" — lentidão: +50% no cooldown de ataque normal do alvo

        [903] = new(ControlType.Stun, 0),       // Dark Knight "Investida Brutal" — atordoa (decisão #50)
        [1403] = new(ControlType.Stun, 0),      // Summoner "Sono Amaldiçoado" — atordoa (sono, decisão #50)
        [1503] = new(ControlType.Stun, 0),      // Rage Fighter "Avanço Implacável" — atordoa (decisão #50)
    };
}
