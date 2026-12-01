using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Loja pessoal (decisão #96, Era 12b), como no original. <b>A sua</b> (tecla P): escreva o preço, pegue um item da mochila
/// e clique na vitrine (8×4); botão direito tira; dê um nome e abra — andar fecha. <b>A de outro</b> (clique no jogador
/// com loja): passe o mouse pra ver o preço e clique com o direito pra comprar.
/// </summary>
public sealed class StoreWindow : GameWindow
{
    private const float Cell = 27;
    private const float GridTop = 96;

    private readonly Hud _hud;
    private readonly Label _title;
    private readonly LineEdit _name;
    private readonly LineEdit _price;
    private readonly Button _openClose;
    private readonly Label _hint;
    private readonly Control _items;
    private readonly Panel _grid;
    private StoreViewData _view = StoreViewData.Empty;

    /// <summary>Loja de outro jogador (só compra) ou a sua (monta a vitrine).</summary>
    public bool Browsing { get; private set; }

    public Func<InventoryItemData?>? BagHeld { get; set; }
    public Func<InventoryItemData, List<(string, Color)>>? Tooltip { get; set; }

    public event Action<Guid, long>? SetItemRequested;
    public event Action<Guid>? RemoveRequested;
    public event Action<string>? OpenRequested;
    public event Action? CloseRequested;
    public event Action<string, Guid>? BuyRequested;

    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");

    public StoreWindow(Vector2 position, Hud hud) : base("Loja pessoal", new Vector2(TradeRules.Columns * Cell + 24, GridTop + TradeRules.Rows * Cell + 92), position)
    {
        _hud = hud;
        _title = UiStyle.Label("", 14, UiStyle.Gold, outline: true);
        Body.AddChild(_title);
        _name = new LineEdit { Position = new Vector2(0, 26), Size = new Vector2(216, 28), PlaceholderText = "Nome da loja", MaxLength = 24, Name = "StoreName" };
        _name.AddThemeFontSizeOverride("font_size", 13);
        Body.AddChild(_name);
        _price = new LineEdit { Position = new Vector2(0, 60), Size = new Vector2(216, 28), PlaceholderText = "Preço (Zen) do próximo item", MaxLength = 12, Name = "StorePrice" };
        _price.AddThemeFontSizeOverride("font_size", 13);
        Body.AddChild(_price);

        _grid = new Panel { Position = new Vector2(0, GridTop), Size = new Vector2(TradeRules.Columns * Cell, TradeRules.Rows * Cell), MouseFilter = Control.MouseFilterEnum.Stop, Name = "StoreGrid" };
        _grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        _grid.MouseExited += _hud.HideTooltip;
        _grid.GuiInput += OnGridInput;
        Body.AddChild(_grid);
        for (var r = 0; r < TradeRules.Rows; r++)
        for (var c = 0; c < TradeRules.Columns; c++)
        {
            var cell = new Panel { Position = new Vector2(c * Cell, r * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (r + c) % 2 == 0 ? new Color(0.06f, 0.05f, 0.035f) : new Color(0.075f, 0.062f, 0.045f),
                BorderColor = new Color(UiStyle.GoldDim, 0.35f), BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            _grid.AddChild(cell);
        }
        _items = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = _grid.Size };
        _grid.AddChild(_items);

        _hint = UiStyle.Label("", 11, UiStyle.TextDim);
        _hint.Position = new Vector2(0, GridTop + TradeRules.Rows * Cell + 4);
        Body.AddChild(_hint);
        _openClose = UiStyle.Button("Abrir loja", 14);
        _openClose.Name = "StoreOpenClose";
        _openClose.Position = new Vector2(0, GridTop + TradeRules.Rows * Cell + 44);
        _openClose.Size = new Vector2(216, 32);
        _openClose.Pressed += () =>
        {
            if (_view.Open) CloseRequested?.Invoke();
            else OpenRequested?.Invoke(_name.Text);
        };
        Body.AddChild(_openClose);
    }

    /// <summary>Estado novo do servidor (a sua loja ou a que você está olhando).</summary>
    public void Set(StoreViewData view, bool browsing)
    {
        _view = view;
        Browsing = browsing;
        _name.Visible = _price.Visible = _openClose.Visible = !browsing;
        if (browsing)
        {
            _title.Text = $"{view.Name}\nde {view.Owner}";
            _hint.Text = "Passe o mouse pra ver o preço · direito: comprar";
        }
        else
        {
            _title.Text = view.Open ? $"Aberta: {view.Name}" : "Sua vitrine";
            _openClose.Text = view.Open ? "Fechar loja" : "Abrir loja";
            if (view.Open) _name.Text = view.Name;
            _name.Editable = _price.Editable = !view.Open;
            _hint.Text = view.Open ? "Loja aberta — se você andar, ela fecha." : "Preço acima, item da mochila na vitrine · direito: tirar";
        }
        foreach (var child in _items.GetChildren()) child.QueueFree();
        foreach (var item in view.Items.Items)
            _items.AddChild(InventoryWindow.ItemView(item, new Vector2(item.GridX * Cell, item.GridY * Cell), new Vector2(item.Width * Cell, item.Height * Cell)));
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Close()
    {
        if (Visible) Toggle();
    }

    protected override void OnClosed() => _hud.HideTooltip();

    private InventoryItemData? ItemAt(Vector2 local)
    {
        var (cx, cy) = ((int)Mathf.Floor(local.X / Cell), (int)Mathf.Floor(local.Y / Cell));
        return _view.Items.Items.Cast<InventoryItemData?>().FirstOrDefault(i => cx >= i!.Value.GridX && cx < i.Value.GridX + i.Value.Width && cy >= i.Value.GridY && cy < i.Value.GridY + i.Value.Height);
    }

    private void OnGridInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } button)
        {
            if (Browsing)
            {
                if (button.ButtonIndex == MouseButton.Right && ItemAt(button.Position) is { } wanted) BuyRequested?.Invoke(_view.Owner, wanted.ItemId);
            }
            else if (button.ButtonIndex == MouseButton.Left && BagHeld?.Invoke() is { } held)
            {
                var text = _price.Text.Replace(".", "").Replace(",", "").Trim();
                if (!long.TryParse(text, out var price) || price <= 0) _hud.Log("Escreva o preço em Zen antes de pôr o item.", UiStyle.TextDim);
                else SetItemRequested?.Invoke(held.ItemId, price);
            }
            else if (button.ButtonIndex == MouseButton.Right && ItemAt(button.Position) is { } item) RemoveRequested?.Invoke(item.ItemId);
            _grid.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && BagHeld?.Invoke() is null)
        {
            if (ItemAt(motion.Position) is { } item && Tooltip is not null)
            {
                var lines = Tooltip(item);
                if (lines.Count > 0) lines.RemoveAt(lines.Count - 1);
                var price = _view.Prices.TryGetValue(item.ItemId, out var p) ? p : 0;
                lines.Add(($"Preço: {price.ToString("N0", Pt)} Zen", UiStyle.Gold));
                lines.Add((Browsing ? "Direito: comprar" : "Direito: tirar da vitrine", UiStyle.GoldDim));
                _hud.ShowTooltip(lines, motion.GlobalPosition);
            }
            else _hud.HideTooltip();
        }
    }
}
