using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Paleta e caixas de estilo da interface (decisão #62): pedra escura com filetes dourados,
/// inspirada no clima dos MMOs clássicos mas desenhada do zero — nenhuma textura de terceiros.
/// </summary>
public static class UiStyle
{
    public static readonly Color Gold = new(0.80f, 0.64f, 0.32f);
    public static readonly Color GoldDim = new(0.48f, 0.38f, 0.20f);
    public static readonly Color Stone = new(0.075f, 0.065f, 0.06f, 0.94f);
    public static readonly Color StoneLight = new(0.14f, 0.12f, 0.10f, 0.96f);
    public static readonly Color SlotColor = new(0.035f, 0.03f, 0.028f, 0.95f);
    public static readonly Color Text = new(0.93f, 0.89f, 0.80f);
    public static readonly Color TextDim = new(0.62f, 0.58f, 0.50f);
    public static readonly Color Hp = new(0.78f, 0.10f, 0.08f);
    public static readonly Color Mp = new(0.12f, 0.30f, 0.86f);
    public static readonly Color Ag = new(0.92f, 0.70f, 0.16f);
    public static readonly Color Sd = new(0.55f, 0.75f, 0.85f);
    public static readonly Color Xp = new(0.55f, 0.82f, 0.22f);

    public static StyleBoxFlat Panel(int border = 2, int radius = 4) => new()
    {
        BgColor = Stone,
        BorderColor = Gold,
        BorderWidthLeft = border, BorderWidthTop = border, BorderWidthRight = border, BorderWidthBottom = border,
        CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
        ShadowColor = new Color(0, 0, 0, 0.5f),
        ShadowSize = 6,
    };

    public static StyleBoxFlat TitleBar() => new()
    {
        BgColor = StoneLight,
        BorderColor = GoldDim,
        BorderWidthBottom = 1,
        CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3,
    };

    public static StyleBoxFlat Slot(bool highlighted = false) => new()
    {
        BgColor = SlotColor,
        BorderColor = highlighted ? Gold : GoldDim,
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2,
    };

    public static StyleBoxFlat Fill(Color color) => new()
    {
        BgColor = color,
        CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2,
    };

    public static Label Label(string text = "", int size = 14, Color? color = null, bool outline = false)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Text);
        if (outline)
        {
            label.AddThemeConstantOverride("outline_size", 5);
            label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        }
        return label;
    }

    /// <summary>Botão de pedra com filete dourado; nunca pega foco (senão Espaço/Enter acionariam ele).</summary>
    public static Button Button(string text, int size = 14)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", size);
        button.AddThemeColorOverride("font_color", Text);
        button.AddThemeColorOverride("font_hover_color", Gold);
        button.AddThemeColorOverride("font_disabled_color", TextDim * new Color(1, 1, 1, 0.6f));
        button.AddThemeStyleboxOverride("normal", Slot());
        button.AddThemeStyleboxOverride("hover", Slot(highlighted: true));
        button.AddThemeStyleboxOverride("pressed", Slot(highlighted: true));
        button.AddThemeStyleboxOverride("disabled", Slot());
        return button;
    }

    /// <summary>Barra fina com texto por cima (AG, SD, XP, HP do alvo).</summary>
    public static ProgressBar Bar(Color color, int fontSize = 11)
    {
        var bar = new ProgressBar { ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("fill", Fill(color));
        bar.AddThemeStyleboxOverride("background", Slot());
        var text = Label("", fontSize, outline: true);
        text.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        text.VerticalAlignment = VerticalAlignment.Center;
        bar.AddChild(text);
        return bar;
    }

    public static void SetBar(ProgressBar bar, double value, double max, string text)
    {
        bar.MaxValue = System.Math.Max(1, max);
        bar.Value = System.Math.Clamp(value, 0, bar.MaxValue);
        bar.GetChild<Label>(0).Text = text;
    }
}
