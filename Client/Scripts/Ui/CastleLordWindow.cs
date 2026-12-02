using System;
using Godot;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Janela do Ancião do Castelo (decisão #104): o lorde ajusta as taxas, saca o cofre e faz o Lord Mix do dia.</summary>
public sealed class CastleLordWindow : GameWindow
{
    private readonly Label _text;
    private readonly Label _storeTax;
    private readonly Label _chaosTax;
    private readonly LineEdit _amount;
    private readonly Control _lordOnly;
    private readonly Button _lordMix;
    private CastleSiegeView _view;

    public event Action<byte, long>? ActionRequested;

    public CastleLordWindow(Vector2 position) : base("Ancião do Castelo", new Vector2(300, 330), position)
    {
        _text = UiStyle.Label("", 13, UiStyle.Text);
        _text.Size = new Vector2(276, 70);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_text);
        _lordOnly = new Control { Position = new Vector2(0, 76), Size = new Vector2(276, 210) };
        Body.AddChild(_lordOnly);

        Label TaxRow(string title, float y, CastleSiegeAction action, Func<int> current, string name)
        {
            var label = UiStyle.Label("", 13, UiStyle.Gold);
            label.Position = new Vector2(0, y + 4);
            _lordOnly.AddChild(label);
            var minus = UiStyle.Button("−", 14);
            minus.Name = name + "Down";
            minus.Position = new Vector2(196, y);
            minus.Size = new Vector2(36, 28);
            minus.Pressed += () => ActionRequested?.Invoke((byte)action, Math.Max(0, current() - 1));
            _lordOnly.AddChild(minus);
            var plus = UiStyle.Button("+", 14);
            plus.Name = name + "Up";
            plus.Position = new Vector2(240, y);
            plus.Size = new Vector2(36, 28);
            plus.Pressed += () => ActionRequested?.Invoke((byte)action, Math.Min(CastleSiegeRules.MaxTaxPercent, current() + 1));
            _lordOnly.AddChild(plus);
            return label;
        }
        _storeTax = TaxRow("lojas", 0, CastleSiegeAction.SetStoreTax, () => _view.StoreTax, "LordStoreTax");
        _chaosTax = TaxRow("máquina do Caos", 36, CastleSiegeAction.SetChaosTax, () => _view.ChaosTax, "LordChaosTax");

        _amount = new LineEdit { Position = new Vector2(0, 80), Size = new Vector2(176, 28), PlaceholderText = "Zen pra sacar", Name = "LordWithdrawAmount" };
        _lordOnly.AddChild(_amount);
        var withdraw = UiStyle.Button("Sacar", 13);
        withdraw.Name = "LordWithdraw";
        withdraw.Position = new Vector2(184, 80);
        withdraw.Size = new Vector2(92, 28);
        withdraw.Pressed += () =>
        {
            var digits = _amount.Text.Replace(".", "").Replace(",", "").Trim();
            ActionRequested?.Invoke((byte)CastleSiegeAction.Withdraw, long.TryParse(digits, out var value) ? value : 0);
        };
        _lordOnly.AddChild(withdraw);
        _lordMix = UiStyle.Button("Lord Mix (1× por dia)", 13);
        _lordMix.Name = "LordMix";
        _lordMix.Position = new Vector2(0, 122);
        _lordMix.Size = new Vector2(276, 32);
        _lordMix.Pressed += () => ActionRequested?.Invoke((byte)CastleSiegeAction.LordMix, 0);
        _lordOnly.AddChild(_lordMix);
        var note = UiStyle.Label($"A taxa (até {CastleSiegeRules.MaxTaxPercent}%) soma ao preço e vai pro cofre; não vale durante o cerco. Saque de até {CastleSiegeRules.MaxWithdraw:N0} por vez.", 11, UiStyle.TextDim);
        note.Position = new Vector2(0, 162);
        note.CustomMinimumSize = new Vector2(276, 0); // força a quebra de linha dentro da janela
        note.Size = new Vector2(276, 44);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _lordOnly.AddChild(note);
    }

    public void Open()
    {
        if (!Visible) Toggle();
        else Root.MoveToFront();
    }

    public void Set(CastleSiegeView v)
    {
        _view = v;
        var owner = v.Owner == "" ? "ninguém" : v.Owner;
        _text.Text = v.IsLord
            ? $"Bem-vindo, lorde. O Castelo de Loren é da {owner}.\nCofre: {v.Treasury:N0} Zen."
            : $"O Castelo de Loren é da {owner}. Só o lorde (o mestre da guilda dona) fala comigo.\nTaxas: lojas {v.StoreTax}% · máquina do Caos {v.ChaosTax}%.";
        _lordOnly.Visible = v.IsLord;
        _storeTax.Text = $"Taxa das lojas: {v.StoreTax}%";
        _chaosTax.Text = $"Taxa da máquina do Caos: {v.ChaosTax}%";
        _lordMix.Disabled = !v.LordMixReady;
        _lordMix.Text = v.LordMixReady ? "Lord Mix (1× por dia)" : "Lord Mix — volte amanhã";
    }
}
