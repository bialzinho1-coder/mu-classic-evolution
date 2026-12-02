using System;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Guilda no jogo (decisão #97, Era 13a): o Mestre da Guilda (Devias) abre a janela de fundar com o editor de emblema; G abre
/// a janela da guilda; "Convidar pra guilda" no menu do jogador manda o convite (Aceitar/Recusar); o chat da guilda é o @texto.
/// </summary>
public partial class Game
{
    private const byte GuildGet = 0, GuildCreate = 1, GuildInviteAction = 2, GuildAccept = 3, GuildDecline = 4, GuildKick = 5, GuildLeave = 6, GuildNotice = 7,
        GuildDeclareWar = 8, GuildAcceptWar = 9, GuildDeclineWar = 10,
        GuildRequestAlliance = 11, GuildAcceptAlliance = 12, GuildDeclineAlliance = 13, GuildLeaveAlliance = 14, // decisão #103
        GuildDeclareHostility = 15, GuildAcceptHostility = 16, GuildDeclineHostility = 17, GuildEndHostility = 18; // decisão #111

    /// <summary>Decisão #111: guildas do lado hostil (os membros delas aparecem com o nome em laranja).</summary>
    private static System.Collections.Generic.HashSet<string> _hostileGuilds = new();

    /// <summary>Decisão #98: guilda inimiga na guerra (os membros dela aparecem com o nome em vermelho) e o placar pro HUD.</summary>
    private static string _warEnemy = "";
    private GuildViewData _guildView = GuildViewData.None;
    private double _guildPollTimer;

    private GuildCreateWindow _guildCreateWindow = null!;
    private GuildWindow _guildWindow = null!;
    private PartyInviteDialog _guildInvite = null!;

    private void BuildGuild()
    {
        _guildCreateWindow = new GuildCreateWindow(new Vector2(340, 60));
        _guildCreateWindow.CreateRequested += (name, emblem) => _ = GuildAsync(GuildCreate, name, emblem);
        _hud.AddWindow(_guildCreateWindow);
        _guildWindow = new GuildWindow(new Vector2(340, 60));
        _guildWindow.NoticeRequested += text => _ = GuildAsync(GuildNotice, text);
        _guildWindow.KickRequested += name => _ = GuildAsync(GuildKick, name);
        _guildWindow.LeaveRequested += () => _ = GuildAsync(GuildLeave);
        _guildWindow.DeclareWarRequested += rival => _ = GuildAsync(GuildDeclareWar, rival);
        _guildWindow.WarAnswered += accept => _ = GuildAsync(accept ? GuildAcceptWar : GuildDeclineWar);
        _guildWindow.AllianceRequested += guild => _ = GuildAsync(GuildRequestAlliance, guild); // decisão #103
        _guildWindow.AllianceAnswered += accept => _ = GuildAsync(accept ? GuildAcceptAlliance : GuildDeclineAlliance);
        _guildWindow.LeaveAllianceRequested += () => _ = GuildAsync(GuildLeaveAlliance);
        _guildWindow.HostilityDeclared += guild => _ = GuildAsync(GuildDeclareHostility, guild); // decisão #111
        _guildWindow.HostilityAnswered += accept => _ = GuildAsync(accept ? GuildAcceptHostility : GuildDeclineHostility);
        _guildWindow.EndHostilityRequested += () => _ = GuildAsync(GuildEndHostility);
        _hud.AddWindow(_guildWindow);
        _guildInvite = new PartyInviteDialog(_hud.Overlay, "{0} te convida pra guilda.");
        _guildInvite.Accepted += id => _ = GuildAsync(GuildAccept, id: id);
        _guildInvite.Declined += id => _ = GuildAsync(GuildDecline, id: id);
        _playerMenu.AddItem("Convidar pra guilda", 4);
    }

    private void ApplyGuildInvite((Guid InviterId, string InviterName)? invite)
    {
        if (invite is { } i) _guildInvite.Show(i.InviterId, i.InviterName);
    }

    private void TickGuild(double delta)
    {
        _guildInvite.Tick(delta);
        // Decisão #98: consulta a guilda a cada 5 s (placar da guerra, declaração recebida, quem está conectado).
        if (!Online || (_guildPollTimer -= delta) > 0) return;
        _guildPollTimer = 5;
        _ = GuildAsync(GuildGet, quiet: true);
    }

    /// <summary>Linha do HUD com a guerra em andamento.</summary>
    private string GuildWarStatus => _guildView.WarEnemy == "" ? ""
        : $"Guerra × {_guildView.WarEnemy}: {_guildView.WarMine} × {_guildView.WarTheirs} ({_guildView.WarSecondsLeft / 60} min)";

    /// <summary>Tecla G: a janela da guilda.</summary>
    private void ToggleGuildWindow()
    {
        if (!Online) { _hud.Log("Modo offline: guilda só online.", UiStyle.TextDim); return; }
        if (_guildWindow.Visible) { _guildWindow.Toggle(); return; }
        _ = GuildAsync(GuildGet, open: true);
    }

    /// <summary>Mestre da Guilda: fundar (ou ver a sua, se já tem).</summary>
    private void OpenGuildMaster() => _ = GuildAsync(GuildGet, openCreate: true);

    private void InviteToGuild(string name) => _ = GuildAsync(GuildInviteAction, name);

    private async System.Threading.Tasks.Task GuildAsync(byte action, string text = "", string text2 = "", Guid id = default, bool open = false, bool openCreate = false,
        bool quiet = false)
    {
        if (!Online) return;
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendGuildAsync(action, text, text2, id);
            if (message != "" && !quiet) _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            _guildView = view;
            _warEnemy = view.WarEnemy;
            _hostileGuilds = new System.Collections.Generic.HashSet<string>(view.Hostile.Split(", ", StringSplitOptions.RemoveEmptyEntries)); // decisão #111
            if (!quiet || _guildWindow.Visible) _guildWindow.Set(view);
            if (openCreate)
            {
                if (view.InGuild) _guildWindow.Open();
                else _guildCreateWindow.Open();
            }
            if (open) _guildWindow.Open();
            if (action == GuildCreate && success)
            {
                _guildCreateWindow.Close();
                _guildWindow.Open();
                _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false); // o Zen da fundação
            }
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na guilda: {e.Message}", UiStyle.TextDim);
        }
    }
}
