using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Opções de gráfico dentro do jogo: a tecla O (ou o botão "Opções" do canto) abre a janela; cada escolha
/// vale na hora nesta cena (ambiente, sol, tela) e fica salva neste computador. Ver <see cref="GraphicsSettings"/>.
/// </summary>
public partial class Game
{
    private OptionsWindow _optionsWindow = null!;

    private void BuildOptions()
    {
        _optionsWindow = new OptionsWindow(new Vector2(GetViewport().GetVisibleRect().Size.X / 2 - 215, 60));
        _optionsWindow.Changed += ApplyGraphics;
        _hud.AddWindow(_optionsWindow);
        _hud.OptionsPressed += () => _optionsWindow.Toggle();
        _hud.SetFpsVisible(GraphicsSettings.ShowFps);
    }

    private void ApplyGraphics()
    {
        GraphicsSettings.Apply(this);
        _hud.SetFpsVisible(GraphicsSettings.ShowFps);
    }
}
