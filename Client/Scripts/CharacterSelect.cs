using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de seleção de personagem — esqueleto da Etapa 5. Ainda não busca personagens reais
/// do servidor (não há opcode definido para isso, nem autenticação implementada); só mostra
/// a estrutura da tela, conforme escopo da Etapa 5.
/// </summary>
public partial class CharacterSelect : Control
{
    private Label _placeholderLabel = null!;
    private Button _backButton = null!;

    public override void _Ready()
    {
        _placeholderLabel = GetNode<Label>("%PlaceholderLabel");
        _backButton = GetNode<Button>("%BackButton");

        _placeholderLabel.Text = GameSession.Characters.Count == 0
            ? "Nenhum personagem nesta conta."
            : string.Join("\n", GameSession.Characters.ConvertAll(
                c => $"{c.Name} — Classe #{c.ClassId} — Nível {c.Level}"));

        _backButton.Pressed += OnBackPressed;
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/Login.tscn");
    }
}
