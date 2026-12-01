using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela do jogo (Personagem, Inventário…): moldura de pedra, barra de título arrastável,
/// botão de fechar, abre/fecha por tecla e vem pra frente ao ser clicada.
/// </summary>
public abstract class GameWindow
{
    private const float TitleHeight = 28;
    private bool _dragging;

    public Panel Root { get; }
    protected Control Body { get; }

    protected GameWindow(string title, Vector2 size, Vector2 position)
    {
        Root = new Panel { Size = size, Position = position, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, Name = title };
        Root.AddThemeStyleboxOverride("panel", UiStyle.Panel());
        Root.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true }) Root.MoveToFront();
        };

        var bar = new Panel
        {
            Position = new Vector2(2, 2), Size = new Vector2(size.X - 4, TitleHeight),
            MouseFilter = Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = Control.CursorShape.Move,
        };
        bar.AddThemeStyleboxOverride("panel", UiStyle.TitleBar());
        bar.GuiInput += OnTitleInput;
        Root.AddChild(bar);

        var caption = UiStyle.Label(title, 15, UiStyle.Gold, outline: true);
        caption.Position = new Vector2(10, 4);
        bar.AddChild(caption);

        var close = UiStyle.Button("X", 12);
        close.Position = new Vector2(size.X - 32, 3);
        close.Size = new Vector2(24, 22);
        close.TooltipText = "Fechar";
        close.Pressed += () =>
        {
            Root.Visible = false;
            OnClosed();
        };
        bar.AddChild(close);

        Body = new Control
        {
            Position = new Vector2(12, TitleHeight + 10), Size = new Vector2(size.X - 24, size.Y - TitleHeight - 20),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Root.AddChild(Body);
    }

    public bool Visible => Root.Visible;

    public void Toggle()
    {
        Root.Visible = !Root.Visible;
        if (!Root.Visible)
        {
            OnClosed();
            return;
        }
        Root.MoveToFront();
        OnOpened();
    }

    protected virtual void OnOpened() { }

    protected virtual void OnClosed() { }

    private void OnTitleInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _dragging = button.Pressed;
            if (button.Pressed) Root.MoveToFront();
            Root.AcceptEvent();
        }
        else if (e is InputEventMouseMotion motion && _dragging)
        {
            var screen = Root.GetViewportRect().Size;
            Root.Position = (Root.Position + motion.Relative).Clamp(Vector2.Zero, screen - new Vector2(80, TitleHeight + 4));
            Root.AcceptEvent();
        }
    }
}
