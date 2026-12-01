using System;
using System.Collections.Generic;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Party (decisão #74, Era 6c): lista no canto esquerdo, convite com Aceitar/Recusar, "/party Nome"
/// no chat e um menu ao clicar em outro jogador (convidar, sussurrar). Quem decide tudo é o servidor;
/// a lista e o convite chegam na consulta do mundo.
/// </summary>
public partial class Game
{
    private const byte PartyInvite = 1, PartyAccept = 2, PartyDecline = 3, PartyLeave = 4, PartyKick = 5;

    private PartyPanel _partyPanel = null!;
    private PartyInviteDialog _partyInvite = null!;
    private PopupMenu _playerMenu = null!;
    private string _menuTarget = "";

    private void BuildParty()
    {
        _partyPanel = new PartyPanel(_hud.Overlay);
        _partyPanel.LeaveRequested += () => _ = PartyActionAsync(PartyLeave);
        _partyPanel.KickRequested += name => _ = PartyActionAsync(PartyKick, name);
        _partyInvite = new PartyInviteDialog(_hud.Overlay);
        _partyInvite.Accepted += id => _ = PartyActionAsync(PartyAccept, otherId: id);
        _partyInvite.Declined += id => _ = PartyActionAsync(PartyDecline, otherId: id);

        _playerMenu = new PopupMenu { Name = "PlayerMenu" };
        _playerMenu.AddItem("Convidar pra party", 0);
        _playerMenu.AddItem("Sussurrar", 1);
        _playerMenu.IdPressed += id =>
        {
            if (id == 0) InviteToParty(_menuTarget);
            else if (id == 2) InviteToTrade(_menuTarget); // decisão #95
            else if (id == 3) BrowseStore(_menuTarget); // decisão #96
            else if (id == 4) InviteToGuild(_menuTarget); // decisão #97
            else if (id == 5) AddFriend(_menuTarget); // decisão #99
            else _hud.OpenChat($"/w {_menuTarget} ");
        };
        _hud.Overlay.AddChild(_playerMenu);
    }

    private void ApplyParty(List<PartyMemberData> party, (Guid InviterId, string InviterName)? invite)
    {
        _partyPanel.Set(party, GameSession.ActiveCharacterName);
        _lastParty = party; // o minimapa mostra onde estão os membros (decisão #75)
        if (invite is { } i) _partyInvite.Show(i.InviterId, i.InviterName);
    }

    /// <summary>Clique em outro jogador: menu no lugar do clique.</summary>
    private void ShowPlayerMenu(string name, Vector2 screenPosition)
    {
        _menuTarget = name;
        _playerMenu.Title = name;
        _playerMenu.Position = (Vector2I)(screenPosition + GetWindow().Position);
        _playerMenu.Popup();
    }

    private void InviteToParty(string name)
    {
        if (!Online)
        {
            _hud.Log("Modo offline: não há outros jogadores pra chamar pra party.", UiStyle.TextDim);
            return;
        }
        _ = PartyActionAsync(PartyInvite, name);
    }

    private async System.Threading.Tasks.Task PartyActionAsync(byte action, string name = "", Guid otherId = default)
    {
        if (!Online) return;
        try
        {
            var (success, message) = await GameSession.Connection!.SendPartyAsync(action, name, otherId);
            if (!success) _hud.Log(message, UiStyle.TextDim); // os avisos de sucesso chegam pelo chat
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na party: {e.Message}", UiStyle.TextDim);
        }
    }
}
