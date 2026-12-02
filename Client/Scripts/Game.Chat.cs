using System;
using System.Collections.Generic;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Chat (decisão #73, Era 6b). Enter abre a caixa; o texto vai pro servidor, que entrega a quem
/// deve (perto, sussurro, guilda). As linhas chegam na consulta do mundo e aparecem no log — a fala
/// normal também num balão em cima da cabeça de quem falou, como no MU.
/// </summary>
public partial class Game
{
    private const double BubbleSeconds = 5;
    private static readonly Color WhisperColor = new(1f, 0.85f, 0.35f);
    private static readonly Color GuildColor = new(0.45f, 0.95f, 0.45f);
    private static readonly Color PartyColor = new(0.55f, 0.8f, 1f);
    private readonly Dictionary<Node3D, Label3D> _bubbles = new();

    private void OnChatSubmitted(string text)
    {
        // "/party Nome" convida pra party (decisão #74) — não é mensagem de chat.
        var trimmed = text.Trim();
        // "/move Nome" teleporta pra cidade do mapa (decisão #77).
        if (trimmed.StartsWith("/move", StringComparison.OrdinalIgnoreCase))
        {
            RequestMove(trimmed.Length > 5 ? trimmed[5..].Trim() : "");
            return;
        }
        if (trimmed.StartsWith("/party", StringComparison.OrdinalIgnoreCase))
        {
            var name = trimmed.Length > 6 ? trimmed[6..].Trim() : "";
            if (name.Length == 0) _hud.Log("Party: /party Nome", UiStyle.TextDim);
            else InviteToParty(name);
            return;
        }
        // Decisão #111: "/bloquear Nome", "/desbloquear Nome", "/bloqueados" — o servidor guarda a lista.
        if (ChatRules.ParseBlock(trimmed) is not null || trimmed.StartsWith("/invasao", StringComparison.OrdinalIgnoreCase)) // #111; #115: teste
        {
            if (Online) _ = SendChatAsync(trimmed);
            else _hud.Log("A lista de bloqueados só existe no jogo online.", UiStyle.TextDim);
            return;
        }
        var (command, error) = ChatRules.Parse(text);
        if (command is not { } cmd)
        {
            _hud.Log(error ?? "Mensagem inválida.", UiStyle.TextDim);
            return;
        }
        if (Online)
        {
            _ = SendChatAsync(text);
            return;
        }
        // Offline não há mais ninguém: a fala normal aparece no próprio herói, o resto explica.
        if (cmd.Kind == ChatKind.Normal)
            ShowChatLine(new ChatLineData((byte)ChatKind.Normal, Guid.Empty, _stats.Name, "", cmd.Text));
        else
            _hud.Log("Modo offline: não há outros jogadores pra receber.", UiStyle.TextDim);
    }

    private async System.Threading.Tasks.Task SendChatAsync(string text)
    {
        try
        {
            var (success, message) = await GameSession.Connection!.SendChatAsync(text);
            if (!success) _hud.Log(message, UiStyle.TextDim); // a própria fala volta na próxima consulta
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no chat: {e.Message}", UiStyle.TextDim);
        }
    }

    /// <summary>Uma linha que chegou: log colorido pelo tipo; fala normal também vira balão.</summary>
    private void ShowChatLine(ChatLineData line)
    {
        var mine = line.From == (Online ? GameSession.ActiveCharacterName : _stats.Name);
        switch ((ChatKind)line.Kind)
        {
            case ChatKind.Whisper:
                _hud.Log(mine ? $"[Sussurro] Para {line.To}: {line.Text}" : $"[Sussurro] {line.From}: {line.Text}", WhisperColor);
                break;
            case ChatKind.Guild:
                _hud.Log($"[Guilda] {line.From}: {line.Text}", GuildColor);
                break;
            case ChatKind.Party:
                _hud.Log($"[Party] {line.From}: {line.Text}", PartyColor);
                break;
            case ChatKind.System:
                _hud.Log(line.Text, PartyColor);
                break;
            case ChatKind.Announcement: // decisão #111
                _hud.Log(line.Text, UiStyle.Gold);
                _hud.ShowNotice(line.Text);
                break;
            default:
                _hud.Log($"{line.From}: {line.Text}", UiStyle.Text);
                var speaker = mine ? _player : _others.TryGetValue(line.FromId, out var other) ? other.Root : null;
                if (speaker is not null) ShowBubble(speaker, line.Text);
                break;
        }
    }

    /// <summary>Balão de fala em cima da cabeça (substitui o anterior da mesma pessoa) que some depois de 5 s.</summary>
    private void ShowBubble(Node3D speaker, string text)
    {
        if (_bubbles.TryGetValue(speaker, out var old) && IsInstanceValid(old)) old.QueueFree();
        var bubble = new Label3D
        {
            // Outros jogadores têm nome + classe em cima (decisão #72): o balão vai acima disso.
            Text = text, Position = new Vector3(0, speaker == _player ? 2.75f : 3.55f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 32, OutlineSize = 10, NoDepthTest = true, Modulate = new Color(1f, 1f, 0.92f),
            OutlineModulate = new Color(0.05f, 0.04f, 0.03f, 0.95f),
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Width = 520, Name = "ChatBubble",
            VerticalAlignment = VerticalAlignment.Bottom, // texto de várias linhas cresce pra cima
        };
        speaker.AddChild(bubble);
        _bubbles[speaker] = bubble;
        var tween = bubble.CreateTween();
        tween.TweenInterval(BubbleSeconds - 0.6);
        tween.TweenProperty(bubble, "modulate:a", 0f, 0.6);
        tween.TweenCallback(Callable.From(() =>
        {
            if (_bubbles.TryGetValue(speaker, out var current) && current == bubble) _bubbles.Remove(speaker);
            bubble.QueueFree();
        }));
    }
}
