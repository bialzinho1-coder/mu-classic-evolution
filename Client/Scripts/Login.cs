using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MuClassicEvolution.Server.Persistence;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de entrada — a primeira tela do jogo desde a decisão #134. Entra com usuário e senha ou cria a conta
/// ali mesmo; se o servidor desta máquina estiver desligado, liga ele sozinho (<see cref="LocalServer"/>).
/// Tudo que o personagem fizer depois de entrar por aqui fica salvo no servidor. "Jogar sem conta" abre o
/// modo offline de antes, que não salva nada.
/// </summary>
public partial class Login : Control
{
    [Export] public string ServerHost { get; set; } = LocalServer.Host;
    [Export] public int ServerPort { get; set; } = LocalServer.Port;
    [Export] public ushort ProtocolVersion { get; set; } = 1;

    /// <summary>
    /// Chave pública do servidor em hexadecimal, pra um servidor em outra máquina. Vazio = servidor desta
    /// máquina: a chave é lida do arquivo que ele grava (<see cref="ServerConnection.LocalServerPublicKey"/>).
    /// </summary>
    [Export] public string ServerIdentityPublicKeyHex { get; set; } = "";

    private LineEdit _userField = null!;
    private LineEdit _passField = null!;
    private LineEdit _againField = null!;
    private Button _enterButton = null!;
    private Button _toggleButton = null!;
    private Button _offlineButton = null!;
    private Label _subtitle = null!;
    private Label _serverLabel = null!;
    private Label _status = null!;

    private bool _creating;
    private bool _busy;
    private Task<(bool Ok, string Message)>? _serverReady;
    private ServerConnection? _connection;

    private bool IsLocalServer => ServerHost is "127.0.0.1" or "localhost" && ServerPort == LocalServer.Port;

    public override void _Ready()
    {
        GraphicsSettings.Apply(this); // opções salvas (tela cheia, sincronia, qualidade) já na tela de entrada
        var box = StartUi.Frame(this, "MU Classic Evolution", "");
        _subtitle = box.GetNode<Label>("Subtitle");

        _serverLabel = UiStyle.Label("", 12, UiStyle.TextDim);
        _serverLabel.Name = "ServerLabel";
        _serverLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _serverLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        box.AddChild(_serverLabel);

        _userField = StartUi.Field("UserField", "Usuário", maxLength: AccountRules.UsernameMax);
        _passField = StartUi.Field("PassField", "Senha", secret: true, maxLength: AccountRules.PasswordMax);
        _againField = StartUi.Field("PassAgainField", "Repita a senha", secret: true, maxLength: AccountRules.PasswordMax);
        box.AddChild(_userField);
        box.AddChild(_passField);
        box.AddChild(_againField);

        _enterButton = StartUi.Button("EnterButton", "");
        _toggleButton = StartUi.Button("ToggleButton", "", small: true);
        _status = StartUi.Status();
        _offlineButton = StartUi.Button("OfflineButton", "Jogar sem conta (offline — não salva o progresso)", small: true);
        box.AddChild(_enterButton);
        box.AddChild(_toggleButton);
        box.AddChild(_status);
        box.AddChild(new HSeparator());
        box.AddChild(_offlineButton);

        _enterButton.Pressed += () => _ = SubmitAsync();
        _toggleButton.Pressed += () => SetCreating(!_creating);
        _offlineButton.Pressed += PlayOffline;
        _userField.TextSubmitted += _ => _passField.GrabFocus();
        _passField.TextSubmitted += text => { if (_creating) _againField.GrabFocus(); else _ = SubmitAsync(); };
        _againField.TextSubmitted += text => { _ = SubmitAsync(); };

        _userField.Text = StartUi.Recall("usuario");
        SetCreating(false);
        (_userField.Text == "" ? _userField : _passField).GrabFocus();

        _serverReady = PrepareServerAsync();
    }

    private void SetCreating(bool creating)
    {
        _creating = creating;
        _subtitle.Text = creating ? "Crie a sua conta" : "Entre com a sua conta";
        _againField.Visible = creating;
        _enterButton.Text = creating ? "Criar conta e entrar" : "Entrar";
        _toggleButton.Text = creating ? "Já tenho conta" : "Não tem conta? Criar conta";
        StartUi.Say(_status, creating ? $"{AccountRules.UsernameHint}\n{AccountRules.PasswordHint}" : "");
    }

