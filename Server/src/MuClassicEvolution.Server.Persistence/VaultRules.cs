using System;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Regras do baú da conta (decisão #69, Era 5b), no espírito do "Safety Guardian" do MU original:
/// grade de 8 colunas × 15 linhas compartilhada pelos personagens da conta, Zen guardado à parte
/// e uma pequena taxa pra retirar item, que cresce com o nível. Lógica pura — o mesmo arquivo é
/// compilado no cliente (modo offline).
/// </summary>
public static class VaultRules
{
    public const int Columns = 8;
    public const int Rows = 15;

    /// <summary>Teto de Zen no baú (o do original: 999.999.999).</summary>
    public const long MaxZen = 999_999_999;

    /// <summary>Taxa pra tirar um item do baú: 10 Zen + 2 por nível do personagem (nível 1 = 12, nível 400 = 810). Guardar é de graça.</summary>
    public static long WithdrawFee(int characterLevel) => 10 + 2L * Math.Max(1, characterLevel);

    // --- Decisão #110: senha do baú (como no original/OpenMU) -------------------------------------------------------------
    // Com senha, o baú começa trancado a cada vez que se entra no jogo: dá pra guardar, mas tirar item, mexer e tirar Zen
    // só depois de destrancar com a senha. Pôr ou tirar a senha pede a senha da conta.

    public const int PinLength = 4;

    /// <summary>Estado do baú mostrado na janela.</summary>
    public const byte NoPin = 0, Locked = 1, Unlocked = 2;

    public static string? PinProblem(string pin) =>
        pin.Length != PinLength || !pin.All(char.IsAsciiDigit) ? $"A senha do baú tem {PinLength} números." : null;

    public const string LockedMessage = "O baú está trancado — destranque com a senha pra tirar ou mexer nos itens.";

    /// <summary>
    /// Quanto Zen dá pra mover: <paramref name="amount"/> positivo guarda (limitado ao que o personagem
    /// tem e ao teto do baú), negativo retira (limitado ao que o baú tem). Devolve o valor efetivo e o erro, se houver.
    /// </summary>
    public static (long Amount, string? Error) ZenTransfer(long amount, long characterZen, long vaultZen)
    {
        if (amount == 0) return (0, "Digite um valor.");
        if (amount > 0)
        {
            if (characterZen <= 0) return (0, "Você não tem Zen pra guardar.");
            var room = MaxZen - vaultZen;
            if (room <= 0) return (0, "O baú já está no limite de Zen.");
            return (Math.Min(Math.Min(amount, characterZen), room), null);
        }

        if (vaultZen <= 0) return (0, "Não há Zen no baú.");
        return (-Math.Min(-amount, vaultZen), null);
    }
}
