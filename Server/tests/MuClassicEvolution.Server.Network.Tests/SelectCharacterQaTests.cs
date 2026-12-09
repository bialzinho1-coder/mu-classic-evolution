namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>
/// Revisão de QA do "Selecionar personagem" (2026-12-09): bordas do estado da conexão que os testes da entrega
/// não cobriam. Sair do mundo não pode zerar o que é da conexão (limite de criação de conta #134, sequência de envio)
/// nem deixar a conexão entrar sem conta.
/// </summary>
public class SelectCharacterQaTests
{
    [Fact]
    public void Release_KeepsTheRegisterAttempts_TheLimitIsNotResetBySwitching()
    {
        var session = new ConnectionSession { AccountId = Guid.NewGuid(), RegisterAttempts = 5 };
        session.Enter(Guid.NewGuid());
        session.ReleaseCharacter();
        Assert.Equal(5, session.RegisterAttempts);
    }

    [Fact]
    public void Release_KeepsTheSendSequence()
    {
        var session = new ConnectionSession { AccountId = Guid.NewGuid(), SendSequence = 41 };
        session.Enter(Guid.NewGuid());
        session.ReleaseCharacter();
        Assert.Equal(41u, session.SendSequence);
    }

    [Fact]
    public void ManyCycles_AlwaysOneCharacterAtATime()
    {
        var session = new ConnectionSession { AccountId = Guid.NewGuid() };
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        for (var i = 0; i < 50; i++)
        {
            var next = i % 2 == 0 ? a : b;
            session.Enter(next);
            Assert.Equal(ConnectionSession.AlreadyInWorld, session.EnterProblem());
            Assert.Equal(next, session.ReleaseCharacter());
            Assert.Null(session.ActiveCharacterId);
        }
    }

    [Fact]
    public void WithoutAccount_EvenAfterRelease_CannotEnter()
    {
        var session = new ConnectionSession { AccountId = Guid.NewGuid() };
        session.Enter(Guid.NewGuid());
        session.ReleaseCharacter();
        session.AccountId = null;
        Assert.Equal(ConnectionSession.NotAuthenticated, session.EnterProblem());
        Assert.Throws<InvalidOperationException>(() => session.Enter(Guid.NewGuid()));
    }
}
