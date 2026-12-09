using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// HUD do jogo (decisão #62, Era 1): esfera de HP à esquerda, de MP à direita, barras de AG e SD,
/// barra de atalhos 1–0 (a tecla escolhe a habilidade ativa; o botão direito no mundo a usa), botões das janelas, barra de XP, barra do alvo no topo e caixa de
/// mensagens. Tudo que é clicável aqui usa MouseFilter.Stop, então clicar no HUD não faz o
/// personagem andar (o clique no chão vem por _UnhandledInput no Game).
/// </summary>
public sealed class Hud
{
    public const int HotbarSlots = 10;
    private const int MaxMessages = 7;
    private const double MessageSeconds = 10;

    private readonly CanvasLayer _layer;
    private readonly Control _windows;
    private readonly Label _header;
    private readonly OrbGauge _hpOrb;
    private readonly OrbGauge _mpOrb;
    private readonly ProgressBar _agBar;
    private readonly ProgressBar _sdBar;
    private readonly ProgressBar _xpBar;
    private readonly Button _helmetButton;
    private readonly FpsLabel _fps;
    private readonly VBoxContainer _log;
    private readonly List<(Label Label, double Age)> _messages = new();
    private readonly Panel _targetPanel;
    private readonly Label _targetName;
    private readonly ProgressBar _targetBar;

    private readonly List<(Panel Cell, TextureRect Icon, Label Abbr, ColorRect Shade, Label Timer)> _hotbar = new();
    private readonly Label _buffs;

    /// <summary>Clique num atalho da barra (0 = tecla 1 … 9 = tecla 0): escolhe a habilidade ativa (Diretor, 2026-12-09).</summary>
    public event Action<int>? HotbarPressed;
    /// <summary>Decisão #113: botão direito num atalho — escolher a habilidade dele.</summary>
    public event Action<int>? HotbarRightClicked;

    private readonly Color?[] _hotbarFrames = new Color?[HotbarSlots];
    private int _hotbarSelected = -1;

    /// <summary>Coloca uma habilidade num atalho (decisão #66): ícone (ou sigla, se não houver), cor da moldura e dica.</summary>
    public void SetHotbarSlot(int index, Texture2D? icon, string abbreviation, Color frame, string tooltip)
    {
        var (cell, iconRect, abbr, _, _) = _hotbar[index];
        iconRect.Texture = icon;
        abbr.Text = icon is null ? abbreviation : "";
        _hotbarFrames[index] = frame;
        ApplyHotbarStyle(index);
        cell.TooltipText = tooltip;
    }

    /// <summary>
    /// Diretor, 2026-12-09: a habilidade ativa (a que o botão direito solta, como no MU) fica com a moldura dourada
    /// clara e grossa; -1 = nenhuma.
    /// </summary>
    public void SetHotbarSelected(int index)
    {
        if (index == _hotbarSelected) return;
        var old = _hotbarSelected;
        _hotbarSelected = index;
        if (old >= 0 && old < HotbarSlots) ApplyHotbarStyle(old);
        if (index >= 0 && index < HotbarSlots) ApplyHotbarStyle(index);
    }

    public int HotbarSelected => _hotbarSelected;

    private void ApplyHotbarStyle(int index)
    {
        var style = UiStyle.Slot(highlighted: true);
        if (_hotbarFrames[index] is { } frame) style.BorderColor = frame;
        else if (index != _hotbarSelected) style = UiStyle.Slot();
        if (index == _hotbarSelected)
        {
            style.BorderColor = UiStyle.Gold.Lightened(0.45f);
            style.BorderWidthLeft = style.BorderWidthTop = style.BorderWidthRight = style.BorderWidthBottom = 3;
        }
        _hotbar[index].Cell.AddThemeStyleboxOverride("panel", style);
    }

    /// <summary>Estado do atalho: bloqueado (nível/atributo), sem MP/AG, ou recarregando (fração que falta e segundos).</summary>
    public void SetHotbarState(int index, bool locked, bool lacksResources, double cooldownFraction, double secondsLeft)
    {
        var (cell, icon, abbr, shade, timer) = _hotbar[index];
        var dim = locked ? new Color(0.35f, 0.35f, 0.35f) : lacksResources ? new Color(0.55f, 0.55f, 0.9f) : Colors.White;
        icon.Modulate = dim;
        abbr.Modulate = dim;
        var height = (float)(cell.Size.Y * Math.Clamp(cooldownFraction, 0, 1));
        shade.Size = new Vector2(cell.Size.X, height);
        shade.Position = new Vector2(0, cell.Size.Y - height);
        timer.Text = secondsLeft > 0.05 ? (secondsLeft >= 10 ? $"{secondsLeft:0}" : $"{secondsLeft:0.0}") : "";
    }

