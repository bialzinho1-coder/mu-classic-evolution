using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela de troca (decisão #95, Era 12a), como no original: em cima o que o outro oferece, embaixo o que você oferece
/// (grades 8×4), o Zen de cada lado e o OK de cada um. Pega um item da mochila e clique na sua grade pra oferecer; botão
/// direito tira. Qualquer mudança desfaz os dois OK; a troca fecha quando os dois confirmam.
/// </summary>
public sealed class TradeWindow : GameWindow
{
    private const float Cell = 27;
    private const float TheirTop = 22;
    private const float MineTop = TheirTop + TradeRules.Rows * Cell + 50;

    private readonly Hud _hud;
    private readonly Label _theirTitle;
    private readonly Label _theirZen;
    private readonly Label _myZen;
    private readonly Control _theirItems;
    private readonly Control _myItems;
    private readonly Panel _myGrid;
    private readonly LineEdit _amount;
    private readonly Button _ok;
    private TradeViewData _view = TradeViewData.Closed;
    private bool _closingByServer;

    public Func<InventoryItemData?>? BagHeld { get; set; }
    public Func<InventoryItemData, List<(string, Color)>>? Tooltip { get; set; }

    public event Action<Guid>? AddRequested;
    public event Action<Guid>? RemoveRequested;
    public event Action<long>? ZenRequested;
    public event Action? ConfirmRequested;
    public event Action? CancelRequested;

    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");

    public TradeWindow(Vector2 position, Hud hud) : base("Troca", new Vector2(TradeRules.Columns * Cell + 24, MineTop + TradeRules.Rows * Cell + 120), position)
    {
        _hud = hud;
        _theirTitle = UiStyle.Label("", 14, UiStyle.Gold, outline: true);
        Body.AddChild(_theirTitle);
        _theirItems = Grid(TheirTop, "TradeTheirGrid", out var theirGrid);
        theirGrid.GuiInput += e => OnGridInput(e, theirGrid, mine: false);
        _theirZen = UiStyle.Label("", 13, UiStyle.Text);
        _theirZen.Position = new Vector2(0, TheirTop + TradeRules.Rows * Cell + 4);
        Body.AddChild(_theirZen);

        var mineTitle = UiStyle.Label("Você oferece", 14, UiStyle.Gold, outline: true);
        mineTitle.Position = new Vector2(0, MineTop - 22);
        Body.AddChild(mineTitle);
        _myItems = Grid(MineTop, "TradeMyGrid", out _myGrid);
        _myGrid.GuiInput += e => OnGridInput(e, _myGrid, mine: true);
        _myZen = UiStyle.Label("", 13, UiStyle.Text);
        _myZen.Position = new Vector2(0, MineTop + TradeRules.Rows * Cell + 4);
        Body.AddChild(_myZen);

        var row = MineTop + TradeRules.Rows * Cell + 26;
        _amount = new LineEdit { Position = new Vector2(0, row), Size = new Vector2(110, 28), PlaceholderText = "Zen", MaxLength = 12, Name = "TradeZenAmount" };
        _amount.AddThemeFontSizeOverride("font_size", 13);
        Body.AddChild(_amount);
        var setZen = UiStyle.Button("Pôr Zen", 12);
        setZen.Position = new Vector2(116, row);
        setZen.Size = new Vector2(100, 28);
        setZen.Pressed += () =>
        {
            var text = _amount.Text.Replace(".", "").Replace(",", "").Trim();
            if (!long.TryParse(text == "" ? "0" : text, out var amount) || amount < 0) { _hud.Log("Digite um valor de Zen válido.", UiStyle.TextDim); return; }
            ZenRequested?.Invoke(amount);
            _amount.Text = "";
        };
        Body.AddChild(setZen);

        _ok = UiStyle.Button("OK", 14);
        _ok.Name = "TradeOk";
        _ok.Position = new Vector2(0, row + 36);
        _ok.Size = new Vector2(104, 32);
        _ok.Pressed += () => ConfirmRequested?.Invoke();
        Body.AddChild(_ok);
        var cancel = UiStyle.Button("Cancelar", 14);
        cancel.Name = "TradeCancel";
        cancel.Position = new Vector2(112, row + 36);
        cancel.Size = new Vector2(104, 32);
        cancel.Pressed += () => CancelRequested?.Invoke();
        Body.AddChild(cancel);
    }

    private Control Grid(float top, string name, out Panel grid)
    {
        grid = new Panel { Position = new Vector2(0, top), Size = new Vector2(TradeRules.Columns * Cell, TradeRules.Rows * Cell), MouseFilter = Control.MouseFilterEnum.Stop, Name = name };
        grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        grid.MouseExited += _hud.HideTooltip;
        Body.AddChild(grid);
        for (var r = 0; r < TradeRules.Rows; r++)
        for (var c = 0; c < TradeRules.Columns; c++)
        {
            var cell = new Panel { Position = new Vector2(c * Cell, r * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (r + c) % 2 == 0 ? new Color(0.06f, 0.05f, 0.035f) : new Color(0.075f, 0.062f, 0.045f),
                BorderColor = new Color(UiStyle.GoldDim, 0.35f), BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            grid.AddChild(cell);
        }
        var items = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = grid.Size };
        grid.AddChild(items);
        return items;
    }

    /// <summary>Estado novo do servidor.</summary>
    public void Set(TradeViewData view)
    {
        _view = view;
        if (!view.Open) { CloseByServer(); return; }
        _theirTitle.Text = $"{view.Partner} oferece" + (view.TheirOk ? "  ✔ OK" : "");
        _theirZen.Text = $"Zen: {view.TheirZen.ToString("N0", Pt)}";
        _myZen.Text = $"Seu Zen na troca: {view.MyZen.ToString("N0", Pt)}" + (view.MyOk ? "  ✔ OK" : "");
        _ok.Disabled = view.MyOk;
        Fill(_theirItems, view.Theirs.Items);
        Fill(_myItems, view.Mine.Items);
        if (!Visible) Toggle();
    }

    private static void Fill(Control into, List<InventoryItemData> items)
    {
        foreach (var child in into.GetChildren()) child.QueueFree();
        foreach (var item in items)
            into.AddChild(InventoryWindow.ItemView(item, new Vector2(item.GridX * Cell, item.GridY * Cell), new Vector2(item.Width * Cell, item.Height * Cell)));
    }

    /// <summary>O servidor fechou a troca (concluída ou cancelada): fecha sem pedir cancelamento.</summary>
    public void CloseByServer()
    {
        if (!Visible) return;
        _closingByServer = true;
        Toggle();
        _closingByServer = false;
    }

    protected override void OnClosed()
    {
        _hud.HideTooltip();
        if (!_closingByServer && _view.Open) CancelRequested?.Invoke(); // fechou no X: cancela a troca
    }

    private InventoryItemData? ItemAt(List<InventoryItemData> items, Vector2 local)
    {
        var (cx, cy) = ((int)Mathf.Floor(local.X / Cell), (int)Mathf.Floor(local.Y / Cell));
        return items.Cast<InventoryItemData?>().FirstOrDefault(i => cx >= i!.Value.GridX && cx < i.Value.GridX + i.Value.Width && cy >= i.Value.GridY && cy < i.Value.GridY + i.Value.Height);
    }

    private void OnGridInput(InputEvent e, Panel grid, bool mine)
    {
        var items = mine ? _view.Mine.Items : _view.Theirs.Items;
        if (e is InputEventMouseButton { Pressed: true } button && mine)
        {
            if (button.ButtonIndex == MouseButton.Left && BagHeld?.Invoke() is { } held) AddRequested?.Invoke(held.ItemId);
            else if (button.ButtonIndex == MouseButton.Right && ItemAt(items, button.Position) is { } item) RemoveRequested?.Invoke(item.ItemId);
            grid.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && BagHeld?.Invoke() is null)
        {
            if (ItemAt(items, motion.Position) is { } item && Tooltip is not null)
            {
                var lines = Tooltip(item);
                if (lines.Count > 0) lines.RemoveAt(lines.Count - 1);
                lines.Add((mine ? "Direito: tirar da troca" : $"Oferecido por {_view.Partner}", UiStyle.GoldDim));
                _hud.ShowTooltip(lines, motion.GlobalPosition);
            }
            else _hud.HideTooltip();
        }
    }
}
