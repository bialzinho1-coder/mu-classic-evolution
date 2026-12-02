using System;
using System.Collections.Generic;
using Godot;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Emblema da guilda (decisão #97) em textura 8×8, sem suavizar (pixel a pixel, como no original).</summary>
public static class GuildEmblem
{
    private static readonly Dictionary<string, ImageTexture> Cache = new();

    public static Color ColorOf(int index)
    {
        var (r, g, b) = GuildEmblemRules.Palette[Math.Clamp(index, 0, 15)];
        return new Color(r / 255f, g / 255f, b / 255f, index == 0 ? 0f : 1f);
    }

    public static ImageTexture? Texture(string emblem)
    {
        if (emblem.Length != GuildEmblemRules.Pixels) return null;
        if (Cache.TryGetValue(emblem, out var cached)) return cached;
        var image = Image.CreateEmpty(GuildEmblemRules.Size, GuildEmblemRules.Size, false, Image.Format.Rgba8);
        for (var y = 0; y < GuildEmblemRules.Size; y++)
        for (var x = 0; x < GuildEmblemRules.Size; x++)
            image.SetPixel(x, y, ColorOf(GuildEmblemRules.ColorAt(emblem, x, y)));
        return Cache[emblem] = ImageTexture.CreateFromImage(image);
    }

    public static TextureRect View(string emblem, float size) => new()
    {
        Texture = Texture(emblem), Size = new Vector2(size, size), CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest, MouseFilter = Control.MouseFilterEnum.Ignore,
    };
}

/// <summary>Fundar a guilda no Mestre da Guilda (decisão #97): nome e o emblema desenhado pixel a pixel (8×8, 16 cores).</summary>
public sealed class GuildCreateWindow : GameWindow
{
    private const float Px = 24;
    private readonly LineEdit _name;
    private readonly ColorRect[,] _cells = new ColorRect[GuildEmblemRules.Size, GuildEmblemRules.Size];
    private readonly Panel _selectedMark;
    private string _emblem = GuildEmblemRules.Empty;
    private int _color = 5;

    public event Action<string, string>? CreateRequested;

    public GuildCreateWindow(Vector2 position) : base("Fundar guilda", new Vector2(8 * Px + 24, 470), position)
    {
        var info = UiStyle.Label("Nível 100 · 1.000.000 Zen\nNome: até 8 letras/números", 12, UiStyle.TextDim);
        Body.AddChild(info);
        _name = new LineEdit { Position = new Vector2(0, 40), Size = new Vector2(8 * Px, 28), PlaceholderText = "Nome da guilda", MaxLength = 8, Name = "GuildNameField" };
        Body.AddChild(_name);

        var canvas = new Panel { Position = new Vector2(0, 76), Size = new Vector2(8 * Px, 8 * Px), Name = "EmblemCanvas", MouseFilter = Control.MouseFilterEnum.Stop };
        canvas.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        canvas.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true } b) Paint(b.Position, b.ButtonIndex == MouseButton.Right ? 0 : _color);
            else if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } m) Paint(m.Position, _color);
        };
        Body.AddChild(canvas);
        for (var y = 0; y < GuildEmblemRules.Size; y++)
        for (var x = 0; x < GuildEmblemRules.Size; x++)
        {
            var checker = (x + y) % 2 == 0 ? new Color(0.12f, 0.11f, 0.09f) : new Color(0.16f, 0.15f, 0.12f);
            canvas.AddChild(new ColorRect { Position = new Vector2(x * Px, y * Px), Size = new Vector2(Px, Px), Color = checker, MouseFilter = Control.MouseFilterEnum.Ignore });
            _cells[x, y] = new ColorRect { Position = new Vector2(x * Px, y * Px), Size = new Vector2(Px, Px), Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };
            canvas.AddChild(_cells[x, y]);
        }

        var paletteTop = 76 + 8 * Px + 8;
        for (var i = 0; i < 16; i++)
        {
            var index = i;
            var swatch = new Button { Position = new Vector2(i % 8 * Px, paletteTop + i / 8 * Px), Size = new Vector2(Px - 2, Px - 2), Name = $"EmblemColor{i}", TooltipText = i == 0 ? "Apagar" : "" };
            swatch.AddThemeStyleboxOverride("normal", UiStyle.Fill(i == 0 ? new Color(0.2f, 0.2f, 0.2f) : GuildEmblem.ColorOf(i)));
            swatch.AddThemeStyleboxOverride("hover", UiStyle.Fill(i == 0 ? new Color(0.3f, 0.3f, 0.3f) : GuildEmblem.ColorOf(i).Lightened(0.2f)));
            swatch.Pressed += () => Select(index);
            Body.AddChild(swatch);
        }
        _selectedMark = new Panel { Size = new Vector2(Px, Px), MouseFilter = Control.MouseFilterEnum.Ignore };
        _selectedMark.AddThemeStyleboxOverride("panel", new StyleBoxFlat { DrawCenter = false, BorderColor = UiStyle.Gold, BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2 });
        Body.AddChild(_selectedMark);
        Select(5);

        var hint = UiStyle.Label("Clique pinta · direito apaga", 11, UiStyle.TextDim);
        hint.Position = new Vector2(0, paletteTop + 2 * Px + 2);
        Body.AddChild(hint);
        var create = UiStyle.Button("Fundar guilda", 14);
        create.Name = "GuildCreateButton";
        create.Position = new Vector2(0, paletteTop + 2 * Px + 24);
        create.Size = new Vector2(8 * Px, 32);
        create.Pressed += () => CreateRequested?.Invoke(_name.Text.Trim(), _emblem);
        Body.AddChild(create);
    }

    public void Open()
    {
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Close()
    {
        if (Visible) Toggle();
    }

    private void Select(int index)
    {
        _color = index;
        _selectedMark.Position = new Vector2(index % 8 * Px - 1, 76 + 8 * Px + 8 + index / 8 * Px - 1);
    }

    /// <summary>Pinta um pixel (usado também pelos testes automáticos).</summary>
    public void PaintPixel(int x, int y, int color)
    {
        _emblem = GuildEmblemRules.WithColor(_emblem, x, y, color);
        _cells[x, y].Color = GuildEmblem.ColorOf(color);
    }

    private void Paint(Vector2 local, int color)
    {
        var (x, y) = ((int)(local.X / Px), (int)(local.Y / Px));
        if (x is < 0 or >= GuildEmblemRules.Size || y is < 0 or >= GuildEmblemRules.Size) return;
        PaintPixel(x, y, color);
    }
}

