using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Contador de quadros por segundo (opção "Mostrar quadros por segundo"): atualiza duas vezes por segundo.</summary>
public partial class FpsLabel : Label
{
    private double _wait;

    public FpsLabel()
    {
        Name = "Fps";
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Right;
        AddThemeFontSizeOverride("font_size", 13);
        AddThemeColorOverride("font_color", UiStyle.Text);
        AddThemeConstantOverride("outline_size", 5);
        AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _wait -= delta;
        if (_wait > 0) return;
        _wait = 0.5;
        Text = $"{Engine.GetFramesPerSecond():0} quadros/s";
    }
}
