using System;
using System.Collections.Generic;
using Godot;
using MUClassicEvolution.Client.Ui;

namespace MUClassicEvolution.Client;

/// <summary>
/// Cena jogável de Lorencia (decisão #60): personagem 3D com clique-pra-andar, câmera fixa
/// inclinada estilo MU, monstros clicáveis e HUD (decisão #62: esferas, atalhos, janelas de
/// Personagem e Inventário). Com servidor conectado, movimento e ataque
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
    private AnimationPlayer? _anim;
    private Camera3D _camera = null!;
    private float _zoom = 1f;

    private Hud _hud = null!;
    private CharacterWindow _characterWindow = null!;
    private InventoryWindow _inventoryWindow = null!;
    private bool _allocateInFlight;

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

    // Ficha mostrada no HUD — online vem do servidor; offline, um Dark Knight nível 1 simulado.
    private readonly PlayerStats _stats = new();
    private long _offlineZen;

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
        _hud.SetHelmet(_helmet is not null, _helmet is { Visible: true });
        foreach (var (spawnId, name, level, color, home) in LorenciaMonsters)
            _monsters.Add(new Monster(this, spawnId, name, level, color, home));

        _player.GlobalPosition = Online
            ? LogicalToWorld(GameSession.PositionX, GameSession.PositionY)
            : new Vector3(0, 0, 9);
        _lastSentLogical = WorldToLogical(_player.GlobalPosition);
        UpdateCamera(0);
        Play("Idle");

        _stats.Name = Online ? GameSession.ActiveCharacterName : "Offline";
        _hud.SetHeader(Online ? $"{GameSession.ActiveCharacterName} — {GameSession.MapName}" : "Modo offline (sem servidor) — Lorencia");
        _hud.Log($"Bem-vindo a {(Online ? GameSession.MapName : "Lorencia")}!", UiStyle.Gold);
        _hud.Log("Clique no chão pra andar e num monstro pra atacar. Roda do mouse: zoom.");
        _hud.Log("Teclas: C personagem · V/I inventário · H capacete · Esc fecha janelas.", UiStyle.TextDim);
        if (!Online) _inventoryWindow.SetZen(0);
        _ = RefreshStatsAsync();
    }

    public override void _Process(double delta)
    {
        _hud.Tick(delta);
        if (_attackTarget is { Alive: true } target) _hud.SetTarget(target.Name, target.Level, target.Hp, target.MaxHp);
        else _hud.ClearTarget();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.H: ToggleHelmet(); return;
                case Key.C: _characterWindow.Toggle(); return;
                case Key.V or Key.I: _inventoryWindow.Toggle(); return;
                case Key.Escape:
                    if (_characterWindow.Visible) _characterWindow.Toggle();
                    if (_inventoryWindow.Visible) _inventoryWindow.Toggle();
                    return;
            }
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
                _hud.Log(r.Message, UiStyle.TextDim);
                return;
            }

            target.ShowDamage(r.DamageDealt, r.WasCritical, r.WasExcellent);
            target.SetHp(r.MonsterRemainingHp, r.MonsterMaxHp);
            _stats.AddAbilityGauge(PlayerStats.AbilityGaugePerHit); // o servidor faz o mesmo (CombatService)
            _hud.UpdateStats(_stats);
            if (r.MonsterKilled)
            {
                target.Kill();
                _attackTarget = null;
                _hud.Log($"{target.Name} derrotado! +{r.XpGained} XP, +{r.ZenGained} Zen");
                if (r.DroppedItemName is not null) _hud.Log($"Item caiu: {r.DroppedItemName}", UiStyle.Gold);
                if (r.LeveledUp) _hud.Log($"Subiu para o nível {r.NewLevel}! Distribua os pontos na janela do personagem (C).", UiStyle.Xp);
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
        var damage = Math.Max(1, _stats.PhysicalAttack - target.Level * 2 + _random.Next(-5, 6));
        var crit = _random.NextDouble() < _stats.CriticalChance;
        if (crit) damage *= 2;
        target.ShowDamage(damage, crit, false);
        target.SetHp(Math.Max(0, target.Hp - damage), target.MaxHp);
        _stats.AddAbilityGauge(PlayerStats.AbilityGaugePerHit);
        if (target.Hp <= 0)
        {
            target.Kill();
            _attackTarget = null;
            var xpGain = (long)(PlayerStats.ExpNeeded(target.Level) * 0.025);
            var zenGain = (long)(target.Level * 50 * (0.8 + _random.NextDouble() * 0.4)); // CombatFormulas.ZenDrop
            _offlineZen += zenGain;
            _inventoryWindow.SetZen(_offlineZen);
            var levels = _stats.GainExperienceOffline(xpGain);
            _hud.Log($"{target.Name} derrotado! +{xpGain} XP, +{zenGain} Zen (offline)");
            if (levels > 0) _hud.Log($"Subiu para o nível {_stats.Level}! Distribua os pontos na janela do personagem (C).", UiStyle.Xp);
        }
        RefreshStatsUi();
    }

    private async System.Threading.Tasks.Task RefreshStatsAsync()
    {
        if (Online)
        {
            var (success, message, stats) = await GameSession.Connection!.SendGetCharacterStatsAsync();
            if (success && stats is { } s) _stats.Apply(s);
            else _hud.Log($"Não foi possível ler a ficha do personagem: {message}", UiStyle.TextDim);
        }
        RefreshStatsUi();
    }

    private async void OnAddPointRequested(byte attribute, int amount)
    {
        if (_allocateInFlight) return;
        amount = Math.Min(amount, _stats.FreePoints);
        if (amount <= 0) return;

        if (!Online)
        {
            var (ok, msg) = _stats.AllocateOffline(attribute, amount);
            if (!ok) _hud.Log(msg, UiStyle.TextDim);
            RefreshStatsUi();
            return;
        }

        _allocateInFlight = true;
        try
        {
            var (success, message, stats) = await GameSession.Connection!.SendAllocatePointsAsync(attribute, amount);
            if (stats is { } s) _stats.Apply(s);
            if (!success) _hud.Log(message, UiStyle.TextDim);
            RefreshStatsUi();
        }
        catch (Exception e)
        {
            _hud.Log($"Erro ao distribuir pontos: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _allocateInFlight = false;
        }
    }

    private void RefreshStatsUi()
    {
        _hud.UpdateStats(_stats);
        _characterWindow.Refresh(_stats);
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
                _hud.Log($"Servidor recusou o movimento: {message}", UiStyle.TextDim);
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

    private void ToggleHelmet()
    {
        if (_helmet is null) return;
        _helmet.Visible = !_helmet.Visible;
        _hud.SetHelmet(true, _helmet.Visible);
        _hud.Log(_helmet.Visible ? "Capacete colocado." : "Capacete retirado.", UiStyle.TextDim);
    }

    private void BuildHud()
    {
        _hud = new Hud(this);
        _hud.CharacterPressed += () => _characterWindow.Toggle();
        _hud.InventoryPressed += () => _inventoryWindow.Toggle();
        _hud.HelmetPressed += ToggleHelmet;

        _characterWindow = new CharacterWindow(new Vector2(16, 46));
        _characterWindow.AddPointRequested += OnAddPointRequested;
        _hud.AddWindow(_characterWindow);

        _inventoryWindow = new InventoryWindow(new Vector2(GetViewport().GetVisibleRect().Size.X - 300 - 8, 40));
        _hud.AddWindow(_inventoryWindow);
        RefreshStatsUi();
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