/// <summary>Janela da guilda (tecla G, decisão #97): emblema, nome, aviso do dia, membros (quem está conectado) e as ações do mestre.</summary>
public sealed class GuildWindow : GameWindow
{
    private readonly Control _emblemHolder;
    private readonly Label _title;
    private readonly Label _notice;
    private readonly LineEdit _noticeEdit;
    private readonly Button _saveNotice;
    private readonly VBoxContainer _members;
    private readonly Button _leave;
    private readonly Label _war;
    private readonly LineEdit _rival;
    private readonly Button _declare;
    private readonly Button _acceptWar;
    private readonly Button _declineWar;
    private GuildViewData _view = GuildViewData.None;
    private readonly Label _alliance; // decisão #103
    private readonly LineEdit _ally;
    private readonly Button _requestAlliance;
    private readonly Button _acceptAlliance;
    private readonly Button _declineAlliance;
    private readonly Button _leaveAlliance;
    private readonly Label _hostility; // decisão #111
    private readonly LineEdit _hostileField;
    private readonly Button _declareHostility, _acceptHostility, _declineHostility, _endHostility;
    public event Action<string>? HostilityDeclared;
    public event Action<bool>? HostilityAnswered;
    public event Action? EndHostilityRequested;

    public event Action<string>? AllianceRequested; // decisão #103
    public event Action<bool>? AllianceAnswered;
    public event Action? LeaveAllianceRequested;
    public event Action<string>? DeclareWarRequested; // decisão #98
    public event Action<bool>? WarAnswered;
    public event Action<string>? NoticeRequested;
    public event Action<string>? KickRequested;
    public event Action? LeaveRequested;

