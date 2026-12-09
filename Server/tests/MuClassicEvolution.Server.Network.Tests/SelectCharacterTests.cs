namespace MuClassicEvolution.Server.Network.Tests;

/// <summary>
/// Selecionar personagem (Diretor, 2026-12-09): sair do mundo sem fechar a conexão. A conexão volta a
/// "autenticada, sem personagem"; trocar de personagem passa obrigatoriamente pela saída.
/// </summary>
public class SelectCharacterTests
{
    [Fact]
    public void LeaveWorld_UsesItsOwnOpcodes_FreeInTheEnum()
    {
        Assert.Equal(1194, (int)GameOpcode.LeaveWorldRequest);
        Assert.Equal(1195, (int)GameOpcode.LeaveWorldResponse);
        var values = Enum.GetValues<GameOpcode>().Select(o => (int)o).ToList();
        Assert.Equal(values.Count, values.Distinct().Count()); // nenhum número repetido
    }

    [Fact]
    public void LeaveWorldResponse_HasTheLoginResponseFormat_RoundTrip()
    {
        var characters = new List<LoginCharacterInfo> { new("Ênio", 1, 47), new("Maga", 2, 1), new("Elfa", 3, 400) };
        var (success, message, read) = LoginResponseMessage.Read(LoginResponseMessage.Write(true, "Você saiu do mundo.", characters));
        Assert.True(success);
        Assert.Equal("Você saiu do mundo.", message);
        Assert.Equal(characters, read);
    }

    [Fact]
    public void LeaveWorldResponse_Refused_HasAnEmptyList()
    {
        var (success, message, read) = LoginResponseMessage.Read(LoginResponseMessage.Write(false, ConnectionSession.NotInWorld, []));
        Assert.False(success);
        Assert.Equal(ConnectionSession.NotInWorld, message);
        Assert.Empty(read);
    }

    [Fact]
    public void Enter_WithoutLogin_IsRefused()
    {
        var session = new ConnectionSession();
        Assert.Equal(ConnectionSession.NotAuthenticated, session.EnterProblem());
        Assert.Throws<InvalidOperationException>(() => session.Enter(Guid.NewGuid()));
        Assert.Null(session.ActiveCharacterId);
    }

    [Fact]
    public void Enter_Twice_IsRefused_TheFirstCharacterStays()
    {
        var first = Guid.NewGuid();
        var session = new ConnectionSession { AccountId = Guid.NewGuid() };
        Assert.Null(session.EnterProblem());
        session.Enter(first);

        Assert.Equal(ConnectionSession.AlreadyInWorld, session.EnterProblem());
        Assert.Throws<InvalidOperationException>(() => session.Enter(Guid.NewGuid()));
        Assert.Equal(first, session.ActiveCharacterId);
    }

    [Fact]
    public void Release_GivesBackTheCharacterOnce_AndKeepsTheAccount()
    {
        var account = Guid.NewGuid();
        var character = Guid.NewGuid();
        var session = new ConnectionSession { AccountId = account };
        session.Enter(character);

        Assert.Equal(character, session.ReleaseCharacter());
        Assert.Null(session.ActiveCharacterId);
        Assert.Equal(account, session.AccountId);

        // Segundo pedido seguido (ou o fim da conexão logo depois): nada a largar, nada a repetir.
        Assert.Null(session.ReleaseCharacter());
        Assert.Null(session.ReleaseCharacter());
    }

    [Fact]
    public void Release_WithoutBeingInTheWorld_DoesNothing()
    {
        Assert.Null(new ConnectionSession().ReleaseCharacter());
        Assert.Null(new ConnectionSession { AccountId = Guid.NewGuid() }.ReleaseCharacter());
    }

    [Fact]
    public void AfterRelease_AnotherCharacterOfTheSameConnection_CanEnter()
    {
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        var session = new ConnectionSession { AccountId = Guid.NewGuid() };
        session.Enter(first);
        session.ReleaseCharacter();

        Assert.Null(session.EnterProblem());
        session.Enter(second);
        Assert.Equal(second, session.ActiveCharacterId);

        // E voltar pro mesmo também vale.
        session.ReleaseCharacter();
        session.Enter(first);
        Assert.Equal(first, session.ActiveCharacterId);
    }
}
