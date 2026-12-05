using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Decisão #134: regras da conta criada pela tela de entrada. Usuário como no MU clássico (4 a 10
/// letras/números, a mesma regra do nome do personagem); senha de 4 a 20 caracteres sem espaço.
/// O cliente usa o mesmo arquivo pra avisar antes de mandar — quem decide é o servidor.
/// </summary>
public static class AccountRules
{
    public const int UsernameMin = 4, UsernameMax = 10;
    public const int PasswordMin = 4, PasswordMax = 20;

    public const string UsernameHint = "Usuário: 4 a 10 letras ou números, sem espaços.";
    public const string PasswordHint = "Senha: 4 a 20 caracteres, sem espaços.";

    /// <summary>O que há de errado com o usuário (nulo = pode).</summary>
    public static string? UsernameProblem(string? username)
    {
        if (string.IsNullOrEmpty(username)) return "Digite um usuário.";
        if (username.Length < UsernameMin || username.Length > UsernameMax || !username.All(IsAsciiLetterOrDigit)) return UsernameHint;
        return null;
    }

    /// <summary>O que há de errado com a senha (nulo = pode).</summary>
    public static string? PasswordProblem(string? password)
    {
        if (string.IsNullOrEmpty(password)) return "Digite uma senha.";
        if (password.Length < PasswordMin || password.Length > PasswordMax || password.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) return PasswordHint;
        return null;
    }

    private static bool IsAsciiLetterOrDigit(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9';
}
