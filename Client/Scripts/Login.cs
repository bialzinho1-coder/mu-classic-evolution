using System;
using Godot;
using MUClassicEvolution.Client.Network;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de login — esqueleto da Etapa 5. Testa a conexão/handshake do protocolo com o
/// GameServer (Etapa 4); ainda não há opcode de autenticação definido (ver pendências em
/// Documentation/PROTOCOL.md), então "conectar" aqui só valida o transporte seguro, não
/// autentica a conta de verdade ainda.
/// </summary>
public partial class Login : Control
{
    [Export] public string ServerHost { get; set; } = "127.0.0.1";
    [Export] public int ServerPort { get; set; } = 55901;
    [Export] public ushort ProtocolVersion { get; set; } = 1;

    /// <summary>
    /// Chave pública de identidade do servidor, em hex, exibida no log do servidor ao iniciar.
    /// Preenchimento manual temporário — pinning de produção ainda é uma pendência de
    /// infraestrutura (ver Documentation/PROTOCOL.md).
    /// </summary>
    [Export] public string ServerIdentityPublicKeyHex { get; set; } = "";

    private LineEdit _usernameField = null!;
    private LineEdit _passwordField = null!;
    private Button _connectButton = null!;
    private Button _skipToCharacterSelectButton = null!;
    private Label _statusLabel = null!;

    private ServerConnection? _connection;

    public override void _Ready()
    {
        _usernameField = GetNode<LineEdit>("%UsernameField");
        _passwordField = GetNode<LineEdit>("%PasswordField");
        _connectButton = GetNode<Button>("%ConnectButton");
        _skipToCharacterSelectButton = GetNode<Button>("%SkipToCharacterSelectButton");
        _statusLabel = GetNode<Label>("%StatusLabel");

        _connectButton.Pressed += OnConnectPressed;
        _skipToCharacterSelectButton.Pressed += OnSkipToCharacterSelectPressed;
    }

    private async void OnConnectPressed()
    {
        _connectButton.Disabled = true;
        _statusLabel.Text = $"Conectando a {ServerHost}:{ServerPort}...";

        _connection?.Dispose();
        _connection = new ServerConnection();

        if (!string.IsNullOrWhiteSpace(ServerIdentityPublicKeyHex))
        {
            _connection.KnownServerPublicKey = Convert.FromHexString(ServerIdentityPublicKeyHex);
        }

        var (connected, connectMessage) = await _connection.ConnectAsync(ServerHost, ServerPort, ProtocolVersion);

        if (!connected)
        {
            _statusLabel.Text = connectMessage;
            _statusLabel.Modulate = Colors.Orange;
            _connectButton.Disabled = false;
            return;
        }

        _statusLabel.Text = "Canal seguro estabelecido. Autenticando...";

        var (loginSuccess, loginMessage, characters) = await _connection.SendLoginAsync(
            _usernameField.Text, _passwordField.Text);

        _statusLabel.Text = loginMessage;
        _statusLabel.Modulate = loginSuccess ? Colors.LightGreen : Colors.Orange;
        _connectButton.Disabled = false;

        if (loginSuccess)
        {
            GameSession.Characters = characters;
            GameSession.Connection = _connection; // transfere a posse — não descartar em _ExitTree
            _connection = null;
            GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
        }
    }

    private void OnSkipToCharacterSelectPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
    }

    public override void _ExitTree()
    {
        // Só descarta se a conexão não foi transferida para a sessão (login falhou/não tentado).
        _connection?.Dispose();
    }
}
