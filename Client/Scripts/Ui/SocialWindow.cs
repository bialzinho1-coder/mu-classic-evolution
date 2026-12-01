using System;
using Godot;
using MUClassicEvolution.Client.Network;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Amigos e correio (decisão #99, tecla F), como no original: aba Amigos (adicionar pelo nome, quem está conectado e em que
/// mapa, mandar carta, remover) e aba Correio (cartas recebidas, a mais nova em cima; clique lê; apagar; escrever uma nova).
/// </summary>
public sealed class SocialWindow : GameWindow
{
    private readonly Control _friendsTab;
    private readonly Control _mailTab;
    private readonly LineEdit _friendName;
    private readonly VBoxContainer _friends;
    private readonly VBoxContainer _letters;
    private readonly Label _reading;
    private readonly Button _delete;
    private readonly LineEdit _to;
    private readonly LineEdit _subject;
    private readonly TextEdit _body;
    private SocialViewData _view = SocialViewData.Empty;

    public event Action<string>? AddFriendRequested;
    public event Action<string>? RemoveFriendRequested;
    public event Action<string, string, string>? SendRequested;
    public event Action<Guid>? ReadRequested;
    public event Action<Guid>? DeleteRequested;

    public SocialWindow(Vector2 position) : base("Amigos e correio", new Vector2(320, 520), position)
    {
        var friendsButton = UiStyle.Button("Amigos", 13);
        friendsButton.Position = new Vector2(0, 0);
        friendsButton.Size = new Vector2(144, 28);
        Body.AddChild(friendsButton);
        var mailButton = UiStyle.Button("Correio", 13);
        mailButton.Name = "SocialMailTab";
        mailButton.Position = new Vector2(152, 0);
        mailButton.Size = new Vector2(144, 28);
        Body.AddChild(mailButton);

        // --- Amigos ---
        _friendsTab = new Control { Position = new Vector2(0, 36), Size = new Vector2(296, 440) };
        Body.AddChild(_friendsTab);
        _friendName = new LineEdit { Size = new Vector2(196, 28), PlaceholderText = "Nome do jogador", MaxLength = 16, Name = "FriendNameField" };
        _friendsTab.AddChild(_friendName);
        var add = UiStyle.Button("Adicionar", 12);
        add.Name = "FriendAddButton";
        add.Position = new Vector2(202, 0);
        add.Size = new Vector2(94, 28);
        add.Pressed += () => AddFriendRequested?.Invoke(_friendName.Text.Trim());
        _friendsTab.AddChild(add);
        var friendsScroll = new ScrollContainer { Position = new Vector2(0, 36), Size = new Vector2(296, 400), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _friends = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0) };
        friendsScroll.AddChild(_friends);
        _friendsTab.AddChild(friendsScroll);

        // --- Correio ---
        _mailTab = new Control { Position = new Vector2(0, 36), Size = new Vector2(296, 440), Visible = false };
        Body.AddChild(_mailTab);
        var lettersScroll = new ScrollContainer { Size = new Vector2(296, 120), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _letters = new VBoxContainer { CustomMinimumSize = new Vector2(290, 0) };
        lettersScroll.AddChild(_letters);
        _mailTab.AddChild(lettersScroll);
        _reading = UiStyle.Label("", 12, UiStyle.Text);
        _reading.Position = new Vector2(0, 126);
        _reading.Size = new Vector2(296, 96);
        _reading.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _mailTab.AddChild(_reading);
        _delete = UiStyle.Button("Apagar carta", 11);
        _delete.Position = new Vector2(196, 222);
        _delete.Size = new Vector2(100, 24);
        _delete.Visible = false;
        _delete.Pressed += () => { if (_view.OpenLetter != Guid.Empty) DeleteRequested?.Invoke(_view.OpenLetter); };
        _mailTab.AddChild(_delete);
        var compose = UiStyle.Label("Escrever carta", 13, UiStyle.Gold, outline: true);
        compose.Position = new Vector2(0, 250);
        _mailTab.AddChild(compose);
        _to = new LineEdit { Position = new Vector2(0, 272), Size = new Vector2(296, 28), PlaceholderText = "Para (nome do personagem)", MaxLength = 16, Name = "LetterToField" };
        _mailTab.AddChild(_to);
        _subject = new LineEdit { Position = new Vector2(0, 304), Size = new Vector2(296, 28), PlaceholderText = "Título", MaxLength = 30, Name = "LetterSubjectField" };
        _mailTab.AddChild(_subject);
        _body = new TextEdit { Position = new Vector2(0, 336), Size = new Vector2(296, 68), PlaceholderText = "Texto (até 300 letras)", Name = "LetterBodyField", WrapMode = TextEdit.LineWrappingMode.Boundary };
        _mailTab.AddChild(_body);
        var send = UiStyle.Button("Enviar", 13);
        send.Name = "LetterSendButton";
        send.Position = new Vector2(0, 408);
        send.Size = new Vector2(296, 28);
        send.Pressed += () => SendRequested?.Invoke(_to.Text.Trim(), _subject.Text.Trim(), _body.Text.Trim());
        _mailTab.AddChild(send);

        friendsButton.Pressed += () => ShowTab(mail: false);
        mailButton.Pressed += () => ShowTab(mail: true);
    }

    private void ShowTab(bool mail)
    {
        _friendsTab.Visible = !mail;
        _mailTab.Visible = mail;
    }

    public void Open(bool mail = false)
    {
        ShowTab(mail);
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    /// <summary>Carta mandada: limpa o formulário.</summary>
    public void ClearCompose()
    {
        _subject.Text = "";
        _body.Text = "";
    }

    public void Set(SocialViewData view)
    {
        _view = view;
        foreach (var child in _friends.GetChildren()) child.QueueFree();
        foreach (var child in _letters.GetChildren()) child.QueueFree();
        if (view.Friends.Count == 0) _friends.AddChild(UiStyle.Label("Ninguém na lista — adicione pelo nome (os dois conectados).", 12, UiStyle.TextDim));
        foreach (var f in view.Friends)
        {
            var row = new HBoxContainer();
            row.AddChild(UiStyle.Label(f.Online ? "●" : "○", 12, f.Online ? new Color(0.4f, 1f, 0.4f) : UiStyle.TextDim));
            var name = UiStyle.Label($"{f.Name} · Nv. {f.Level}" + (f.Online ? $" · {f.MapName}" : ""), 12, f.Online ? UiStyle.Text : UiStyle.TextDim);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            var letter = UiStyle.Button("Carta", 11);
            letter.CustomMinimumSize = new Vector2(48, 22);
            var target = f.Name;
            letter.Pressed += () => { _to.Text = target; ShowTab(mail: true); };
            row.AddChild(letter);
            var remove = UiStyle.Button("X", 11);
            remove.CustomMinimumSize = new Vector2(24, 22);
            remove.TooltipText = "Remover da lista";
            remove.Pressed += () => RemoveFriendRequested?.Invoke(target);
            row.AddChild(remove);
            _friends.AddChild(row);
        }
        if (view.Letters.Count == 0) _letters.AddChild(UiStyle.Label("Nenhuma carta.", 12, UiStyle.TextDim));
        foreach (var l in view.Letters)
        {
            var button = UiStyle.Button($"{(l.Read ? "" : "● ")}{l.Subject} — {l.From} · {l.SentAt.ToLocalTime():dd/MM HH:mm}", 11);
            button.Alignment = HorizontalAlignment.Left;
            button.CustomMinimumSize = new Vector2(290, 22);
            if (!l.Read) button.AddThemeColorOverride("font_color", UiStyle.Gold);
            var id = l.Id;
            button.Pressed += () => ReadRequested?.Invoke(id);
            _letters.AddChild(button);
        }
        var open = view.Letters.Find(l => l.Id == view.OpenLetter);
        _reading.Text = view.OpenLetter != Guid.Empty && open.Id != Guid.Empty ? $"De {open.From}: {open.Subject}\n\n{view.OpenBody}" : "Clique numa carta pra ler.";
        _delete.Visible = view.OpenLetter != Guid.Empty;
    }
}
