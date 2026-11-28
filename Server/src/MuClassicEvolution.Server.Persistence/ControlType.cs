namespace MuClassicEvolution.Server.Persistence;

/// <summary>Tipos de controle (CC) das habilidades de Mobilidade/Controle (decisão #48).</summary>
public enum ControlType
{
    /// <summary>Atordoamento/confusão — impede qualquer ação (ataque normal, habilidade, Buff) enquanto ativo.</summary>
    Stun,

    /// <summary>Lentidão — aumenta o cooldown de ataque normal do alvo enquanto ativo.</summary>
    Slow,
}
