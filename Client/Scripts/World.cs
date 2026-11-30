using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
    private const float World3DScale = 0.015f; // unidades lógicas (0-999) → unidades 3D (~0-15)

    // Espelha Server/src/MuClassicEvolution.Server.Persistence/MonsterCatalog.cs (só Lorencia
    // tem spawns definidos por ora — ver pendência em Documentation/DECISIONS.md).
    private static readonly (int SpawnId, string Name)[] LorenciaSpawns =
    {
        (0, "Bull Fighter"), (1, "Hound"), (2, "Spider"),
    };

    private Label _mapLabel = null!;
    private Label _statusLabel = null!;
    private Control _playerAvatar = null!;
    private Node3D _worldModel = null!;
    private AnimationPlayer? _worldAnimPlayer;
    private Camera3D _worldCamera = null!;
    private Vector3 _cameraOffset;
    private Button _exitButton = null!;
    private VBoxContainer _monsterButtonsContainer = null!;
    private Button _inventoryButton = null!;
    private ItemList _inventoryList = null!;
    private Button _equipButton = null!;
    private Button _unequipButton = null!;
    private LineEdit _guildNameField = null!;
    private Button _foundGuildButton = null!;
    private Button _guildInfoButton = null!;
    private LineEdit _guildTargetField = null!;
    private Button _inviteButton = null!;
    private Button _kickButton = null!;
    private Button _leaveGuildButton = null!;
    private Button _enterBloodCastleButton = null!;
    private Button _enterDevilSquareButton = null!;
    private Button _enterChaosCastleButton = null!;
    private Button _exitEventButton = null!;
    private LineEdit _pvpTargetField = null!;
    private Button _attackPlayerButton = null!;
    private Label _statsLabel = null!;

    // Espelha Server/src/.../Persistence/Item.cs — guarda só o necessário para as ações da UI.
    private List<(Guid ItemId, int TemplateId, string TemplateName, int UpgradeLevel, bool IsExcellent, int EquippedSlot)> _inventoryItems = new();

    public override void _Ready()
    {
        _mapLabel = GetNode<Label>("%MapLabel");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _playerAvatar = GetNode<Control>("%PlayerAvatar");
        _worldModel = GetNode<Node3D>("%DarkKnightModel");
        _worldCamera = GetNode<Camera3D>("%Camera3D");
        _worldAnimPlayer = _worldModel.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        _cameraOffset = _worldCamera.Position - _worldModel.Position;
        if (_worldAnimPlayer is not null)
        {
            // O importador do Godot não sabe quais clipes devem repetir — define isso
            // explicitamente aqui (Idle/Walk em loop; Attack/Hit/Death tocam uma vez e voltam
            // pro Idle via OnWorldAnimationFinished).
            SetLoop("Idle", loop: true);
            SetLoop("Walk", loop: true);
            SetLoop("Attack", loop: false);
            SetLoop("Hit", loop: false);
            SetLoop("Death", loop: false);

            _worldAnimPlayer.AnimationFinished += OnWorldAnimationFinished;
            _worldAnimPlayer.Play("Idle");
        }
        _exitButton = GetNode<Button>("%ExitButton");
        _monsterButtonsContainer = GetNode<VBoxContainer>("%MonsterButtonsContainer");
        _inventoryButton = GetNode<Button>("%InventoryButton");
        _inventoryList = GetNode<ItemList>("%InventoryList");
        _equipButton = GetNode<Button>("%EquipButton");
        _unequipButton = GetNode<Button>("%UnequipButton");

        _inventoryButton.Pressed += () => _ = RefreshInventoryAsync();
        _equipButton.Pressed += () => _ = EquipSelectedAsync(equip: true);
        _unequipButton.Pressed += () => _ = EquipSelectedAsync(equip: false);

        _guildNameField = GetNode<LineEdit>("%GuildNameField");
        _foundGuildButton = GetNode<Button>("%FoundGuildButton");
        _guildInfoButton = GetNode<Button>("%GuildInfoButton");
        _guildTargetField = GetNode<LineEdit>("%GuildTargetField");
        _inviteButton = GetNode<Button>("%InviteButton");
        _kickButton = GetNode<Button>("%KickButton");
        _leaveGuildButton = GetNode<Button>("%LeaveGuildButton");

        _foundGuildButton.Pressed += () => _ = RunGuildActionAsync(() => GameSession.Connection!.SendCreateGuildAsync(_guildNameField.Text));
        _guildInfoButton.Pressed += () => _ = ShowGuildInfoAsync();
        _inviteButton.Pressed += () => _ = RunGuildActionAsync(() => GameSession.Connection!.SendInviteToGuildAsync(_guildTargetField.Text));
        _kickButton.Pressed += () => _ = RunGuildActionAsync(() => GameSession.Connection!.SendKickFromGuildAsync(_guildTargetField.Text));
        _leaveGuildButton.Pressed += () => _ = RunGuildActionAsync(() => GameSession.Connection!.SendLeaveGuildAsync());

        _enterBloodCastleButton = GetNode<Button>("%EnterBloodCastleButton");
        _enterDevilSquareButton = GetNode<Button>("%EnterDevilSquareButton");
        _enterChaosCastleButton = GetNode<Button>("%EnterChaosCastleButton");
        _exitEventButton = GetNode<Button>("%ExitEventButton");
        _pvpTargetField = GetNode<LineEdit>("%PvpTargetField");
        _attackPlayerButton = GetNode<Button>("%AttackPlayerButton");

        _enterBloodCastleButton.Pressed += () => _ = EnterEventAsync(1);
        _enterDevilSquareButton.Pressed += () => _ = EnterEventAsync(2);
        _enterChaosCastleButton.Pressed += () => _ = EnterEventAsync(3);
        _exitEventButton.Pressed += () => _ = ExitEventAsync();
        _attackPlayerButton.Pressed += () => _ = AttackPlayerAsync();

        // Decisão #59 — distribuição de pontos de atributo (1 ponto por clique).
        _statsLabel = GetNode<Label>("%StatsLabel");
        GetNode<Button>("%AddStrButton").Pressed += () => _ = AllocatePointAsync(1);
        GetNode<Button>("%AddAgiButton").Pressed += () => _ = AllocatePointAsync(2);
        GetNode<Button>("%AddVitButton").Pressed += () => _ = AllocatePointAsync(3);
        GetNode<Button>("%AddEneButton").Pressed += () => _ = AllocatePointAsync(4);
        GetNode<Button>("%AddCmdButton").Pressed += () => _ = AllocatePointAsync(5);
        GetNode<Button>("%RefreshStatsButton").Pressed += () => _ = RefreshStatsAsync();
        _ = RefreshStatsAsync();

        _mapLabel.Text = $"{GameSession.MapName} (mapa #{GameSession.MapId}) — {GameSession.ActiveCharacterName}";
        UpdateAvatarPosition();
        UpdateModelPosition();

        _exitButton.Pressed += OnExitPressed;

        if (GameSession.MapId == 1)
        {
            foreach (var (spawnId, name) in LorenciaSpawns)
            {
                var button = new Button { Text = $"Atacar {name}" };
                button.Pressed += () => _ = AttackAsync(spawnId, name);
                _monsterButtonsContainer.AddChild(button);
            }
        }
    }

    private async System.Threading.Tasks.Task AttackAsync(int spawnId, string monsterName)
    {
        if (GameSession.Connection is null)
            return;

        var result = await GameSession.Connection.SendAttackMonsterAsync(spawnId);

        if (!result.Success)
        {
            _statusLabel.Text = result.Message;
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        var tags = (result.WasCritical ? " [Crítico!]" : "") + (result.WasExcellent ? " [Excelente!]" : "");
        _statusLabel.Text = result.MonsterKilled
            ? $"{monsterName} derrotado!{tags} +{result.XpGained} XP, +{result.ZenGained} Zen." + (result.LeveledUp ? $" Subiu para o nível {result.NewLevel}!" : "")
            : $"{result.DamageDealt} de dano em {monsterName}{tags} ({result.MonsterRemainingHp}/{result.MonsterMaxHp} HP).";
        _statusLabel.Modulate = Colors.LightGreen;
        PlayWorldAnimation("Attack");

        if (result.MonsterKilled)
        {
            await RefreshStatsAsync();
        }
    }

    private async System.Threading.Tasks.Task RefreshStatsAsync()
    {
        if (GameSession.Connection is null)
        {
            _statsLabel.Text = "Atributos: modo de teste local (sem servidor)";
            return;
        }

        var (success, message, stats) = await GameSession.Connection.SendGetCharacterStatsAsync();
        if (success && stats is { } s)
        {
            ShowStats(s);
        }
        else
        {
            _statsLabel.Text = $"Atributos: {message}";
        }
    }

    private async System.Threading.Tasks.Task AllocatePointAsync(byte attribute)
    {
        if (GameSession.Connection is null)
        {
            _statusLabel.Text = "Distribuir pontos precisa do servidor (faça login pelo fluxo normal).";
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        var (success, message, stats) = await GameSession.Connection.SendAllocatePointsAsync(attribute, 1);
        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
        if (stats is { } s)
        {
            ShowStats(s);
        }
    }

    private void ShowStats(Network.CharacterStatsInfo s)
    {
        var xp = s.ExperienceToNextLevel > 0 ? $"{s.Experience}/{s.ExperienceToNextLevel}" : "máximo";
        var command = s.Command > 0 ? $" CMD {s.Command}" : "";
        _statsLabel.Text = $"Nv {s.Level} (XP {xp}) | STR {s.Strength} AGI {s.Agility} VIT {s.Vitality} ENE {s.Energy}{command} | Pontos livres: {s.FreePoints}";
    }

    private async System.Threading.Tasks.Task RefreshInventoryAsync()
    {
        if (GameSession.Connection is null)
            return;

        var (success, message, items) = await GameSession.Connection.SendGetInventoryAsync();
        if (!success)
        {
            _statusLabel.Text = message;
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        _inventoryItems = items;
        _inventoryList.Clear();
        foreach (var item in _inventoryItems)
        {
            var equippedTag = item.EquippedSlot != 0 ? " [Equipado]" : "";
            var excellentTag = item.IsExcellent ? " (Excelente)" : "";
            _inventoryList.AddItem($"{item.TemplateName} +{item.UpgradeLevel}{excellentTag}{equippedTag}");
        }
    }

    private async System.Threading.Tasks.Task EquipSelectedAsync(bool equip)
    {
        if (GameSession.Connection is null)
            return;

        var selected = _inventoryList.GetSelectedItems();
        if (selected.Length == 0)
        {
            _statusLabel.Text = "Selecione um item no inventário primeiro.";
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        var itemId = _inventoryItems[selected[0]].ItemId;
        var (success, message) = await GameSession.Connection.SendEquipItemAsync(itemId, equip);

        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;

        if (success)
        {
            await RefreshInventoryAsync();
        }
    }

    public override void _Input(InputEvent @event)
    {
        // _Input (não _UnhandledInput) de propósito: nessa tela de depuração tem muitos
        // Button/LineEdit que podem roubar o foco do teclado e engolir as setas pra navegação
        // de UI antes de chegarem no jogo — _Input roda antes disso, garantindo que mover o
        // personagem sempre funciona aqui, não importa o que esteja com foco.

        var direction = Vector2I.Zero;
        if (Input.IsActionJustPressed("ui_up")) direction.Y -= 1;
        if (Input.IsActionJustPressed("ui_down")) direction.Y += 1;
        if (Input.IsActionJustPressed("ui_left")) direction.X -= 1;
        if (Input.IsActionJustPressed("ui_right")) direction.X += 1;

        if (direction == Vector2I.Zero)
            return;

        // Consome o evento aqui — sem isso, a mesma tecla de seta continua se propagando pro
        // sistema de foco de UI do Godot depois, fazendo o destaque pular entre os botões da
        // tela de depuração ao mesmo tempo que o personagem se move.
        GetViewport().SetInputAsHandled();

        if (GameSession.Connection is null)
        {
            // Sem servidor conectado (ex.: rodando World.tscn direto via F5, decisão de
            // conveniência de teste) — move só localmente, pra poder testar o visual/animação
            // sem precisar do fluxo completo de login. Com conexão real, usa MoveAsync abaixo.
            GameSession.PositionX += direction.X * MoveStep;
            GameSession.PositionY += direction.Y * MoveStep;
            UpdateAvatarPosition();
            UpdateModelPosition();
            PlayWorldAnimation("Walk");
            _statusLabel.Text = $"[Teste local] Posição: ({GameSession.PositionX}, {GameSession.PositionY})";
            _statusLabel.Modulate = Colors.White;
            return;
        }

        _ = MoveAsync(direction);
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
            UpdateModelPosition();
            PlayWorldAnimation("Walk");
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

    private void UpdateModelPosition()
    {
        var newPosition = new Vector3(GameSession.PositionX * World3DScale, _worldModel.Position.Y, GameSession.PositionY * World3DScale);
        _worldModel.Position = newPosition;
        _worldCamera.Position = newPosition + _cameraOffset;
    }

    private void SetLoop(string animationName, bool loop)
    {
        var animation = _worldAnimPlayer?.GetAnimation(animationName);
        if (animation is not null)
        {
            animation.LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        }
    }

    private void PlayWorldAnimation(string name)
    {
        if (_worldAnimPlayer is null || !_worldAnimPlayer.HasAnimation(name))
            return;

        // Se já está tocando esse mesmo clipe, não reinicia — segurar ou apertar a seta várias
        // vezes seguidas gerava vários MoveAsync/PlayWorldAnimation("Walk") em sequência, e cada
        // Play() do zero cortava o ciclo de andar bem no começo, antes de passar da pose inicial
        // (parecia o personagem só balançando, sem andar de verdade).
        if (_worldAnimPlayer.CurrentAnimation == name && _worldAnimPlayer.IsPlaying())
            return;

        _worldAnimPlayer.Play(name);
    }

    private void OnWorldAnimationFinished(StringName animName)
    {
        if (animName != "Idle")
        {
            PlayWorldAnimation("Idle");
        }
    }

    private void OnExitPressed()
    {
        GameSession.Connection?.Dispose();
        GameSession.Connection = null;
        GetTree().ChangeSceneToFile("res://Scenes/Login.tscn");
    }

    private async System.Threading.Tasks.Task RunGuildActionAsync(Func<Task<(bool Success, string Message)>> action)
    {
        if (GameSession.Connection is null)
            return;

        var (success, message) = await action();
        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
    }

    private async System.Threading.Tasks.Task ShowGuildInfoAsync()
    {
        if (GameSession.Connection is null)
            return;

        var (success, message, inGuild, guildName, notice, members) = await GameSession.Connection.SendGetGuildInfoAsync();
        if (!success || !inGuild)
        {
            _statusLabel.Text = message;
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        var memberLines = string.Join(", ", members.ConvertAll(m => $"{m.Name}{(m.IsMaster ? " [Master]" : "")} (nv.{m.Level})"));
        _statusLabel.Text = $"Guilda {guildName}: {memberLines}";
        _statusLabel.Modulate = Colors.LightGreen;
    }

    private async Task EnterEventAsync(byte eventType)
    {
        if (GameSession.Connection is null)
            return;

        var (success, message, mapId) = await GameSession.Connection.SendEnterEventAsync(eventType);
        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
        if (success)
        {
            GameSession.MapId = mapId;
        }
    }

    private async Task ExitEventAsync()
    {
        if (GameSession.Connection is null)
            return;

        var (success, message) = await GameSession.Connection.SendExitEventAsync();
        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
    }

    private async Task AttackPlayerAsync()
    {
        if (GameSession.Connection is null)
            return;

        var (success, message, _, _) = await GameSession.Connection.SendAttackPlayerAsync(_pvpTargetField.Text);
        _statusLabel.Text = message;
        _statusLabel.Modulate = success ? Colors.LightGreen : Colors.Orange;
    }
}
