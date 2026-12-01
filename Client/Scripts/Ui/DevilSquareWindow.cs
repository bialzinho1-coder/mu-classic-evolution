using System;
using Godot;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Janela da Charon (decisão #101): a sua praça, o próximo horário, entrar e, em teste, abrir na hora.</summary>
public sealed class DevilSquareWindow : GameWindow
{
    private readonly Label _text;
    private readonly Button _enter;
    private readonly Button _debug;

    public event Action? EnterRequested;
    public event Action? DebugOpenRequested;

    public DevilSquareWindow(Vector2 position) : base("Devil Square", new Vector2(300, 290), position)
    {
        _text = UiStyle.Label("", 13, UiStyle.Text);
        _text.Size = new Vector2(276, 160);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_text);
        _enter = UiStyle.Button("Entrar", 14);
        _enter.Name = "DevilSquareEnter";
        _enter.Position = new Vector2(0, 168);
        _enter.Size = new Vector2(276, 32);
        _enter.Pressed += () => EnterRequested?.Invoke();
        Body.AddChild(_enter);
        _debug = UiStyle.Button("Abrir agora (teste)", 12);
        _debug.Name = "DevilSquareDebugOpen";
        _debug.Position = new Vector2(0, 208);
        _debug.Size = new Vector2(276, 28);
        _debug.Pressed += () => DebugOpenRequested?.Invoke();
        Body.AddChild(_debug);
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

    public void Set(BloodCastleView view)
    {
        var square = view.Tier;
        var who = square == 0 ? "Você precisa de pelo menos nível 15 (MG/DL 10)." : $"Sua praça: Devil Square {square} (níveis {DevilSquareRules.LevelRange(square)}).\nEntrada: Convite do Diabo +{square}.";
        var when = view.Phase switch
        {
            1 => $"ABERTO! Começa em {view.Seconds / 60}:{view.Seconds % 60:00}.",
            2 => $"Em andamento — {view.Seconds / 60} min pro fim.",
            3 => "Terminando.",
            _ => $"Próximo às {view.NextStart} (a entrada abre 5 min antes).",
        };
        _text.Text = $"{who}\n\n{when}\nA cada 2 horas. Ondas de monstros por 20 min; os melhores em pontos levam o prêmio.";
        _enter.Disabled = view.Phase != 1 || square == 0;
        _debug.Visible = view.DebugAllowed && view.Phase == 0;
    }
}
