using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela de loja de NPC (decisão #68, Era 5a). Lista o que o NPC vende com ícone e preço;
/// clique compra 1, Shift+clique compra 10 (só itens que empilham). Pra vender, pega o item na
/// mochila e solta em cima desta janela (como no MU) — o preço de venda aparece na dica do item.
/// Quem decide é o servidor (ou a simulação offline com as mesmas regras do ShopCatalog).
/// </summary>
public sealed class ShopWindow : GameWindow
{
    private const float RowHeight = 44;
    private readonly Hud _hud;
    private readonly Label _subtitle;
    private readonly VBoxContainer _list;
    private readonly ScrollContainer _scroll;

    public int NpcId { get; private set; }

    public event Action<int, int, int>? BuyRequested;   // npcId, templateId, quantidade
    public event Action? Closed;

    /// <summary>Tem item preso ao mouse? Se tiver, clicar na janela é "vender" em vez de comprar.</summary>
    public Func<bool>? HoldingItem { get; set; }
    public event Action? SellHeldRequested;

    /// <summary>Treinador (decisão #82): npcId e ação (1 criar corvo, 2 criar cavalo, 3 curar).</summary>
    public event Action<int, byte>? TrainerRequested;
    private readonly HBoxContainer _trainer;

    /// <summary>Decisão #89: consertar os equipados neste NPC.</summary>
    public event Action<int>? RepairRequested;
    private readonly Button _repair;

    /// <summary>Sebina e Marlon (decisão #87): npcId e ação (1 aceitar, 2 entregar a missão).</summary>
    public event Action<int, byte>? QuestRequested;
    private readonly HBoxContainer _quest;
    private readonly Label _questText;
    private readonly Label _hint;
    private const string FullHint = "Clique: comprar · Shift+clique: 10 poções\nVender: solte o item da mochila aqui";

    public ShopWindow(Vector2 position, Hud hud) : base("Loja", new Vector2(300, 480), position)
    {
        _hud = hud;
        _subtitle = UiStyle.Label("", 14, UiStyle.Gold, outline: true);
        _subtitle.Position = new Vector2(0, 0);
        Body.AddChild(_subtitle);

        _scroll = new ScrollContainer
        {
            Position = new Vector2(0, 26), Size = new Vector2(276, 360),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, MouseFilter = Control.MouseFilterEnum.Pass,
        };
        Body.AddChild(_scroll);
        _list = new VBoxContainer { CustomMinimumSize = new Vector2(266, 0), MouseFilter = Control.MouseFilterEnum.Pass };
        _list.AddThemeConstantOverride("separation", 4);
        _scroll.AddChild(_list);

        _hint = UiStyle.Label(FullHint, 11, UiStyle.TextDim);
        _hint.Position = new Vector2(0, 394);
        Body.AddChild(_hint);

        // Treinador (decisão #82): criar o corvo e o cavalo a partir do espírito e curar os pets.
        _trainer = new HBoxContainer { Position = new Vector2(0, 392), Visible = false };
        _trainer.AddThemeConstantOverride("separation", 6);
        Body.AddChild(_trainer);
        static string Recipe(MuClassicEvolution.Server.Persistence.PetRules.PetRecipe r) =>
            $"Espírito + {r.Bless} Bênção + {r.Soul} Alma + {r.Chaos} Caos + {r.Zen:N0} Zen  ·  chance {r.Chance:P0}";
        foreach (var (text, action, tip) in new (string, byte, string)[]
                 {
                     ("Criar corvo", 1, Recipe(MuClassicEvolution.Server.Persistence.PetRules.RavenRecipe)),
                     ("Criar cavalo", 2, Recipe(MuClassicEvolution.Server.Persistence.PetRules.HorseRecipe)),
                     ("Curar pets", 3, "Recupera a vida do corvo e do cavalo (Zen pela vida que falta e pelo nível)"),
                 })
        {
            var button = UiStyle.Button(text, 13);
            button.CustomMinimumSize = new Vector2(84, 30);
            button.TooltipText = tip;
            button.Pressed += () => TrainerRequested?.Invoke(NpcId, action);
            _trainer.AddChild(button);
        }

        // Decisão #89: o ferreiro e as lojas de equipamento consertam.
        _repair = UiStyle.Button("Consertar equipados", 13);
        _repair.Position = new Vector2(150, 392);
        _repair.CustomMinimumSize = new Vector2(126, 30);
        _repair.Visible = false;
        _repair.Pressed += () => RepairRequested?.Invoke(NpcId);
        Body.AddChild(_repair);

        // Missões de classe (decisão #87): o que a missão pede e os botões de aceitar/entregar.
        _questText = UiStyle.Label("", 12, UiStyle.Text);
        _questText.Position = new Vector2(0, 300);
        _questText.Size = new Vector2(276, 88);
        _questText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _questText.Visible = false;
        Body.AddChild(_questText);
        _quest = new HBoxContainer { Position = new Vector2(0, 392), Visible = false };
        _quest.AddThemeConstantOverride("separation", 8);
        Body.AddChild(_quest);
        foreach (var (text, action) in new (string, byte)[] { ("Aceitar missão", 1), ("Entregar missão", 2) })
        {
            var button = UiStyle.Button(text, 13);
            button.CustomMinimumSize = new Vector2(130, 30);
            button.Pressed += () => QuestRequested?.Invoke(NpcId, action);
            _quest.AddChild(button);
        }

        Root.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && HoldingItem?.Invoke() == true)
            {
                SellHeldRequested?.Invoke();
                Root.AcceptEvent();
            }
        };
    }

    /// <summary>A janela inteira (pra saber se o item preso ao mouse foi solto nela = vender).</summary>
    public bool ContainsScreenPoint(Vector2 point) => Visible && Root.GetGlobalRect().HasPoint(point);

    public void Open(int npcId, string title, List<(InventoryItemData Item, long Price)> stock)
    {
        NpcId = npcId;
        _subtitle.Text = title;
        var trainer = npcId == MuClassicEvolution.Server.Persistence.PetRules.TrainerNpcId;
        var quest = npcId is MuClassicEvolution.Server.Persistence.QuestRules.SebinaNpcId or MuClassicEvolution.Server.Persistence.QuestRules.MarlonNpcId;
        (_trainer.Visible, _hint.Visible, _quest.Visible, _questText.Visible) = (trainer, !trainer && !quest, quest, quest);
        _scroll.Size = new Vector2(276, quest ? 266 : 360);
        _repair.Visible = MuClassicEvolution.Server.Persistence.DurabilityRules.RepairNpcs.Contains(npcId);
        _hint.Text = _repair.Visible ? "Clique: comprar\nSolte o item aqui: vender" : FullHint; // decisão #89: cabe ao lado do botão
        foreach (var child in _list.GetChildren()) child.QueueFree();
        foreach (var (item, price) in stock) _list.AddChild(Row(item, price));
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    /// <summary>Texto da missão (decisão #87) — o jogo atualiza com a ficha de agora.</summary>
    public void SetQuestText(string text)
    {
        if (_questText.Text != text) _questText.Text = text;
    }

    public bool IsQuestNpc => NpcId is MuClassicEvolution.Server.Persistence.QuestRules.SebinaNpcId or MuClassicEvolution.Server.Persistence.QuestRules.MarlonNpcId;

    public void Close()
    {
        if (Visible) Toggle();
    }

    protected override void OnClosed()
    {
        _hud.HideTooltip();
        NpcId = 0;
        Closed?.Invoke();
    }

    private Control Row(InventoryItemData item, long price)
    {
        var row = new Panel { CustomMinimumSize = new Vector2(266, RowHeight), MouseFilter = Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        var normal = UiStyle.Slot();
        var hover = UiStyle.Slot(highlighted: true);
        row.AddThemeStyleboxOverride("panel", normal);

        var icon = new TextureRect
        {
            Texture = ItemVisuals.Icon(item.ItemSlot, item.TemplateId), MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = new Vector2(4, 4), Size = new Vector2(36, 36),
        };
        row.AddChild(icon);
        var name = UiStyle.Label(item.Name, 13, ItemVisuals.NameColor(item.IsExcellent, item.UpgradeLevel));
        name.Position = new Vector2(48, 4);
        row.AddChild(name);
        var cost = UiStyle.Label($"{price.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} Zen", 12, UiStyle.Gold);
        cost.Position = new Vector2(48, 22);
        row.AddChild(cost);
        if (item.LevelRequirement > 1)
        {
            var req = UiStyle.Label($"nível {item.LevelRequirement}", 11, UiStyle.TextDim);
            req.Position = new Vector2(200, 22);
            row.AddChild(req);
        }

        var stackable = MuClassicEvolution.Server.Persistence.ConsumableCatalog.IsStackable(item.TemplateId);
        row.MouseEntered += () => row.AddThemeStyleboxOverride("panel", hover);
        row.MouseExited += () =>
        {
            row.AddThemeStyleboxOverride("panel", normal);
            _hud.HideTooltip();
        };
        row.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
            {
                if (HoldingItem?.Invoke() == true) SellHeldRequested?.Invoke();
                else BuyRequested?.Invoke(NpcId, item.TemplateId, (click.ShiftPressed && stackable ? 10 : 1) * MuClassicEvolution.Server.Persistence.ConsumableCatalog.BuyBundle(item.TemplateId));
                row.AcceptEvent();
            }
            else if (e is InputEventMouseMotion motion)
            {
                var lines = new List<(string, Color)>
                {
                    (item.Name, ItemVisuals.NameColor(item.IsExcellent, item.UpgradeLevel)),
                    ($"{Slots.Name(item.ItemSlot)}  ·  {item.Width}×{item.Height}", UiStyle.TextDim),
                };
                if (item.MaxDamage > 0) lines.Add(($"Dano: {item.MinDamage} – {item.MaxDamage}", UiStyle.Text));
                if (item.Defense > 0) lines.Add(($"Defesa: {item.Defense}", UiStyle.Text));
                if (ConsumableText(item.TemplateId) is { } effect) lines.Add((effect, UiStyle.Text));
                if (item.LevelRequirement > 1) lines.Add(($"Nível necessário: {item.LevelRequirement}", UiStyle.TextDim));
                lines.Add(($"Preço: {price.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))} Zen", UiStyle.Gold));
                lines.Add((stackable ? "Clique: 1  ·  Shift+clique: 10" : "Clique: comprar", UiStyle.GoldDim));
                _hud.ShowTooltip(lines, motion.GlobalPosition);
            }
        };
        return row;
    }

    /// <summary>Texto do efeito do consumível (mesmos valores do ConsumableCatalog do servidor).</summary>
    public static string? ConsumableText(int templateId)
    {
        if (!MuClassicEvolution.Server.Persistence.ConsumableCatalog.Definitions.TryGetValue(templateId, out var c)) return null;
        return c.Effect switch
        {
            MuClassicEvolution.Server.Persistence.ConsumableEffect.HealHpPercent => $"Recupera {c.Amount * 100:0}% da Vida",
            MuClassicEvolution.Server.Persistence.ConsumableEffect.HealMpPercent => $"Recupera {c.Amount * 100:0}% da Mana",
            MuClassicEvolution.Server.Persistence.ConsumableEffect.ReturnToTown => "Leva de volta à cidade",
            _ => null,
        };
    }
}