    public string HotbarTooltip(int index) => _hotbar[index].Cell.TooltipText;

    // Atalhos de poção (decisão #68): Q = vida (ao lado da esfera de HP), W = mana (ao lado da de MP).
    private readonly List<(Panel Cell, TextureRect Icon, Label Count)> _potions = new();

    /// <summary>Clique num atalho de poção (0 = Q/vida, 1 = W/mana).</summary>
    public event Action<int>? PotionPressed;

    /// <summary>Mostra a poção do atalho e quantas sobram na mochila (0 = apagado).</summary>
    public void SetPotionSlot(int index, Texture2D? icon, int count, string tooltip)
    {
        var (cell, iconRect, label) = _potions[index];
        iconRect.Texture = icon;
        iconRect.Modulate = count > 0 ? Colors.White : new Color(0.35f, 0.35f, 0.35f, 0.7f);
        label.Text = count > 0 ? count.ToString(CultureInfo.InvariantCulture) : "";
        cell.TooltipText = tooltip;
    }

    public string PotionCountText(int index) => _potions[index].Count.Text;

    /// <summary>Buffs ativos (ex.: "Grito de Guerra 12s").</summary>
    public void SetBuffs(string text) => _buffs.Text = text;

    public event Action? CharacterPressed;
    public event Action? InventoryPressed;
    public event Action? HelmetPressed;
    public event Action? OptionsPressed;

    public CanvasLayer Layer => _layer;
    public string HpText => _hpOrb.ValueText;
    public string MpText => _mpOrb.ValueText;
    public bool TargetVisible => _targetPanel.Visible;

    public Hud(Node parent)
    {
        _layer = new CanvasLayer { Layer = 1, Name = "Hud" };
        parent.AddChild(_layer);

        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(root);

        _header = UiStyle.Label("", 18, UiStyle.Gold, outline: true);
        _header.Position = new Vector2(16, 10);
        root.AddChild(_header);

        // --- barra de baixo ---------------------------------------------------------------
        const float width = 1000, height = 130, orb = 120;
        var bottom = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Name = "BottomBar" };
        bottom.AnchorLeft = bottom.AnchorRight = 0.5f;
        bottom.AnchorTop = bottom.AnchorBottom = 1f;
        bottom.OffsetLeft = -width / 2; bottom.OffsetRight = width / 2;
        bottom.OffsetTop = -height - 6; bottom.OffsetBottom = -6;
        root.AddChild(bottom);

        var frame = new Panel { Position = new Vector2(90, 42), Size = new Vector2(width - 180, 86), MouseFilter = Control.MouseFilterEnum.Stop };
        frame.AddThemeStyleboxOverride("panel", UiStyle.Panel(radius: 6));
        bottom.AddChild(frame);

        _hpOrb = new OrbGauge("HP", UiStyle.Hp, orb);
        _hpOrb.Root.Position = new Vector2(0, 6);
        bottom.AddChild(_hpOrb.Root);
        _mpOrb = new OrbGauge("MP", UiStyle.Mp, orb);
        _mpOrb.Root.Position = new Vector2(width - orb, 6);
        bottom.AddChild(_mpOrb.Root);

        const float left = 42, inner = 736; // área entre as esferas, em coordenadas do frame
        _agBar = UiStyle.Bar(UiStyle.Ag, 10);
        _agBar.Position = new Vector2(left, 7); _agBar.Size = new Vector2(inner / 2 - 4, 13);
        _agBar.TooltipText = "AG — gasto pelas habilidades";
        frame.AddChild(_agBar);
        _sdBar = UiStyle.Bar(UiStyle.Sd, 10);
        _sdBar.Position = new Vector2(left + inner / 2 + 4, 7); _sdBar.Size = new Vector2(inner / 2 - 4, 13);
        frame.AddChild(_sdBar);
        UiStyle.SetBar(_sdBar, 0, 1, "SD"); // decisão #105: SD em todo PvP