    public GuildWindow(Vector2 position) : base("Guilda", new Vector2(300, 530), position)
    {
        _emblemHolder = new Control { Size = new Vector2(64, 64) };
        Body.AddChild(_emblemHolder);
        _title = UiStyle.Label("", 18, UiStyle.Gold, outline: true);
        _title.Position = new Vector2(74, 4);
        Body.AddChild(_title);
        _notice = UiStyle.Label("", 12, UiStyle.Text);
        _notice.Position = new Vector2(74, 32);
        _notice.Size = new Vector2(200, 34);
        _notice.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_notice);
        _noticeEdit = new LineEdit { Position = new Vector2(0, 74), Size = new Vector2(196, 28), PlaceholderText = "Aviso do dia", MaxLength = 80, Name = "GuildNoticeField" };
        Body.AddChild(_noticeEdit);
        _saveNotice = UiStyle.Button("Salvar", 12);
        _saveNotice.Position = new Vector2(202, 74);
        _saveNotice.Size = new Vector2(74, 28);
        _saveNotice.Pressed += () => NoticeRequested?.Invoke(_noticeEdit.Text);
        Body.AddChild(_saveNotice);

        // Decisão #98: guerra de guildas — placar, declarar (mestre) e aceitar/recusar a declaração recebida.
        _war = UiStyle.Label("", 13, new Color(1f, 0.45f, 0.3f), outline: true);
        _war.Position = new Vector2(0, 108);
        _war.Size = new Vector2(276, 20);
        Body.AddChild(_war);
        _rival = new LineEdit { Position = new Vector2(0, 108), Size = new Vector2(150, 28), PlaceholderText = "Guilda rival", MaxLength = 8, Name = "GuildRivalField" };
        Body.AddChild(_rival);
        _declare = UiStyle.Button("Declarar guerra", 12);
        _declare.Name = "GuildDeclareWar";
        _declare.Position = new Vector2(156, 108);
        _declare.Size = new Vector2(120, 28);
        _declare.Pressed += () => DeclareWarRequested?.Invoke(_rival.Text.Trim());
        Body.AddChild(_declare);
        _acceptWar = UiStyle.Button("Aceitar guerra", 12);
        _acceptWar.Name = "GuildAcceptWar";
        _acceptWar.Position = new Vector2(0, 132);
        _acceptWar.Size = new Vector2(134, 26);
        _acceptWar.Pressed += () => WarAnswered?.Invoke(true);
        Body.AddChild(_acceptWar);
        _declineWar = UiStyle.Button("Recusar", 12);
        _declineWar.Position = new Vector2(142, 132);
        _declineWar.Size = new Vector2(134, 26);
        _declineWar.Pressed += () => WarAnswered?.Invoke(false);
        Body.AddChild(_declineWar);