    /// <summary>Confere se o servidor está atendendo e, sendo o desta máquina e estando desligado, liga.</summary>
    private async Task<(bool Ok, string Message)> PrepareServerAsync()
    {
        if (await LocalServer.IsListeningAsync(ServerHost, ServerPort))
        {
            _serverLabel.Text = "Servidor ligado.";
            return (true, "");
        }

        if (!IsLocalServer || !LocalServer.Available)
        {
            _serverLabel.Text = "Servidor desligado.";
            return (false, $"O servidor em {ServerHost}:{ServerPort} não está respondendo.");
        }

        LocalServer.StopWhenTheGameCloses(GetTree());
        var result = await LocalServer.StartAsync(text => _serverLabel.Text = text);
        if (!IsInsideTree()) return result;
        _serverLabel.Text = result.Ok ? "Servidor ligado." : "Servidor desligado.";
        if (!result.Ok && !_busy) StartUi.Say(_status, result.Message, ok: false);
        return result;
    }

    private async Task SubmitAsync()
    {
        if (_busy) return;
        var (username, password) = (_userField.Text.Trim(), _passField.Text);

        var problem = _creating
            ? AccountRules.UsernameProblem(username) ?? AccountRules.PasswordProblem(password) ?? (password != _againField.Text ? "As duas senhas não são iguais." : null)
            : username == "" ? "Digite o usuário." : password == "" ? "Digite a senha." : null;
        if (problem is not null)
        {
            StartUi.Say(_status, problem, ok: false);
            return;
        }

        SetBusy(true);
        try
        {
            StartUi.Say(_status, "Esperando o servidor...");
            var ready = await (_serverReady ?? PrepareServerAsync());
            if (!ready.Ok)
            {
                _serverReady = null; // a próxima tentativa confere (e liga) de novo
                StartUi.Say(_status, ready.Message, ok: false);
                return;
            }

            var key = string.IsNullOrWhiteSpace(ServerIdentityPublicKeyHex)
                ? (IsLocalServer ? ServerConnection.LocalServerPublicKey() : null)
                : Convert.FromHexString(ServerIdentityPublicKeyHex.Trim());
            if (key is null)
            {
                StartUi.Say(_status, "Não achei a chave do servidor. Feche o servidor e abra o jogo de novo (ele liga o servidor sozinho).", ok: false);
                return;
            }

            StartUi.Say(_status, "Conectando...");
            _connection?.Dispose();
            _connection = new ServerConnection { KnownServerPublicKey = key };
            var (connected, connectMessage) = await _connection.ConnectAsync(ServerHost, ServerPort, ProtocolVersion);
            if (!connected)
            {
                _serverReady = null;
                StartUi.Say(_status, connectMessage, ok: false);
                return;
            }

            if (_creating)
            {
                StartUi.Say(_status, "Criando a conta...");
                var (created, createMessage) = await _connection.SendRegisterAsync(username, password);
                if (!created)
                {
                    StartUi.Say(_status, createMessage, ok: false);
                    return;
                }
            }

            StartUi.Say(_status, "Entrando...");
            var (loggedIn, loginMessage, characters) = await _connection.SendLoginAsync(username, password);
            if (!loggedIn)
            {
                StartUi.Say(_status, loginMessage, ok: false);
                return;
            }

            StartUi.Remember("usuario", username);
            GameSession.Characters = characters;
            GameSession.Connection = _connection; // a conexão passa pra sessão: não descartar ao sair da tela
            _connection = null;
            GetTree().ChangeSceneToFile(characters.Count == 0 ? "res://Scenes/CharacterCreate.tscn" : "res://Scenes/CharacterSelect.tscn");
        }
        catch (Exception e)
        {
            _serverReady = null;
            StartUi.Say(_status, "A conexão com o servidor caiu: " + e.Message, ok: false);
        }
        finally
        {
            if (IsInsideTree()) SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _enterButton.Disabled = busy;
        _toggleButton.Disabled = busy;
        _offlineButton.Disabled = busy;
    }

    private void PlayOffline()
    {
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        GameSession.Characters = new List<(string Name, byte ClassId, int Level)>();
        GameSession.ActiveCharacterName = "";
        GameSession.ActiveCharacterClass = 1;
        (GameSession.MapId, GameSession.MapName, GameSession.PositionX, GameSession.PositionY) = (0, "", 0, 0);
        GetTree().ChangeSceneToFile("res://Scenes/Game.tscn");
    }

    public override void _ExitTree()
    {
        // Só descarta se a conexão não foi passada pra sessão (entrada falhou ou não foi tentada).
        _connection?.Dispose();
    }
}
