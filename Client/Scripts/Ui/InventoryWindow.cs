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
/// Janela do Inventário (V ou I) — decisão #63, Era 2. Grade 8×8 onde cada item ocupa o seu
/// tamanho, 12 espaços de equipamento em volta, Zen e dica ao passar o mouse.
///
/// Controles no estilo do MU: clique pega o item (ele fica preso ao mouse), clique de novo solta
/// (numa célula da mochila, num espaço de equipamento, ou fora da janela pra largar no chão);
/// botão direito equipa/desequipa direto; Esc ou botão direito com item na mão cancela.
/// A janela só pede — quem decide é o servidor (ou a simulação offline), e a resposta volta
/// por <see cref="SetInventory"/>.
/// </summary>
public sealed class InventoryWindow : GameWindow
{
    public const int GridColumns = InventoryGrid.Columns;
    public const int GridRows = InventoryGrid.Rows;
    private const float Cell = 34;
    private const float GridTop = 204;

    // Espaços de equipamento (nome, número do espaço, x, y, largura, altura) em volta da silhueta.
    private static readonly (string Name, int Slot, float X, float Y, float W, float H)[] EquipmentSlots =
    {
        ("Pet", Slots.Pet, 0, 0, 44, 44),
        ("Elmo", Slots.Helm, 116, 0, 44, 44),
        ("Asas", Slots.Wings, 184, 0, 92, 44),
        ("Arma", Slots.Weapon, 0, 52, 44, 88),
        ("Colar", Slots.Pendant, 70, 52, 36, 36),
        ("Armadura", Slots.Armor, 116, 52, 44, 64),
        ("Escudo", Slots.Shield, 232, 52, 44, 88),
        ("Anel", Slots.RingLeft, 70, 124, 36, 36),
        ("Calça", Slots.Pants, 116, 124, 44, 44),
        ("Anel", Slots.RingRight, 170, 124, 36, 36),
        ("Luvas", Slots.Gloves, 0, 148, 44, 44),
        ("Botas", Slots.Boots, 232, 148, 44, 44),
    };

    private readonly PlayerStats _stats;
    private readonly Hud _hud;
    private readonly Panel _grid;
    private readonly Control _gridItems;
    private readonly ColorRect _highlight;
    private readonly Dictionary<int, Panel> _slotPanels = new();
    private readonly Label _zen;
    private readonly TextureRect _cursorIcon;
    private InventoryData _data = new(0, new List<InventoryItemData>());
    private readonly Dictionary<Guid, Control> _views = new();

    /// <summary>Item preso ao mouse (pego com clique), ou nulo.</summary>
    public InventoryItemData? Held { get; private set; }

    public InventoryData Data => _data;

    /// <summary>Loja aberta (decisão #68): a dica do item mostra quanto o NPC paga por ele.</summary>
    public bool ShopOpen { get; set; }

    /// <summary>Baú aberto (decisão #69): botão direito guarda o item no baú em vez de equipar/usar.</summary>
    public bool VaultOpen { get; set; }

    /// <summary>Item preso ao mouse que veio de outra janela (o baú) — clicar na mochila pede pra trazer pra cá.</summary>
    public Func<InventoryItemData?>? ExternalHeld { get; set; }
    public event Action<int, int>? ExternalDropRequested;
    public event Action<Guid>? DepositRequested;

    public event Action<Guid, int, int>? MoveToGridRequested;
    public event Action<Guid, int>? EquipRequested;
    public event Action<Guid>? UseRequested;

    /// <summary>Decisão #89: consertar os equipados pela mochila.</summary>
    public event Action? RepairRequested;
    public event Action<string>? Notice;

    /// <summary>Máquina do Caos aberta (decisão #71): botão direito coloca/tira o item da máquina.</summary>
    public bool ChaosOpen { get; set; }

    /// <summary>Item da mochila que está na máquina do Caos (fica apagado; clicar nele tira de lá).</summary>
    public Func<Guid, bool>? InMachine { get; set; }
    public event Action<Guid>? MachineAddRequested;
    public event Action<Guid>? MachineRemoveRequested;

