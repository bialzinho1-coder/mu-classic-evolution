using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Tela de mundo — esqueleto da primeira movimentação real. Sem mapas/sprites de verdade
/// ainda (nenhum asset do Mu-Linux é usado, decisão #9); o "mapa" é só uma área retangular
/// de cor sólida e o personagem é um quadrado colorido, só para validar o fluxo de
/// movimentação cliente-servidor de ponta a ponta.
/// </summary>
public partial class World : Control
{
    private const int MoveStep = 20;
    private const float RenderScale = 0.5f; // mapa provisório 0-999 → viewport ~500px

    private Label _mapLabel = null!;
    private Label _statusLabel = null!;
    private Control _playerAvatar = null!;
    private Button _exitButton = null!;

    public override void _Ready()
    {
        _mapLabel = GetNode<Label>("%MapLabel");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _playerAvatar = GetNode<Control>("%PlayerAvatar");
        _exitButton = GetNode<Button>("%ExitButton");

        _mapLabel.Text = $"{GameSession.MapName} (mapa #{GameSession.MapId}) — {GameSession.ActiveCharacterName}";
        UpdateAvatarPosition();

        _exitButton.Pressed += OnExitPressed;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (GameSession.Connection is null)
            return;

        var direction = Vector2I.Zero;
        if (Input.IsActionJustPressed("ui_up")) direction.Y -= 1;
        if (Input.IsActionJustPressed("ui_down")) direction.Y += 1;
        if (Input.IsActionJustPressed("ui_left")) direction.X -= 1;
        if (Input.IsActionJustPressed("ui_right")) direction.X += 1;

        if (direction != Vector2I.Zero)
        {
            _ = MoveAsync(direction);
        }
    }

    private async System.Threading.Tasks.Task MoveAsync(Vector2I direction)
    {
        if (GameSession.Connection is null)
            return;

        var targetX = GameSession.PositionX + direction.X * MoveStep;
        var targetY = GameSession.PositionY + direction.Y * MoveStep;

        var (success, message, actualX, actualY) = await GameSession.Connection.SendMoveAsync(targetX, targetY);

        if (success)
        {
            GameSession.PositionX = actualX;
            GameSession.PositionY = actualY;
            UpdateAvatarPosition();
            _statusLabel.Text = $"Posição: ({actualX}, {actualY})";
            _statusLabel.Modulate = Colors.White;
        }
        else
        {
            _statusLabel.Text = message;
            _statusLabel.Modulate = Colors.Orange;
        }
    }

    private void UpdateAvatarPosition()
    {
        _playerAvatar.Position = new Vector2(GameSession.PositionX * RenderScale, GameSession.PositionY * RenderScale);
    }

    private void OnExitPressed()
    {
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        GetTree().ChangeSceneToFile("res://Scenes/Login.tscn");
    }
}
