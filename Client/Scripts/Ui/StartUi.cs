using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Decisão #134: moldura comum das telas de antes do jogo (entrada, escolher personagem, criar personagem) —
/// mesmo visual de pedra escura e filete dourado da interface do jogo (<see cref="UiStyle"/>). Também guarda as
/// duas lembranças da tela de entrada: o último usuário e o último personagem (nunca a senha).
/// </summary>
public static class StartUi
{
    private const string ConfigPath = "user://entrada.cfg";
    private const string Section = "entrada";

    public static readonly Color Ok = new(0.55f, 0.85f, 0.45f);
    public static readonly Color Warn = new(0.95f, 0.65f, 0.30f);

    /// <summary>Fundo escuro + painel no centro com título e subtítulo; devolve a coluna onde a tela põe o resto.</summary>
    public static VBoxContainer Frame(Control root, string title, string subtitle, float width = 460)
    {
        var background = new ColorRect { Color = new Color(0.03f, 0.027f, 0.032f), MouseFilter = Control.MouseFilterEnum.Ignore };
        background.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(background);

        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        panel.AddThemeStyleboxOverride("panel", UiStyle.Panel());
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 28);
        margin.AddThemeConstantOverride("margin_right", 28);
        margin.AddThemeConstantOverride("margin_top", 20);
        margin.AddThemeConstantOverride("margin_bottom", 20);
        panel.AddChild(margin);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 9);
        margin.AddChild(box);

        var titleLabel = UiStyle.Label(title, 26, UiStyle.Gold, outline: true);
        titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(titleLabel);

        var subtitleLabel = UiStyle.Label(subtitle, 14, UiStyle.TextDim);
        subtitleLabel.Name = "Subtitle";
        subtitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(subtitleLabel);
        return box;
    }

    public static LineEdit Field(string name, string placeholder, bool secret = false, int maxLength = 20)
    {
        var field = new LineEdit
        {
            Name = name, PlaceholderText = placeholder, Secret = secret, MaxLength = maxLength,
            CustomMinimumSize = new Vector2(0, 36), ContextMenuEnabled = false,
        };
        field.AddThemeFontSizeOverride("font_size", 16);
        field.AddThemeColorOverride("font_color", UiStyle.Text);
        field.AddThemeColorOverride("font_placeholder_color", UiStyle.TextDim);
        field.AddThemeColorOverride("caret_color", UiStyle.Gold);
        field.AddThemeStyleboxOverride("normal", Padded(UiStyle.Slot()));
        field.AddThemeStyleboxOverride("focus", Padded(UiStyle.Slot(highlighted: true)));
        return field;
    }

    /// <summary>Botão das telas de entrada. <paramref name="small"/> = botão de apoio (voltar, jogar offline).</summary>
    public static Button Button(string name, string text, bool small = false)
    {
        var button = UiStyle.Button(text, small ? 13 : 16);
        button.Name = name;
        button.CustomMinimumSize = new Vector2(0, small ? 28 : 38);
        return button;
    }

    public static Label Status()
    {
        var status = UiStyle.Label("", 14, UiStyle.TextDim);
        status.Name = "Status";
        status.HorizontalAlignment = HorizontalAlignment.Center;
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        status.CustomMinimumSize = new Vector2(0, 40);
        return status;
    }

    /// <summary><paramref name="ok"/>: verdadeiro = verde, falso = laranja, nulo = aviso neutro.</summary>
    public static void Say(Label status, string text, bool? ok = null)
    {
        status.Text = text;
        status.AddThemeColorOverride("font_color", ok switch { true => Ok, false => Warn, _ => UiStyle.TextDim });
    }

    public static void Remember(string key, string value)
    {
        var config = new ConfigFile();
        config.Load(ConfigPath); // não existir ainda é normal
        config.SetValue(Section, key, value);
        config.Save(ConfigPath);
    }

    public static string Recall(string key)
    {
        var config = new ConfigFile();
        return config.Load(ConfigPath) == Error.Ok ? config.GetValue(Section, key, "").AsString() : "";
    }

    private static StyleBoxFlat Padded(StyleBoxFlat box)
    {
        box.ContentMarginLeft = 10;
        box.ContentMarginRight = 10;
        box.ContentMarginTop = 6;
        box.ContentMarginBottom = 6;
        return box;
    }
}
