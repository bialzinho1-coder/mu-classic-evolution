using System.Collections.Generic;

namespace MUClassicEvolution.Client;

/// <summary>
/// Estado simples compartilhado entre cenas (login → seleção de personagem). Esqueleto da
/// Etapa 5/gameplay inicial — sem gerenciamento de sessão/token real ainda (ver pendências em
/// Documentation/PROTOCOL.md).
/// </summary>
public static class GameSession
{
    public static List<(string Name, byte ClassId, int Level)> Characters { get; set; } = new();
}
