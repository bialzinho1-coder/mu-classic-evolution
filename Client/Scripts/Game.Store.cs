using System;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Loja pessoal (decisão #96, Era 12b): P abre a sua vitrine; clicar num jogador com loja aberta mostra a dele. Com a sua
/// loja aberta, a janela confere a cada 1,5 s o que já vendeu (e a mochila e o Zen se atualizam).
/// </summary>
public partial class Game
{
    private const byte StoreMine = 0, StoreSet = 1, StoreRemove = 2, StoreOpen = 3, StoreClose = 4, StoreBrowse = 5, StoreBuy = 6;

    private StoreWindow _storeWindow = null!;
    private bool _myStoreOpen;
    private double _storePollTimer;
    private bool _storeInFlight;

    private void BuildStore()
    {
        var vw = GetViewport().GetVisibleRect().Size;
        _storeWindow = new StoreWindow(new Vector2(vw.X - 300 - 8 - 240 - 8, 40), _hud);
        _storeWindow.BagHeld = () => _inventoryWindow.Held;
        _storeWindow.Tooltip = item => _inventoryWindow.TooltipLines(item);
        _storeWindow.SetItemRequested += (id, price) => _ = StoreAsync(StoreSet, id: id, price: price);
        _storeWindow.RemoveRequested += id => _ = StoreAsync(StoreRemove, id: id);
        _storeWindow.OpenRequested += name => _ = StoreAsync(StoreOpen, name);
        _storeWindow.CloseRequested += () => _ = StoreAsync(StoreClose);
        _storeWindow.BuyRequested += (owner, id) => _ = StoreAsync(StoreBuy, owner, id);
        _hud.AddWindow(_storeWindow);
        _playerMenu.AddItem("Ver loja", 3);
    }

    /// <summary>Tecla P: a sua vitrine (abre e fecha a janela; a loja só fecha no botão ou andando).</summary>
    private void ToggleMyStore()
    {
        if (!Online) { _hud.Log("Modo offline: não há pra quem vender.", UiStyle.TextDim); return; }
        if (_storeWindow.Visible && !_storeWindow.Browsing) { _storeWindow.Close(); return; }
        _ = StoreAsync(StoreMine);
    }

    private void BrowseStore(string owner) => _ = StoreAsync(StoreBrowse, owner);

    /// <summary>Clique num jogador com loja aberta: mostra a loja (como no original).</summary>
    private bool TryBrowseStoreOf(string name)
    {
        if (_others.Values.FirstOrDefault(o => o.Name == name) is not { StoreName.Length: > 0 }) return false;
        BrowseStore(name);
        return true;
    }

    private void TickStore(double delta)
    {
        if (!Online || !_myStoreOpen || _storeInFlight) return;
        if ((_storePollTimer -= delta) > 0) return;
        _storePollTimer = 1.5;
        _ = StoreAsync(StoreMine, poll: true);
    }

    private async System.Threading.Tasks.Task StoreAsync(byte action, string text = "", Guid id = default, long price = 0, bool poll = false)
    {
        if (!Online) return;
        _storeInFlight = true;
        try
        {
            var (success, message, view, bag) = await GameSession.Connection!.SendStoreAsync(action, text, id, price);
            if (message != "") _hud.Log(message, success ? UiStyle.Text : UiStyle.TextDim);
            var browsing = action is StoreBrowse or StoreBuy;
            if (!browsing) _myStoreOpen = view.Open;
            if (!poll || _storeWindow.Visible && !_storeWindow.Browsing)
            {
                if (success || action is StoreMine or StoreBrowse) _storeWindow.Set(view, browsing);
            }
            if (action != StoreMine && action != StoreBrowse || poll) ApplyInventory(bag);
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na loja: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _storeInFlight = false;
        }
    }
}
