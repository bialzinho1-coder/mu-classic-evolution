using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>
/// Janela de Opções (tecla O ou o botão do canto): o jogador escolhe a qualidade dos gráficos conforme a máquina,
/// tela cheia, sincronia vertical, o contador e o limite de quadros. Cada clique vale na hora e já fica salvo.
/// </summary>
public sealed class OptionsWindow : GameWindow
{
    private const float Width = 430, Inner = Width - 24, Gap = 6, RowHeight = 30;

    private readonly List<Action> _refresh = new();
    private readonly Label _summary;

    /// <summary>Uma opção mudou (já salva): quem escuta põe em vigor na cena.</summary>
    public event Action? Changed;

    public OptionsWindow(Vector2 position) : base("Opções", new Vector2(Width, 400), position)
    {
        Heading("Qualidade dos gráficos", 0);
        Choice(0, Inner, 22, GraphicsSettings.Levels.Select(level => level.Name).ToArray(),
            () => (int)GraphicsSettings.Quality, index => GraphicsSettings.Quality = (GraphicsQuality)index);

        _summary = UiStyle.Label("", 12, UiStyle.TextDim);
        _summary.Name = "Summary";
        _summary.Position = new Vector2(0, 58);
        _summary.Size = new Vector2(Inner, 50);
        _summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Body.AddChild(_summary);
        _refresh.Add(() => _summary.Text = GraphicsSettings.Level.Summary);

        const float side = 204;
        Heading("Tela", 122);
        Choice(side, Inner - side, 116, new[] { "Janela", "Tela cheia" },
            () => GraphicsSettings.Fullscreen ? 1 : 0, index => GraphicsSettings.Fullscreen = index == 1);
        Heading("Sincronia vertical", 160);
        Choice(side, Inner - side, 154, new[] { "Desligada", "Ligada" },
            () => GraphicsSettings.VSync ? 1 : 0, index => GraphicsSettings.VSync = index == 1);
        Heading("Mostrar quadros por segundo", 198);
        Choice(side, Inner - side, 192, new[] { "Não", "Sim" },
            () => GraphicsSettings.ShowFps ? 1 : 0, index => GraphicsSettings.ShowFps = index == 1);

        Heading("Limite de quadros por segundo", 236);
        Choice(0, Inner, 258, GraphicsSettings.FpsLimits.Select(limit => limit == 0 ? "Sem limite" : limit.ToString()).ToArray(),
            () => Array.IndexOf(GraphicsSettings.FpsLimits, GraphicsSettings.FpsLimit), index => GraphicsSettings.FpsLimit = GraphicsSettings.FpsLimits[index]);

        var note = UiStyle.Label("Vale na hora e fica salvo neste computador.", 12, UiStyle.TextDim);
        note.Position = new Vector2(0, 300);
        Body.AddChild(note);
        var adapter = UiStyle.Label($"Placa de vídeo: {RenderingServer.GetVideoAdapterName()}", 12, UiStyle.TextDim);
        adapter.Name = "Adapter";
        adapter.Position = new Vector2(0, 320);
        adapter.Size = new Vector2(Inner, 18);
        adapter.ClipText = true;
        Body.AddChild(adapter);

        Refresh();
    }

    protected override void OnOpened() => Refresh();

    private void Refresh()
    {
        foreach (var refresh in _refresh) refresh();
    }

    private void Heading(string text, float y)
    {
        var label = UiStyle.Label(text, 13, UiStyle.Text);
        label.Position = new Vector2(0, y);
        Body.AddChild(label);
    }

    /// <summary>Fileira de botões em que um fica marcado (o valor atual); clicar em outro troca, salva e avisa.</summary>
    private void Choice(float x, float width, float y, string[] names, Func<int> current, Action<int> choose)
    {
        var buttonWidth = (width - Gap * (names.Length - 1)) / names.Length;
        var buttons = new Button[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            var index = i;
            var button = UiStyle.Button(names[i], 13);
            button.Name = $"Choice_{names[i]}";
            button.Position = new Vector2(x + i * (buttonWidth + Gap), y);
            button.Size = new Vector2(buttonWidth, RowHeight);
            button.Pressed += () =>
            {
                if (current() == index) return;
                choose(index);
                GraphicsSettings.Save();
                Refresh();
                Changed?.Invoke();
            };
            Body.AddChild(button);
            buttons[i] = button;
        }
        _refresh.Add(() =>
        {
            var chosen = current();
            for (var i = 0; i < buttons.Length; i++)
            {
                var on = i == chosen;
                buttons[i].AddThemeStyleboxOverride("normal", on ? UiStyle.Fill(UiStyle.GoldDim) : UiStyle.Slot());
                buttons[i].AddThemeStyleboxOverride("hover", on ? UiStyle.Fill(UiStyle.GoldDim) : UiStyle.Slot(highlighted: true));
                buttons[i].AddThemeColorOverride("font_color", on ? Colors.White : UiStyle.Text);
            }
        });
    }
}
