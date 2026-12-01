using System;
using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Guilda no jogo (decisão #97, Era 13a): o Mestre da Guilda (Devias) abre a janela de fundar com o editor de emblema; G abre
/// a janela da guilda; "Convidar pra guilda" no menu do jogador manda o convite (Aceitar/Recusar); o chat da guilda é o @texto.
/// </summary>
public partial class Game
{
    private const byte GuildGet = 0, GuildCreate = 1, GuildInviteAction = 2, GuildAccept = 3, GuildDecline = 4, GuildKick = 5, GuildLeave = 6, GuildNotice = 7;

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

    private void TickGuild(double delta) => _guildInvite.Tick(delta);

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

    private async System.Threading.Tasks.Task GuildAsync(byte action, string text = "", string text2 = "", Guid id = default, bool open = false, bool openCreate = false)
    {
        if (!Online) return;
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendGuildAsync(action, text, text2, id);
            if (message != "") _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            _guildWindow.Set(view);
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