        // Decisão #103: aliança (até 4 guildas) — pedir pra entrar na de outra guilda, aceitar/recusar o pedido recebido, sair.
        _alliance = UiStyle.Label("", 12, new Color(0.55f, 0.8f, 1f));
        _alliance.Position = new Vector2(0, 164);
        _alliance.Size = new Vector2(276, 18);
        Body.AddChild(_alliance);
        _ally = new LineEdit { Position = new Vector2(0, 186), Size = new Vector2(150, 28), PlaceholderText = "Guilda aliada", MaxLength = 8, Name = "GuildAllyField" };
        Body.AddChild(_ally);
        _requestAlliance = UiStyle.Button("Pedir aliança", 12);
        _requestAlliance.Name = "GuildRequestAlliance";
        _requestAlliance.Position = new Vector2(156, 186);
        _requestAlliance.Size = new Vector2(120, 28);
        _requestAlliance.Pressed += () => AllianceRequested?.Invoke(_ally.Text.Trim());
        Body.AddChild(_requestAlliance);
        _acceptAlliance = UiStyle.Button("Aceitar aliança", 12);
        _acceptAlliance.Name = "GuildAcceptAlliance";
        _acceptAlliance.Position = new Vector2(0, 186);
        _acceptAlliance.Size = new Vector2(134, 28);
        _acceptAlliance.Pressed += () => AllianceAnswered?.Invoke(true);
        Body.AddChild(_acceptAlliance);
        _declineAlliance = UiStyle.Button("Recusar", 12);
        _declineAlliance.Position = new Vector2(142, 186);
        _declineAlliance.Size = new Vector2(134, 28);
        _declineAlliance.Pressed += () => AllianceAnswered?.Invoke(false);
        Body.AddChild(_declineAlliance);
        _leaveAlliance = UiStyle.Button("Sair da aliança", 12);
        _leaveAlliance.Name = "GuildLeaveAlliance";
        _leaveAlliance.Position = new Vector2(0, 186);
        _leaveAlliance.Size = new Vector2(276, 28);
        _leaveAlliance.Pressed += () => LeaveAllianceRequested?.Invoke();
        Body.AddChild(_leaveAlliance);

        // Decisão #111: hostilidade entre alianças (o mestre declara; o mestre do outro lado aceita; qualquer um dos dois desfaz).
        _hostility = UiStyle.Label("", 12, new Color(1f, 0.6f, 0.2f));
        _hostility.Position = new Vector2(0, 220);
        _hostility.Size = new Vector2(276, 18);
        Body.AddChild(_hostility);
        _hostileField = new LineEdit { Position = new Vector2(0, 240), Size = new Vector2(150, 28), PlaceholderText = "Guilda hostil", MaxLength = 8, Name = "GuildHostileField" };
        Body.AddChild(_hostileField);
        Button HostilityButton(string text, string name, float x, float width, Action pressed)
        {
            var b = UiStyle.Button(text, 12);
            (b.Name, b.Position, b.Size) = (name, new Vector2(x, 240), new Vector2(width, 28));
            b.Pressed += pressed;
            Body.AddChild(b);
            return b;
        }
        _declareHostility = HostilityButton("Declarar hostilidade", "GuildDeclareHostility", 156, 120, () => HostilityDeclared?.Invoke(_hostileField.Text.Trim()));
        _acceptHostility = HostilityButton("Aceitar hostilidade", "GuildAcceptHostility", 0, 134, () => HostilityAnswered?.Invoke(true));
        _declineHostility = HostilityButton("Recusar", "GuildDeclineHostility", 142, 134, () => HostilityAnswered?.Invoke(false));
        _endHostility = HostilityButton("Desfazer hostilidade", "GuildEndHostility", 0, 276, () => EndHostilityRequested?.Invoke());

        var scroll = new ScrollContainer { Position = new Vector2(0, 276), Size = new Vector2(276, 164), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _members = new VBoxContainer { CustomMinimumSize = new Vector2(270, 0) };
        _members.AddThemeConstantOverride("separation", 2);
        scroll.AddChild(_members);
        Body.AddChild(scroll);

        _leave = UiStyle.Button("Sair da guilda", 13);
        _leave.Position = new Vector2(0, 448);
        _leave.Size = new Vector2(276, 30);
        _leave.Pressed += () => LeaveRequested?.Invoke();
        Body.AddChild(_leave);
    }