    /// <summary>Apaga na mochila os itens que estão na máquina do Caos.</summary>
    public void RefreshMachineMarks()
    {
        foreach (var (id, view) in _views)
        {
            if (Held is { } held && held.ItemId == id) continue;
            view.Modulate = InMachine?.Invoke(id) == true ? new Color(1, 1, 1, 0.25f) : Colors.White;
        }
    }

    private bool IsInMachine(InventoryItemData item) => InMachine?.Invoke(item.ItemId) == true;

    /// <summary>Joia presa ao mouse solta em cima de outro item da mochila (decisão #70): joia, alvo.</summary>
    public event Action<Guid, Guid>? JewelRequested;
    private bool _jewelTip;

    public InventoryWindow(Vector2 position, PlayerStats stats, Hud hud) : base("Inventário", new Vector2(300, 556), position)
    {
        (_stats, _hud) = (stats, hud);

        foreach (var (name, slot, x, y, w, h) in EquipmentSlots)
        {
            var panel = new Panel { Position = new Vector2(x, y), Size = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Stop, Name = $"Slot{slot}" };
            panel.AddThemeStyleboxOverride("panel", UiStyle.Slot(highlighted: true));
            var label = UiStyle.Label(name, 9, UiStyle.TextDim);
            label.Size = new Vector2(w, h);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Name = "Caption";
            panel.AddChild(label);
            var slotId = slot;
            panel.GuiInput += e => OnSlotInput(slotId, e);
            panel.MouseExited += _hud.HideTooltip;
            Body.AddChild(panel);
            _slotPanels[slot] = panel;
        }

        _grid = new Panel { Position = new Vector2(0, GridTop), Size = new Vector2(GridColumns * Cell, GridRows * Cell), MouseFilter = Control.MouseFilterEnum.Stop, Name = "Grid" };
        _grid.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        _grid.GuiInput += OnGridInput;
        _grid.MouseExited += _hud.HideTooltip;
        Body.AddChild(_grid);
        for (var row = 0; row < GridRows; row++)
        for (var col = 0; col < GridColumns; col++)
        {
            var cell = new Panel { Position = new Vector2(col * Cell, row * Cell), Size = new Vector2(Cell, Cell), MouseFilter = Control.MouseFilterEnum.Ignore };
            cell.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = (row + col) % 2 == 0 ? new Color(0.05f, 0.045f, 0.04f) : new Color(0.065f, 0.058f, 0.05f),
                BorderColor = new Color(UiStyle.GoldDim, 0.35f),
                BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            _grid.AddChild(cell);
        }

        _highlight = new ColorRect { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _grid.AddChild(_highlight);
        _gridItems = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Size = _grid.Size };
        _grid.AddChild(_gridItems);

        _zen = UiStyle.Label("Zen: —", 15, UiStyle.Gold, outline: true);
        _zen.Position = new Vector2(0, GridTop + GridRows * Cell + 8);
        Body.AddChild(_zen);
        // Decisão #89: consertar os equipados aqui mesmo (2,5× mais caro que no ferreiro).
        var repair = UiStyle.Button("Consertar", 12);
        repair.Position = new Vector2(186, GridTop + GridRows * Cell + 4);
        repair.CustomMinimumSize = new Vector2(86, 26);
        repair.TooltipText = "Conserta os itens equipados aqui mesmo — 2,5× mais caro que no Hanzo.\nBotão direito num item: equipar / usar.";
        repair.Pressed += () => RepairRequested?.Invoke();
        Body.AddChild(repair);

        _cursorIcon = new TextureRect
        {
            Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Modulate = new Color(1, 1, 1, 0.85f),
        };
        _hud.Overlay.AddChild(_cursorIcon);
    }

    // --- dados ---------------------------------------------------------------------------------