        const float slot = 40, gap = 4;
        for (var i = 0; i < HotbarSlots; i++)
        {
            var cell = new Panel { Position = new Vector2(left + i * (slot + gap), 25), Size = new Vector2(slot, slot), MouseFilter = Control.MouseFilterEnum.Stop, Name = $"Hotbar{i}" };
            cell.AddThemeStyleboxOverride("panel", UiStyle.Slot());
            cell.TooltipText = $"Atalho {(i + 1) % 10} — vazio";
            var icon = new TextureRect
            {
                Position = new Vector2(2, 2), Size = new Vector2(slot - 4, slot - 4), MouseFilter = Control.MouseFilterEnum.Ignore,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            };
            cell.AddChild(icon);
            var abbr = UiStyle.Label("", 13, UiStyle.Text, outline: true);
            abbr.Size = new Vector2(slot, slot);
            abbr.HorizontalAlignment = HorizontalAlignment.Center;
            abbr.VerticalAlignment = VerticalAlignment.Center;
            cell.AddChild(abbr);
            var shade = new ColorRect { Color = new Color(0, 0, 0, 0.65f), MouseFilter = Control.MouseFilterEnum.Ignore, Size = new Vector2(slot, 0) };
            cell.AddChild(shade);
            var timer = UiStyle.Label("", 13, UiStyle.Text, outline: true);
            timer.Size = new Vector2(slot, slot);
            timer.HorizontalAlignment = HorizontalAlignment.Center;
            timer.VerticalAlignment = VerticalAlignment.Center;
            cell.AddChild(timer);
            var key = UiStyle.Label(((i + 1) % 10).ToString(CultureInfo.InvariantCulture), 10, UiStyle.TextDim, outline: true);
            key.Position = new Vector2(3, 0);
            cell.AddChild(key);
            var index = i;
            cell.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    HotbarPressed?.Invoke(index);
                    cell.AcceptEvent();
                }
                else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
                {
                    HotbarRightClicked?.Invoke(index);
                    cell.AcceptEvent();
                }
            };
            frame.AddChild(cell);
            _hotbar.Add((cell, icon, abbr, shade, timer));
        }

        foreach (var (index, keyName, x) in new[] { (0, "Q", orb + 4f), (1, "W", width - orb - 4f - 38f) })
        {
            var cell = new Panel { Position = new Vector2(x, 2), Size = new Vector2(38, 38), MouseFilter = Control.MouseFilterEnum.Stop, Name = $"Potion{keyName}" };
            cell.AddThemeStyleboxOverride("panel", UiStyle.Slot(highlighted: true));
            var icon = new TextureRect
            {
                Position = new Vector2(2, 2), Size = new Vector2(34, 34), MouseFilter = Control.MouseFilterEnum.Ignore,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            };
            cell.AddChild(icon);
            var key = UiStyle.Label(keyName, 10, UiStyle.TextDim, outline: true);
            key.Position = new Vector2(3, 0);
            cell.AddChild(key);
            var count = UiStyle.Label("", 11, UiStyle.Text, outline: true);
            count.HorizontalAlignment = HorizontalAlignment.Right;
            count.Size = new Vector2(35, 14);
            count.Position = new Vector2(0, 23);
            cell.AddChild(count);
            var potionIndex = index;
            cell.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    PotionPressed?.Invoke(potionIndex);
                    cell.AcceptEvent();
                }
            };
            bottom.AddChild(cell);
            _potions.Add((cell, icon, count));
        }

        _buffs = UiStyle.Label("", 13, UiStyle.Gold, outline: true);
        _buffs.Position = new Vector2(16, 36);
        root.AddChild(_buffs);

        var buttonsLeft = left + HotbarSlots * (slot + gap) + 6;
        var buttonWidth = (left + inner - buttonsLeft - 2 * 6) / 3;
        var character = WindowButton(frame, "Personagem", "Janela do personagem (C)", new Vector2(buttonsLeft, 25), buttonWidth);
        character.Pressed += () => CharacterPressed?.Invoke();
        var inventory = WindowButton(frame, "Inventário", "Inventário (V ou I)", new Vector2(buttonsLeft + buttonWidth + 6, 25), buttonWidth);
        inventory.Pressed += () => InventoryPressed?.Invoke();
        _helmetButton = WindowButton(frame, "Capacete", "Tirar/colocar o capacete (H)", new Vector2(buttonsLeft + 2 * (buttonWidth + 6), 25), buttonWidth);
        _helmetButton.Pressed += () => HelmetPressed?.Invoke();

        _xpBar = UiStyle.Bar(UiStyle.Xp, 10);
        _xpBar.Position = new Vector2(left, 69); _xpBar.Size = new Vector2(inner, 12);
        frame.AddChild(_xpBar);

        // --- opções (canto de baixo, à direita): qualidade dos gráficos, tela e quadros por segundo ---
        var options = UiStyle.Button("Opções", 13);
        options.Name = "OptionsButton";
        options.TooltipText = "Opções de gráfico (O)";
        options.AnchorLeft = options.AnchorRight = options.AnchorTop = options.AnchorBottom = 1f;
        options.OffsetLeft = -106; options.OffsetRight = -14; options.OffsetTop = -42; options.OffsetBottom = -10;
        options.Pressed += () => OptionsPressed?.Invoke();
        root.AddChild(options);
        _fps = new FpsLabel { Visible = false };
        _fps.AnchorLeft = _fps.AnchorRight = _fps.AnchorTop = _fps.AnchorBottom = 1f;
        _fps.OffsetLeft = -214; _fps.OffsetRight = -14; _fps.OffsetTop = -66; _fps.OffsetBottom = -46;
        root.AddChild(_fps);

        // --- mensagens (acima da barra, à esquerda) ---------------------------------------
        _log = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End, Name = "MessageLog" };
        _log.AnchorTop = _log.AnchorBottom = 1f;
        _log.OffsetLeft = 16; _log.OffsetRight = 620;
        _log.OffsetTop = -height - 6 - 170; _log.OffsetBottom = -height - 6 - 8;
        _log.AddThemeConstantOverride("separation", 1);
        root.AddChild(_log);

        // --- chat (decisão #73): Enter abre, Enter manda, Esc cancela -----------------------
        _chatInput = new LineEdit
        {
            Visible = false, Name = "ChatInput", MaxLength = 90,
            PlaceholderText = "Mensagem  ·  /w Nome texto = sussurro  ·  @texto = guilda",
        };
        _chatInput.AnchorTop = _chatInput.AnchorBottom = 1f;
        _chatInput.OffsetLeft = 16; _chatInput.OffsetRight = 520;
        _chatInput.OffsetTop = -height - 6 - 36; _chatInput.OffsetBottom = -height - 6 - 6;
        _chatInput.AddThemeFontSizeOverride("font_size", 14);
        _chatInput.AddThemeStyleboxOverride("normal", UiStyle.Fill(new Color(0.05f, 0.045f, 0.04f, 0.88f)));
        _chatInput.TextSubmitted += text =>
        {
            CloseChat();
            if (text.Trim().Length > 0) ChatSubmitted?.Invoke(text);
        };
        _chatInput.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape })
            {
                CloseChat();
                _chatInput.AcceptEvent();
            }
        };
        root.AddChild(_chatInput);
        _logBottom = (_log.OffsetTop, _log.OffsetBottom);

        // --- alvo (topo, centro) ---------------------------------------------------------
        _targetPanel = new Panel { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Target" };
        _targetPanel.AnchorLeft = _targetPanel.AnchorRight = 0.5f;
        _targetPanel.OffsetLeft = -170; _targetPanel.OffsetRight = 170;
        _targetPanel.OffsetTop = 10; _targetPanel.OffsetBottom = 58;
        _targetPanel.AddThemeStyleboxOverride("panel", UiStyle.Panel());
        root.AddChild(_targetPanel);
        _targetName = UiStyle.Label("", 15, UiStyle.Text, outline: true);
        _targetName.Position = new Vector2(0, 3); _targetName.Size = new Vector2(340, 20);
        _targetName.HorizontalAlignment = HorizontalAlignment.Center;
        _targetPanel.AddChild(_targetName);
        _targetBar = UiStyle.Bar(UiStyle.Hp, 11);
        _targetBar.Position = new Vector2(12, 26); _targetBar.Size = new Vector2(316, 14);
        _targetPanel.AddChild(_targetBar);

        // Aviso grande no meio da tela (morte, decisão #64).
        _banner = UiStyle.Label("", 40, UiStyle.Hp, outline: true);
        _banner.Name = "Banner";
        _banner.AddThemeConstantOverride("outline_size", 10);
        _banner.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _banner.AnchorLeft = 0; _banner.AnchorRight = 1;
        _banner.OffsetTop = 150; _banner.OffsetBottom = 260;
        _banner.HorizontalAlignment = HorizontalAlignment.Center;
        _banner.Visible = false;
        root.AddChild(_banner);

        // Janelas ficam por cima do resto do HUD.
        _windows = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Windows" };
        _windows.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_windows);

        // Camada mais alta: item preso ao mouse e dica do item (decisão #63).
        Overlay = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Overlay" };
        Overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(Overlay);

        _tooltip = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Name = "Tooltip" };
        var tooltipStyle = UiStyle.Panel(border: 1);
        tooltipStyle.ContentMarginLeft = tooltipStyle.ContentMarginRight = 10;
        tooltipStyle.ContentMarginTop = tooltipStyle.ContentMarginBottom = 6;
        _tooltip.AddThemeStyleboxOverride("panel", tooltipStyle);
        _tooltipLines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _tooltipLines.AddThemeConstantOverride("separation", 1);
        _tooltip.AddChild(_tooltipLines);
        Overlay.AddChild(_tooltip);
    }

    private readonly Label _banner;
    private Label? _notice;
    private Tween? _noticeTween;

    /// <summary>Decisão #111: anúncio pra todos (eventos, cerco) — dourado, no alto da tela, some em 8 s.</summary>
    public void ShowNotice(string text)
    {
        if (_notice is null)
        {
            _notice = UiStyle.Label("", 20, UiStyle.Gold, outline: true);
            _notice.Name = "Notice";
            _notice.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
            _notice.AnchorLeft = 0; _notice.AnchorRight = 1;
            _notice.OffsetTop = 70; _notice.OffsetBottom = 130;
            _notice.HorizontalAlignment = HorizontalAlignment.Center;
            _notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _notice.MouseFilter = Control.MouseFilterEnum.Ignore;
            _banner.GetParent().AddChild(_notice);
        }
        _noticeTween?.Kill();
        _notice.Text = text;
        _notice.Modulate = Colors.White;
        _notice.Visible = true;
        _noticeTween = _notice.CreateTween();
        _noticeTween.TweenInterval(6.0);
        _noticeTween.TweenProperty(_notice, "modulate:a", 0f, 2.0);
    }

    public void ShowBanner(string text)
    {
        _banner.Text = text;
        _banner.Visible = true;
    }

    public void HideBanner() => _banner.Visible = false;

    public bool BannerVisible => _banner.Visible;

    private readonly PanelContainer _tooltip;
    private readonly VBoxContainer _tooltipLines;

    /// <summary>Camada acima das janelas (item preso ao mouse).</summary>
    public Control Overlay { get; }

    public bool TooltipVisible => _tooltip.Visible;

    public string TooltipText
    {
        get
        {
            var lines = new List<string>();
            foreach (var child in _tooltipLines.GetChildren())
                if (child is Label l) lines.Add(l.Text);
            return string.Join(" / ", lines);
        }
    }

    /// <summary>Mostra a dica perto do mouse (sem sair da tela).</summary>
    public void ShowTooltip(IEnumerable<(string Text, Color Color)> lines, Vector2 mouse)
    {
        foreach (var child in _tooltipLines.GetChildren())
        {
            _tooltipLines.RemoveChild(child);
            child.QueueFree();
        }
        var first = true;
        foreach (var (text, color) in lines)
        {
            _tooltipLines.AddChild(UiStyle.Label(text, first ? 15 : 13, color, outline: first));
            first = false;
        }
        _tooltip.Visible = true;
        _tooltip.ResetSize();
        var screen = _tooltip.GetViewportRect().Size;
        var size = _tooltip.GetCombinedMinimumSize();
        var position = mouse + new Vector2(18, 18);
        if (position.X + size.X > screen.X) position.X = mouse.X - size.X - 12;
        if (position.Y + size.Y > screen.Y) position.Y = screen.Y - size.Y - 4;
        _tooltip.Position = position;
    }

    public void HideTooltip() => _tooltip.Visible = false;

    public void AddWindow(GameWindow window) => _windows.AddChild(window.Root);

    public void SetHeader(string text) => _header.Text = text;

    /// <summary>Liga ou desliga o contador de quadros por segundo (opção da janela de Opções).</summary>
    public void SetFpsVisible(bool visible) => _fps.Visible = visible;

    public void UpdateStats(PlayerStats s)
    {
        _hpOrb.SetValue(s.CurrentHp, s.MaxHp);
        _mpOrb.SetValue(s.CurrentMp, s.MaxMp);
        UiStyle.SetBar(_agBar, s.CurrentAg, s.MaxAg, $"AG {s.CurrentAg}/{s.MaxAg}");
        if (s.MaxSd > 0) UiStyle.SetBar(_sdBar, s.CurrentSd, s.MaxSd, $"SD {s.CurrentSd}/{s.MaxSd}");

        var percent = s.ExperienceToNext > 0 ? 100.0 * s.Experience / s.ExperienceToNext : 100;
        var pt = CultureInfo.GetCultureInfo("pt-BR");
        UiStyle.SetBar(_xpBar, s.ExperienceToNext > 0 ? s.Experience : 1, Math.Max(1, s.ExperienceToNext),
            s.ExperienceToNext > 0
                ? $"Nível {s.Level}   XP {s.Experience.ToString("N0", pt)} / {s.ExperienceToNext.ToString("N0", pt)}   ({percent.ToString("0.0", pt)}%)"
                : $"Nível {s.Level} (máximo)");
    }

    /// <summary>Botão do elmo: desde a Era 2 só esconde/mostra o elmo equipado (visual); tirar de verdade é pelo inventário.</summary>
    public void SetHelmet(bool available, bool shown)
    {
        _helmetButton.Disabled = !available;
        _helmetButton.Text = shown ? "Ocultar elmo" : "Mostrar elmo";
        _helmetButton.TooltipText = available
            ? "Esconde ou mostra o elmo no personagem (H) — só visual"
            : "Nenhum elmo equipado";
    }

    /// <summary>Mensagem do sistema na caixa de mensagens (some sozinha depois de alguns segundos).</summary>
    public void Log(string text, Color? color = null)
    {
        var label = UiStyle.Label(text, 14, color ?? UiStyle.Text, outline: true);
        _log.AddChild(label);
        _messages.Add((label, 0));
        while (_messages.Count > MaxMessages)
        {
            _messages[0].Label.QueueFree();
            _messages.RemoveAt(0);
        }
    }

    public string LastMessage => _messages.Count == 0 ? "" : _messages[^1].Label.Text;

    public void SetTarget(string name, int level, int hp, int maxHp)
    {
        _targetPanel.Visible = true;
        _targetName.Text = $"{name}  (nível {level})";
        UiStyle.SetBar(_targetBar, hp, maxHp, $"{hp}/{maxHp}");
    }

    public void ClearTarget() => _targetPanel.Visible = false;

    // --- chat (decisão #73) -------------------------------------------------------------------

    private LineEdit _chatInput = null!;
    private (float Top, float Bottom) _logBottom;

    /// <summary>O jogador apertou Enter numa mensagem (texto como digitado).</summary>
    public event Action<string>? ChatSubmitted;

    public bool ChatOpen => _chatInput.Visible;

    /// <summary>Enter no jogo: mostra a caixa de texto (o log sobe pra dar lugar) e põe o foco nela.</summary>
    public void OpenChat(string prefill = "")
    {
        _chatInput.Visible = true;
        _log.OffsetTop = _logBottom.Top - 34;
        _log.OffsetBottom = _logBottom.Bottom - 34;
        _chatInput.Text = prefill;
        _chatInput.GrabFocus();
        _chatInput.CaretColumn = prefill.Length;
    }

    public void CloseChat()
    {
        _chatInput.ReleaseFocus();
        _chatInput.Visible = false;
        (_log.OffsetTop, _log.OffsetBottom) = _logBottom;
    }

    public void Tick(double delta)
    {
        _hpOrb.Tick(delta);
        _mpOrb.Tick(delta);
        for (var i = _messages.Count - 1; i >= 0; i--)
        {
            var (label, age) = _messages[i];
            age += delta;
            _messages[i] = (label, age);
            if (age > MessageSeconds - 1)
                label.Modulate = new Color(1, 1, 1, (float)Math.Max(0, MessageSeconds - age));
            if (age < MessageSeconds) continue;
            label.QueueFree();
            _messages.RemoveAt(i);
        }
    }

    private static Button WindowButton(Control parent, string text, string tooltip, Vector2 position, float width)
    {
        var button = UiStyle.Button(text, 13);
        button.Position = position;
        button.Size = new Vector2(width, 40);
        button.TooltipText = tooltip;
        parent.AddChild(button);
        return button;
    }
}
