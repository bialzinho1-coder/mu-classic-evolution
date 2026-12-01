using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de criação de personagem. Precisa de uma conexão já autenticada em
/// <see cref="GameSession.Connection"/> (login feito na tela anterior) — o servidor associa a
/// sessão ao socket, não a cada pacote (ver Server/src/.../GameTcpListener.cs).
/// </summary>
public partial class CharacterCreate : Control
{
    // Mantido em sincronia manualmente com Server/src/MuClassicEvolution.Server.Persistence/CharacterClass.cs
    // (decisão #13/#23) — Client e Server são independentes, não compartilham esse enum.
    private static readonly (string Name, byte Id)[] Classes =
    {
        ("Dark Knight", 1), ("Dark Wizard", 2), ("Fairy Elf", 3), ("Magic Gladiator", 4),
        ("Dark Lord", 5), ("Summoner", 6), ("Rage Fighter", 7), ("Grow Lancer", 8),
        ("Rune Mage", 9), ("Slayer", 10), ("Gun Crusher", 11), ("White Wizard", 12),
        ("Illusion Knight", 13), ("Alchemist", 14), ("Crusader", 15),
    };

    private LineEdit _nameField = null!;
    private OptionButton _classOption = null!;
    private Button _createButton = null!;
    private Button _backButton = null!;
    private Label _statusLabel = null!;

    public override void _Ready()
    {
        _nameField = GetNode<LineEdit>("%NameField");
        _classOption = GetNode<OptionButton>("%ClassOption");
        _createButton = GetNode<Button>("%CreateButton");
        _backButton = GetNode<Button>("%BackButton");
        _statusLabel = GetNode<Label>("%StatusLabel");

        foreach (var (name, id) in Classes)
        {
            // Decisão #81: MG e DL mostram o nível que a conta precisa ter (o servidor confere).
            var unlock = MuClassicEvolution.Server.Persistence.ClassUnlockRules.RequiredLevel((MuClassicEvolution.Server.Persistence.CharacterClass)id);
            _classOption.AddItem(unlock is { } level ? $"{name} (conta com nível {level})" : name);
        }

        _createButton.Pressed += OnCreatePressed;
        _backButton.Pressed += OnBackPressed;
    }

    private async void OnCreatePressed()
    {
        if (GameSession.Connection is null)
        {
            _statusLabel.Text = "Sem conexão autenticada — volte e faça login novamente.";
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        _createButton.Disabled = true;
        var classId = Classes[_classOption.Selected].Id;

        var (success, message, _) = await GameSession.Connection.SendCharacterCreateAsync(_nameField.Text, classId);

        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
        _createButton.Disabled = false;

        if (success)
        {
            GameSession.Characters.Add((_nameField.Text, classId, 1));
            GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
        }
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
    }
}