    public void SetInventory(InventoryData data)
    {
        _data = data;
        Held = null;
        _cursorIcon.Visible = false;
        _highlight.Visible = false;
        _zen.Text = $"Zen: {data.Zen.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))}";

        _views.Clear();
        foreach (var child in _gridItems.GetChildren()) child.QueueFree();
        foreach (var item in data.Items.Where(i => !i.IsEquipped))
        {
            var view = ItemView(item, new Vector2(item.GridX * Cell, item.GridY * Cell), new Vector2(item.Width * Cell, item.Height * Cell));
            _gridItems.AddChild(view);
            _views[item.ItemId] = view;
        }

        foreach (var (slot, panel) in _slotPanels)
        {
            if (panel.GetNodeOrNull("Item") is Node old)
            {
                panel.RemoveChild(old);
                old.QueueFree();
            }
            var equipped = data.Items.FirstOrDefault(i => i.EquippedSlot == slot);
            panel.GetNode<Label>("Caption").Visible = !equipped.IsEquipped;
            if (!equipped.IsEquipped) continue;
            var view = ItemView(equipped, Vector2.Zero, panel.Size);
            view.Name = "Item";
            panel.AddChild(view);
            _views[equipped.ItemId] = view;
        }
        RefreshMachineMarks();
    }

    public InventoryItemData? EquippedIn(int slot)
    {
        var item = _data.Items.FirstOrDefault(i => i.EquippedSlot == slot);
        return item.IsEquipped ? item : null;
    }

