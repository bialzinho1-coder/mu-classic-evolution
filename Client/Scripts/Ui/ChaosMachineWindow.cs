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
/// Máquina do Caos (decisão #71, Era 5d), aberta no Chaos Goblin. Como no MU: os itens são colocados
/// numa grade 8×4 (pegar na mochila e soltar aqui, ou botão direito na mochila), a máquina reconhece a
/// combinação e mostra a chance e o custo; "Combinar" pede ao servidor. Os itens continuam sendo da
/// mochila até combinar — aqui só se marca quais vão (na mochila eles ficam apagados).
/// </summary>
public sealed class ChaosMachineWindow : GameWindow
{
    public const float Cell = 34;
    private const float GridTop = 0;

    private readonly Hud _hud;
    private readonly Panel _grid;
    private readonly Control _gridItems;
    private readonly ColorRect _highlight;
    private readonly Label _recipe;
    private readonly Label _detail;
    private readonly Button _combine;
    private readonly List<(InventoryItemData Item, int X, int Y)> _slots = new();

    public int NpcId { get; private set; }

    /// <summary>Item da mochila preso ao mouse (vem da janela do inventário).</summary>
    public Func<InventoryItemData?>? BagHeld { get; set; }
    public Func<InventoryItemData, List<(string, Color)>>? Tooltip { get; set; }
    public Func<long>? CharacterZen { get; set; }

    public event Action<InventoryItemData, int, int>? AddRequested; // item da mochila, célula da máquina
    public event Action<Guid>? RemoveRequested;
    public event Action<int, List<Guid>>? MixRequested;
    public event Action? Changed;
    public event Action? Closed;

