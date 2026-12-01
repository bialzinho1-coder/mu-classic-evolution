using System.Collections.Generic;
using MUClassicEvolution.Client.Network;

namespace MUClassicEvolution.Client;

/// <summary>
/// Estado simples compartilhado entre cenas (login → seleção/criação de personagem). A
/// conexão viva fica aqui para sobreviver à troca de cena — sem gerenciamento de sessão/token
/// real ainda (ver pendências em Documentation/PROTOCOL.md).
/// </summary>
public static class GameSession
{
    public static List<(string Name, byte ClassId, int Level)> Characters { get; set; } = new();

    public static ServerConnection? Connection { get; set; }

    // Estado do personagem ativo depois de EnterWorldRequest — esqueleto simples, sem um
    // "modelo de personagem" completo no cliente ainda.
    public static string ActiveCharacterName { get; set; } = "";

    /// <summary>Classe do personagem ativo (mesmos números de CharacterClass do servidor; 1 = Dark Knight) — decide a barra de habilidades (decisão #66).</summary>
    public static byte ActiveCharacterClass { get; set; } = 1;
    public static int MapId { get; set; }
    public static string MapName { get; set; } = "";
    public static int PositionX { get; set; }
    public static int PositionY { get; set; }
}
