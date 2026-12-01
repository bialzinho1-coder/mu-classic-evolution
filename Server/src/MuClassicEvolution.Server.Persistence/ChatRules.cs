using System;
using System.Linq;
using System.Text;

namespace MuClassicEvolution.Server.Persistence;

public enum ChatKind : byte
{
    Normal = 1,
    Whisper = 2,
    Guild = 3,
    Party = 4,
    /// <summary>Aviso do jogo (party: entrou, saiu, recusou...) — sem autor (decisão #74).</summary>
    System = 5,
}

/// <summary>O que o jogador digitou, já entendido: tipo, destinatário (sussurro) e o texto limpo.</summary>
public readonly record struct ChatCommand(ChatKind Kind, string Target, string Text);

/// <summary>
/// Chat (decisão #73, Era 6b), no estilo do MU: texto normal fala com quem está perto (balão em cima
/// da cabeça); "/w Nome texto" sussurra pra uma pessoa em qualquer lugar; "@texto" vai pra guilda;
/// "~texto" pra party (Era 6c, decisão #74). Arquivo puro, compartilhado com o cliente.
/// </summary>
public static class ChatRules
{
    /// <summary>Tamanho máximo da mensagem (o MU clássico limitava perto disso).</summary>
    public const int MaxLength = 60;

    /// <summary>Anti-spam: no máximo <see cref="BurstMessages"/> mensagens a cada <see cref="BurstSeconds"/> segundos.</summary>
    public const int BurstMessages = 4;
    public const double BurstSeconds = 2;

    /// <summary>Entende o que foi digitado. Erro = texto pra mostrar ao jogador (nada é enviado).</summary>
    public static (ChatCommand? Command, string? Error) Parse(string raw)
    {
        var text = Clean(raw);
        if (text.Length == 0) return (null, "Digite uma mensagem.");

        if (text.StartsWith("/w ", StringComparison.OrdinalIgnoreCase) || text.Equals("/w", StringComparison.OrdinalIgnoreCase))
        {
            var rest = text.Length > 3 ? text[3..].TrimStart() : "";
            var space = rest.IndexOf(' ');
            if (space <= 0) return (null, "Sussurro: /w Nome mensagem");
            var target = rest[..space];
            var body = rest[(space + 1)..].Trim();
            if (body.Length == 0) return (null, "Sussurro: /w Nome mensagem");
            return Checked(new ChatCommand(ChatKind.Whisper, target, body));
        }
        if (text.StartsWith('/')) return (null, "Comando desconhecido. Sussurro: /w Nome mensagem · party: /party Nome · guilda: @mensagem");
        if (text.StartsWith('@')) return Checked(new ChatCommand(ChatKind.Guild, "", text[1..].Trim()));
        if (text.StartsWith('~')) return Checked(new ChatCommand(ChatKind.Party, "", text[1..].Trim()));
        return Checked(new ChatCommand(ChatKind.Normal, "", text));
    }

    private static (ChatCommand?, string?) Checked(ChatCommand command)
    {
        if (command.Text.Length == 0) return (null, "Digite uma mensagem.");
        if (command.Text.Length > MaxLength) return (null, $"Mensagem longa demais (máximo {MaxLength} letras).");
        return (command, null);
    }

    /// <summary>Tira quebras de linha e caracteres de controle e junta espaços repetidos.</summary>
    public static string Clean(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        var lastSpace = false;
        foreach (var c in raw)
        {
            var ch = char.IsControl(c) || char.IsWhiteSpace(c) ? ' ' : c;
            if (ch == ' ' && lastSpace) continue;
            lastSpace = ch == ' ';
            sb.Append(ch);
        }
        return sb.ToString().Trim();
    }

    /// <summary>Pode mandar mais uma? <paramref name="recent"/> = horários das últimas mensagens.</summary>
    public static bool WithinRate(System.Collections.Generic.IEnumerable<DateTimeOffset> recent, DateTimeOffset now) =>
        recent.Count(t => (now - t).TotalSeconds < BurstSeconds) < BurstMessages;
}
