using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de seleção de personagem — esqueleto da Etapa 5. Ainda não busca personagens reais
/// do servidor (não há opcode definido para isso, nem autenticação implementada); só mostra
/// a estrutura da tela, conforme escopo da Etapa 5.
/// </summary>
public partial class CharacterSelect : Control
{
    private ItemList _characterList = null!;
    private Button _backButton = null!;
    private Button _createCharacterButton = null!;
    private Button _enterWorldButton = null!;
    private Label _statusLabel = null!;

    public override void _Ready()
    {
        _characterList = GetNode<ItemList>("%CharacterList");
        _backButton = GetNode<Button>("%BackButton");
        _createCharacterButton = GetNode<Button>("%CreateCharacterButton");
        _enterWorldButton = GetNode<Button>("%EnterWorldButton");
        _statusLabel = GetNode<Label>("%StatusLabel");

        RefreshCharacterList();

        _backButton.Pressed += OnBackPressed;
        _createCharacterButton.Pressed += OnCreateCharacterPressed;
        _enterWorldButton.Pressed += OnEnterWorldPressed;
    }

    private void RefreshCharacterList()
    {
        _characterList.Clear();
        foreach (var c in GameSession.Characters)
        {
            _characterList.AddItem($"{c.Name} — Classe #{c.ClassId} — Nível {c.Level}");
        }
    }

    private async void OnEnterWorldPressed()
    {
        var selected = _characterList.GetSelectedItems();
        if (selected.Length == 0 || GameSession.Connection is null)
        {
            _statusLabel.Text = "Selecione um personagem (e esteja conectado) antes de entrar no mundo.";
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        var characterName = GameSession.Characters[selected[0]].Name;
        _enterWorldButton.Disabled = true;

        var (success, message, mapId, mapName, posX, posY) = await GameSession.Connection.SendEnterWorldAsync(characterName);

        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
        _enterWorldButton.Disabled = false;

        if (success)
        {
            GameSession.ActiveCharacterName = characterName;
            GameSession.ActiveCharacterClass = GameSession.Characters[selected[0]].ClassId;
            GameSession.MapId = mapId;
            GameSession.MapName = mapName;
            GameSession.PositionX = posX;
            GameSession.PositionY = posY;
            GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
        }
    }

    private void OnBackPressed()
    {
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        GetTree().ChangeSceneToFile("res://Scenes/Login.tscn");
    }

    private void OnCreateCharacterPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/CharacterCreate.tscn");
    }
}
