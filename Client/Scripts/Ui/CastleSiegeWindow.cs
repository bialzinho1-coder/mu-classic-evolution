using System;
using System.Linq;
using Godot;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Janela do Castle Siege (decisão #103): fase da semana, dono do castelo, ranking, inscrição, marcas e o selo.</summary>
public sealed class CastleSiegeWindow : GameWindow
{
    private readonly Label _text;
    private readonly Label _ranking;
    private readonly Button _register;
    private readonly Button _marks;
    private readonly Button _seal;
    private readonly Button _debug;

    public event Action<byte>? ActionRequested;

    public CastleSiegeWindow(Vector2 position) : base("Castle Siege", new Vector2(320, 500), position)
    {
        _text = UiStyle.Label("", 13, UiStyle.Text);
        _text.Size = new Vector2(296, 196);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_text);
        _ranking = UiStyle.Label("", 12, UiStyle.TextDim);
        _ranking.Position = new Vector2(0, 204);
        _ranking.Size = new Vector2(296, 90);
        _ranking.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_ranking);
        Button Add(string text, string name, float y, CastleSiegeAction action)
        {
            var button = UiStyle.Button(text, 13);
            button.Name = name;
            button.Position = new Vector2(0, y);
            button.Size = new Vector2(296, 30);
            button.Pressed += () => ActionRequested?.Invoke((byte)action);
            Body.AddChild(button);
            return button;
        }
        _register = Add("Inscrever a guilda", "CastleSiegeRegister", 300, CastleSiegeAction.Register);
        _marks = Add("Entregar as Marcas do Lorde", "CastleSiegeMarks", 336, CastleSiegeAction.DeliverMarks);
        _seal = Add("Registrar o selo do lorde", "CastleSiegeSeal", 372, CastleSiegeAction.Seal);
        _debug = Add("Próxima fase (teste)", "CastleSiegeDebugNext", 408, CastleSiegeAction.DebugNextPhase);
    }

    public void Open()
    {
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Set(CastleSiegeView v)
    {
        var phase = (SiegePhase)v.Phase;
        var left = v.SecondsLeft >= 86_400 ? $"{v.SecondsLeft / 86_400}d {v.SecondsLeft / 3600 % 24}h" : $"{v.SecondsLeft / 3600}h{v.SecondsLeft / 60 % 60:00}";
        var owner = v.Owner == "" ? "sem dono" : v.Owner;
        var lines = $"Dono do castelo: {owner}\nFase: {CastleSiegeRules.PhaseName(phase)} (falta {left})\nPróximo cerco: {v.NextBattle}";
        if (phase == SiegePhase.Battle)
        {
            var gates = Enumerable.Range(1, 3).Count(i => (v.Structures & (1 << i)) != 0);
            var statues = Enumerable.Range(4, 4).Count(i => (v.Structures & (1 << i)) != 0);
            var side = v.Side switch { 1 => "Você ATACA.", 2 => "Você DEFENDE.", _ => "Sua guilda está de fora." };
            lines += $"\n\n{side} Com o selo: {(v.Holder == "" ? "ninguém" : v.Holder)}.\nDefendem: {(v.Defenders == "" ? "—" : v.Defenders)}\nAtacam: {(v.Attackers == "" ? "—" : v.Attackers)}"
                     + $"\nPortões de pé: {gates}/3 · estátuas: {statues}/4" + (v.SealSeconds > 0 ? $"\nSELO: {v.SealSeconds}/{CastleSiegeRules.SealDuration.TotalSeconds:0} s" : "");
        }
        else
        {
            lines += v.MyGuildRegistered ? $"\n\nSua guilda está inscrita ({v.MyGuildMarks} marcas)." : "\n\nInscrição: domingo e segunda, pelo mestre da guilda (nível 200, 20 membros). Marcas do Lorde: terça (caem de qualquer monstro).";
        }
        _text.Text = lines;
        _ranking.Text = v.Ranking == "" ? "Nenhuma guilda inscrita nesta semana." : "Inscritas (marcas × 5 + membros + nível do mestre ÷ 4):\n" + v.Ranking;
        _register.Visible = phase == SiegePhase.Registration && !v.MyGuildRegistered;
        _marks.Visible = phase == SiegePhase.Marks && v.MyGuildRegistered;
        _seal.Visible = phase == SiegePhase.Battle && v.Side == (byte)SiegeSide.Attacker;
        _debug.Visible = v.DebugAllowed;
    }
}
