using System;
using System.Collections.Generic;
using Godot;

namespace MUClassicEvolution.Client;

/// <summary>
/// Cena jogável de Lorencia (decisão #60): personagem 3D com clique-pra-andar, câmera fixa
/// inclinada estilo MU, monstros clicáveis e HUD. Com servidor conectado, movimento e ataque
/// passam pelos opcodes reais (MoveRequest/AttackMonsterRequest); sem servidor (F5 direto),
/// roda em modo offline com uma simulação local simples, só pra testar o visual e o controle.
/// </summary>
public partial class Game : Node3D
{
    // 1 unidade lógica do servidor (mapa 0-999) = 0,12 m → o mapa inteiro tem 120 m, centrado na origem.
    private const float WorldScale = 0.12f;
    private const float MapHalfSize = 59f;
    private const float WalkSpeed = 4.5f;
    private const float AttackRange = 2.4f;
    private const double MoveSyncInterval = 0.25;
    private const double OfflineAttackCooldown = 0.9;
    private static readonly Vector3 CameraOffset = new(0, 8.5f, 6.5f);

    // Lorencia (mapa 1) — espelha MonsterCatalog do servidor; posições só visuais (o servidor
    // ainda não tem posição de monstro, decisão #49).
    private static readonly (int SpawnId, string Name, int Level, Color Color, Vector3 Home)[] LorenciaMonsters =
    {
        (0, "Bull Fighter", 5, new Color(0.55f, 0.30f, 0.18f), new Vector3(-8, 0, 46)),
        (1, "Hound", 8, new Color(0.35f, 0.33f, 0.30f), new Vector3(9, 0, 50)),
        (2, "Spider", 10, new Color(0.18f, 0.16f, 0.20f), new Vector3(0, 0, 56)),
    };

    private CharacterBody3D _player = null!;
    private NavigationAgent3D _agent = null!;
    private Node3D _model = null!;
    private Node3D? _helmet;
    private Button _helmetButton = null!;
    private AnimationPlayer? _anim;
    private Camera3D _camera = null!;
    private float _zoom = 1f;

    private Label _nameLabel = null!;
    private Label _statusLabel = null!;
    private ProgressBar _hpBar = null!;
    private ProgressBar _mpBar = null!;
    private ProgressBar _xpBar = null!;

    private Vector3? _moveTarget;
    private Monster? _attackTarget;
    private double _moveSyncTimer;
    private Vector2I _lastSentLogical;
    private bool _moveInFlight;
    private bool _spawnSnapped;
    private int _spawnWaitFrames;
    private bool _attackInFlight;
    private double _attackCooldown;
    private readonly List<Monster> _monsters = new();
    private readonly Random _random = new();

    private bool Online => GameSession.Connection is not null;

    // Atributos mostrados no HUD — no modo offline, os de um Dark Knight nível 1.
    private int _level = 1, _strength = 28, _agility = 20, _vitality = 25, _energy = 10;
    private long _xp, _xpToNext = 1_500;

