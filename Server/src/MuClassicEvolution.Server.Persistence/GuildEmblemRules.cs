using System;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>
/// Emblema da guilda (decisão #97, Era 13a), como no original: o fundador desenha um emblema de 8×8 pixels com 16 cores
/// (a 0 é transparente). Guardado como 64 dígitos hexadecimais, um por pixel, linha por linha. Arquivo compartilhado
/// com o cliente.
/// </summary>
public static class GuildEmblemRules
{
    public const int Size = 8;
    public const int Pixels = Size * Size;

    /// <summary>As 16 cores (R, G, B) — a 0 é transparente (paleta própria, no espírito da do original).</summary>
    public static readonly (byte R, byte G, byte B)[] Palette =
    [
        (0, 0, 0), (0, 0, 0), (96, 96, 96), (176, 176, 176), (255, 255, 255), (220, 30, 30), (255, 140, 0), (255, 220, 0),
        (120, 200, 40), (20, 150, 60), (0, 200, 220), (40, 90, 230), (20, 30, 120), (140, 50, 200), (230, 80, 180), (120, 70, 30),
    ];

    public static readonly string Empty = new('0', Pixels);

    /// <summary>64 dígitos hex, e pelo menos um pixel pintado.</summary>
    public static bool IsValid(string? emblem) =>
        emblem is { Length: Pixels } && emblem.All(Uri.IsHexDigit) && emblem.Any(c => c != '0');

    public static int ColorAt(string emblem, int x, int y) =>
        emblem.Length == Pixels ? Convert.ToInt32(emblem[y * Size + x].ToString(), 16) : 0;

    public static string WithColor(string emblem, int x, int y, int color)
    {
        var chars = (emblem.Length == Pixels ? emblem : Empty).ToCharArray();
        chars[y * Size + x] = Math.Clamp(color, 0, 15).ToString("x")[0];
        return new string(chars);
    }
}
