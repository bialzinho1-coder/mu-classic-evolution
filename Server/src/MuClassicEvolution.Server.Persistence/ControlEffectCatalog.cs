namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Efeito de controle (CC) de uma habilidade de Mobilidade/Controle (decisão #48,
/// SKILLS_CLASSES_MODERNAS_LVL400.md §2/§4). <see cref="Magnitude"/> só é usado por
/// <see cref="ControlType.Slow"/> (fração de aumento no cooldown de ataque normal do alvo);
/// para <see cref="ControlType.Stun"/> é sempre 0 (atordoamento é só presença/ausência).
/// </summary>
public readonly record struct ControlEffectDefinition(ControlType Type, double Magnitude);

/// <summary>
/// Das 8 habilidades de Mobilidade/Controle (103/203/.../803), só 3 têm um efeito de controle
/// de verdade sobre o alvo no design aprovado — as outras 5 são deslocamento puro (teleporte/
/// gap-closer/recuo), sem nenhum efeito listado no catálogo (decisão #48, ver nota de escopo:
/// o deslocamento em si não está implementado em código, só o dano e, quando existir, o CC).
/// </summary>
public static class ControlEffectCatalog
{
    public static readonly Dictionary<int, ControlEffectDefinition> Definitions = new()
    {
        [103] = new(ControlType.Stun, 0),       // Grow Lancer "Investida Ágil" — atordoa 1,5s
        [603] = new(ControlType.Stun, 0),       // Illusion Knight "Clone Evasivo" — confunde (tratado como atordoamento)
        [703] = new(ControlType.Slow, 0.50),    // Alchemist "Fuga Alquímica" — lentidão: +50% no cooldown de ataque normal do alvo
    };
}
