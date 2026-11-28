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

        var (success, message) = await _connection.ConnectAsync(ServerHost, ServerPort, ProtocolVersion);

        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
        _connectButton.Disabled = false;

        // TODO (pendência): quando o opcode de login existir, enviar usuário/senha cifrados
        // pelo canal já estabelecido e só então ir para a seleção de personagem.
    }

    private void OnSkipToCharacterSelectPressed()
    {
        GetTree().ChangeSceneToFile("res://Scenes/CharacterSelect.tscn");
    }

    public override void _ExitTree()
    {
        _connection?.Dispose();
    }
}
