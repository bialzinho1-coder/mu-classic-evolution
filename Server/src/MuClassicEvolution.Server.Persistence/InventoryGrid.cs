using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Item ocupando um retângulo da mochila (coluna/linha do canto superior esquerdo + tamanho).</summary>
public readonly record struct GridItem(Guid Id, int X, int Y, int Width, int Height);

/// <summary>
/// Regras da mochila 8×8 (decisão #63, Era 2): cada item ocupa um retângulo de células e dois
/// itens nunca se sobrepõem. Lógica pura, sem banco — o mesmo arquivo é compilado no cliente
/// (modo offline) pra que as duas pontas sigam exatamente a mesma regra.
/// </summary>
public static class InventoryGrid
{
    public const int Columns = 8;
    public const int Rows = 8;

    /// <summary>O retângulo cabe dentro da grade e não encosta em nenhum outro item (exceto <paramref name="ignoreId"/>, o próprio item sendo movido).</summary>
    public static bool Fits(IEnumerable<GridItem> items, int width, int height, int x, int y, Guid? ignoreId = null) =>
        Fits(items, width, height, x, y, ignoreId, Columns, Rows);

    /// <summary>Mesma regra numa grade de outro tamanho (o baú, 8×15 — decisão #69).</summary>
    public static bool Fits(IEnumerable<GridItem> items, int width, int height, int x, int y, Guid? ignoreId, int columns, int rows)
    {
        if (width < 1 || height < 1 || x < 0 || y < 0 || x + width > columns || y + height > rows)
            return false;

        foreach (var other in items)
        {
            if (ignoreId is { } id && other.Id == id) continue;
            var overlap = x < other.X + other.Width && other.X < x + width && y < other.Y + other.Height && other.Y < y + height;
            if (overlap) return false;
        }

        return true;
    }

    /// <summary>Primeiro espaço livre, varrendo linha por linha a partir do canto superior esquerdo.</summary>
    public static (int X, int Y)? FindFreeSpot(IReadOnlyCollection<GridItem> items, int width, int height, Guid? ignoreId = null) =>
        FindFreeSpot(items, width, height, ignoreId, Columns, Rows);

    public static (int X, int Y)? FindFreeSpot(IReadOnlyCollection<GridItem> items, int width, int height, Guid? ignoreId, int columns, int rows)
    {
        for (var y = 0; y + height <= rows; y++)
        for (var x = 0; x + width <= columns; x++)
        {
            if (Fits(items, width, height, x, y, ignoreId, columns, rows))
                return (x, y);
        }

        return null;
    }
}