    internal static Control ItemView(InventoryItemData item, Vector2 position, Vector2 size)
    {
        var frame = new Panel { Position = position + Vector2.One, Size = size - Vector2.One * 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = item.IsExcellent ? new Color(0.10f, 0.22f, 0.10f, 0.85f) : new Color(0.12f, 0.10f, 0.13f, 0.85f),
            BorderColor = item.IsExcellent ? ItemVisuals.ExcellentName : new Color(UiStyle.GoldDim, 0.6f),
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        });
        var icon = new TextureRect
        {
            Texture = ItemVisuals.Icon(item.ItemSlot, item.TemplateId), MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = new Vector2(2, 2), Size = frame.Size - new Vector2(4, 4),
        };
        frame.AddChild(icon);
        if (item.Quantity > 1)
        {
            var count = UiStyle.Label(item.Quantity.ToString(), 11, UiStyle.Text, outline: true);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            count.Size = new Vector2(frame.Size.X - 3, 14);
            count.Position = new Vector2(0, frame.Size.Y - 16);
            frame.AddChild(count);
        }
        if (item.UpgradeLevel > 0)
        {
            var plus = UiStyle.Label($"+{item.UpgradeLevel}", 10, ItemVisuals.NameColor(false, item.UpgradeLevel), outline: true);
            plus.Position = new Vector2(2, 0);
            frame.AddChild(plus);
        }
        return frame;
    }

    // --- mouse ---------------------------------------------------------------------------------

    private InventoryItemData? BagItemAt(Vector2I cell)
    {
        foreach (var item in _data.Items)
        {
            if (item.IsEquipped) continue;
            if (cell.X >= item.GridX && cell.X < item.GridX + item.Width && cell.Y >= item.GridY && cell.Y < item.GridY + item.Height)
                return item;
        }
        return null;
    }

    private static Vector2I CellAt(Vector2 local) => new((int)Mathf.Floor(local.X / Cell), (int)Mathf.Floor(local.Y / Cell));

    /// <summary>Célula do canto superior esquerdo pro item preso, centralizado no mouse.</summary>
    private Vector2I DropOrigin(Vector2 local, InventoryItemData held) =>
        CellAt(local - new Vector2((held.Width - 1) * Cell / 2f, (held.Height - 1) * Cell / 2f));

    private void OnGridInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } button)
        {
            var cell = CellAt(button.Position);
            if (button.ButtonIndex == MouseButton.Left)
            {
                if (Held is { } held && JewelTarget(held, cell) is { } target)
                {
                    JewelRequested?.Invoke(held.ItemId, target.ItemId);
                }
                else if (Held is { } held2)
                {
                    var origin = DropOrigin(button.Position, held2);
                    MoveToGridRequested?.Invoke(held2.ItemId, origin.X, origin.Y);
                }
                else if (ExternalHeld?.Invoke() is { } external)
                {
                    var origin = DropOrigin(button.Position, external);
                    ExternalDropRequested?.Invoke(origin.X, origin.Y);
                }
                else if (BagItemAt(cell) is { } inMachine && IsInMachine(inMachine))
                {
                    MachineRemoveRequested?.Invoke(inMachine.ItemId);
                }
                else if (BagItemAt(cell) is { } item)
                {
                    Pick(item);
                }
            }
            else if (button.ButtonIndex == MouseButton.Right)
            {
                if (Held is not null) CancelHold();
                else if (ChaosOpen && BagItemAt(cell) is { } forMachine)
                {
                    if (IsInMachine(forMachine)) MachineRemoveRequested?.Invoke(forMachine.ItemId);
                    else MachineAddRequested?.Invoke(forMachine.ItemId);
                }
                else if (BagItemAt(cell) is { } item && VaultOpen) DepositRequested?.Invoke(item.ItemId);
                else if (BagItemAt(cell) is { } item2) QuickEquip(item2);
            }
            _grid.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && Held is null)
        {
            if (BagItemAt(CellAt(motion.Position)) is { } item) _hud.ShowTooltip(TooltipLines(item), motion.GlobalPosition);
            else _hud.HideTooltip();
        }
    }

    /// <summary>Item da mochila sob o mouse que recebe a joia presa (nulo se o preso não é joia ou a célula está vazia).</summary>
    private InventoryItemData? JewelTarget(InventoryItemData held, Vector2I cell) =>
        JewelRules.IsJewel(held.TemplateId) && BagItemAt(cell) is { } target && target.ItemId != held.ItemId ? target : null;

    private void OnSlotInput(int slot, InputEvent e)
    {
        var equipped = EquippedIn(slot);
        if (e is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.Left)
            {
                if (Held is { } held) EquipRequested?.Invoke(held.ItemId, slot);
                else if (equipped is { } item) Pick(item);
            }
            else if (button.ButtonIndex == MouseButton.Right)
            {
                if (Held is not null) CancelHold();
                else if (equipped is { } item) QuickUnequip(item);
            }
            _slotPanels[slot].AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && Held is null)
        {
            if (equipped is { } item) _hud.ShowTooltip(TooltipLines(item), motion.GlobalPosition);
            else _hud.HideTooltip();
        }
    }

    private void Pick(InventoryItemData item)
    {
        Held = item;
        if (_views.TryGetValue(item.ItemId, out var origin)) origin.Modulate = new Color(1, 1, 1, 0.3f); // lugar de origem fica apagado
        _hud.HideTooltip();
        _cursorIcon.Texture = ItemVisuals.Icon(item.ItemSlot, item.TemplateId);
        _cursorIcon.Size = new Vector2(item.Width * Cell, item.Height * Cell);
        _cursorIcon.Visible = true;
    }

    public void CancelHold()
    {
        if (Held is { } held && _views.TryGetValue(held.ItemId, out var origin)) origin.Modulate = Colors.White;
        Held = null;
        _cursorIcon.Visible = false;
        _highlight.Visible = false;
        ResetSlotHighlights();
        RefreshMachineMarks();
    }

    private void QuickEquip(InventoryItemData item)
    {
        if (item.ItemSlot == Slots.Consumable)
        {
            if (JewelRules.IsJewel(item.TemplateId)) Notice?.Invoke($"Pegue a {item.Name} (clique) e solte em cima de um equipamento da mochila.");
            else if (ConsumableCatalog.Definitions.ContainsKey(item.TemplateId)) UseRequested?.Invoke(item.ItemId);
            else Notice?.Invoke($"{item.Name} não pode ser usado.");
            return;
        }
        var slot = item.ItemSlot is Slots.RingLeft or Slots.RingRight
            ? (EquippedIn(Slots.RingLeft) is null ? Slots.RingLeft : Slots.RingRight)
            : item.ItemSlot == Slots.Weapon // duas armas (2026-12-09): a mesma escolha de mão do servidor
            ? HandRules.DefaultHand(item.TemplateId, EquippedIn(Slots.Weapon)?.TemplateId, EquippedIn(Slots.Shield) is not null, WearerClass)
            : item.ItemSlot;
        EquipRequested?.Invoke(item.ItemId, slot);
    }

    private void QuickUnequip(InventoryItemData item)
    {
        var bag = _data.Items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height)).ToList();
        if (InventoryGrid.FindFreeSpot(bag, item.Width, item.Height) is { } spot)
            MoveToGridRequested?.Invoke(item.ItemId, spot.X, spot.Y);
        else
            Notice?.Invoke("Inventário cheio — libere espaço antes de desequipar.");
    }

    protected override void OnClosed()
    {
        CancelHold();
        _hud.HideTooltip();
    }

    /// <summary>Chamado todo quadro pelo Game: item preso segue o mouse e a grade mostra onde ele cai (verde cabe, vermelho não).</summary>
    public void Tick()
    {
        if (Held is not { } held)
        {
            if (_highlight.Visible) _highlight.Visible = false;
            HideJewelTip();
            return;
        }

        var mouse = Root.GetViewport().GetMousePosition();
        _cursorIcon.Position = mouse - _cursorIcon.Size / 2;
        ResetSlotHighlights();

        // Joia em cima de um item: o item acende (dourado = dá pra usar, vermelho = não) e a dica mostra a chance.
        if (Root.Visible && _grid.GetGlobalRect().HasPoint(mouse) && JewelTarget(held, CellAt(mouse - _grid.GlobalPosition)) is { } target)
        {
            var template = ItemCatalog.Templates.GetValueOrDefault(target.TemplateId);
            var problem = target.IsEquipped ? "Só itens da mochila." : JewelRules.Problem(held.TemplateId, template, target.UpgradeLevel, ItemOptions.Life(target.Options));
            _highlight.Color = problem is null ? new Color(1f, 0.8f, 0.25f, 0.35f) : new Color(0.9f, 0.15f, 0.1f, 0.30f);
            _highlight.Position = new Vector2(target.GridX * Cell, target.GridY * Cell);
            _highlight.Size = new Vector2(target.Width * Cell, target.Height * Cell);
            _highlight.Visible = true;
            var chance = JewelRules.SuccessChance(held.TemplateId, target.UpgradeLevel, ItemOptions.HasLuck(target.Options)); // decisão #90: Sorte na Alma
            var lines = new List<(string, Color)> { (ItemVisuals.DisplayName(target), ItemVisuals.NameColor(target.IsExcellent, target.UpgradeLevel)) };
            if (problem is not null) lines.Add((problem, ItemVisuals.Requirement));
            else
            {
                lines.Add((held.TemplateId == JewelRules.Life && JewelryRules.IsJewelry(target.TemplateId) // decisão #114: no anel/colar, recuperação de HP
                    ? $"{held.Name}: recuperação de HP +{ItemOptions.Life(target.Options)}% → +{ItemOptions.Life(target.Options) + 1}%  ·  chance {chance * 100:0}%"
                    : held.TemplateId == JewelRules.Life // decisão #90
                    ? $"{held.Name}: adicional +{ItemOptions.LifeBonus(target.Options)} → +{ItemOptions.LifeBonus(target.Options) + ItemOptions.LifeStep}  ·  chance {chance * 100:0}%"
                    : $"{held.Name}: +{target.UpgradeLevel} → +{target.UpgradeLevel + 1}  ·  chance {chance * 100:0}%", UiStyle.Gold));
                if (chance < 1) lines.Add(("Se falhar, o item volta pra +0 (a joia some).", ItemVisuals.Requirement));
                lines.Add(("Clique pra usar a joia", UiStyle.GoldDim));
            }
            _hud.ShowTooltip(lines, mouse + new Vector2(18, 18));
            _jewelTip = true;
            return;
        }
        HideJewelTip();

        if (Root.Visible && _grid.GetGlobalRect().HasPoint(mouse))
        {
            var origin = DropOrigin(mouse - _grid.GlobalPosition, held);
            var bag = _data.Items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height));
            var fits = InventoryGrid.Fits(bag, held.Width, held.Height, origin.X, origin.Y, held.ItemId);
            _highlight.Color = fits ? new Color(0.2f, 0.8f, 0.2f, 0.28f) : new Color(0.9f, 0.15f, 0.1f, 0.30f);
            _highlight.Position = new Vector2(origin.X * Cell, origin.Y * Cell);
            _highlight.Size = new Vector2(held.Width * Cell, held.Height * Cell);
            _highlight.Visible = true;
            return;
        }

        _highlight.Visible = false;
        if (!Root.Visible) return;
        foreach (var (slot, panel) in _slotPanels)
        {
            if (!panel.GetGlobalRect().HasPoint(mouse)) continue;
            var ok = Slots.Accepts(slot, held.ItemSlot, held.TemplateId, WearerClass) && RequirementProblems(held).Count == 0
                && HandProblem(held, slot) is null // duas armas: o par das mãos (o servidor confere de novo)
                && (!held.IsEquipped || EquippedIn(slot) is not { } occupant || occupant.ItemId == held.ItemId // troca com o ocupante (QA)
                    || HandRules.OccupantSwapProblem(held.EquippedSlot, occupant.ItemSlot, occupant.TemplateId, WearerClass) is null);
            var style = UiStyle.Slot(highlighted: true);
            style.BorderColor = ok ? new Color(0.3f, 0.9f, 0.3f) : new Color(0.95f, 0.25f, 0.2f);
            style.BorderWidthLeft = style.BorderWidthTop = style.BorderWidthRight = style.BorderWidthBottom = 2;
            panel.AddThemeStyleboxOverride("panel", style);
        }
    }

    private void HideJewelTip()
    {
        if (!_jewelTip) return;
        _jewelTip = false;
        _hud.HideTooltip();
    }

    private void ResetSlotHighlights()
    {
        foreach (var panel in _slotPanels.Values)
            panel.AddThemeStyleboxOverride("panel", UiStyle.Slot(highlighted: true));
    }

    // --- dica ----------------------------------------------------------------------------------

    private static CharacterClass WearerClass => (CharacterClass)GameSession.ActiveCharacterClass;

    /// <summary>Duas armas: por que o item não vai nesse espaço de mão com o que está na outra (nulo = vai).</summary>
    private string? HandProblem(InventoryItemData item, int slot)
    {
        int? Other(int hand) => EquippedIn(hand) is { } e && e.ItemId != item.ItemId ? e.TemplateId : null;
        return HandRules.Problem(item.TemplateId, slot, Other(Slots.Weapon), Other(Slots.Shield), WearerClass);
    }

    private List<string> RequirementProblems(InventoryItemData item)
    {
        var problems = new List<string>();
        if (_stats.Level < item.LevelRequirement) problems.Add($"Requer nível {item.LevelRequirement}");
        if (ItemCatalog.Templates.TryGetValue(item.TemplateId, out var template) // decisão #92
            && ItemClassRules.Problem(template, (CharacterClass)GameSession.ActiveCharacterClass) is not null)
            problems.Add($"Só {ItemClassRules.Who(template)}");
        var have = item.RequiredAttribute switch { 1 => _stats.Strength, 2 => _stats.Agility, 3 => _stats.Vitality, 4 => _stats.Energy, _ => int.MaxValue };
        if (item.RequiredAttribute != 0 && have < item.RequiredAttributeAmount)
            problems.Add($"Requer {item.RequiredAttributeAmount} de {Slots.AttributeName(item.RequiredAttribute)}");
        return problems;
    }

    /// <summary>
    /// Decisão #93: item Ancient — o +5/+10 de Vitalidade, as peças do set (as equipadas acesas) e as opções do set,
    /// acesas as que já valem com as peças equipadas, como na dica do original.
    /// </summary>
    private void AddAncientLines(InventoryItemData item, List<(string, Color)> lines)
    {
        if (!AncientRules.ById.TryGetValue(AncientRules.SetOf(item.Options), out var set)) return;
        var dim = new Color(0.55f, 0.55f, 0.6f);
        lines.Add(($"Vitalidade +{AncientRules.Bonus(item.Options)}", new Color(0.5f, 0.72f, 1f)));
        var equipped = _data.Items.Where(i => i.IsEquipped && AncientRules.SetOf(i.Options) == set.Id).Select(i => i.TemplateId).ToHashSet();
        lines.Add(($"Set {set.Name.Replace("do ", "").Replace("da ", "").Replace("de ", "")}  ({equipped.Count}/{set.Items.Length} peças)", ItemVisuals.AncientName));
        foreach (var id in set.Items)
            if (ItemCatalog.Templates.TryGetValue(id, out var t))
                lines.Add(($"  {t.Name}", equipped.Contains(id) ? ItemVisuals.AncientName : dim));
        var active = AncientRules.ActiveOptions(set, equipped.Count);
        for (var n = 0; n < set.Options.Length; n++)
            lines.Add(($"  {AncientRules.Describe(set.Options[n])}", n < active ? UiStyle.Gold : dim));
    }

    public List<(string, Color)> TooltipLines(InventoryItemData item)
    {
        var lines = new List<(string, Color)>
        {
            (ItemVisuals.DisplayName(item), AncientRules.IsAncient(item.Options) ? ItemVisuals.AncientName : ItemVisuals.NameColor(item.IsExcellent, item.UpgradeLevel)),
            ($"{Slots.Name(item.ItemSlot)}  ·  {item.Width}×{item.Height}", UiStyle.TextDim),
        };
        if (item.MaxDamage > 0) lines.Add(($"Dano: {item.MinDamage} – {item.MaxDamage}", UiStyle.Text));
        if (item.Defense > 0) lines.Add(($"Defesa: {item.Defense}", UiStyle.Text));
        // Decisão #92: o que as asas e o escudo dão, no nível do item.
        if (WingRules.IsWing(item.TemplateId))
            lines.Add(($"Dano +{WingRules.Damage(item.TemplateId, item.UpgradeLevel) * 100:0}%  ·  absorve {WingRules.Absorb(item.TemplateId, item.UpgradeLevel) * 100:0}% do dano", UiStyle.Text));
        if (ShieldRules.IsShield(item.TemplateId))
            lines.Add(($"Taxa de defesa: {ShieldRules.DefenseRate(item.TemplateId, item.UpgradeLevel)}  (bloqueia {ShieldRules.Block(item.TemplateId, item.UpgradeLevel) * 100:0.#}% dos golpes)", UiStyle.Text));
        if (item.MaxDurability > 0) // decisão #89
        {
            var factor = DurabilityRules.Factor(item.Durability, item.MaxDurability);
            var color = factor >= 1 ? UiStyle.Text : factor >= 0.7 ? new Color(1f, 0.85f, 0.3f) : factor > 0 ? new Color(1f, 0.55f, 0.3f) : new Color(1f, 0.3f, 0.25f);
            lines.Add(($"Durabilidade: {item.Durability}/{item.MaxDurability}" + (factor <= 0 ? " (quebrado)" : factor < 1 ? $" ({factor:P0} dos atributos)" : ""), color));
            var price = DurabilityRules.RepairPrice(item.TemplateId, item.UpgradeLevel, item.IsExcellent, item.Durability, atNpc: true);
            if (price > 0) lines.Add(($"Conserto: {price:N0} Zen no ferreiro (2,5× na mochila)", UiStyle.TextDim));
        }
        // Decisão #90: opções do item — azul (Sorte, Joia da Vida) e verde (Excelentes), como no original.
        var optionBlue = new Color(0.5f, 0.72f, 1f);
        if (ItemOptions.HasLuck(item.Options)) lines.Add(("Sorte (crítico +5%, Joia da Alma +25%)", optionBlue));
        if (ItemOptions.Life(item.Options) > 0 && !WingRules.IsWing(item.TemplateId) && !JewelryRules.IsJewelry(item.TemplateId)) // #107 asas; #114 anel/colar: linhas abaixo
            lines.Add(($"{(ItemOptions.GroupOf(item.TemplateId) == OptionGroup.Weapon ? "Dano" : "Defesa")} adicional +{ItemOptions.LifeBonus(item.Options)}", optionBlue));
        foreach (var extra in ItemOptions.ExtraLines(item.TemplateId, item.Options, item.UpgradeLevel)) // decisão #107: Skill e opções das asas
            lines.Add((extra, extra.StartsWith("Sem ") ? UiStyle.TextDim : optionBlue));
        foreach (var name in ItemOptions.ExcellentNames(item.TemplateId, ItemOptions.Effective(item.Options, item.IsExcellent)))
            lines.Add((name, ItemVisuals.ExcellentName));
        AddAncientLines(item, lines);
        if (ShopWindow.ConsumableText(item.TemplateId) is { } effect) lines.Add((effect, UiStyle.Text));
        if (JewelRules.IsJewel(item.TemplateId)) lines.Add((JewelRules.Description(item.TemplateId), UiStyle.Text));
        if (item.Quantity > 1) lines.Add(($"Quantidade: {item.Quantity}", UiStyle.Text));
        if (PetRules.IsPet(item.TemplateId)) // decisão #82: pets do Dark Lord
        {
            var pet = item.PetLevel >= PetRules.MaxLevel ? "nível máximo" : $"XP {item.PetExperience:N0} / {PetRules.ExpNeeded(Math.Max(1, item.PetLevel)):N0}";
            lines.Add(($"Pet nível {item.PetLevel}  ·  {pet}", UiStyle.Text));
            lines.Add(($"Vida: {item.PetLife} / {PetRules.MaxLife}", item.PetLife > 0 ? UiStyle.Text : ItemVisuals.Requirement));
            if (item.TemplateId == PetRules.Raven)
                lines.Add(($"Comando necessário: {PetRules.RavenCommandRequired(item.PetLevel)}", _stats.Command < PetRules.RavenCommandRequired(item.PetLevel) ? ItemVisuals.Requirement : UiStyle.TextDim));
            else
                lines.Add(("Montaria: +25% velocidade, absorve 15% do dano, libera o Terremoto", UiStyle.TextDim));
        }

        var problems = RequirementProblems(item);
        if (item.LevelRequirement > 1)
            lines.Add(($"Nível necessário: {item.LevelRequirement}", _stats.Level < item.LevelRequirement ? ItemVisuals.Requirement : UiStyle.TextDim));
        if (item.RequiredAttribute != 0)
            lines.Add(($"{Slots.AttributeName(item.RequiredAttribute)} necessária: {item.RequiredAttributeAmount}",
                problems.Any(p => p.Contains(Slots.AttributeName(item.RequiredAttribute))) ? ItemVisuals.Requirement : UiStyle.TextDim));
        // Decisão #92: quem usa o item (asas e escudos de mais de uma classe), em vermelho se não é a sua.
        if (item.ItemSlot != Slots.Consumable && ItemCatalog.Templates.TryGetValue(item.TemplateId, out var classTemplate) && ItemClassRules.Who(classTemplate) is { } who)
            lines.Add(($"Classe: {who}", problems.Any(p => p.StartsWith("Só ")) ? ItemVisuals.Requirement : UiStyle.TextDim));
        if (item.IsExcellent) lines.Add(("Item Excelente", ItemVisuals.ExcellentName));
        // Duas armas (Diretor, 2026-12-09): a arma de uma mão que a classe pode pôr na esquerda.
        if (ItemCatalog.Templates.TryGetValue(item.TemplateId, out var handTemplate) && DualWieldRules.CanGoInLeftHand(handTemplate, WearerClass))
            lines.Add(("Pode ir na mão esquerda", UiStyle.TextDim));
        if (ShopOpen && !item.IsEquipped)
            lines.Add(($"Vende por: {ShopCatalog.SellPriceOf(item.TemplateId, item.UpgradeLevel, item.IsExcellent, item.Quantity).ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} Zen", UiStyle.Gold));
        var usable = ConsumableCatalog.Definitions.ContainsKey(item.TemplateId);
        if (ChaosOpen && !item.IsEquipped)
        {
            lines.Add((IsInMachine(item) ? "Na máquina do Caos  ·  Clique: tirar de lá" : "Clique: pegar  ·  Direito: colocar na máquina", UiStyle.GoldDim));
            return lines;
        }
        if (VaultOpen && !item.IsEquipped)
        {
            lines.Add(("Clique: pegar  ·  Direito: guardar no baú", UiStyle.GoldDim));
            return lines;
        }
        lines.Add((item.IsEquipped ? "Clique: pegar  ·  Direito: desequipar"
            : JewelRules.IsJewel(item.TemplateId) ? "Clique: pegar e soltar num equipamento"
            : usable ? "Clique: pegar  ·  Direito: usar"
            : item.ItemSlot == Slots.Consumable ? "Clique: pegar" : "Clique: pegar  ·  Direito: equipar", UiStyle.GoldDim));
        return lines;
    }
}
