using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Network;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Lista da party no canto esquerdo (decisão #74, Era 6c), como no MU: nome (★ = líder), nível e
/// barra de HP de cada membro; quem está longe (não divide a XP) fica apagado. "Sair" deixa a
/// party; o líder tem um "×" pra tirar alguém.
/// </summary>
public sealed class PartyPanel
{
    private const float Width = 210;
    private readonly VBoxContainer _rows;
    private readonly Button _leave;
    private string _signature = "";

    public Control Root { get; }
    public event Action? LeaveRequested;
    public event Action<string>? KickRequested;

    public PartyPanel(Control parent)
    {
        Root = new PanelContainer { Name = "PartyPanel", Visible = false, Position = new Vector2(12, 46), MouseFilter = Control.MouseFilterEnum.Stop };
        Root.AddThemeStyleboxOverride("panel", UiStyle.Panel(1, 3));
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        Root.AddChild(box);

        var header = new HBoxContainer();
        var title = UiStyle.Label("Party", 13, UiStyle.Gold, outline: true);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(title);
        _leave = UiStyle.Button("Sair", 11);
        _leave.CustomMinimumSize = new Vector2(44, 20);
        _leave.TooltipText = "Sair da party";
        _leave.Pressed += () => LeaveRequested?.Invoke();
        header.AddChild(_leave);
        box.AddChild(header);

        _rows = new VBoxContainer { Name = "PartyRows" };
        _rows.AddThemeConstantOverride("separation", 3);
        box.AddChild(_rows);
        parent.AddChild(Root);
    }

    /// <summary>Lista nova (a cada consulta). Só reconstrói quando muda quem está nela; o HP atualiza sempre.</summary>
    public void Set(IReadOnlyList<PartyMemberData> members, string myName)
    {
        Root.Visible = members.Count > 0;
        if (members.Count == 0)
        {
            _signature = "";
            return;
        }
        var iAmLeader = members[0].Name == myName;
        var signature = string.Join("|", members.Select(m => m.CharacterId)) + iAmLeader;
        if (signature != _signature)
        {
            _signature = signature;
            foreach (var child in _rows.GetChildren()) child.QueueFree();
            foreach (var m in members) _rows.AddChild(Row(m, iAmLeader && m.Name != myName));
        }
        var rows = _rows.GetChildren().OfType<Control>().Where(c => !c.IsQueuedForDeletion()).ToList();
        for (var i = 0; i < members.Count && i < rows.Count; i++)
        {
            var m = members[i];
            var row = rows[i];
            row.Modulate = new Color(1, 1, 1, m.Near ? 1f : 0.45f);
            row.TooltipText = m.Near ? "Perto: divide a XP" : "Longe ou em outro mapa: não divide a XP";
            UiStyle.SetBar(row.GetNode<ProgressBar>("Hp"), m.Hp, Math.Max(1, m.MaxHp), $"{m.Hp}/{m.MaxHp}");
            row.GetNode<Label>("Top/Name").Text = $"{(m.Leader ? "★ " : "")}{m.Name}  Nv. {m.Level}";
        }
    }

    private Control Row(PartyMemberData m, bool canKick)
    {
        var row = new VBoxContainer { Name = $"Member_{m.Name}", CustomMinimumSize = new Vector2(Width, 0), MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", 1);
        var top = new HBoxContainer { Name = "Top" };
        var name = UiStyle.Label("", 12, UiStyle.Text, outline: true);
        name.Name = "Name";
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        top.AddChild(name);
        if (canKick)
        {
            var kick = UiStyle.Button("×", 11);
            kick.CustomMinimumSize = new Vector2(20, 18);
            kick.TooltipText = $"Tirar {m.Name} da party";
            var who = m.Name;
            kick.Pressed += () => KickRequested?.Invoke(who);
            top.AddChild(kick);
        }
        row.AddChild(top);
        var hp = UiStyle.Bar(UiStyle.Hp, 9);
        hp.Name = "Hp";
        hp.CustomMinimumSize = new Vector2(Width, 11);
        row.AddChild(hp);
        return row;
    }
}

/// <summary>Convite de party (decisão #74): "Fulano convida você" com Aceitar/Recusar; some sozinho em 15 s.</summary>
public sealed class PartyInviteDialog
{
    private readonly Label _text;
    private double _timeLeft;
    private Guid _answeredId;
    private double _answeredFor; // o servidor leva uma consulta pra saber da resposta: não reabre nesse meio-tempo

    public Control Root { get; }
    public Guid InviterId { get; private set; }
    public event Action<Guid>? Accepted;
    public event Action<Guid>? Declined;

    private readonly string _format;

    public PartyInviteDialog(Control parent, string format = "{0} convida você pra party.")
    {
        _format = format; // decisão #95: o mesmo diálogo serve pro convite de troca
        Root = new PanelContainer { Name = "PartyInvite", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        Root.AnchorLeft = Root.AnchorRight = 0.5f;
        Root.OffsetLeft = -170; Root.OffsetRight = 170; Root.OffsetTop = 90; Root.OffsetBottom = 170;
        Root.AddThemeStyleboxOverride("panel", UiStyle.Panel());
        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddThemeConstantOverride("separation", 8);
        Root.AddChild(box);
        _text = UiStyle.Label("", 14, UiStyle.Text, outline: true);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(_text);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        var accept = UiStyle.Button("Aceitar", 13);
        accept.Name = "Accept";
        accept.CustomMinimumSize = new Vector2(96, 28);
        accept.Pressed += () => Answer(true);
        var decline = UiStyle.Button("Recusar", 13);
        decline.Name = "Decline";
        decline.CustomMinimumSize = new Vector2(96, 28);
        decline.Pressed += () => Answer(false);
        buttons.AddChild(accept);
        buttons.AddChild(decline);
        box.AddChild(buttons);
        parent.AddChild(Root);
    }

    public void Show(Guid inviterId, string inviterName)
    {
        if (Root.Visible && InviterId == inviterId) return;
        if (inviterId == _answeredId && _answeredFor > 0) return;
        InviterId = inviterId;
        _text.Text = string.Format(_format, inviterName);
        _timeLeft = 15;
        Root.Visible = true;
    }

    public void Tick(double delta)
    {
        _answeredFor -= delta;
        if (Root.Visible && (_timeLeft -= delta) <= 0) Root.Visible = false;
    }

    private void Answer(bool accept)
    {
        Root.Visible = false;
        (_answeredId, _answeredFor) = (InviterId, 3.0);
        if (accept) Accepted?.Invoke(InviterId);
        else Declined?.Invoke(InviterId);
    }
}