    public void Open()
    {
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Set(GuildViewData view)
    {
        _view = view;
        foreach (var child in _emblemHolder.GetChildren()) child.QueueFree();
        foreach (var child in _members.GetChildren()) child.QueueFree();
        _noticeEdit.Visible = _saveNotice.Visible = view.InGuild && view.IsMaster;
        _leave.Visible = view.InGuild;
        var atWar = view.WarEnemy != "";
        _war.Visible = atWar || view.PendingWarFrom != "";
        _war.Text = atWar ? $"Guerra × {view.WarEnemy}: {view.WarMine} × {view.WarTheirs} · {view.WarSecondsLeft / 60} min"
            : view.PendingWarFrom != "" ? $"{view.PendingWarFrom} declarou guerra!" : "";
        _rival.Visible = _declare.Visible = view.InGuild && view.IsMaster && !atWar && view.PendingWarFrom == "";
        _acceptWar.Visible = _declineWar.Visible = view.IsMaster && !atWar && view.PendingWarFrom != "";
        // Decisão #103: aliança.
        var allied = view.Alliance != "";
        var pendingAlliance = view.PendingAllianceFrom != "";
        _alliance.Visible = view.InGuild;
        _alliance.Text = pendingAlliance ? $"{view.PendingAllianceFrom} quer entrar na sua aliança!" : allied ? $"Aliança: {view.Alliance}" : "Sem aliança";
        _acceptAlliance.Visible = _declineAlliance.Visible = view.IsMaster && pendingAlliance;
        _ally.Visible = _requestAlliance.Visible = view.InGuild && view.IsMaster && !pendingAlliance && !allied;
        _leaveAlliance.Visible = view.InGuild && view.IsMaster && !pendingAlliance && allied;
        // Decisão #111: hostilidade.
        var hostile = view.Hostile != "";
        var pendingHostility = view.PendingHostilityFrom != "";
        _hostility.Visible = view.InGuild;
        _hostility.Text = pendingHostility ? $"{view.PendingHostilityFrom} declarou hostilidade!" : hostile ? $"Hostil: {view.Hostile}" : "Sem hostilidade";
        _acceptHostility.Visible = _declineHostility.Visible = view.IsMaster && pendingHostility;
        _hostileField.Visible = _declareHostility.Visible = view.InGuild && view.IsMaster && !pendingHostility && !hostile;
        _endHostility.Visible = view.InGuild && view.IsMaster && !pendingHostility && hostile;
        if (!view.InGuild)
        {
            _title.Text = "Sem guilda";
            _notice.Text = "Funde uma no Mestre da Guilda, em Devias (nível 100, 1.000.000 Zen), ou aceite um convite.";
            return;
        }
        _emblemHolder.AddChild(GuildEmblem.View(view.Emblem, 64));
        var online = view.Members.FindAll(m => m.Online).Count;
        _title.Text = view.Name;
        _notice.Text = view.Notice == "" ? $"{view.Members.Count} membros · {online} conectados" : view.Notice;
        _leave.Text = view.IsMaster ? "Dissolver a guilda" : "Sair da guilda";
        foreach (var m in view.Members)
        {
            var row = new HBoxContainer();
            var dot = UiStyle.Label(m.Online ? "●" : "○", 12, m.Online ? new Color(0.4f, 1f, 0.4f) : UiStyle.TextDim);
            dot.CustomMinimumSize = new Vector2(16, 0);
            row.AddChild(dot);
            var name = UiStyle.Label($"{m.Name}{(m.IsMaster ? " ★" : "")}  ·  Nv. {m.Level}", 13, m.Online ? UiStyle.Text : UiStyle.TextDim);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            if (view.IsMaster && !m.IsMaster)
            {
                var kick = UiStyle.Button("Expulsar", 11);
                kick.CustomMinimumSize = new Vector2(70, 22);
                var target = m.Name;
                kick.Pressed += () => KickRequested?.Invoke(target);
                row.AddChild(kick);
            }
            _members.AddChild(row);
        }
    }
}
