namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Estado de uma conexão — vive durante toda a vida do socket. A conta é a do login desta conexão e o
/// personagem é o que entrou no mundo por ela: nenhum dos dois vem do pacote.
/// Desde o "Selecionar personagem" (Diretor, 2026-12-09) a conexão pode voltar a "autenticada, sem
/// personagem" sem fechar: <see cref="ReleaseCharacter"/> é o único jeito de largar o personagem, usado
/// tanto pelo pedido de sair do mundo quanto pelo fim da conexão.
/// </summary>
public sealed class ConnectionSession
{
    public uint SendSequence;
    public Guid? AccountId;
    public Guid? ActiveCharacterId { get; private set; }
    public int RegisterAttempts; // decisão #134

    public const string NotAuthenticated = "Não autenticado — faça login antes de entrar no mundo.";
    public const string AlreadyInWorld = "Você já está no mundo — use \"Selecionar personagem\" antes de entrar com outro.";
    public const string NotInWorld = "Nenhum personagem ativo.";

    public const string LoginWhileInWorld = "Você está no mundo — saia antes de entrar com outra conta.";

    /// <summary>Motivo pra recusar um login nesta conexão agora (revisão de QA, 2026-12-09): com personagem no mundo, a conta não troca.</summary>
    public string? LoginProblem() => ActiveCharacterId is not null ? LoginWhileInWorld : null;

    /// <summary>Motivo pra recusar a entrada no mundo agora, ou nulo se pode entrar.</summary>
    public string? EnterProblem() =>
        AccountId is null ? NotAuthenticated
        : ActiveCharacterId is not null ? AlreadyInWorld
        : null;

    /// <summary>O servidor aceitou a entrada: a conexão passa a falar por esse personagem.</summary>
    public void Enter(Guid characterId)
    {
        if (EnterProblem() is { } problem) throw new InvalidOperationException(problem);
        ActiveCharacterId = characterId;
    }

    /// <summary>
    /// Larga o personagem ativo e devolve quem era (nulo se não havia — a segunda chamada não faz nada).
    /// A conta continua autenticada.
    /// </summary>
    public Guid? ReleaseCharacter()
    {
        var released = ActiveCharacterId;
        ActiveCharacterId = null;
        return released;
    }
}
