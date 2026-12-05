using System;
using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de escolher personagem (decisão #134): a lista vem do servidor no login, com classe e nível de como o
/// personagem foi deixado. Enter ou dois cliques entram no jogo; o último personagem usado já vem marcado.
/// </summary>
public partial class CharacterSelect : Control
{
    public const int MaxCharacters = 5; // o mesmo limite do servidor (CharacterService)

    private ItemList _list = null!;
    private Button _enterButton = null!;
    private Button _createButton = null!;
    private Button _backButton = null!;
    private Label _status = null!;
    private bool _busy;

    public override void _Ready()
    {
        var box = StartUi.Frame(this, "Escolha o personagem", $"{GameSession.Characters.Count} de {MaxCharacters} personagens na conta");

        _list = new ItemList { Name = "CharacterList", CustomMinimumSize = new Vector2(0, 196), AllowReselect = true };
        _list.AddThemeFontSizeOverride("font_size", 17);
        _list.AddThemeColorOverride("font_color", UiStyle.Text);
        _list.AddThemeColorOverride("font_selected_color", UiStyle.Gold);
        _list.AddThemeConstantOverride("v_separation", 10);
        _list.AddThemeStyleboxOverride("panel", UiStyle.Slot());
        // O foco é desenhado por cima das linhas: só o filete, sem fundo, senão apaga o texto.
        var focus = UiStyle.Slot(highlighted: true);
        focus.DrawCenter = false;
        _list.AddThemeStyleboxOverride("focus", focus);
        _list.AddThemeColorOverride("font_hovered_color", UiStyle.Text);
        _list.AddThemeColorOverride("font_hovered_selected_color", UiStyle.Gold);
        _list.AddThemeStyleboxOverride("selected", UiStyle.Fill(UiStyle.StoneLight));
        _list.AddThemeStyleboxOverride("selected_focus", UiStyle.Fill(UiStyle.StoneLight));
        box.AddChild(_list);

        _enterButton = StartUi.Button("EnterWorldButton", "Entrar no jogo");
        _createButton = StartUi.Button("CreateCharacterButton", "Criar personagem");
        _status = StartUi.Status();
        _backButton = StartUi.Button("BackButton", "Sair da conta", small: true);
        box.AddChild(_enterButton);
        box.AddChild(_createButton);
        box.AddChild(_status);
        box.AddChild(new HSeparator());
        box.AddChild(_backButton);

        var remembered = StartUi.Recall("personagem");
        for (var i = 0; i < GameSession.Characters.Count; i++)
        {
            var c = GameSession.Characters[i];
            _list.AddItem($"  {c.Name}     {ClassInfo.Name(c.ClassId)}     Nível {c.Level}");
            if (c.Name == remembered) _list.Select(i);
        }
        if (_list.ItemCount > 0 && _list.GetSelectedItems().Length == 0) _list.Select(0);

        _enterButton.Disabled = _list.ItemCount == 0;
        if (GameSession.Characters.Count >= MaxCharacters)
        {
            _createButton.Disabled = true;
            _createButton.Text = $"Criar personagem (limite de {MaxCharacters} atingido)";
        }
        if (_list.ItemCount == 0) StartUi.Say(_status, "Esta conta ainda não tem personagem. Crie o primeiro.");

        _list.ItemActivated += index => { _ = EnterAsync(); };
        _enterButton.Pressed += () => _ = EnterAsync();
        _createButton.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/CharacterCreate.tscn");
        _backButton.Pressed += OnBackPressed;
        _list.GrabFocus();
    }

    private async System.Threading.Tasks.Task EnterAsync()
    {
        if (_busy) return;
        var selected = _list.GetSelectedItems();
        if (selected.Length == 0 || GameSession.Connection is null)
        {
            StartUi.Say(_status, GameSession.Connection is null ? "Sem conexão — saia da conta e entre de novo." : "Escolha um personagem.", ok: false);
            return;
        }

        var character = GameSession.Characters[selected[0]];
        _busy = true;
        _enterButton.Disabled = true;
        StartUi.Say(_status, $"Entrando com {character.Name}...");
        try
        {
            if (await EnterWorldAsync(character.Name, character.ClassId) is { } problem)
            {
                StartUi.Say(_status, problem, ok: false);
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
            if (IsInsideTree()) _enterButton.Disabled = false;
        }
    }

    /// <summary>
    /// Pede ao servidor pra entrar no mundo com o personagem e deixa a sessão pronta pra cena do jogo.
    /// Devolve o motivo da recusa, ou nulo se entrou. Usado também logo depois de criar um personagem.
    /// </summary>
    public static async System.Threading.Tasks.Task<string?> EnterWorldAsync(string name, byte classId)
    {
        if (GameSession.Connection is null) return "Sem conexão — saia da conta e entre de novo.";
        var (success, message, mapId, mapName, posX, posY) = await GameSession.Connection.SendEnterWorldAsync(name);
        if (!success) return message;

        GameSession.ActiveCharacterName = name;
        GameSession.ActiveCharacterClass = classId;
        GameSession.MapId = mapId;
        GameSession.MapName = mapName;
        GameSession.PositionX = posX;
        GameSession.PositionY = posY;
        StartUi.Remember("personagem", name);
        return null;
    }

    private void OnBackPressed()
    {
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        GetTree().ChangeSceneToFile("res://Scenes/Login.tscn");
    }
}
