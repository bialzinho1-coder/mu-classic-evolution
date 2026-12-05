namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #134: regras da conta criada pela tela de entrada.</summary>
public class AccountTests134
{
    [Theory]
    [InlineData("Heroi")]
    [InlineData("abcd")]
    [InlineData("Jogador123")]
    public void Username_WithFourToTenLettersOrDigits_IsAccepted(string username) =>
        Assert.Null(AccountRules.UsernameProblem(username));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]            // curto
    [InlineData("abcdefghijk")]    // 11
    [InlineData("meu nome")]       // espaço
    [InlineData("joão1")]          // acento
    [InlineData("a_b-c")]          // símbolo
    public void Username_OutsideTheRule_IsRefused(string? username) =>
        Assert.NotNull(AccountRules.UsernameProblem(username));

    [Theory]
    [InlineData("1234")]
    [InlineData("Senha!@#2026")]
    [InlineData("12345678901234567890")] // 20
    public void Password_WithFourToTwentyCharacters_IsAccepted(string password) =>
        Assert.Null(AccountRules.PasswordProblem(password));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("123456789012345678901")] // 21
    [InlineData("com espaco")]
    [InlineData("tab\tdentro")]
    public void Password_OutsideTheRule_IsRefused(string? password) =>
        Assert.NotNull(AccountRules.PasswordProblem(password));

    [Fact]
    public void EmptyFields_SayWhatIsMissing()
    {
        Assert.Equal("Digite um usuário.", AccountRules.UsernameProblem(""));
        Assert.Equal("Digite uma senha.", AccountRules.PasswordProblem(""));
        Assert.Equal(AccountRules.UsernameHint, AccountRules.UsernameProblem("ab"));
        Assert.Equal(AccountRules.PasswordHint, AccountRules.PasswordProblem("ab"));
    }
}