    public override void _Ready()
    {
        _player = GetNode<CharacterBody3D>("Player");
        _model = GetNode<Node3D>("Player/Model");
        _camera = GetNode<Camera3D>("Camera3D");
        _agent = GetNode<NavigationAgent3D>("Player/NavigationAgent3D");

        // Malha de navegação gerada das colisões de Lorencia (muralhas, casas, troncos, fonte) —
        // é o que faz o clique-pra-andar contornar obstáculos e passar pelos portões.
        var navRegion = GetNode<NavigationRegion3D>("Navigation");
        navRegion.BakeNavigationMesh(false);

        // O modelo da Tripo vem com 1 m de altura e olhando pro +X; aqui vira 1,8 m olhando pro +Z
        // (rotação 0 = frente pra +Z, a convenção usada por FaceTowards).
        var hero = GetNode<Node3D>("Player/Model/Hero");
        hero.RotationDegrees = new Vector3(0, -90, 0);
        hero.Scale = Vector3.One * 1.8f;
        _anim = _model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        if (_anim is not null)
        {
            foreach (var name in new[] { "Idle", "Walk", "Run" })
                if (_anim.HasAnimation(name)) _anim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
            foreach (var name in new[] { "Attack", "Hit", "Death" })
                if (_anim.HasAnimation(name)) _anim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.None;
            _anim.AnimationFinished += _ => PlayIfIdle();
        }

        BuildHud();

        // Capacete: peça separada presa ao osso da cabeça (BoneAttachment3D vindo do GLB).
        _helmet = _model.FindChild("Helmet", true, false) as Node3D;
        _helmetButton.Disabled = _helmet is null;
        UpdateHelmetButton();
        foreach (var (spawnId, name, level, color, home) in LorenciaMonsters)
            _monsters.Add(new Monster(this, spawnId, name, level, color, home));

        _player.GlobalPosition = Online
            ? LogicalToWorld(GameSession.PositionX, GameSession.PositionY)
            : new Vector3(0, 0, 9);
        _lastSentLogical = WorldToLogical(_player.GlobalPosition);
        UpdateCamera(0);
        Play("Idle");

        _nameLabel.Text = Online ? $"{GameSession.ActiveCharacterName} — {GameSession.MapName}" : "Modo offline (sem servidor) — Lorencia";
        SetStatus("Clique no chão pra andar. Clique num monstro pra atacar. Roda do mouse: zoom.");
        _ = RefreshStatsAsync();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.H })
        {
            ToggleHelmet();
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } mouse)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp) _zoom = Mathf.Clamp(_zoom - 0.1f, 0.5f, 1.6f);
            else if (mouse.ButtonIndex == MouseButton.WheelDown) _zoom = Mathf.Clamp(_zoom + 0.1f, 0.5f, 1.6f);
            else if (mouse.ButtonIndex == MouseButton.Left) HandleClick(mouse.Position);
        }
    }

    private void HandleClick(Vector2 screenPosition)
    {
        var from = _camera.ProjectRayOrigin(screenPosition);
        var to = from + _camera.ProjectRayNormal(screenPosition) * 300f;
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));
        if (hit.Count == 0) return;

        var collider = hit["collider"].As<Node>();
        if (collider is not null && collider.HasMeta("monster"))
        {
            _attackTarget = _monsters[collider.GetMeta("monster").AsInt32()];
            _moveTarget = null;
            return;
        }

        _attackTarget = null;
        _moveTarget = hit["position"].AsVector3();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_spawnSnapped && !SnapSpawnToNavigation())
            return;

        _attackCooldown -= delta;
        foreach (var m in _monsters) m.Tick(delta);

        Vector3? destination = _moveTarget;
        if (_attackTarget is { Alive: true } target)
        {
            if (Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position)) > AttackRange)
                destination = target.Position;
            else
            {
                destination = null;
                FaceTowards(target.Position);
                TryAttack(target);
            }
        }

        var velocity = Vector3.Zero;
        if (destination is { } dest)
        {
            if (_agent.TargetPosition.DistanceTo(dest) > 0.1f)
                _agent.TargetPosition = dest;

            if (Flat(dest).DistanceTo(Flat(_player.GlobalPosition)) < 0.2f || _agent.IsNavigationFinished())
                _moveTarget = null;
            else
            {
                var toNext = Flat(_agent.GetNextPathPosition()) - Flat(_player.GlobalPosition);
                if (toNext.LengthSquared() > 0.0001f)
                {
                    var dir = toNext.Normalized();
                    velocity = new Vector3(dir.X, 0, dir.Y) * WalkSpeed;
                    FaceTowards(_player.GlobalPosition + velocity);
                }
            }
        }

        velocity.Y = _player.IsOnFloor() ? 0 : _player.Velocity.Y - 20f * (float)delta;
        _player.Velocity = velocity;
        _player.MoveAndSlide();
        var p = _player.GlobalPosition;
        _player.GlobalPosition = new Vector3(Mathf.Clamp(p.X, -MapHalfSize, MapHalfSize), p.Y, Mathf.Clamp(p.Z, -MapHalfSize, MapHalfSize));

        var moving = new Vector2(velocity.X, velocity.Z).Length() > 0.1f;
        if (moving) Play("Walk");
        else if (_anim?.CurrentAnimation == "Walk") Play("Idle");

        UpdateCamera(delta);
        SyncMovement(delta);
    }

    /// <summary>
    /// A posição salva no servidor pode cair dentro de uma muralha ou casa (o servidor ainda não
    /// conhece os obstáculos do mapa) — aí o personagem nasceria preso. Espera a malha de
    /// navegação ficar pronta e puxa o personagem pro ponto andável mais próximo.
    /// </summary>
    private bool SnapSpawnToNavigation()
    {
        // A malha gerada no _Ready só chega no servidor de navegação alguns quadros depois; até
        // lá a consulta devolve (0,0,0). Espera ela ficar pronta (com um limite, por segurança).
        var map = _agent.GetNavigationMap();
        if (NavigationServer3D.MapGetIterationId(map) == 0)
            return false;

        var closest = NavigationServer3D.MapGetClosestPoint(map, _player.GlobalPosition);
        if (closest == Vector3.Zero && ++_spawnWaitFrames < 120)
            return false;

        if (closest != Vector3.Zero && Flat(closest).DistanceTo(Flat(_player.GlobalPosition)) > 0.3f)
            _player.GlobalPosition = closest + Vector3.Up * 0.1f;
        _spawnSnapped = true;
        return true;
    }

    private void TryAttack(Monster target)
    {
        if (_attackCooldown > 0 || _attackInFlight) return;
        _attackCooldown = OfflineAttackCooldown;
        Play("Attack", restart: true);

        if (Online) _ = AttackOnlineAsync(target);
        else AttackOffline(target);
    }

    private async System.Threading.Tasks.Task AttackOnlineAsync(Monster target)
    {
        _attackInFlight = true;
        try
        {
            var r = await GameSession.Connection!.SendAttackMonsterAsync(target.SpawnId);
            if (!r.Success)
            {
                SetStatus(r.Message);
                return;
            }

            target.ShowDamage(r.DamageDealt, r.WasCritical, r.WasExcellent);
            target.SetHp(r.MonsterRemainingHp, r.MonsterMaxHp);
            if (r.MonsterKilled)
            {
                target.Kill();
                _attackTarget = null;
                SetStatus($"{target.Name} derrotado! +{r.XpGained} XP, +{r.ZenGained} Zen" + (r.LeveledUp ? $" — subiu para o nível {r.NewLevel}!" : "")
                    + (r.DroppedItemName is null ? "" : $" Drop: {r.DroppedItemName}"));
                await RefreshStatsAsync();
            }
        }
        finally
        {
            _attackInFlight = false;
        }
    }

    private void AttackOffline(Monster target)
    {
        var attack = _strength * 2 + 15;
        var damage = Math.Max(1, attack - target.Level * 2 + _random.Next(-5, 6));
        var crit = _random.NextDouble() < Math.Min(0.30, _agility / 500.0);
        if (crit) damage *= 2;
        target.ShowDamage(damage, crit, false);
        target.SetHp(Math.Max(0, target.Hp - damage), target.MaxHp);
        if (target.Hp > 0) return;

        target.Kill();
        _attackTarget = null;
        var xpGain = (long)((500L * target.Level * target.Level + 1000L * target.Level) * 0.025);
        _xp += xpGain;
        var leveled = false;
        while (_xp >= _xpToNext && _level < 400)
        {
            _xp -= _xpToNext;
            _level++;
            _xpToNext = 500L * _level * _level + 1000L * _level;
            leveled = true;
        }
        SetStatus($"{target.Name} derrotado! +{xpGain} XP" + (leveled ? $" — subiu para o nível {_level}!" : "") + " (offline)");
        UpdateBars();
    }

    private async System.Threading.Tasks.Task RefreshStatsAsync()
    {
        if (!Online)
        {
            UpdateBars();
            return;
        }

        var (success, _, stats) = await GameSession.Connection!.SendGetCharacterStatsAsync();
        if (success && stats is { } s)
        {
            (_level, _strength, _agility, _vitality, _energy) = (s.Level, s.Strength, s.Agility, s.Vitality, s.Energy);
            (_xp, _xpToNext) = (s.Experience, Math.Max(1, s.ExperienceToNextLevel));
        }
        UpdateBars();
    }

    private void SyncMovement(double delta)
    {
        if (!Online) return;
        _moveSyncTimer -= delta;
        if (_moveSyncTimer > 0 || _moveInFlight) return;
        _moveSyncTimer = MoveSyncInterval;

        var logical = WorldToLogical(_player.GlobalPosition);
        if (logical == _lastSentLogical) return;
        _ = SendMoveAsync(logical);
    }

    private async System.Threading.Tasks.Task SendMoveAsync(Vector2I logical)
    {
        _moveInFlight = true;
        try
        {
            var (success, message, x, y) = await GameSession.Connection!.SendMoveAsync(logical.X, logical.Y);
            if (success)
            {
                _lastSentLogical = new Vector2I(x, y);
                GameSession.PositionX = x;
                GameSession.PositionY = y;
            }
            else
            {
                SetStatus($"Servidor recusou o movimento: {message}");
                _player.GlobalPosition = LogicalToWorld(GameSession.PositionX, GameSession.PositionY);
                _moveTarget = null;
            }
        }
        finally
        {
            _moveInFlight = false;
        }
    }

    private void UpdateCamera(double delta)
    {
        var target = _player.GlobalPosition + CameraOffset * _zoom;
        _camera.GlobalPosition = delta <= 0 ? target : _camera.GlobalPosition.Lerp(target, (float)Math.Min(1, delta * 8));
        _camera.LookAt(_player.GlobalPosition + Vector3.Up * 1.0f);
    }

    private void FaceTowards(Vector3 point)
    {
        var d = Flat(point) - Flat(_player.GlobalPosition);
        if (d.LengthSquared() < 0.0001f) return;
        _model.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Y), 0);
    }

    private void Play(string name, bool restart = false)
    {
        if (_anim is null || !_anim.HasAnimation(name)) return;
        if (!restart && _anim.CurrentAnimation == name && _anim.IsPlaying()) return;
        if (!restart && _anim.CurrentAnimation == "Attack" && _anim.IsPlaying()) return;
        _anim.Play(name, customBlend: 0.15);
        if (restart) _anim.Seek(0, true);
    }

    private void PlayIfIdle()
    {
        if (_anim is not null && !_anim.IsPlaying()) _anim.Play("Idle", customBlend: 0.15);
    }

    private void UpdateBars()
    {
        var maxHp = 100 + _vitality * 3 + _level * 2;
        var maxMp = 50 + _energy * 3 + _level;
        _hpBar.MaxValue = maxHp; _hpBar.Value = maxHp;
        _mpBar.MaxValue = maxMp; _mpBar.Value = maxMp;
        _xpBar.MaxValue = _xpToNext; _xpBar.Value = _xp;
        _hpBar.GetChild<Label>(0).Text = $"HP {maxHp}/{maxHp}";
        _mpBar.GetChild<Label>(0).Text = $"MP {maxMp}/{maxMp}";
        _xpBar.GetChild<Label>(0).Text = $"Nível {_level} — XP {_xp}/{_xpToNext}";
    }

    private void SetStatus(string text) => _statusLabel.Text = text;

    private void ToggleHelmet()
    {
        if (_helmet is null) return;
        _helmet.Visible = !_helmet.Visible;
        UpdateHelmetButton();
        SetStatus(_helmet.Visible ? "Capacete colocado." : "Capacete retirado.");
    }

    private void UpdateHelmetButton() =>
        _helmetButton.Text = _helmet is { Visible: true } ? "Tirar capacete (H)" : "Colocar capacete (H)";

    private void BuildHud()
    {
        var hud = new CanvasLayer();
        AddChild(hud);

        _nameLabel = new Label { Position = new Vector2(16, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        _nameLabel.AddThemeFontSizeOverride("font_size", 20);
        hud.AddChild(_nameLabel);

        _statusLabel = new Label { Position = new Vector2(16, 42), MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.AddChild(_statusLabel);

        _hpBar = Bar(hud, new Vector2(16, 612), new Color(0.75f, 0.12f, 0.12f));
        _mpBar = Bar(hud, new Vector2(16, 640), new Color(0.15f, 0.30f, 0.85f));
        _xpBar = Bar(hud, new Vector2(16, 668), new Color(0.85f, 0.70f, 0.15f), width: 560);

        _helmetButton = new Button { Position = new Vector2(312, 612), Size = new Vector2(190, 50), FocusMode = Control.FocusModeEnum.None };
        _helmetButton.Pressed += ToggleHelmet;
        hud.AddChild(_helmetButton);
    }

    private static ProgressBar Bar(CanvasLayer hud, Vector2 position, Color color, float width = 280)
    {
        var bar = new ProgressBar { Position = position, Size = new Vector2(width, 22), ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = color });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.55f) });
        var label = new Label { Position = new Vector2(8, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.AddChild(label);
        hud.AddChild(bar);
        return bar;
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 LogicalToWorld(int x, int y) => new((x - 500) * WorldScale, 0.1f, (y - 500) * WorldScale);

    private static Vector2I WorldToLogical(Vector3 p) => new(
        Math.Clamp((int)Math.Round(p.X / WorldScale + 500), 0, 999),
        Math.Clamp((int)Math.Round(p.Z / WorldScale + 500), 0, 999));

    /// <summary>Monstro visual (placeholder sem modelo 3D ainda): corpo, nome, HP e números de dano.</summary>
    private sealed class Monster
    {
        private const double RespawnSeconds = 3;

        private readonly Node3D _root;
        private readonly Label3D _label;
        private readonly Game _game;
        private readonly Vector3 _home;
        private Vector3 _wanderTarget;
        private double _wanderTimer;
        private double _respawnTimer;

        public int SpawnId { get; }
        public string Name { get; }
        public int Level { get; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public bool Alive => _root.Visible;
        public Vector3 Position => _root.GlobalPosition;

        public Monster(Game game, int spawnId, string name, int level, Color color, Vector3 home)
        {
            (_game, SpawnId, Name, Level, _home) = (game, spawnId, name, level, home);
            MaxHp = Hp = 50 + level * 15;

            var body = new StaticBody3D();
            body.SetMeta("monster", game._monsters.Count);
            body.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.7f, Height = 1.8f }, Position = new Vector3(0, 0.9f, 0) });
            var material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.8f };
            body.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.6f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0), MaterialOverride = material });
            body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f }, Position = new Vector3(0, 1.75f, 0.25f), MaterialOverride = material });
            _label = new Label3D { Position = new Vector3(0, 2.6f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 48, OutlineSize = 10 };
            body.AddChild(_label);

            _root = body;
            game.AddChild(body);
            body.GlobalPosition = home;
            _wanderTarget = home;
            UpdateLabel();
        }

        public void Tick(double delta)
        {
            if (!Alive)
            {
                _respawnTimer -= delta;
                if (_respawnTimer <= 0) Respawn();
                return;
            }

            _wanderTimer -= delta;
            if (_wanderTimer <= 0)
            {
                _wanderTimer = 2 + _game._random.NextDouble() * 3;
                _wanderTarget = _home + new Vector3((float)(_game._random.NextDouble() * 6 - 3), 0, (float)(_game._random.NextDouble() * 6 - 3));
            }

            if (_game._attackTarget == this) return;
            var p = _root.GlobalPosition;
            _root.GlobalPosition = p.MoveToward(_wanderTarget, (float)delta * 1.2f);
        }

        public void SetHp(int hp, int max)
        {
            (Hp, MaxHp) = (hp, max);
            UpdateLabel();
        }

        public void Kill()
        {
            _root.Visible = false;
            _root.GetChild<CollisionShape3D>(0).Disabled = true;
            _respawnTimer = RespawnSeconds;
        }

        private void Respawn()
        {
            Hp = MaxHp;
            _root.GlobalPosition = _home;
            _root.Visible = true;
            _root.GetChild<CollisionShape3D>(0).Disabled = false;
            UpdateLabel();
        }

        public void ShowDamage(int damage, bool critical, bool excellent)
        {
            var text = new Label3D
            {
                Text = damage + (critical ? "!" : "") + (excellent ? "★" : ""),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = critical || excellent ? 72 : 56,
                OutlineSize = 12,
                Modulate = excellent ? new Color(0.4f, 1f, 0.4f) : critical ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.85f, 0.2f),
            };
            _game.AddChild(text);
            text.GlobalPosition = _root.GlobalPosition + new Vector3(0, 2.2f, 0);
            var tween = text.CreateTween();
            tween.TweenProperty(text, "global_position", text.GlobalPosition + new Vector3(0, 1.5f, 0), 0.8);
            tween.Parallel().TweenProperty(text, "modulate:a", 0f, 0.8);
            tween.TweenCallback(Callable.From(text.QueueFree));
        }

        private void UpdateLabel() => _label.Text = $"{Name} (nv {Level})\n{Hp}/{MaxHp}";
    }
}