    public ChaosMachineWindow(Vector2 position, Hud hud)
        : base("Máquina do Caos", new Vector2(ChaosMixRules.Columns * Cell + 24, ChaosMixRules.Rows * Cell + 150), position)
    {
        _hud = hud;
        _grid = new Panel { Position = new Vector2(0, GridTop), Size = new Vector2(ChaosMixRules.Columns * Cell, ChaosMixRules.Rows * Cell), MouseFilter = Control.MouseFilterEnum.Stop, Name = "ChaosGrid" };
        _grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        _grid.GuiInput += OnGridInput;
        _grid.MouseExited += _hud.HideTooltip;
        Body.AddChild(_grid);
        for (var row = 0; row < ChaosMixRules.Rows; row++)
        for (var col = 0; col < ChaosMixRules.Columns; col++)
        {
            var cell = new Panel { Position = new Vector2(col * Cell, row * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (row + col) % 2 == 0 ? new Color(0.07f, 0.04f, 0.07f) : new Color(0.085f, 0.05f, 0.085f),
                BorderColor = new Color(0.55f, 0.35f, 0.75f, 0.35f),
                BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            _grid.AddChild(cell);
        }
        _highlight = new ColorRect { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _grid.AddChild(_highlight);
        _gridItems = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = _grid.Size, Name = "ChaosItems" };
        _grid.AddChild(_gridItems);

        var top = ChaosMixRules.Rows * Cell + 8;
        _recipe = UiStyle.Label("", 14, UiStyle.Gold, outline: true);
        _recipe.Position = new Vector2(0, top);
        _recipe.Name = "ChaosRecipe";
        Body.AddChild(_recipe);
        _detail = UiStyle.Label("", 12, UiStyle.Text);
        _detail.Position = new Vector2(0, top + 22);
        _detail.Size = new Vector2(ChaosMixRules.Columns * Cell, 44);
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_detail);

        _combine = UiStyle.Button("Combinar", 14);
        _combine.Name = "ChaosCombine";
        _combine.Position = new Vector2(ChaosMixRules.Columns * Cell / 2 - 60, top + 72);
        _combine.Size = new Vector2(120, 30);
        _combine.Pressed += () =>
        {
            if (Plan().Valid) MixRequested?.Invoke(NpcId, _slots.Select(s => s.Item.ItemId).ToList());
        };
        Body.AddChild(_combine);
        Refresh();
    }

    public IReadOnlyList<InventoryItemData> Items => _slots.Select(s => s.Item).ToList();

    public bool Contains(Guid itemId) => _slots.Any(s => s.Item.ItemId == itemId);

    public void Open(int npcId)
    {
        NpcId = npcId;
        Clear();
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Close()
    {
        if (Visible) Toggle();
    }

    protected override void OnClosed()
    {
        Clear();
        _hud.HideTooltip();
        NpcId = 0;
        Closed?.Invoke();
    }

    public void Clear()
    {
        _slots.Clear();
        Refresh();
    }

    /// <summary>Coloca um item na célula pedida (ou no primeiro lugar livre com x = -1). Falso se não couber.</summary>
    public bool Add(InventoryItemData item, int x = -1, int y = -1)
    {
        if (Contains(item.ItemId)) return false;
        var grid = _slots.Select(s => new GridItem(s.Item.ItemId, s.X, s.Y, s.Item.Width, s.Item.Height)).ToList();
        (int X, int Y)? spot = x < 0
            ? InventoryGrid.FindFreeSpot(grid, item.Width, item.Height, null, ChaosMixRules.Columns, ChaosMixRules.Rows)
            : InventoryGrid.Fits(grid, item.Width, item.Height, x, y, null, ChaosMixRules.Columns, ChaosMixRules.Rows) ? (x, y) : null;
        if (spot is not { } s) return false;
        _slots.Add((item, s.X, s.Y));
        Refresh();
        return true;
    }

    public void Remove(Guid itemId)
    {
        _slots.RemoveAll(s => s.Item.ItemId == itemId);
        Refresh();
    }

    /// <summary>A mochila mudou: tira o que sumiu ou foi equipado e atualiza os dados (nível) do resto.</summary>
    public void Sync(InventoryData inventory)
    {
        for (var i = _slots.Count - 1; i >= 0; i--)
        {
            var current = inventory.Items.FirstOrDefault(it => it.ItemId == _slots[i].Item.ItemId);
            if (current.ItemId == Guid.Empty || current.IsEquipped) _slots.RemoveAt(i);
            else _slots[i] = (current, _slots[i].X, _slots[i].Y);
        }
        Refresh();
    }

    public MixPlan Plan() => ChaosMixRules.Evaluate(_slots.Select(s => new MixInput(s.Item.TemplateId, s.Item.UpgradeLevel, s.Item.IsExcellent)).ToList());

    private void Refresh()
    {
        foreach (var child in _gridItems.GetChildren()) child.QueueFree();
        foreach (var (item, x, y) in _slots)
            _gridItems.AddChild(InventoryWindow.ItemView(item, new Vector2(x * Cell, y * Cell), new Vector2(item.Width * Cell, item.Height * Cell)));

        var plan = Plan();
        var pt = CultureInfo.GetCultureInfo("pt-BR");
        if (_slots.Count == 0)
        {
            _recipe.Text = "Coloque os itens";
            _detail.Text = "+10 a +15 · Arma do Caos · Asas · Convite do Devil Square. Toda combinação leva uma Joia do Caos.";
            _detail.AddThemeColorOverride("font_color", UiStyle.TextDim);
        }
        else if (!plan.Valid)
        {
            _recipe.Text = plan.Name == "" ? "Combinação inválida" : plan.Name;
            _detail.Text = plan.Error ?? "";
            _detail.AddThemeColorOverride("font_color", ItemVisuals.Requirement);
        }
        else
        {
            var zen = CharacterZen?.Invoke() ?? long.MaxValue;
            _recipe.Text = $"{plan.Name} — chance {plan.ChancePercent}%";
            _detail.Text = $"Custo: {plan.Zen.ToString("N0", pt)} Zen{(zen < plan.Zen ? " (você não tem)" : "")}\n" +
                           (plan.Recipe == ChaosRecipe.ItemUpgrade ? "Se falhar, o item e as joias são destruídos." : "Se falhar, tudo o que está na máquina se perde.");
            _detail.AddThemeColorOverride("font_color", zen < plan.Zen ? ItemVisuals.Requirement : UiStyle.Text);
        }
        _combine.Disabled = !plan.Valid;
        Changed?.Invoke();
    }

    private (InventoryItemData Item, int X, int Y)? SlotAt(Vector2I cell) =>
        _slots.Cast<(InventoryItemData Item, int X, int Y)?>().FirstOrDefault(s =>
            cell.X >= s!.Value.X && cell.X < s.Value.X + s.Value.Item.Width && cell.Y >= s.Value.Y && cell.Y < s.Value.Y + s.Value.Item.Height);

    private static Vector2I CellAt(Vector2 local) => new((int)Mathf.Floor(local.X / Cell), (int)Mathf.Floor(local.Y / Cell));

    private static Vector2I DropOrigin(Vector2 local, InventoryItemData held) =>
        CellAt(local - new Vector2((held.Width - 1) * Cell / 2f, (held.Height - 1) * Cell / 2f));

    private void OnGridInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.Left && BagHeld?.Invoke() is { } fromBag)
            {
                var origin = DropOrigin(button.Position, fromBag);
                AddRequested?.Invoke(fromBag, origin.X, origin.Y);
            }
            else if (SlotAt(CellAt(button.Position)) is { } slot)
            {
                RemoveRequested?.Invoke(slot.Item.ItemId); // clique num item da máquina: volta pra mochila
                _hud.HideTooltip();
            }
            _grid.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && BagHeld?.Invoke() is null)
        {
            if (SlotAt(CellAt(motion.Position)) is { } slot && Tooltip is not null)
            {
                var lines = Tooltip(slot.Item);
                if (lines.Count > 0) lines.RemoveAt(lines.Count - 1);
                lines.Add(("Clique: tirar da máquina", UiStyle.GoldDim));
                _hud.ShowTooltip(lines, motion.GlobalPosition);
            }
            else _hud.HideTooltip();
        }
    }

    /// <summary>Todo quadro: com um item da mochila preso, mostra onde ele cai na máquina.</summary>
    public void Tick()
    {
        var mouse = Root.GetViewport().GetMousePosition();
        if (BagHeld?.Invoke() is not { } held || !Visible || !_grid.GetGlobalRect().HasPoint(mouse))
        {
            if (_highlight.Visible) _highlight.Visible = false;
            return;
        }
        var origin = DropOrigin(mouse - _grid.GlobalPosition, held);
        var grid = _slots.Select(s => new GridItem(s.Item.ItemId, s.X, s.Y, s.Item.Width, s.Item.Height));
        var fits = !Contains(held.ItemId) && InventoryGrid.Fits(grid, held.Width, held.Height, origin.X, origin.Y, null, ChaosMixRules.Columns, ChaosMixRules.Rows);
        _highlight.Color = fits ? new Color(0.6f, 0.3f, 0.9f, 0.35f) : new Color(0.9f, 0.15f, 0.1f, 0.30f);
        _highlight.Position = new Vector2(origin.X * Cell, origin.Y * Cell);
        _highlight.Size = new Vector2(held.Width * Cell, held.Height * Cell);
        _highlight.Visible = true;
    }
}
