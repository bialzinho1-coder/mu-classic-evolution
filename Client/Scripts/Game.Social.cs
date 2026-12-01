using System;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Amigos e correio (decisão #99, Era 13c): F abre a janela; "Adicionar amigo" no menu do jogador manda o pedido (Aceitar/
/// Recusar); cartas chegam mesmo desconectado e o HUD mostra quantas não foram lidas.
/// </summary>
public partial class Game
{
    private const byte SocialGet = 0, SocialAdd = 1, SocialAccept = 2, SocialDecline = 3, SocialRemove = 4, SocialSend = 5, SocialRead = 6, SocialDelete = 7;

    private SocialWindow _socialWindow = null!;
    private PartyInviteDialog _friendInvite = null!;
    private int _unreadLetters;

    private void BuildSocial()
    {
        _socialWindow = new SocialWindow(new Vector2(660, 60));
        _socialWindow.AddFriendRequested += name => _ = SocialAsync(SocialAdd, name);
        _socialWindow.RemoveFriendRequested += name => _ = SocialAsync(SocialRemove, name);
        _socialWindow.SendRequested += (to, subject, body) => _ = SocialAsync(SocialSend, to, $"{subject}\n{body}");
        _socialWindow.ReadRequested += id => _ = SocialAsync(SocialRead, id: id);
        _socialWindow.DeleteRequested += id => _ = SocialAsync(SocialDelete, id: id);
        _hud.AddWindow(_socialWindow);
        _friendInvite = new PartyInviteDialog(_hud.Overlay, "{0} quer ser seu amigo.");
        _friendInvite.Accepted += id => _ = SocialAsync(SocialAccept, id: id);
        _friendInvite.Declined += id => _ = SocialAsync(SocialDecline, id: id);
        _playerMenu.AddItem("Adicionar amigo", 5);
    }

    private void ApplySocialSignals((Guid InviterId, string InviterName)? invite, int unread)
    {
        if (invite is { } i) _friendInvite.Show(i.InviterId, i.InviterName);
        _unreadLetters = unread;
    }

    private void TickSocial(double delta) => _friendInvite.Tick(delta);

    /// <summary>Linha do HUD com as cartas não lidas.</summary>
    private string MailStatus => _unreadLetters > 0 ? $"Cartas novas: {_unreadLetters} (F)" : "";

    /// <summary>Tecla F: amigos e correio (abre no correio se tem carta nova).</summary>
    private void ToggleSocial()
    {
        if (!Online) { _hud.Log("Modo offline: amigos e correio só online.", UiStyle.TextDim); return; }
        if (_socialWindow.Visible) { _socialWindow.Toggle(); return; }
        _ = SocialAsync(SocialGet, open: true);
    }

    private void AddFriend(string name) => _ = SocialAsync(SocialAdd, name);

    private async System.Threading.Tasks.Task SocialAsync(byte action, string text = "", string text2 = "", Guid id = default, bool open = false)
    {
        if (!Online) return;
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendSocialAsync(action, text, text2, id);
            if (message != "") _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            _socialWindow.Set(view);
            if (open) _socialWindow.Open(mail: _unreadLetters > 0);
            if (action == SocialSend && success) _socialWindow.ClearCompose();
            if (action == SocialRead) _unreadLetters = view.Letters.FindAll(l => !l.Read).Count;
        }
        catch (Exception e)
        {
            _hud.Log($"Erro em amigos/correio: {e.Message}", UiStyle.TextDim);
        }
    }
}
