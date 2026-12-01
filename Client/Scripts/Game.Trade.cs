using System;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Troca entre jogadores (decisão #95, Era 12a): "Trocar" no menu do jogador manda o convite; quem recebe vê
/// Aceitar/Recusar; aberta, a janela consulta o servidor a cada meio segundo (os dois lados se veem mexendo).
/// </summary>
public partial class Game
{
    private const byte TradeGet = 0, TradeInvite = 1, TradeAccept = 2, TradeDecline = 3, TradeAdd = 4, TradeRemove = 5, TradeZen = 6,
        TradeConfirm = 7, TradeCancel = 8;

    private TradeWindow _tradeWindow = null!;
    private PartyInviteDialog _tradeInvite = null!;
    private double _tradePollTimer;
    private bool _tradeInFlight;
    private bool _tradeOpen;

    private void BuildTrade()
    {
        var vw = GetViewport().GetVisibleRect().Size;
        _tradeWindow = new TradeWindow(new Vector2(vw.X - 300 - 8 - 240 - 8, 40), _hud);
        _tradeWindow.BagHeld = () => _inventoryWindow.Held;
        _tradeWindow.Tooltip = item => _inventoryWindow.TooltipLines(item); // a mochila nasce depois
        _tradeWindow.AddRequested += id => _ = TradeAsync(TradeAdd, id: id);
        _tradeWindow.RemoveRequested += id => _ = TradeAsync(TradeRemove, id: id);
        _tradeWindow.ZenRequested += amount => _ = TradeAsync(TradeZen, amount: amount);
        _tradeWindow.ConfirmRequested += () => _ = TradeAsync(TradeConfirm);
        _tradeWindow.CancelRequested += () => _ = TradeAsync(TradeCancel);
        _hud.AddWindow(_tradeWindow);
        _tradeInvite = new PartyInviteDialog(_hud.Overlay, "{0} quer trocar com você.");
        _tradeInvite.Accepted += id => _ = TradeAsync(TradeAccept, id: id);
        _tradeInvite.Declined += id => _ = TradeAsync(TradeDecline, id: id);
        _playerMenu.AddItem("Trocar", 2);
    }

    /// <summary>Da consulta do mundo: convite de troca e se há uma troca aberta.</summary>
    private void ApplyTradeSignals((Guid InviterId, string InviterName)? invite, bool open)
    {
        if (invite is { } i) _tradeInvite.Show(i.InviterId, i.InviterName);
        if (open && !_tradeOpen) _tradePollTimer = 0; // o outro aceitou: abre já
        _tradeOpen = open || _tradeWindow.Visible;
    }

    private void TickTrade(double delta)
    {
        _tradeInvite.Tick(delta);
        if (!Online || !_tradeOpen || _tradeInFlight) return;
        if ((_tradePollTimer -= delta) > 0) return;
        _tradePollTimer = 0.5;
        _ = TradeAsync(TradeGet);
    }

    private void InviteToTrade(string name)
    {
        if (!Online) { _hud.Log("Modo offline: não há com quem trocar.", UiStyle.TextDim); return; }
        _ = TradeAsync(TradeInvite, name);
    }

    private async System.Threading.Tasks.Task TradeAsync(byte action, string name = "", Guid id = default, long amount = 0)
    {
        if (!Online) return;
        _tradeInFlight = true;
        try
        {
            var (success, message, view, bag) = await GameSession.Connection!.SendTradeAsync(action, name, id, amount);
            if (message != "" && action != TradeGet) _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            else if (!success && message != "") _hud.Log(message, UiStyle.TextDim);
            var wasOpen = _tradeWindow.Visible;
            _tradeOpen = view.Open;
            _tradeWindow.Set(view);
            // Mudou a mochila (item posto/tirado, troca fechada): atualiza; consulta simples não mexe no que você está segurando.
            if (action != TradeGet || (wasOpen && !view.Open)) ApplyInventory(bag);
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na troca: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _tradeInFlight = false;
        }
    }
}
