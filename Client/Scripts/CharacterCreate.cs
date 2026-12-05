using System;
using System.Linq;
using Godot;
using MuClassicEvolution.Server.Persistence;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de criar personagem (decisão #134): nome, classe e já entra no jogo. O servidor é quem valida e cria
/// (nome único, 4 a 10 letras/números, limite por conta, classes que se liberam por nível — decisão #81); o
/// personagem nasce no nível 1 com os atributos, o kit e a habilidade inicial da classe, e tudo que ele fizer
/// dali em diante fica salvo. Precisa da conexão já autenticada em <see cref="GameSession.Connection"/>.
/// </summary>
public partial class CharacterCreate : Control
{
    private LineEdit _nameField = null!;
    private Label _about = null!;
    private Button _createButton = null!;
    private Button _backButton = null!;
    private Label _status = null!;
    private readonly System.Collections.Generic.Dictionary<CharacterClass, Button> _classButtons = new();
    private CharacterClass _class = CharacterClass.DarkKnight;
    private bool _busy;

    public override void _Ready()
    {
        var box = StartUi.Frame(this, "Criar personagem", "Escolha o nome e a classe", width: 520);

        _nameField = StartUi.Field("NameField", "Nome do personagem (4 a 10 letras ou números)", maxLength: 10);
        box.AddChild(_nameField);

        var highest = GameSession.Characters.Count == 0 ? 0 : GameSession.Characters.Max(c => c.Level);
        foreach (var (characterClass, _) in ClassInfo.Creatable)
        {
            var name = ClassInfo.Name((byte)characterClass);
            var locked = ClassUnlockRules.Problem(characterClass, highest) is not null;
            var button = StartUi.Button($"Class{(int)characterClass}", locked ? $"{name}  —  conta com um personagem nível {ClassUnlockRules.RequiredLevel(characterClass)}" : name);
            button.Disabled = locked;
            var picked = characterClass;
            button.Pressed += () => Pick(picked);
            _classButtons[characterClass] = button;
            box.AddChild(button);
        }

        _about = UiStyle.Label("", 14, UiStyle.Text);
        _about.Name = "About";
        _about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _about.CustomMinimumSize = new Vector2(0, 84);
        box.AddChild(_about);

        _createButton = StartUi.Button("CreateButton", "Criar e entrar no jogo");
        _status = StartUi.Status();
        _backButton = StartUi.Button("BackButton", "Voltar", small: true);
        box.AddChild(_createButton);
        box.AddChild(_status);
        box.AddChild(new HSeparator());
        box.AddChild(_backButton);

        _createButton.Pressed += () => _ = CreateAsync();
        _nameField.TextSubmitted += text => { _ = CreateAsync(); };
        _nameField.TextChanged += text => StartUi.Say(_status, "");
        _backButton.Pressed += () => GetTree().ChangeSceneToFile(GameSession.Connection is null ? "res://Scenes/Login.tscn" : "res://Scenes/CharacterSelect.tscn");

        Pick(_class);
        _nameField.GrabFocus();
    }

    private void Pick(CharacterClass characterClass)
    {
        _class = characterClass;
        foreach (var (c, button) in _classButtons)
        {
            // A classe escolhida fica acesa: fundo mais claro, filete e letra dourados.
            var chosen = c == characterClass;
            var box = UiStyle.Slot(highlighted: chosen);
            if (chosen) box.BgColor = UiStyle.StoneLight;
            button.AddThemeStyleboxOverride("normal", box);
            button.AddThemeColorOverride("font_color", chosen ? UiStyle.Gold : UiStyle.Text);
        }
        var stats = ClassBaseStatsTable.Values[characterClass];
        var about = ClassInfo.Creatable.First(c => c.Class == characterClass).About;
        var command = stats.Command > 0 ? $"  ·  Comando {stats.Command}" : "";
        _about.Text = $"{about}\nForça {stats.Strength}  ·  Agilidade {stats.Agility}  ·  Vitalidade {stats.Vitality}  ·  Energia {stats.Energy}{command}\n" +
                      $"Começa no nível 1 em {ClassInfo.StartTown(characterClass)}, com {stats.PointsPerLevel} pontos por nível.";
    }

    private async System.Threading.Tasks.Task CreateAsync()
    {
        if (_busy) return;
        if (GameSession.Connection is null)
        {
            StartUi.Say(_status, "Sem conexão — volte e entre na conta de novo.", ok: false);
            return;
        }

        var name = _nameField.Text.Trim();
        if (name.Length is < 4 or > 10 || !name.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9'))
        {
            StartUi.Say(_status, "Nome: 4 a 10 letras ou números, sem espaços, acentos ou símbolos.", ok: false);
            return;
        }

        _busy = true;
        _createButton.Disabled = true;
        StartUi.Say(_status, "Criando...");
        try
        {
            var classId = (byte)_class;
            var (success, message, _) = await GameSession.Connection.SendCharacterCreateAsync(name, classId);
            if (!success)
            {
                StartUi.Say(_status, message, ok: false);
                return;
            }

            GameSession.Characters.Add((name, classId, 1));
            StartUi.Say(_status, $"{name} criado. Entrando...", ok: true);
            if (await CharacterSelect.EnterWorldAsync(name, classId) is { } problem)
            {
                // Criou, mas não entrou: a tela de escolher mostra o personagem e deixa tentar de novo.
                StartUi.Say(_status, problem, ok: false);
                GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
                return;
            }
            GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
        }
        catch (Exception e)
        {
            StartUi.Say(_status, "A conexão com o servidor caiu: " + e.Message, ok: false);
        }
        finally
        {
            _busy = false;
            if (IsInsideTree()) _createButton.Disabled = false;
        }
    }
}
