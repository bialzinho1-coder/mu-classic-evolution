using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela do baú da conta (decisão #69, Era 5b). Grade 8×15 compartilhada pelos personagens da
/// conta e o Zen guardado. Como no MU: pega o item com clique e solta na outra grade — da mochila
/// pro baú guarda, do baú pra mochila retira (com taxa pelo nível); botão direito faz o mesmo
/// direto pro primeiro lugar livre. Quem decide é o servidor (ou a simulação offline).
/// </summary>
public sealed class VaultWindow : GameWindow
{
    private const float Cell = 27;
    private const float GridTop = 60;

    private readonly Hud _hud;
    private readonly Panel _grid;
    private readonly Control _gridItems;
    private readonly ColorRect _highlight;
    private readonly Label _zen;
    private readonly Label _fee;
    private readonly LineEdit _amount;
    private readonly TextureRect _cursorIcon;
    private readonly Dictionary<Guid, Control> _views = new();
    private VaultData _data = new(0, new List<InventoryItemData>());
    private long _withdrawFee;

    public int NpcId { get; private set; }

    /// <summary>Item do baú preso ao mouse, ou nulo.</summary>
    public InventoryItemData? Held { get; private set; }

    /// <summary>Item da mochila preso ao mouse (vem da janela do inventário).</summary>
    public Func<InventoryItemData?>? BagHeld { get; set; }

    /// <summary>Dica do item (a mesma da mochila — a última linha, de comandos, é trocada).</summary>
    public Func<InventoryItemData, List<(string, Color)>>? Tooltip { get; set; }

    public event Action<Guid, int, int>? DepositRequested;   // item da mochila, célula do baú
    public event Action<Guid, int, int>? MoveRequested;      // item do baú, nova célula do baú
    public event Action<Guid, int, int>? WithdrawRequested;  // item do baú, célula da mochila (-1 = primeiro livre)
    public event Action<long>? ZenRequested;                 // positivo guarda, negativo retira
    public event Action<byte, string, string>? LockRequested; // decisão #110: ação, PIN, senha da conta
    public event Action? Closed;

    // Decisão #110: senha do baú.
    private const float LockTop = GridTop + VaultRules.Rows * Cell + 40;
    private readonly Label _lockStatus;
    private readonly LineEdit _pin, _accountPassword;
    private readonly Button _setPin, _unlock, _lockButton, _removePin;

    public VaultWindow(Vector2 position, Hud hud) : base("Baú", new Vector2(VaultRules.Columns * Cell + 24, GridTop + VaultRules.Rows * Cell + 170), position)
    {
        _hud = hud;
        _zen = UiStyle.Label("Zen no baú: 0", 14, UiStyle.Gold, outline: true);
        Body.AddChild(_zen);

        _amount = new LineEdit { Position = new Vector2(0, 24), Size = new Vector2(80, 28), PlaceholderText = "valor", MaxLength = 10, Name = "VaultZenAmount" };
        _amount.AddThemeFontSizeOverride("font_size", 13);
        Body.AddChild(_amount);
        var deposit = UiStyle.Button("Guardar", 12);
        deposit.Name = "VaultZenDeposit";
        deposit.Position = new Vector2(84, 24);
        deposit.Size = new Vector2(64, 28);
        deposit.TooltipText = "Guarda esse valor de Zen no baú (vazio = todo o Zen)";
        deposit.Pressed += () => RequestZen(+1);
        Body.AddChild(deposit);
        var withdraw = UiStyle.Button("Retirar", 12);
        withdraw.Name = "VaultZenWithdraw";
        withdraw.Position = new Vector2(152, 24);
        withdraw.Size = new Vector2(64, 28);
        withdraw.TooltipText = "Retira esse valor de Zen do baú (vazio = todo o Zen do baú)";
        withdraw.Pressed += () => RequestZen(-1);
        Body.AddChild(withdraw);

        _grid = new Panel { Position = new Vector2(0, GridTop), Size = new Vector2(VaultRules.Columns * Cell, VaultRules.Rows * Cell), MouseFilter = Control.MouseFilterEnum.Stop, Name = "VaultGrid" };
        _grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        _grid.GuiInput += OnGridInput;
        _grid.MouseExited += _hud.HideTooltip;
        Body.AddChild(_grid);
        for (var row = 0; row < VaultRules.Rows; row++)
        for (var col = 0; col < VaultRules.Columns; col++)
        {
            var cell = new Panel { Position = new Vector2(col * Cell, row * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (row + col) % 2 == 0 ? new Color(0.06f, 0.05f, 0.035f) : new Color(0.075f, 0.062f, 0.045f),
                BorderColor = new Color(UiStyle.GoldDim, 0.35f),
                BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            _grid.AddChild(cell);
        }
        _highlight = new ColorRect { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _grid.AddChild(_highlight);
        _gridItems = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = _grid.Size, Name = "VaultItems" };
        _grid.AddChild(_gridItems);

        _fee = UiStyle.Label("", 11, UiStyle.TextDim);
        _fee.Position = new Vector2(0, GridTop + VaultRules.Rows * Cell + 6);
        Body.AddChild(_fee);

        // Decisão #110: senha do baú (PIN de 4 números; pôr ou tirar pede a senha da conta).
        _lockStatus = UiStyle.Label("", 12, UiStyle.Gold);
        _lockStatus.Position = new Vector2(0, LockTop);
        Body.AddChild(_lockStatus);
        _pin = new LineEdit { Position = new Vector2(0, LockTop + 20), Size = new Vector2(46, 26), PlaceholderText = "PIN", MaxLength = VaultRules.PinLength, Secret = true, Name = "VaultPin" };
        _accountPassword = new LineEdit { Position = new Vector2(50, LockTop + 20), Size = new Vector2(88, 26), PlaceholderText = "senha conta", Secret = true, Name = "VaultAccountPassword",
            TooltipText = "Senha da sua conta (pra pôr ou tirar a senha do baú)" };
        foreach (var field in new[] { _pin, _accountPassword }) { field.AddThemeFontSizeOverride("font_size", 11); Body.AddChild(field); }
        Button LockButton(string text, string name, byte action, float x, float width, string tip)
        {
            var b = UiStyle.Button(text, 11);
            (b.Name, b.Position, b.Size, b.TooltipText) = (name, new Vector2(x, LockTop + 20), new Vector2(width, 26), tip);
            b.Pressed += () =>
            {
                LockRequested?.Invoke(action, _pin.Text.Trim(), _accountPassword.Text);
                (_pin.Text, _accountPassword.Text) = ("", "");
            };
            Body.AddChild(b);
            return b;
        }
        _setPin = LockButton("Pôr senha", "VaultSetPin", 1, 142, 74, "Tranca o baú com esse PIN de 4 números (pede a senha da conta)");
        _unlock = LockButton("Destrancar", "VaultUnlock", 2, 50, 80, "Destranca o baú com o PIN");
        _lockButton = LockButton("Trancar", "VaultLock", 3, 0, 52, "Tranca o baú de novo");
        _removePin = LockButton("Tirar senha", "VaultRemovePin", 4, 142, 74, "Tira a senha do baú (pede a senha da conta)");
        ShowLockState(VaultRules.NoPin);

        _cursorIcon = new TextureRect
        {
            Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Modulate = new Color(1, 1, 1, 0.85f),
        };
        _hud.Overlay.AddChild(_cursorIcon);
    }

    public void Open(int npcId, VaultData data, long withdrawFee)
    {
        NpcId = npcId;
        _withdrawFee = withdrawFee;
        _fee.Text = $"Retirar item custa {withdrawFee.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} Zen\nGuardar é de graça · baú de toda a conta";
        SetVault(data);
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Close()
    {
        if (Visible) Toggle();
    }

    protected override void OnClosed()
    {
        CancelHold();
        _hud.HideTooltip();
        NpcId = 0;
        Closed?.Invoke();
    }

    /// <summary>Decisão #110: mostra o estado da senha e os campos/botões que valem nele.</summary>
    private void ShowLockState(byte state)
    {
        _lockStatus.Text = state switch
        {
            VaultRules.Locked => "Baú trancado — digite o PIN pra tirar itens",
            VaultRules.Unlocked => "Baú destrancado",
            _ => "Baú sem senha",
        };
        _lockStatus.AddThemeColorOverride("font_color", state == VaultRules.Locked ? new Color(1f, 0.45f, 0.35f) : UiStyle.Gold);
        _pin.Visible = state != VaultRules.Unlocked;
        _accountPassword.Visible = state != VaultRules.Locked;
        _setPin.Visible = state == VaultRules.NoPin;
        _unlock.Visible = state == VaultRules.Locked;
        _lockButton.Visible = state == VaultRules.Unlocked;
        _removePin.Visible = state == VaultRules.Unlocked;
    }

    public void SetVault(VaultData data)
    {
        _data = data;
        ShowLockState(data.LockState);
        CancelHold();
        _zen.Text = $"Zen no baú: {data.Zen.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))}";
        _views.Clear();
        foreach (var child in _gridItems.GetChildren()) child.QueueFree();
        foreach (var item in data.Items)
        {
            var view = InventoryWindow.ItemView(item, new Vector2(item.GridX * Cell, item.GridY * Cell), new Vector2(item.Width * Cell, item.Height * Cell));
            _gridItems.AddChild(view);
            _views[item.ItemId] = view;
        }
    }

    private void RequestZen(int sign)
    {
        var text = _amount.Text.Replace(".", "").Replace(",", "").Trim();
        long amount;
        if (text == "") amount = long.MaxValue / 4; // vazio = tudo (o servidor limita ao que dá)
        else if (!long.TryParse(text, out amount) || amount <= 0)
        {
            _hud.Log("Digite um valor de Zen válido.", UiStyle.TextDim);
            return;
        }
        ZenRequested?.Invoke(sign * amount);
        _amount.Text = "";
    }

    private InventoryItemData? ItemAt(Vector2I cell) =>
        _data.Items.Cast<InventoryItemData?>().FirstOrDefault(i =>
            cell.X >= i!.Value.GridX && cell.X < i.Value.GridX + i.Value.Width && cell.Y >= i.Value.GridY && cell.Y < i.Value.GridY + i.Value.Height);

    private static Vector2I CellAt(Vector2 local) => new((int)Mathf.Floor(local.X / Cell), (int)Mathf.Floor(local.Y / Cell));

    private static Vector2I DropOrigin(Vector2 local, InventoryItemData held) =>
        CellAt(local - new Vector2((held.Width - 1) * Cell / 2f, (held.Height - 1) * Cell / 2f));

    private void OnGridInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.Left)
            {
                if (Held is { } held)
                {
                    var origin = DropOrigin(button.Position, held);
                    MoveRequested?.Invoke(held.ItemId, origin.X, origin.Y);
                }
                else if (BagHeld?.Invoke() is { } fromBag)
                {
                    var origin = DropOrigin(button.Position, fromBag);
                    DepositRequested?.Invoke(fromBag.ItemId, origin.X, origin.Y);
                }
                else if (ItemAt(CellAt(button.Position)) is { } item)
                {
                    Pick(item);
                }
            }
            else if (button.ButtonIndex == MouseButton.Right)
            {
                if (Held is not null) CancelHold();
                else if (ItemAt(CellAt(button.Position)) is { } item) WithdrawRequested?.Invoke(item.ItemId, -1, -1);
            }
            _grid.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && Held is null && BagHeld?.Invoke() is null)
        {
            if (ItemAt(CellAt(motion.Position)) is { } item && Tooltip is not null)
            {
                var lines = Tooltip(item);
                if (lines.Count > 0) lines.RemoveAt(lines.Count - 1);
                lines.Add(($"Retirar: taxa de {_withdrawFee.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} Zen", UiStyle.Gold));
                lines.Add(("Clique: pegar  ·  Direito: retirar pra mochila", UiStyle.GoldDim));
                _hud.ShowTooltip(lines, motion.GlobalPosition);
            }
            else _hud.HideTooltip();
        }
    }

    private void Pick(InventoryItemData item)
    {
        Held = item;
        if (_views.TryGetValue(item.ItemId, out var origin)) origin.Modulate = new Color(1, 1, 1, 0.3f);
        _hud.HideTooltip();
        _cursorIcon.Texture = ItemVisuals.Icon(item.ItemSlot, item.TemplateId);
        _cursorIcon.Size = new Vector2(item.Width * 34, item.Height * 34);
        _cursorIcon.Visible = true;
    }

    public void CancelHold()
    {
        if (Held is { } held && _views.TryGetValue(held.ItemId, out var origin)) origin.Modulate = Colors.White;
        Held = null;
        _cursorIcon.Visible = false;
        _highlight.Visible = false;
    }

    /// <summary>Todo quadro: item preso segue o mouse; a grade do baú mostra onde cai (o da mochila ou o do próprio baú).</summary>
    public void Tick()
    {
        var mouse = Root.GetViewport().GetMousePosition();
        if (Held is not null) _cursorIcon.Position = mouse - _cursorIcon.Size / 2;
        var held = Held ?? BagHeld?.Invoke();
        if (held is not { } h || !Visible || !_grid.GetGlobalRect().HasPoint(mouse))
        {
            if (_highlight.Visible) _highlight.Visible = false;
            return;
        }
        var origin = DropOrigin(mouse - _grid.GlobalPosition, h);
        var grid = _data.Items.Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height));
        var fits = InventoryGrid.Fits(grid, h.Width, h.Height, origin.X, origin.Y, Held?.ItemId, VaultRules.Columns, VaultRules.Rows);
        _highlight.Color = fits ? new Color(0.2f, 0.8f, 0.2f, 0.28f) : new Color(0.9f, 0.15f, 0.1f, 0.30f);
        _highlight.Position = new Vector2(origin.X * Cell, origin.Y * Cell);
        _highlight.Size = new Vector2(h.Width * Cell, h.Height * Cell);
        _highlight.Visible = true;
    }
}
