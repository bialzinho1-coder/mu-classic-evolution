using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MuClassicEvolution.Server.Persistence;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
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
    // 1 unidade lógica do servidor = 0,12 m, com o centro do mapa na origem. Decisão #117: cada mapa tem o seu tamanho
    // (os provisórios, 1000 = 120 m; os refeitos fiéis ao original, 256 tiles × 8 = 2048 ≈ 246 m).
    private const float WorldScale = 0.12f;
    private static float MapHalfSize => CurrentMapSize * WorldScale / 2 - 1f;

    /// <summary>Tamanho do mapa atual em unidades lógicas (decisão #117).</summary>
    public static int CurrentMapSize => MapCatalog.SizeOf(GameSession.MapId);
    private static int MapCenter => MapCatalog.CenterOf(GameSession.MapId);

    /// <summary>
    /// Decisão #117: nos mapas fiéis ao original o y lógico cresce pro −Z do mundo (no Godot o +Z aponta "pra baixo" visto de
    /// cima), pra o mapa não aparecer espelhado em relação ao MU; nos provisórios segue como antes (+Z).
    /// </summary>
    private static float MapYSign => MapCatalog.IsFaithful(GameSession.MapId) ? -1f : 1f;
    /// <summary>Decisão #124: anda na cidade (zona segura), corre fora dela, como no original.</summary>
    private bool InTown
    {
        get
        {
            var p = WorldToLogical(_player.GlobalPosition);
            return MovementRules.WalksAt(GameSession.MapId, p.X, p.Y);
        }
    }

    /// <summary>DEC-182: fora da cidade começa andando e embala na corrida; na cidade anda sempre (#124).</summary>
    private float WalkSpeed => _momentum.Speed;
    private const float AttackRange = 2.4f;
    private const float ChaseSlack = 0.4f;      // #132: quanto entra além da borda do alcance ao perseguir
    private const uint ClickLayer = 4;          // camada 3: só o raio do clique enxerga — monstros (#132) e itens no chão (#133); o herói não bate neles
    private const double BlockedLimit = 0.4;    // #133: travado num obstáculo por esse tempo = larga a ordem e para
    private const float ActionCutPoint = 0.55f; // #126/#132: fração do golpe a partir da qual andar pode interrompê-lo

    /// <summary>Alcance do arco (decisão #78): 7,6 m — o servidor aceita até 8,4 m (ArcheryRules.BowReach).</summary>
    private const float BowRange = 7.6f;
    private const double MoveSyncInterval = 0.25;
    private const double OfflineAttackCooldown = 0.9;
    // Decisão #117: câmera diagonal, como no original (o mapa aparece girado 45°). Mesma altura e distância da #116.
    private static readonly Vector3 CameraOffset = new(6.5f / Mathf.Sqrt2, 8.5f, 6.5f / Mathf.Sqrt2);

    // Monstros vivos (decisão #65): online o servidor manda posição/HP ~5×/s; offline o mesmo
    // MonsterBrain do servidor roda aqui. O catálogo (MonsterCatalog) é o mesmo arquivo do servidor.
    private const double MonsterPollInterval = 0.2;
    private static readonly Guid LocalHeroId = new("00000000-0000-0000-0000-00000000a001");
    private double _monsterPollTimer;
    private bool _monsterPollInFlight;
    private readonly List<MonsterAttackIntent> _offlineAttacks = new();

    private CharacterBody3D _player = null!;
    private NavigationAgent3D _agent = null!;
    private Node3D _model = null!;
    private Node3D? _helmet;
    private AnimationPlayer? _anim;
    private Camera3D _camera = null!;
    private float _zoom = 1f;
    // Decisão #116: zoom suave (a roda muda o alvo; a câmera chega lá aos poucos) e o ponto que a câmera segue.
    private float _zoomTarget = 1f;
    private Vector3 _cameraFocus;
    private bool _cameraPlaced;

    private Hud _hud = null!;
    private CharacterWindow _characterWindow = null!;
    private InventoryWindow _inventoryWindow = null!;
    private bool _allocateInFlight;

    // Inventário e itens no chão (decisão #63).
    private IInventoryBackend _inventory = null!;
    private OfflineInventory? _offlineInventory;
    private bool _inventoryBusy;
    private Node3D? _sword;
    private bool _helmetHidden;
    private readonly Dictionary<Guid, GroundItemView> _groundViews = new();
    private GroundItemView? _pickupTarget;
    private bool _pickupInFlight;
    private double _groundPollTimer;
    private const double GroundPollInterval = 3.0;
    private const float PickUpDistance = 1.6f;

    // Personagem vivo (decisão #64).
    private const double RespawnDelay = 3.5;
    private const double StatsPollInterval = 2.0;
    private bool _dead;
    private double _respawnTimer;
    private Vector2I _respawnLogical;
    private int _respawnMap; // decisão #100: renascer em outro mapa (Blood Castle → Devias) troca a cena
    private double _statsPollTimer;
    private double _hudRefreshTimer;
    private double _clock;

    private Vector3? _moveTarget;
    private Monster? _attackTarget;
    private bool _closingIn;
    private double _blockedFor; // #133: há quanto tempo o herói manda andar e não sai do lugar
    private double _moveSyncTimer;
    private Vector2I _lastSentLogical;
    private bool _moveInFlight;
    private bool _spawnSnapped;
    private int _spawnWaitFrames;
    private bool _attackInFlight;
    private double _attackCooldown;
    private readonly Dictionary<int, Monster> _monsters = new();
    private readonly Random _random = new();

    private bool Online => GameSession.Connection is not null;

    // Ficha mostrada no HUD — online vem do servidor; offline, um Dark Knight nível 1 simulado.
    private readonly PlayerStats _stats = new();

    public override void _Ready()
    {
        _player = GetNode<CharacterBody3D>("Player");
        _model = GetNode<Node3D>("Player/Model");
        _camera = GetNode<Camera3D>("Camera3D");
        _agent = GetNode<NavigationAgent3D>("Player/NavigationAgent3D");
        GraphicsSettings.Apply(this); // qualidade escolhida nas Opções: ambiente e sol desta cena

        // Cenário do mapa (decisão #76): Lorencia vem na cena; os outros mapas trocam o cenário
        // antes de gerar a malha de navegação. Offline começa em Lorencia.
        if (!Online && GameSession.MapId == 0) GameSession.MapId = GameSession.ActiveCharacterClass == (byte)CharacterClass.FairyElf ? 2 : 1; // a elfa nasce em Noria (decisão #78)
        var navRegion = GetNode<NavigationRegion3D>("Navigation");
        LoadScenery(navRegion, GameSession.MapId);
        _newSceneryBody = GameSession.MapId == 1 && NewLorencia ? navRegion.GetNodeOrNull<StaticBody3D>("Lorencia/Colisao") : null;

        // Os objetos colados nos NPCs (os baús do Guardião) barram o herói: entram antes da malha, para o caminho contornar.
        SpawnNpcCompanions(navRegion, GameSession.MapId);

        // Malha de navegação gerada das colisões do cenário (muralhas, casas, troncos, cercas) —
        // é o que faz o clique-pra-andar contornar obstáculos e passar pelos portões.
        navRegion.BakeNavigationMesh(false);
        FitBodyToNavigation(navRegion);

        // O modelo da Tripo vem com 1 m de altura e olhando pro +X; aqui vira 1,8 m olhando pro +Z
        // (rotação 0 = frente pra +Z, a convenção usada por FaceTowards).
        var hero = SwapHeroModel();
        (_walkClipSpeed, _runClipSpeed) = ClipSpeedsOf(HeroModelFor(GameSession.ActiveCharacterClass));
        (_walkStartPhase, _runStartPhase) = StartPhasesOf(HeroModelFor(GameSession.ActiveCharacterClass));
        hero.RotationDegrees = new Vector3(0, -90, 0);
        hero.Scale = Vector3.One * 1.8f;
        _anim = _model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        if (_anim is not null)
        {
            foreach (var name in new[] { "Idle", "Walk", "Run" })
                if (_anim.HasAnimation(name)) _anim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
            foreach (var name in _anim.GetAnimationList())
                if (name is "Hit" or "Death" || AnimationRules.IsAction(name)) _anim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.None;
            _anim.AnimationFinished += _ => PlayIfIdle();
        }

        // A ficha mostra a classe certa (online e offline); offline começa com os atributos da classe (ClassBaseStatsTable).
        _stats.ClassName = ClassDisplayName(GameSession.ActiveCharacterClass);
        _stats.Class = (CharacterClass)GameSession.ActiveCharacterClass;
        if (!Online) _stats.ApplyClassBase(_stats.Class);

        BuildHud();

        // Elmo e espada: peças separadas presas aos ossos (vindas do GLB). Desde a Era 2 elas
        // aparecem conforme o que está equipado no inventário.
        _helmet = _model.FindChild("Helmet", true, false) as Node3D;
        foreach (var (key, nodes) in CollectArmorPieces(_model)) _armorPieces[key] = nodes; // decisão #80
        _sword = _model.FindChild("Weapon_*", true, false) as Node3D; // espada, cajado ou arco (decisão #78)
        if (HeroModelFor(GameSession.ActiveCharacterClass) == HeroScene) _gear = new HeroGearView(_model, _anim); // arma, escudo e postura do cavaleiro
        if (Online)
        {
            _inventory = new OnlineInventoryBackend(GameSession.Connection!);
        }
        else
        {
            Func<(int X, int Y)> position = () => (WorldToLogical(_player.GlobalPosition).X, WorldToLogical(_player.GlobalPosition).Y);
            if (_offlineCache is null)
            {
                _offlineCache = new OfflineInventory(_stats, position);
                _offlineCache.GiveStarterKit();
            }
            else _offlineCache.Rebind(_stats, position); // voltou de outro mapa (decisão #77)
            _offlineInventory = _offlineCache;
            _stats.LearnedSkills = _offlineInventory.LearnedSkills; // decisão #79
            _inventory = _offlineInventory;
        }
        var mapId = GameSession.MapId;
        if (MonsterCatalog.SpawnsByMap.TryGetValue(mapId, out var spawns))
            foreach (var template in spawns.Where(s => s.HasHome))
                _monsters[template.SpawnId] = new Monster(this, template);
        SpawnNpcs(mapId);
        BuildMap();

        _player.GlobalPosition = Online
            ? LogicalToWorld(GameSession.PositionX, GameSession.PositionY)
            : OfflineStart();
        _lastSentLogical = WorldToLogical(_player.GlobalPosition);
        UpdateCamera(0);
        Play("Idle");

        _stats.Name = Online ? GameSession.ActiveCharacterName : "Offline";
        _hud.SetHeader(Online ? $"{GameSession.ActiveCharacterName} — {GameSession.MapName}" : $"Modo offline (sem servidor) — {CurrentMapName}");
        _hud.Log($"Bem-vindo a {CurrentMapName}!", UiStyle.Gold);
        _hud.Log("Clique no chão pra andar e num monstro pra atacar. Roda do mouse: zoom.");
        _hud.Log("Habilidades: 1–9 escolhe a habilidade; botão direito usa; segure para repetir.");
        _hud.Log("Teclas: C personagem · V/I inventário · Q/W poções · H oculta o elmo · Esc fecha janelas (sem janela: menu).", UiStyle.TextDim);
        _hud.Log(TownHint(mapId), UiStyle.TextDim);
        if (_arrivalMessage is { } arrival)
        {
            _hud.Log(arrival, UiStyle.Gold);
            _arrivalMessage = null;
        }
        _hud.Log("Enter: chat  ·  /w Nome texto = sussurro  ·  @texto = guilda  ·  ~texto = party  ·  /party Nome = convidar  ·  Tab/M: mapa", UiStyle.TextDim);
        SetupSkillBar();
        _ = RefreshStatsAsync();
        _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
        _ = RefreshGroundAsync();
    }

    public override void _Process(double delta)
    {
        if (_leavingWorld) return; // saindo pra seleção de personagem: nada mais vai pro servidor
        TickSystemMenu(delta);
        _hud.Tick(delta);
        _inventoryWindow.Tick();
        TickEconomy(delta);
        if (_attackTarget is { Alive: true } target) _hud.SetTarget(target.Name, target.Level, target.Hp, target.MaxHp);
        else _hud.ClearTarget();

        foreach (var view in _groundViews.Values) view.Tick(delta);
        TickSpacePickUp(delta); // drop de Zen (Diretor, 2026-12-09): barra de espaço pega do chão
        TickOtherPlayers(delta);
        TickTravel(delta);
        _partyInvite.Tick(delta);
        TickTrade(delta); // decisão #95
        TickStore(delta); // decisão #96
        TickGuild(delta); // decisão #97
        TickSocial(delta); // decisão #99
        TickBloodCastle(delta); // decisão #100
        TickDevilSquare(delta); // decisão #101
        TickChaosCastle(delta); // decisão #102
        TickCastleSiege(delta); // decisão #103
        if (Online && (_groundPollTimer -= delta) <= 0)
        {
            _groundPollTimer = GroundPollInterval;
            _ = RefreshGroundAsync();
        }

        _clock += delta;
        TickSkillBar();
        TickDarkLord(delta);
        if (Online)
        {
            if ((_monsterPollTimer -= delta) <= 0 && !_monsterPollInFlight)
            {
                _monsterPollTimer = MonsterPollInterval;
                _ = PollMonstersAsync();
            }
        }
        else if (_spawnSnapped)
        {
            StepOfflineMonsters(delta);
        }
        TickVitals(delta);
        TickMovement(delta); // decisão #116: herói, monstros e câmera a cada quadro da tela (antes, 60×/s na física — dava trancos)
    }

    /// <summary>Regeneração (offline: simulada; online: lê a ficha do servidor de tempos em tempos) e contagem pra renascer.</summary>
    private void TickVitals(double delta)
    {
        if (_dead)
        {
            if ((_respawnTimer -= delta) <= 0) Respawn();
            return;
        }

        if (!Online)
        {
            _stats.RegenOffline(delta);
            if ((_hudRefreshTimer -= delta) <= 0)
            {
                _hudRefreshTimer = 0.25;
                _hud.UpdateStats(_stats);
            }
        }
        else if (_stats.HpOrMpMissing && (_statsPollTimer -= delta) <= 0)
        {
            _statsPollTimer = StatsPollInterval;
            _ = RefreshStatsAsync();
        }
    }

    /// <summary>Número de dano (ou "Errou") sobre o herói, e animação de golpe se ele estiver parado.</summary>
    /// <summary>Decisão #112: o tiro/magia dos monstros que atacam de longe (o dano já veio do servidor).</summary>
    private void ShowMonsterShot(Monster attacker)
    {
        var sheet = attacker.State.Sheet;
        if (sheet.Attack == MonsterAttackKind.Melee) return;
        var from = attacker.Position + Vector3.Up * 1.4f;
        var to = _player.GlobalPosition + Vector3.Up * 1.0f;
        switch (sheet.Attack)
        {
            case MonsterAttackKind.Arrow:
                MUClassicEvolution.Client.Effects.ClassSkillEffects.Arrow(this, from, to, 0.45);
                break;
            case MonsterAttackKind.EnergyBall:
                MUClassicEvolution.Client.Effects.ClassSkillEffects.Orb(this, from, to, new Color(0.45f, 0.75f, 1f), 0.25f, 0.45);
                break;
            case MonsterAttackKind.Meteorite: // cai de cima, como no original
                MUClassicEvolution.Client.Effects.ClassSkillEffects.Orb(this, to + new Vector3(0.8f, 7f, 0.4f), to, new Color(1f, 0.45f, 0.1f), 0.35f, 0.45);
                break;
            case MonsterAttackKind.Ice:
                MUClassicEvolution.Client.Effects.ClassSkillEffects.Orb(this, from, to, new Color(0.7f, 0.95f, 1f), 0.2f, 0.4);
                break;
            case MonsterAttackKind.PowerWave:
                MUClassicEvolution.Client.Effects.ClassSkillEffects.Bolt(this, from, to, new Color(0.75f, 0.5f, 1f), 0.35);
                break;
        }
    }

    /// <summary>Faz agora ou daqui a pouco (se a cena ainda existir).</summary>
    private void After(double seconds, Action action)
    {
        if (seconds < 0.02) { action(); return; }
        GetTree().CreateTimer(seconds).Timeout += () => { if (GodotObject.IsInstanceValid(this) && IsInsideTree()) action(); };
    }

    private void ShowPlayerHit(int damage, bool missed)
    {
        var text = new Label3D
        {
            Text = missed ? "Esquivou" : $"-{damage}",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = missed ? 44 : 60, OutlineSize = 12,
            Modulate = missed ? new Color(0.8f, 0.8f, 0.8f) : new Color(1f, 0.25f, 0.2f), NoDepthTest = true,
        };
        AddChild(text);
        text.GlobalPosition = _player.GlobalPosition + new Vector3(0.4f, 2.3f, 0);
        var tween = text.CreateTween();
        tween.TweenProperty(text, "global_position", text.GlobalPosition + new Vector3(0, 1.2f, 0), 0.9);
        tween.Parallel().TweenProperty(text, "modulate:a", 0f, 0.9);
        tween.TweenCallback(Callable.From(text.QueueFree));
        var current = _anim?.CurrentAnimation.ToString() ?? "";
        if (!missed && (current == "Idle" || current == "")) Play("Hit", restart: true);
    }

    /// <summary>Aplica o revide que o servidor mandou.</summary>
    private void ApplyCounter(MonsterCounterInfo counter, string monsterName)
    {
        ShowPlayerHit(counter.Damage, counter.Missed);
        if (counter.PlayerDied)
        {
            _stats.SetHp(0, counter.PlayerMaxHp);
            _hud.UpdateStats(_stats);
            Die($"{monsterName} te derrotou.", new Vector2I(counter.RespawnX, counter.RespawnY));
            return;
        }
        _stats.SetHp(counter.PlayerHp, counter.PlayerMaxHp);
        _hud.UpdateStats(_stats);
        _statsPollTimer = StatsPollInterval;
    }

    /// <summary>Online: pede ao servidor a posição/HP dos monstros, os golpes que o herói levou e se morreu.</summary>
    private async System.Threading.Tasks.Task PollMonstersAsync()
    {
        _monsterPollInFlight = true;
        try
        {
            var (success, monsters, hits, died, hp, maxHp, players, chat, party, invite, teleport, summons) = await GameSession.Connection!.SendGetMonstersAsync();
            if (!success) return;
            var seenMonsters = new HashSet<int>();
            foreach (var view in monsters)
            {
                seenMonsters.Add(view.SpawnId);
                if (_monsters.TryGetValue(view.SpawnId, out var monster)) monster.ApplyServer(view);
            }
            foreach (var (spawnId, absent) in _monsters) // decisão #100: adormecidos (fora da fase do evento)
                if (!seenMonsters.Contains(spawnId) && !absent.Absent) absent.SetAbsent(true);
            ApplyOtherPlayers(players);
            foreach (var line in chat) ShowChatLine(line);
            ApplyParty(party, invite);
            ApplyTradeSignals(GameSession.Connection!.TradeInvite, GameSession.Connection.TradeOpen); // decisão #95
            ApplyGuildInvite(GameSession.Connection.GuildInvite); // decisão #97
            ApplySocialSignals(GameSession.Connection.FriendInvite, GameSession.Connection.UnreadLetters); // decisão #99
            ApplySummon(teleport); // decisão #82
            ApplySummons(summons); // decisão #86: invocações da elfa
            if (_dead) return;

            foreach (var hit in hits)
            {
                // Decisão #132: o tiro e o número do dano saem quando o golpe do monstro acerta, não quando ele começa.
                var lands = 0.0;
                if (_monsters.TryGetValue(hit.SpawnId, out var attacker)) lands = attacker.PlayAttack(_player.GlobalPosition);
                After(lands, () =>
                {
                    if (attacker is not null && attacker.Alive) ShowMonsterShot(attacker); // decisão #112: flecha, bola de energia, meteoro, gelo ou onda de poder
                    ShowPlayerHit(hit.Damage, hit.Missed);
                });
                
            }
            if (maxHp > 0) _stats.SetHp(died is null ? hp : 0, maxHp);
            if (hits.Count > 0 || maxHp > 0) _hud.UpdateStats(_stats);

            if (died is { } respawn)
            {
                // Decisão #94: sem golpe de monstro foi outro jogador — o servidor já disse quem foi no chat.
                var killer = hits.Count > 0 && _monsters.TryGetValue(hits[^1].SpawnId, out var k) ? $"{k.Name} te derrotou." : "Você caiu.";
                _respawnMap = respawn.MapId;
                Die(killer, new Vector2I(respawn.X, respawn.Y));
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"Monstros: {e.Message}");
        }
        finally
        {
            _monsterPollInFlight = false;
        }
    }

    /// <summary>Offline: roda o mesmo cérebro de monstro do servidor, com o herói como único alvo.</summary>
    private void StepOfflineMonsters(double delta)
    {
        var hero = WorldToLogical(_player.GlobalPosition);
        var players = new List<BrainTarget> { new(LocalHeroId, hero.X, hero.Y, !_dead) };
        if (OfflineSummonTarget is { } summonTarget) players.Add(summonTarget); // decisão #86: os monstros revidam na invocação
        _offlineAttacks.Clear();
        foreach (var m in _monsters.Values)
        {
            MonsterBrain.Step(m.State, delta, players, _random, _offlineAttacks, MapObstacles.For(GameSession.MapId)); // #109
            m.TargetingYou = m.State.Target == LocalHeroId;
        }
        MonsterBrain.Separate(_monsters.Values.Select(m => m.State).ToList(), delta, MapObstacles.For(GameSession.MapId));
        foreach (var attack in _offlineAttacks)
        {
            if (OfflineHitSummon(attack)) continue; // decisão #86
            if (_monsters.TryGetValue(attack.SpawnId, out var attacker) && !_dead)
            {
                attacker.PlayAttack(_player.GlobalPosition);
                OfflineMonsterAttack(attacker);
            }
        }
        StepOfflineSummon(delta);
    }

    /// <summary>Offline: golpe de monstro no herói (mesma fórmula e esquiva do servidor).</summary>
    private void OfflineMonsterAttack(Monster monster)
    {
        if (_random.NextDouble() < _stats.EvasionChance)
        {
            ShowPlayerHit(0, true);
            return;
        }
        var damage = PlayerStats.MonsterDamage(monster.Level, _stats.Defense + ElfDefenseBonus); // decisão #84: Defesa Maior
        // Decisão #84: a Barreira de Alma segura parte do dano, pagando MP (a mesma conta do servidor).
        if (_clock < _barrierUntil)
        {
            var (held, spent) = ClassicSkills.ApplySoulBarrier(damage, _barrierReduction, _stats.CurrentMp, _stats.MaxMp);
            if (spent > 0) { damage = held; _stats.SpendOffline(spent, 0); }
        }
        ShowPlayerHit(damage, false);
        var died = _stats.TakeDamageOffline(damage);
        _hud.UpdateStats(_stats);
        if (died)
        {
            var (_, rx, ry) = MapCatalog.RespawnPoint(GameSession.MapId);
            Die($"{monster.Name} te derrotou.", new Vector2I(rx, ry));
        }
    }

    private void Die(string killer, Vector2I respawnLogical)
    {
        _dead = true;
        _momentum.Reset(); // DEC-182
        _respawnTimer = RespawnDelay;
        _respawnLogical = respawnLogical;
        _attackTarget = null;
        _pickupTarget = null;
        _moveTarget = null;
        _npcTarget = null;
        _shopWindow.Close();
        _vaultWindow.Close();
        _chaosWindow.Close();
        _inventoryWindow.CancelHold();
        Play("Death", restart: true);
        _hud.ShowBanner("Você morreu");
        _hud.Log($"{killer} Você vai renascer na cidade.", UiStyle.Hp);

        // O servidor já levou o personagem pra cidade: não manda mais a posição antiga.
        GameSession.PositionX = respawnLogical.X;
        GameSession.PositionY = respawnLogical.Y;
        _lastSentLogical = respawnLogical;
    }

    private void Respawn()
    {
        if (Online && _respawnMap != 0 && _respawnMap != GameSession.MapId) // decisão #100
        {
            var map = _respawnMap;
            _respawnMap = 0;
            ChangeMap(map, MapCatalog.Names.TryGetValue(map, out var name) ? name : "?", _respawnLogical.X, _respawnLogical.Y, $"Você renasceu em {name}.");
            return;
        }
        _respawnMap = 0;
        _dead = false;
        _momentum.Reset(); // DEC-182: volta à vida andando
        _hud.HideBanner();
        _player.Velocity = Vector3.Zero;
        _player.GlobalPosition = LogicalToWorld(_respawnLogical.X, _respawnLogical.Y);
        _spawnSnapped = false; // reencaixa na malha de navegação (o ponto pode cair perto da fonte)
        _spawnWaitFrames = 0;
        _lastSentLogical = WorldToLogical(_player.GlobalPosition);
        UpdateCamera(0);
        Play("Idle", restart: true);
        _stats.Revive();
        RefreshStatsUi();
        _hud.Log($"Você renasceu em {CurrentMapName}.", UiStyle.Gold);
        if (Online) _ = RefreshStatsAsync();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_leavingWorld) return;
        if (@event is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.Keycode)
            {
                case Key.H: ToggleHelmet(); return;
                case Key.P: ToggleMyStore(); return; // decisão #96
                case Key.G: ToggleGuildWindow(); return; // decisão #97
                case Key.F: ToggleSocial(); return; // decisão #99
                case Key.O: _optionsWindow.Toggle(); return;
                case Key.R: CycleRavenMode(); return; // decisão #82
                // Diretor, 2026-12-09: como no MU, a tecla escolhe a habilidade ativa; o botão direito no mundo a usa.
                case >= Key.Key1 and <= Key.Key9: SelectSkillSlot((int)(key.Keycode - Key.Key1)); return;
                case Key.Key0: SelectSkillSlot(9); return;
                case Key.C: _characterWindow.Toggle(); return;
                case Key.V or Key.I: _inventoryWindow.Toggle(); return;
                case Key.Q: UsePotion(0); return;
                case Key.W: UsePotion(1); return;
                case Key.Enter or Key.KpEnter: _hud.OpenChat(); return;
                case Key.Tab or Key.M: ToggleWorldMap(); return;
                case Key.Escape:
                    // Diretor, 2026-12-09: Esc fecha o que estiver aberto; sem nada aberto, abre o menu do jogo.
                    if (EscapeSystemMenu()) return;
                    if (!AnythingOpenForEscape())
                    {
                        OpenSystemMenu();
                        return;
                    }
                    if (_inventoryWindow.Held is not null || _vaultWindow.Held is not null)
                    {
                        _inventoryWindow.CancelHold();
                        _vaultWindow.CancelHold();
                        return;
                    }
                    _shopWindow.Close();
                    _vaultWindow.Close();
                    _chaosWindow.Close();
                    _worldMap.Visible = false;
                    if (_optionsWindow.Visible) _optionsWindow.Toggle();
                    if (_characterWindow.Visible) _characterWindow.Toggle();
                    if (_inventoryWindow.Visible) _inventoryWindow.Toggle();
                    return;
            }
        }

        if (@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right }) ReleaseSkillButton();
        if (@event is InputEventMouseButton { Pressed: true } mouse)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp) _zoomTarget = Mathf.Clamp(_zoomTarget - 0.1f, ZoomMin, ZoomMax);
            else if (mouse.ButtonIndex == MouseButton.WheelDown) _zoomTarget = Mathf.Clamp(_zoomTarget + 0.1f, ZoomMin, ZoomMax);
            else if (mouse.ButtonIndex == MouseButton.Right && _inventoryWindow.Held is not null) _inventoryWindow.CancelHold();
            else if (mouse.ButtonIndex == MouseButton.Right && _vaultWindow.Held is not null) _vaultWindow.CancelHold();
            else if (mouse.ButtonIndex == MouseButton.Right) PressSkillButton(); // Diretor, 2026-12-09: usa a habilidade ativa (segurar repete)
            else if (mouse.ButtonIndex == MouseButton.Left)
            {
                // Item do baú não vai pro chão: clicar no mundo só solta ele de volta.
                if (_vaultWindow.Held is not null)
                {
                    _vaultWindow.CancelHold();
                    return;
                }
                // Item preso ao mouse + clique no mundo = largar no chão (como no MU).
                if (_inventoryWindow.Held is { } held)
                {
                    _ = DropHeldAsync(held.ItemId);
                    return;
                }
                HandleClick(mouse.Position);
            }
        }
    }

    private void HandleClick(Vector2 screenPosition)
    {
        if (_dead) return;
        _pvpTarget = null; // decisão #94: qualquer clique larga o alvo de PvP (o Ctrl+clique abaixo escolhe de novo)
        var from = _camera.ProjectRayOrigin(screenPosition);
        var to = from + _camera.ProjectRayNormal(screenPosition) * 300f;
        // Decisão #94: Ctrl+clique mira só nos jogadores (camada 2) — monstro na frente não atrapalha.
        if (Input.IsKeyPressed(Key.Ctrl) && Online)
        {
            var playerHit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, collisionMask: 2));
            if (playerHit.Count > 0 && playerHit["collider"].As<Node>() is { } p && p.HasMeta("player") && StartPvp(p.GetMeta("player").AsString())) return;
        }
        // Decisão #157: na Lorencia nova o cenário não entra neste raio (ver SkipNewScenery); o clique no chão vale no plano do chão.
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(SkipNewScenery(PhysicsRayQueryParameters3D.Create(from, to)));
        var floor = _newSceneryBody is null ? null : FloorPoint(from, to);
        if (hit.Count == 0 && floor is null) return;

        var collider = hit.Count == 0 ? null : hit["collider"].As<Node>();
        if (TryClickNpc(collider)) return;
        _npcTarget = null;
        if (collider is not null && collider.HasMeta("player"))
        {
            if (Input.IsKeyPressed(Key.Ctrl) && StartPvp(collider.GetMeta("player").AsString())) return; // decisão #94
            if (TryBrowseStoreOf(collider.GetMeta("player").AsString())) return; // decisão #96: jogador com loja aberta
            ShowPlayerMenu(collider.GetMeta("player").AsString(), screenPosition); // decisão #74
            return;
        }
        if (collider is not null && collider.HasMeta("monster"))
        {
            if (!_monsters.TryGetValue(collider.GetMeta("monster").AsInt32(), out var clicked)) return;
            _attackTarget = clicked;
            _moveTarget = null;
            _pickupTarget = null;
            return;
        }

        if (collider is not null && collider.HasMeta("ground_item")
            && _groundViews.TryGetValue(Guid.Parse(collider.GetMeta("ground_item").AsString()), out var groundItem))
        {
            _pickupTarget = groundItem;
            _attackTarget = null;
            _moveTarget = null;
            return;
        }

        _attackTarget = null;
        _pickupTarget = null;
        _moveTarget = floor ?? hit["position"].AsVector3();
    }

    /// <summary>
    /// Decisão #116: movimento do herói, dos monstros e da câmera — a cada quadro da tela (era o _PhysicsProcess, a 60×/s:
    /// com a tela em outro ritmo, a imagem dava trancos). O MoveAndSlide usa o tempo do quadro quando chamado fora da física.
    /// </summary>
    private void TickMovement(double delta)
    {
        if (!_spawnSnapped && !SnapSpawnToNavigation())
            return;

        if (_dead)
        {
            foreach (var m in _monsters.Values) m.Tick(delta);
            TickSummonViews(delta);
            UpdateCamera(delta);
            return;
        }

        _attackCooldown -= delta;
        foreach (var m in _monsters.Values) m.Tick(delta);
        TickSummonViews(delta); // decisão #86

        Vector3? destination = _moveTarget;
        if (_npcTarget is not null)
        {
            destination = TickNpcInteraction();
        }
        else if (_pickupTarget is { } pickup)
        {
            if (!_groundViews.ContainsKey(pickup.GroundId)) _pickupTarget = null;
            else if (Flat(_player.GlobalPosition).DistanceTo(Flat(pickup.Position)) > PickUpDistance) destination = pickup.Position;
            else
            {
                destination = null;
                _pickupTarget = null;
                _ = PickUpAsync(pickup.GroundId);
            }
        }
        else if (_pvpTarget is { } pvp) // decisão #94: Ctrl+clique num jogador
        {
            if (pvp.Dead || !_others.ContainsValue(pvp)) _pvpTarget = null;
            else if (Flat(_player.GlobalPosition).DistanceTo(Flat(pvp.Position)) > (HasBow ? BowRange : AttackRange))
                destination = pvp.Position;
            else
            {
                destination = null;
                FaceTowards(pvp.Position);
                TryAttackPlayer(pvp);
            }
        }
        else if (_attackTarget is { Alive: true } target)
        {
            // Decisão #132: depois de chegar, só volta a andar se o alvo sair mesmo do alcance; e ao perseguir entra um
            // pouco além da borda — antes qualquer centímetro do monstro fazia o herói dar um passinho entre os golpes.
            var range = HasBow ? BowRange : AttackRange;
            var gap = Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position));
            if (gap > range || (_closingIn && gap > range - ChaseSlack))
            {
                destination = target.Position;
                _closingIn = true;
            }
            else
            {
                _closingIn = false;
                destination = null;
                FaceTowards(target.Position);
                TryAttack(target);
            }
        }

        var velocity = Vector3.Zero;
        if (ActionLocksMovement) { } // decisão #132: golpe em andamento = pés no chão (o destino fica guardado e ele anda em seguida)
        else if (destination is { } dest)
        {
            // Decisão #178: o caminho é traçado quando o destino muda e seguido ponto a ponto (ver PlanPath). Ordem nova é
            // o destino que pula (clique em outro lugar); o alvo que só andou um pouco (monstro perseguido) não conta.
            var newOrder = false;
            // O corpo não está onde o último passo o deixou (Investida, Teleporte, volta à vida): o caminho antigo não
            // vale mais, e ir reto para um ponto dele podia cruzar uma parede.
            if (Flat(_player.GlobalPosition).DistanceTo(_pathBodyAt) > 0.02f) _path = [];
            // Traçar um caminho custa perto de 1 ms na malha da Lorencia nova: destino que só andou um pouco (monstro
            // perseguido, cliques seguidos quase no mesmo lugar) refaz o caminho no máximo a cada PathRefresh segundos.
            _pathAge += delta;
            var shifted = _path.Length == 0 ? float.MaxValue : _pathDest.DistanceTo(dest);
            if (shifted > 1f || (shifted > 0.1f && _pathAge >= PathRefresh))
            {
                newOrder = shifted > 1f;
                PlanPath(dest);
            }

            Vector2? onPath = null;
            if (Flat(dest).DistanceTo(Flat(_player.GlobalPosition)) >= 0.2f)
            {
                onPath = NextPathPoint();
                // O caminho acabou e o destino já não é aquele para o qual ele foi traçado: traça já, sem esperar.
                if (onPath is null && _pathDest.DistanceTo(dest) > 0.1f)
                {
                    PlanPath(dest);
                    onPath = NextPathPoint();
                }
            }

            if (onPath is not { } next)
                _moveTarget = null;
            else
            {
                var toNext = next - Flat(_player.GlobalPosition);
                if (toNext.LengthSquared() > 0.0001f)
                {
                    var dir = toNext.Normalized();
                    // Decisão #178: o passo deste quadro não passa do ponto do caminho (com a tela lenta e a quina
                    // curta, o herói passava do ponto e voltava).
                    // Saindo do parado o corpo ganha velocidade em StartRamp segundos, junto com a troca do clipe (antes
                    // ele já saía na velocidade cheia com as pernas ainda na pose de parado, e o pé arrastava 40 cm).
                    var ramp = Mathf.Clamp((float)(_movingFor / StartRamp), 0.3f, 1f);
                    var speed = Mathf.Min(CurrentWalkSpeed * ramp, toNext.Length() / Mathf.Max((float)delta, 0.0001f)); // cavalo: +25% (decisão #82)
                    velocity = new Vector3(dir.X, 0, dir.Y) * speed;
                    // Decisão #178: saindo do parado, ou com uma ordem nova para um rumo bem diferente, o herói vira de
                    // uma vez, como no original (girando aos poucos com o corpo já andando, os dois pés varriam o chão).
                    // Decisão #116: no resto (curvas do caminho, acertos pequenos) vira suave. Empurrado de lado por um
                    // obstáculo, olha para onde o corpo vai de verdade, e não para onde queria ir.
                    if (_movingFor <= 0 || (newOrder && FacingOff(dir) > SnapTurn)) FaceDirection(dir);
                    else TurnTowards(_deflectedTo ?? dir, delta);
                }
            }
        }

        if (destination is null) _path = []; // sem destino: a próxima ordem traça um caminho novo
        velocity.Y = _player.IsOnFloor() ? 0 : _player.Velocity.Y - 20f * (float)delta;
        _player.Velocity = velocity;
        var before = Flat(_player.GlobalPosition);
        _player.MoveAndSlide();
        FollowPathThroughScenery(before, velocity, (float)delta);
        var p = _player.GlobalPosition;
        _player.GlobalPosition = new Vector3(Mathf.Clamp(p.X, -MapHalfSize, MapHalfSize), p.Y, Mathf.Clamp(p.Z, -MapHalfSize, MapHalfSize));
        _pathBodyAt = Flat(_player.GlobalPosition);

        var moving = new Vector2(velocity.X, velocity.Z).Length() > 0.1f;
        _deflectedTo = DeflectedDirection(new Vector2(velocity.X, velocity.Z), Flat(_player.GlobalPosition) - before, (float)delta);
        // Decisão #133: mandou andar e o corpo quase não saiu do lugar (parede, portão, NPC na frente) — depois de um
        // instante larga a ordem e para, em vez de ficar correndo sem sair do lugar.
        var wanted = new Vector2(velocity.X, velocity.Z).Length() * (float)delta;
        var stuck = moving && Flat(_player.GlobalPosition).DistanceTo(before) < wanted * 0.2f;
        _blockedFor = stuck ? _blockedFor + delta : 0;
        if (_blockedFor > BlockedLimit)
        {
            (_moveTarget, _pickupTarget, _attackTarget, _npcTarget, _pvpTarget) = (null, null, null, null, null);
            (_blockedFor, moving) = (0, false);
            _momentum.Reset(); // DEC-182: travou e largou a ordem = parou
        }
        _movingFor = moving ? _movingFor + delta : 0;
        // DEC-182: o embalo. Golpe e habilidade zeram (a morte zera em Die e Respawn); parar por um instante entre dois
        // cliques, não. Conta o corpo que saiu do lugar: empurrando uma parede (#133) ele está parado.
        var town = InTown; // uma leitura por quadro: o embalo e a arma nas costas seguem o mesmo sinal
        if (_anim is not null && _anim.IsPlaying() && AnimationRules.IsAction(_anim.CurrentAnimation)) _momentum.Reset();
        else _momentum.Advance((float)delta, moving && !stuck, town);
        UpdateSheath(town, delta); // 2026-12-10: na cidade a arma vai para as costas (Game.Weapons.cs)
        if (moving)
        {
            var move = MoveAnimation;
            if (_anim?.CurrentAnimation != move) { _groundSpeed = CurrentWalkSpeed; Play(move); }
            // O ritmo do passo segue o chão que o corpo andou de verdade, não a velocidade pedida: encostado numa
            // quina ou fazendo a curva o corpo anda menos, e com o clipe na velocidade cheia o pé patinava.
            else if (_anim is not null)
            {
                var real = Flat(_player.GlobalPosition).DistanceTo(before) / Mathf.Max((float)delta, 0.0001f);
                // na saída o passo acompanha o corpo quadro a quadro; depois, amortecido
                // (DEC-182: e também enquanto a velocidade passa do andar para a corrida, senão o clipe atrasa e o pé escorrega)
                _groundSpeed = _movingFor < StartRamp * 1.5 || _momentum.Run is > 0f and < 1f
                    ? real : Mathf.Lerp(_groundSpeed, real, 1f - Mathf.Exp(-12f * (float)delta));
                var clipSpeed = move == "Run" ? _runClipSpeed : _walkClipSpeed;
                // DEC-182: o AnimationPlayer tem um ritmo só para os dois clipes enquanto eles se misturam. O chão que o
                // pé cobre nessa hora é a média dos dois, no peso da mistura: com o ritmo do clipe novo sozinho, o pé do
                // clipe que sai ficava para trás (andar → corrida) ou disparava (corrida → andar na borda da cidade).
                if (_gaitBlendLeft > 0f) clipSpeed = Mathf.Lerp(clipSpeed, _gaitFromClipSpeed, _gaitBlendLeft / _gaitBlendTotal);
                _anim.SpeedScale = Mathf.Clamp(_groundSpeed / clipSpeed, 0.3f, 2.2f);
                if (_gaitBlendLeft > 0f) _gaitBlendLeft -= (float)delta * _anim.SpeedScale; // a mistura conta no tempo do clipe
            }
        }
        else if ((string?)_anim?.CurrentAnimation is "Walk" or "Run") Play("Idle");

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

        // Decisão #160: na Lorencia nova o ponto andável mais próximo pode ser um bolsão fechado da planta (um tile
        // livre no meio de uma construção) ou o topo de um bloco — de lá o herói não sai. Vale o chão ligado à cidade.
        if (_newSceneryBody is not null && closest != Vector3.Zero && ReachableGround(map, closest) is { } open)
            closest = open;

        if (closest != Vector3.Zero && Flat(closest).DistanceTo(Flat(_player.GlobalPosition)) > 0.3f)
        {
            _player.GlobalPosition = closest + Vector3.Up * 0.1f;
            var logical = WorldToLogical(_player.GlobalPosition);
            if (Online && ((Vector2)(logical - _lastSentLogical)).Length() > ServerMoveStep)
                _ = RelocateOnServerAsync(logical);
        }
        _spawnSnapped = true;
        return true;
    }

    /// <summary>Passo de cada pedido ao levar o herói a um ponto distante (o servidor aceita 50 unidades por pedido).</summary>
    private const float ServerMoveStep = 40f;

    /// <summary>
    /// Decisão #160: devolve o chão andável mais próximo de <paramref name="from"/> que tem caminho até a chegada da
    /// cidade do mapa, ou <c>null</c> se o próprio ponto já serve. Procura em anéis de um tile em volta.
    /// </summary>
    private static Vector3? ReachableGround(Rid map, Vector3 from)
    {
        var (_, townX, townY) = MapCatalog.RespawnPoint(GameSession.MapId);
        var town = NavigationServer3D.MapGetClosestPoint(map, LogicalToWorld(townX, townY));
        if (town == Vector3.Zero) return null;

        bool Reaches(Vector3 p)
        {
            if (Mathf.Abs(p.Y - town.Y) > 0.5f) return false; // em cima de um bloco, não no chão
            var path = NavigationServer3D.MapGetPath(map, p, town, true);
            return path.Length > 0 && Flat(path[^1]).DistanceTo(Flat(town)) < 0.5f;
        }

        if (Reaches(from)) return null;
        const float tile = 0.96f;
        for (var radius = tile; radius <= 40 * tile; radius += tile)
            for (var i = 0; i < 16; i++)
            {
                var angle = Mathf.Tau * i / 16;
                var probe = new Vector3(from.X + Mathf.Cos(angle) * radius, town.Y, from.Z + Mathf.Sin(angle) * radius);
                var near = NavigationServer3D.MapGetClosestPoint(map, probe);
                if (Flat(near).DistanceTo(Flat(probe)) < 0.3f && Reaches(near)) return near;
            }
        return town;
    }

    /// <summary>
    /// Decisão #160: avisa o servidor de que o herói foi levado a um ponto longe do salvo, em passos que ele aceita —
    /// senão o primeiro movimento seria recusado e o herói voltaria para o lugar de onde não sai.
    /// </summary>
    private async System.Threading.Tasks.Task RelocateOnServerAsync(Vector2I to)
    {
        _moveInFlight = true;
        try
        {
            var at = (Vector2)_lastSentLogical;
            var goal = (Vector2)to;
            for (var guard = 0; guard < 64 && at.DistanceTo(goal) > 0.5f; guard++)
            {
                var next = at.DistanceTo(goal) <= ServerMoveStep ? goal : at + (goal - at).Normalized() * ServerMoveStep;
                var (success, _, x, y) = await GameSession.Connection!.SendMoveAsync(Mathf.RoundToInt(next.X), Mathf.RoundToInt(next.Y));
                if (!success) break;
                at = new Vector2(x, y);
                _lastSentLogical = new Vector2I(x, y);
                (GameSession.PositionX, GameSession.PositionY) = (x, y);
            }
        }
        finally
        {
            _moveInFlight = false;
        }
    }

    private void TryAttack(Monster target)
    {
        if (_attackCooldown > 0 || _attackInFlight || SkillSwingUncut) return; // não corta o golpe de uma habilidade antes do ponto de corte (VFX/M8)
        if (HasBow && !HasArrows) // decisão #78: arco sem flechas não atira
        {
            _hud.Log(ArcheryRules.NoArrows, UiStyle.TextDim);
            _attackTarget = null;
            return;
        }
        // Mesmo intervalo do servidor (CombatFormulas.AttackCooldownMs) + folga da rede — senão ele recusa com "aguarde o cooldown".
        _attackCooldown = Math.Max(OfflineAttackCooldown, _stats.AttackCooldownMs / 1000.0 + 0.06);
        PlayAttack();
        if (HasBow) ShootArrowVisual(target);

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
                // "Chegue mais perto": o monstro andou — o herói continua indo atrás, sem poluir as mensagens.
                if (r.Message.StartsWith("Chegue mais perto")) return;
                if (r.Message.Contains("já foi derrotado"))
                {
                    _attackTarget = null; // normalmente foi uma habilidade sua que acabou de matar: sem aviso
                    return;
                }
                if (r.Message == ArcheryRules.NoArrows) _attackTarget = null;
                _hud.Log(r.Message, UiStyle.TextDim);
                return;
            }
            // A flecha gasta (decisão #78): a mochila mostra quantas sobraram.
            if (HasBow && !r.MonsterKilled) _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);

            await ApplyOnlineHitAsync(target, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
            if (r.Counter is { } counter) ApplyCounter(counter, target.Name);
        }
        finally
        {
            _attackInFlight = false;
        }
    }

    /// <summary>Golpe aceito pelo servidor (ataque normal ou habilidade): número de dano, HP do monstro e, se morreu, as recompensas.</summary>
    private async System.Threading.Tasks.Task ApplyOnlineHitAsync(Monster? target, int damage, bool critical, bool excellent, bool killed, int remainingHp,
        long xp, long zen, bool leveledUp, int newLevel, string? dropName, bool dropExcellent)
    {
        await WaitForImpactAsync(); // decisão #126: o número aparece quando a arma acerta, não no clique
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (target is not null)
        {
            target.ShowDamage(damage, critical, excellent);
            if (!killed) target.State.Hp = remainingHp;
        }
        _hud.UpdateStats(_stats);
        if (!killed) return;

        if (target is not null)
        {
            target.State.Alive = false; // o servidor confirma na próxima consulta (e diz quando ele volta)
            if (_attackTarget == target) _attackTarget = null;
            _hud.Log(GameSession.MapId == CastleSiegeRules.MapId ? $"{target.Name} caiu!" : $"{target.Name} derrotado! +{xp} XP.{ZenOnGroundNote(zen)}"); // #103: portão/estátua não dão nada
        }
        else
        {
            _hud.Log($"Monstros derrotados! +{xp} XP.{ZenOnGroundNote(zen)}");
        }
        if (dropName is not null) _hud.Log($"Item caiu no chão: {dropName}{(dropExcellent ? " (Excelente!)" : "")}", UiStyle.Gold);
        if (leveledUp) _hud.Log($"Subiu para o nível {newLevel}! Distribua os pontos na janela do personagem (C).", UiStyle.Xp);
        await RefreshStatsAsync();
        await RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false); // Zen novo
        if (dropName is not null || zen > 0) await RefreshGroundAsync(); // o Zen também cai no chão (Diretor, 2026-12-09)
    }

    /// <summary>Drop de Zen (Diretor, 2026-12-09): o abate diz que o Zen caiu; ele só entra ao pegar.</summary>
    private static string ZenOnGroundNote(long zen) => zen > 0 ? $" {ItemCatalog.ZenName(zen)} no chão." : "";

    private void AttackOffline(Monster target)
    {
        if (_offlineInventory!.ShootArrow() is { } noArrows) // mesma regra do servidor (decisão #78)
        {
            _hud.Log(noArrows, UiStyle.TextDim);
            _attackTarget = null;
            return;
        }
        if (HasBow) _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
        var damage = Math.Max(1, (int)(_stats.RollPhysicalAttack(_random) * OfflineDamageBuff) - target.Level * 2);
        var crit = _random.NextDouble() < _stats.CriticalChance;
        if (crit) damage *= 2;
        var excellent = _random.NextDouble() < _stats.Gear.ExcellentChance; // decisão #91: só com a opção da arma
        if (excellent) damage = (int)(damage * 1.3);
        target.ShowDamage(damage, crit, excellent);
        if (MonsterBrain.ApplyDamage(target.State, damage, LocalHeroId)) // mesmo cérebro do servidor: passa a te perseguir, ou morre
            OfflineMonsterKilled(target);
        RefreshStatsUi();
    }

    /// <summary>Offline: recompensas de monstro morto (mesmas fórmulas do servidor) e drop no chão.</summary>
    private void OfflineMonsterKilled(Monster target)
    {
        if (_attackTarget == target) _attackTarget = null;
        var xpGain = (long)(PlayerStats.ExpNeeded(target.Level) * 0.025);
        if (_stats.Gear.HpOnKill) _stats.HealHpFraction(1 / 8.0); // decisão #91: recupera 1/8 ao matar
        if (_stats.Gear.MpOnKill) _stats.HealMpFraction(1 / 8.0);
        var levels = _stats.GainExperienceOffline(xpGain);
        if (_stats.Class == CharacterClass.DarkLord) _offlineInventory!.FeedPets(xpGain, _stats.Command); // decisão #82
        // Drop de Zen (Diretor, 2026-12-09), como no servidor: Zen ou item, nunca os dois; o Zen cai no chão onde o monstro morreu.
        var spot = WorldToLogical(target.Position);
        long zenGain = 0;
        var drop = _offlineInventory!.RollOfflineDrop(target.Level, spot.X, spot.Y);
        if (drop is null && _random.NextDouble() < ItemCatalog.ZenDropChance)
        {
            zenGain = ItemOptions.ApplyZen((long)(target.Level * 50 * (0.8 + _random.NextDouble() * 0.4)), _stats.Gear); // CombatFormulas.ZenDrop; #91
            _offlineInventory.DropZen(zenGain, spot.X, spot.Y);
        }
        _hud.Log($"{target.Name} derrotado! +{xpGain} XP.{ZenOnGroundNote(zenGain)} (offline)");
        if (levels > 0) _hud.Log($"Subiu para o nível {_stats.Level}! Distribua os pontos na janela do personagem (C).", UiStyle.Xp);
        if (drop is { } d)
            _hud.Log($"Item caiu no chão: {ItemVisuals.DisplayName(d.Name, d.IsExcellent, d.UpgradeLevel)}", UiStyle.Gold);
        _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
        _ = RefreshGroundAsync();
    }

    /// <summary>Decisão #89: faixa da durabilidade já avisada de cada item equipado (pra não repetir o aviso).</summary>
    private readonly Dictionary<Guid, double> _durabilityWarned = new();

    /// <summary>Avisa quando uma peça equipada cai abaixo de 20% ou quebra (como o ícone de durabilidade do original).</summary>
    private void WarnDurability(InventoryData inventory)
    {
        foreach (var item in inventory.Items.Where(i => i.IsEquipped && i.MaxDurability > 0))
        {
            var factor = DurabilityRules.Factor(item.Durability, item.MaxDurability);
            var band = factor <= 0 ? 0 : factor <= 0.5 ? 0.5 : 1;
            var before = _durabilityWarned.GetValueOrDefault(item.ItemId, 1);
            _durabilityWarned[item.ItemId] = band;
            if (band >= before) continue;
            var pair = DualWieldRules.IsWeapon(item.TemplateId) && inventory.Items.Count(i => i.IsEquipped && DualWieldRules.IsWeapon(i.TemplateId)) > 1;
            _hud.Log(band <= 0
                ? $"{item.Name} quebrou e não dá mais atributos{(pair ? " (nem conta como segunda arma)" : "")} — conserte com o Hanzo (ou na mochila)."
                : $"{item.Name} está quase quebrando ({item.Durability}/{item.MaxDurability}).", UiStyle.TextDim);
        }
    }

    private async System.Threading.Tasks.Task RefreshStatsAsync()
    {
        if (Online)
        {
            var (success, message, stats) = await GameSession.Connection!.SendGetCharacterStatsAsync();
            if (success && stats is { } s) { _stats.Apply(s); RebuildSkillBar(); } // #113: magia nova aprendida entra na barra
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

    // --- inventário e chão (decisão #63) --------------------------------------------------------

    /// <summary>Executa uma ação de inventário (servidor ou offline) e aplica o inventário que volta.</summary>
    private async System.Threading.Tasks.Task<bool> RunInventoryActionAsync(
        Func<System.Threading.Tasks.Task<(bool Success, string Message, InventoryData Inventory)>> action, bool logSuccess = true)
    {
        if (_inventoryBusy) return false;
        _inventoryBusy = true;
        try
        {
            var (success, message, inventory) = await action();
            if (!success) _hud.Log(message, UiStyle.TextDim);
            else if (logSuccess) _hud.Log(message);

            // Falha "dura" (sem personagem) volta vazia: não apaga a janela por isso.
            if (success || inventory.Items.Count > 0) ApplyInventory(inventory);
            else _inventoryWindow.CancelHold();
            return success;
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no inventário: {e.Message}", UiStyle.TextDim);
            _inventoryWindow.CancelHold();
            return false;
        }
        finally
        {
            _inventoryBusy = false;
        }
    }

    private void ApplyInventory(InventoryData inventory)
    {
        _chaosWindow?.Sync(inventory); // antes da mochila: ela apaga o que ainda está na máquina
        _inventoryWindow.SetInventory(inventory);

        var weapon = _inventoryWindow.EquippedIn(Items.Slots.Weapon);
        var defense = 0;
        foreach (var item in inventory.Items)
            if (item.IsEquipped && item.EquippedSlot is not Items.Slots.Weapon && !DualWieldRules.IsWeapon(item.TemplateId)) // decisão #92: o escudo também conta (arma na esquerda não), como no servidor
                defense += (int)(item.Defense * DurabilityRules.Factor(item.Durability, item.MaxDurability)); // decisão #89
        static (int Min, int Max) Damage(InventoryItemData w)
        {
            var factor = DurabilityRules.Factor(w.Durability, w.MaxDurability);
            return factor < 1 ? ((int)(w.MinDamage * factor), (int)(w.MaxDamage * factor)) : (w.MinDamage, w.MaxDamage);
        }
        // Duas armas (Diretor, 2026-12-09), como DualWieldRules.WeaponHands no servidor: a arma da esquerda conta; com duas
        // (classe que pode) vale a média de cada ponta e o × DualMultiplier; classe que não pode fica com a primeira.
        var hands = new[] { weapon, _inventoryWindow.EquippedIn(Items.Slots.Shield) }
            .OfType<InventoryItemData>().Where(i => DualWieldRules.IsWeapon(i.TemplateId)).ToList();
        if (hands.Count > 1 && !DualWieldRules.CanDualWield((CharacterClass)GameSession.ActiveCharacterClass)) hands = [hands[0]];
        hands = DualWieldRules.CountingWeapons(hands, i => i.MaxDurability > 0 && i.Durability <= 0); // quebrada não conta como segunda arma (Diretor, 2026-12-09)
        var damages = hands.Select(Damage).ToList();
        var (weaponMin, weaponMax) = damages.Count == 0 ? (0, 0) : (damages.Sum(d => d.Min) / damages.Count, damages.Sum(d => d.Max) / damages.Count);
        _stats.SetEquipment(weaponMin, weaponMax, defense, weapon is { } w && ArcheryRules.IsBow(w.TemplateId),
            hands.Count > 1 ? DualWieldRules.DualMultiplier : 1);
        WarnDurability(inventory);
        _stats.SetGear(ItemOptions.Gear(inventory.Items.Where(i => i.IsEquipped).Select(i => // decisões #90/#91: Sorte e opções Excelentes
            new GearPiece(i.TemplateId, i.Options, i.IsExcellent, i.MaxDurability > 0 && i.Durability <= 0, i.UpgradeLevel)))); // #92: nível das asas/escudo
        RebuildSkillBar(); // decisão #85: o golpe da arma muda com a arma
        RefreshStatsUi();
        ApplyEquipmentVisuals();
        UpdatePotionSlots();
    }

    /// <summary>As cinco peças de armadura e a arma do modelo 3D acompanham o inventário (decisões #80 e #127).</summary>
    private void ApplyEquipmentVisuals()
    {
        var helmEquipped = _inventoryWindow.EquippedIn(Items.Slots.Helm) is not null;
        if (_helmet is not null) _helmet.Visible = helmEquipped && !_helmetHidden;
        ApplyArmorVisuals();
        ApplyWeaponVisuals();
        _hud.SetHelmet((_helmet is not null || _armorPieces.Count > 0) && helmEquipped, helmEquipped && !_helmetHidden);
    }

    private async System.Threading.Tasks.Task DropHeldAsync(Guid itemId)
    {
        if (await RunInventoryActionAsync(() => _inventory.DropAsync(itemId)))
            await RefreshGroundAsync();
    }

    private async System.Threading.Tasks.Task PickUpAsync(Guid groundId)
    {
        if (_pickupInFlight) return;
        _pickupInFlight = true;
        try
        {
            // O servidor confere a distância pela posição que ele conhece: manda a atual antes.
            if (Online)
            {
                var logical = WorldToLogical(_player.GlobalPosition);
                if (logical != _lastSentLogical) await SendMoveAsync(logical);
            }
            // Drop de Zen (Diretor, 2026-12-09): a pilha soma o Zen (a janela da mochila atualiza com a resposta) e o log mostra "+N Zen".
            // Quem pega fica com a pilha inteira (o Diretor tirou a divisão): o servidor credita exatamente a quantia dela.
            var zen = _groundViews.TryGetValue(groundId, out var view) && view.IsZen;
            string? answer = null;
            var ok = await RunInventoryActionAsync(async () =>
            {
                var r = await _inventory.PickUpAsync(groundId);
                answer = r.Message;
                return r;
            });
            if (ok && zen) _hud.Log($"+{ItemCatalog.ZenName(view!.ZenAmount)}", UiStyle.Gold);
            else if (!ok && answer is not null) RefusePickUp(groundId, answer); // só recusa que veio da resposta (não "ocupado")
            await RefreshGroundAsync();
        }
        finally
        {
            _pickupInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task RefreshGroundAsync()
    {
        try
        {
            var (success, _, items) = await _inventory.GroundItemsAsync();
            if (success) SyncGroundItems(items);
        }
        catch (Exception e)
        {
            GD.PrintErr($"Itens no chão: {e.Message}");
        }
    }

    private void SyncGroundItems(List<GroundItemData> items)
    {
        var current = new HashSet<Guid>();
        foreach (var item in items)
        {
            current.Add(item.GroundId);
            if (_groundViews.ContainsKey(item.GroundId)) continue;
            var position = LogicalToWorld(item.X, item.Y);
            var map = _agent.GetNavigationMap();
            var onGround = NavigationServer3D.MapGetClosestPoint(map, position);
            if (onGround != Vector3.Zero && Flat(onGround).DistanceTo(Flat(position)) < 1.5f) position = onGround;
            _groundViews[item.GroundId] = new GroundItemView(this, item, position);
        }

        foreach (var id in new List<Guid>(_groundViews.Keys))
        {
            if (current.Contains(id)) continue;
            _groundViews[id].Free();
            _groundViews.Remove(id);
        }
    }

    private void SyncMovement(double delta)
    {
        if (!Online || _dead) return;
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

    /// <summary>
    /// Decisão #116: câmera de ângulo fixo, como no MU — a câmera fica sempre na mesma posição em relação a um ponto que
    /// segue o herói suavemente (e o zoom chega no alvo aos poucos). Antes ela atrasava a posição mas olhava direto pro herói,
    /// então o ângulo mudava a cada passo ("nadava"). Suavização independente do FPS.
    /// </summary>
    private void UpdateCamera(double delta)
    {
        var focus = _player.GlobalPosition + Vector3.Up * 1.0f;
        if (delta <= 0 || !_cameraPlaced)
        {
            (_cameraFocus, _zoom, _cameraPlaced) = (focus, _zoomTarget, true);
        }
        else
        {
            _cameraFocus = _cameraFocus.Lerp(focus, 1f - Mathf.Exp(-CameraFollow * (float)delta));
            _zoom = Mathf.Lerp(_zoom, _zoomTarget, 1f - Mathf.Exp(-CameraZoomSpeed * (float)delta));
        }
        // Do zoom normal pra fora o ângulo é fixo, como no MU. Decisão #130: ao aproximar, a câmera também desce
        // e mira na altura do rosto, pra dar pra ver o personagem de frente em vez de só o topo da cabeça.
        var arm = CameraOffset - Vector3.Up * 1.0f;
        var near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, ZoomMin, Mathf.Min(_zoom, 1f)));
        var flat = (arm with { Y = 0 }).Normalized();
        var pitch = Mathf.Lerp(Mathf.Atan2(arm.Y, (arm with { Y = 0 }).Length()), Mathf.DegToRad(CloseUpPitch), near);
        var target = _cameraFocus + Vector3.Up * (CloseUpRise * near);
        _camera.GlobalPosition = target + (flat * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch)) * (arm.Length() * _zoom);
        _camera.LookAt(target);
        Minimap.View = ScreenBasisOfMap();
    }

    /// <summary>
    /// Decisão #117: como os eixos lógicos do mapa aparecem na tela (direita, baixo) com a câmera atual — o minimapa e o
    /// mapa grande giram junto, como no original.
    /// </summary>
    private Transform2D ScreenBasisOfMap()
    {
        var right = (_camera.GlobalBasis.X with { Y = 0 }).Normalized();
        var forward = ((-_camera.GlobalBasis.Z) with { Y = 0 }).Normalized();
        Vector2 OnScreen(Vector3 d) => new(d.Dot(right), -d.Dot(forward));
        return new Transform2D(OnScreen(Vector3.Right), OnScreen(new Vector3(0, 0, MapYSign)), Vector2.Zero);
    }

    /// <summary>Decisão #116: quão rápido a câmera alcança o herói e o zoom alcança o alvo (por segundo).</summary>
    private const float CameraFollow = 14f, CameraZoomSpeed = 10f, TurnSpeed = 18f;
    /// <summary>Zoom: 1 é a distância normal. No mais perto a câmera fica a <see cref="CloseUpPitch"/> graus do chão e mira <see cref="CloseUpRise"/> m acima do peito.</summary>
    private const float ZoomMin = 0.3f, ZoomMax = 1.6f, CloseUpPitch = 12f, CloseUpRise = 0.45f;

    // Decisão #178: para onde o corpo foi de verdade no último quadro, quando um obstáculo o desviou do rumo pedido.
    private Vector2? _deflectedTo;
    // Decisão #178: há quanto tempo o herói anda sem parar; em quantos segundos ele ganha velocidade ao sair do parado
    // (o mesmo tempo da troca do clipe de parado para o de andar); e a partir de que ângulo uma ordem nova vira de uma vez.
    private double _movingFor;
    // DEC-182: há quanto tempo anda sem parar fora da cidade, e a passagem de velocidade do andar para a corrida.
    private MovementRules.Momentum _momentum; // campo, nunca propriedade: é uma struct que muda a si mesma
    // DEC-182: mistura do andar com a corrida, no tempo do clipe. Para a corrida é curta: o pé da corrida sai do chão
    // bem antes do pé do andar, e enquanto os dois se misturam o pé de apoio é puxado (medido: 16 cm com 0,22, 11 com
    // 0,12). Para o andar (borda da cidade) dura o mesmo que a perda de velocidade, senão o andar sobra sozinho com o
    // corpo ainda rápido e as pernas disparam.
    private const float ToRunBlend = 0.12f, ToWalkBlend = 0.22f;
    private float _gaitBlendLeft, _gaitBlendTotal = ToRunBlend, _gaitFromClipSpeed; // quanto falta da mistura, quanto ela dura e a velocidade do clipe que sai
    private const double StartRamp = 0.12, StartBlend = 0.03, LeaveActionBlend = 0.05;
    // Em que fração do clipe um pé está embaixo do corpo e o outro passa no ar: o andar e o correr saem do parado a
    // partir daí. Depende do modelo (ver StartPhasesOf); zero é o começo do clipe, como era antes.
    private float _walkStartPhase, _runStartPhase;
    private const float SnapTurn = Mathf.Pi / 3f;

    /// <summary>O rumo real do corpo quando ele anda mais de um quinto do pedido e mais de 14 graus fora do rumo; senão nulo.</summary>
    private static Vector2? DeflectedDirection(Vector2 wanted, Vector2 moved, float delta)
    {
        var asked = wanted.Length() * delta;
        if (asked < 0.0001f || moved.Length() < asked * 0.2f) return null;
        var real = moved.Normalized();
        return real.Dot(wanted.Normalized()) < 0.97f ? real : null;
    }

    /// <summary>
    /// Decisão #178: o corpo do herói cabe na folga que a malha de navegação deixa das paredes. Na Lorencia nova a folga
    /// é de 0,25 m e o corpo tinha 0,35 m de raio: em toda quina ele raspava na parede, perdia metade da velocidade e o
    /// pé escorregava (o Diretor viu o herói "mancando" e "deslizando"). Se o corpo não cabe na folga (raio acima de
    /// 0,75 da folga), o raio passa a metade dela. Nos mapas de folga 0,5 m o corpo (0,35 m) cabe e não muda: na rota
    /// medida ele não raspava em nada.
    /// </summary>
    private void FitBodyToNavigation(NavigationRegion3D navRegion)
    {
        var margin = navRegion.NavigationMesh?.AgentRadius ?? 0.5f;
        if (GetNodeOrNull<CollisionShape3D>("Player/CollisionShape3D") is { Shape: CapsuleShape3D capsule } body && capsule.Radius > margin * 0.75f)
            body.Shape = new CapsuleShape3D { Radius = margin * 0.5f, Height = capsule.Height };
    }

    // Decisão #178: o caminho do herói até o destino, o ponto dele para onde o herói anda agora e o destino para o
    // qual foi traçado.
    private Vector3[] _path = [];
    private int _pathAt;
    private Vector3 _pathDest;
    private float _pathGap; // quanto faltava até o ponto do caminho no último quadro
    private Vector2 _pathBodyAt; // onde o último passo deixou o corpo
    private double _pathAge; // há quanto tempo o caminho foi traçado
    private const double PathRefresh = 0.2;
    /// <summary>A que distância, no chão, um ponto do caminho conta como alcançado.</summary>
    private const float PathReach = 0.05f;

    /// <summary>
    /// Decisão #178: traça o caminho pela malha de navegação e o herói passa por todos os pontos dele, um por um.
    /// Antes quem dava o próximo ponto era o agente de navegação, que troca de ponto a 0,6 m de distância: nas quinas ele
    /// cortava caminho por cima da folga da parede, e onde dois pontos ficam a menos de 0,6 m um do outro pulava o do
    /// meio e mandava o herói reto contra a ponta da parede, onde ele ficava andando no lugar.
    /// </summary>
    private void PlanPath(Vector3 dest)
    {
        _path = NavigationServer3D.MapGetPath(_agent.GetNavigationMap(), _player.GlobalPosition, dest, true);
        (_pathAt, _pathDest, _pathGap, _pathAge) = (0, dest, float.MaxValue, 0);
    }

    /// <summary>O próximo ponto do caminho que o herói ainda não alcançou; nulo quando o caminho acabou.</summary>
    private Vector2? NextPathPoint()
    {
        var here = Flat(_player.GlobalPosition);
        // O herói ficou mais longe do ponto do que estava: algo o tirou do caminho (habilidade que desloca, volta à
        // vida). Traça de novo a partir de onde ele está, em vez de ir reto para um ponto do caminho antigo.
        if (_pathAt < _path.Length && here.DistanceTo(Flat(_path[_pathAt])) > _pathGap + 0.3f) PlanPath(_pathDest);
        var at = _pathAt;
        while (_pathAt < _path.Length && here.DistanceTo(Flat(_path[_pathAt])) <= PathReach) _pathAt++;
        if (_pathAt >= _path.Length) return null;
        var next = Flat(_path[_pathAt]);
        _pathGap = _pathAt == at ? Mathf.Min(_pathGap, here.DistanceTo(next)) : here.DistanceTo(next);
        return next;
    }

    /// <summary>
    /// Decisão #178: na Lorencia nova quem mantém o herói fora das paredes é o caminho, que só passa por onde a grade
    /// do mapa deixa (DEC-156). A malha de navegação encosta na quina de algumas paredes (a folga some na diagonal da
    /// célula), e ali o corpo batia na ponta da parede e parava. Se neste quadro o corpo esbarrou no cenário, vale o
    /// passo pedido pelo caminho — mas só se esse passo termina em cima da malha: um passo que sai dela (caminho velho,
    /// reta que cruza uma parede) fica barrado pela parede. NPC, que não está na malha, continua barrando.
    /// </summary>
    private void FollowPathThroughScenery(Vector2 before, Vector3 velocity, float delta)
    {
        if (_newSceneryBody is null || new Vector2(velocity.X, velocity.Z).LengthSquared() < 0.01f) return;
        for (var i = 0; i < _player.GetSlideCollisionCount(); i++)
        {
            var hit = _player.GetSlideCollision(i);
            if (hit.GetCollider() != _newSceneryBody || hit.GetNormal().Y > 0.7f) continue; // outro corpo, ou o chão
            var step = new Vector3(before.X + velocity.X * delta, _player.GlobalPosition.Y, before.Y + velocity.Z * delta);
            var onNav = NavigationServer3D.MapGetClosestPoint(_agent.GetNavigationMap(), step);
            if (Flat(onNav).DistanceTo(Flat(step)) <= OnNavTolerance) _player.GlobalPosition = step;
            return;
        }
    }

    /// <summary>A que distância da malha de navegação, no chão, um passo ainda conta como em cima dela.</summary>
    private const float OnNavTolerance = 0.03f;

    /// <summary>Quanto o modelo está virado para fora do rumo, em radianos.</summary>
    private float FacingOff(Vector2 direction) => Mathf.Abs(Mathf.AngleDifference(_model.Rotation.Y, Mathf.Atan2(direction.X, direction.Y)));

    /// <summary>Vira de uma vez para o rumo.</summary>
    private void FaceDirection(Vector2 direction) => _model.Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Y), 0);

    /// <summary>Decisão #116: vira o herói aos poucos na direção do movimento (rápido: ~0,15 s pra meia volta).</summary>
    private void TurnTowards(Vector2 direction, double delta)
    {
        if (direction.LengthSquared() < 0.0001f) return;
        var target = Mathf.Atan2(direction.X, direction.Y);
        var y = Mathf.LerpAngle(_model.Rotation.Y, target, 1f - Mathf.Exp(-TurnSpeed * (float)delta));
        _model.Rotation = new Vector3(0, y, 0);
    }

    /// <summary>Vira de uma vez pro ponto (atacar, usar habilidade, falar com NPC — como no original).</summary>
    private void FaceTowards(Vector3 point)
    {
        var d = Flat(point) - Flat(_player.GlobalPosition);
        if (d.LengthSquared() < 0.0001f) return;
        _model.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Y), 0);
    }

    // Decisões #123/#124/#126: no tamanho do herói, a corrida do Mixamo cobre ~3,5 m/s e o andar ~1,75 m/s (clipes a
    // 30 quadros/s); o ritmo acompanha a velocidade de verdade (cidade, campo, cavalo, lentidão) pra os pés não escorregarem.
    private const float RunAnimationSpeed = AnimationRules.RunClipSpeed, WalkAnimationSpeed = AnimationRules.WalkClipSpeed;
    // Quanto chão os clipes do modelo do herói cobrem por segundo (ver ClipSpeedsOf) e quanto o corpo andou de verdade.
    private float _runClipSpeed = RunAnimationSpeed, _walkClipSpeed = WalkAnimationSpeed, _groundSpeed;

    // Decisão #126: o golpe toca no ritmo do intervalo de ataque e o dano aparece quando a arma acerta.
    private float _actionSpeed = 1f;
    private int _swing;
    private ulong _impactAtMs;

    /// <summary>Toca um golpe do começo, na velocidade que cabe no intervalo até o próximo (decisão #126).</summary>
    private void PlayAction(string clip, double window, bool melee)
    {
        if (_anim is null) return;
        string? name = clip;
        while (name is not null && !_anim.HasAnimation(name)) name = AnimationRules.Fallback(name);
        if (name is null) return;
        // 2026-12-10: a arma guardada nas costas volta à mão no começo de qualquer golpe, habilidade ou buff, antes de
        // o rastro olhar para ela (StartAttackTrails e StartWeaponTrail só seguem arma visível). 2026-12-11: só as peças;
        // os clipes de parado e andar ficam como estão até o golpe sair (trocar agora cortaria a mistura em curso)
        _gear?.SetSheathed(false, clipsLater: true);
        var length = _anim.GetAnimation(name).Length;
        _actionSpeed = AnimationRules.ActionSpeed(length, window);
        _impactAtMs = melee ? Time.GetTicksMsec() + (ulong)(ImpactDelay(name, length, _actionSpeed) * 1000) : 0;
        Play(name, restart: true);
    }

    /// <summary>Ataque normal: dois cortes que se alternam; o arco só tem o tiro (a flecha já mostra o tempo).
    /// Com arma de corpo a corpo, a lâmina deixa o rastro da composição do clipe (StartAttackTrails; só aparência).</summary>
    private void PlayAttack()
    {
        PlayAction(HasBow ? "Attack" : AnimationRules.AttackClip(_swing++), _attackCooldown, melee: !HasBow);
        StartAttackTrails();
    }

    /// <summary>Cada habilidade com o seu golpe (AnimationRules.SkillClip), no ritmo da recarga dela.</summary>
    private void PlaySkill(SkillTemplate s)
    {
        var clip = AnimationRules.SkillClip(s);
        CutAttackTrails(); // o rastro do ataque normal não passa para a habilidade (nem quando ela toca o mesmo clipe)
        PlayAction(clip, CooldownSeconds(s), melee: clip.StartsWith("Skill", StringComparison.Ordinal));
    }

    private async System.Threading.Tasks.Task WaitForImpactAsync()
    {
        var now = Time.GetTicksMsec();
        if (_impactAtMs > now)
            await ToSignal(GetTree().CreateTimer((_impactAtMs - now) / 1000.0), SceneTreeTimer.SignalName.Timeout);
    }

    /// <summary>Anda na cidade (decisão #124); fora dela anda até embalar e então corre (DEC-182). Modelos sem
    /// corrida usam o andar.</summary>
    private string MoveAnimation => _momentum.Running && _anim?.HasAnimation("Run") == true ? "Run" : "Walk";

    /// <summary>Decisão #132: enquanto o golpe não pode ser cortado pelo andar, o herói também não sai do lugar —
    /// antes ele andava com o clipe do golpe tocando e deslizava em pé.</summary>
    private bool ActionLocksMovement => _anim is not null && _anim.IsPlaying() && AnimationRules.IsAction(_anim.CurrentAnimation)
        && _anim.CurrentAnimationPosition < _anim.CurrentAnimationLength * ActionCutPoint;

    private void Play(string name, bool restart = false)
    {
        if (_anim is null || !_anim.HasAnimation(name)) return;
        if (!restart && _anim.CurrentAnimation == name && _anim.IsPlaying()) return;
        // Um golpe em andamento não é cortado — mas depois do impacto, andar já pode interromper a recuperação (#126).
        if (!restart && AnimationRules.IsAction(_anim.CurrentAnimation) && _anim.IsPlaying()
            && (name is not ("Walk" or "Run") || _anim.CurrentAnimationPosition < _anim.CurrentAnimationLength * ActionCutPoint)) return;
        var action = AnimationRules.IsAction(name);
        // 2026-12-10: saindo de um golpe dentro da cidade, a arma volta às costas ANTES de o parado ou o andar começar
        // (Game.Weapons.cs): o clipe novo já entra na versão de mãos vazias, misturando a partir do fim do golpe.
        // 2026-12-11: com a luta em curso ela fica na mão; e é aqui que a volta à vida na cidade guarda a arma
        if (!action) SheathBeforeClip(name);
        // DEC-182: do andar para a corrida (e de volta) o clipe novo entra no mesmo ponto do passo, com o mesmo pé no
        // chão: os pontos de entrada medidos dos dois clipes são o mesmo instante do passo. O ritmo não muda na troca:
        // quem o leva de um clipe ao outro é o TickMovement, junto com a mistura.
        var gaitSwap = !restart && name is "Walk" or "Run" && (string?)_anim.CurrentAnimation is "Walk" or "Run"
            && _anim.CurrentAnimation != name && _anim.CurrentAnimationLength > 0;
        var stepPhase = gaitSwap ? (float)(_anim.CurrentAnimationPosition / _anim.CurrentAnimationLength) : 0f;
        _gaitBlendTotal = name == "Run" ? ToRunBlend : ToWalkBlend;
        (_gaitBlendLeft, _gaitFromClipSpeed) = gaitSwap
            ? (_gaitBlendTotal, (string?)_anim.CurrentAnimation == "Run" ? _runClipSpeed : _walkClipSpeed) : (0f, 0f);
        // Saindo de um golpe (depois do corte) o andar também entra no ponto do passo, numa troca mais curta: do começo
        // do clipe, com a troca longa, os pés ficavam na base do golpe e eram arrastados.
        var leavingAction = !restart && name is "Walk" or "Run" && AnimationRules.IsAction(_anim.CurrentAnimation) && _anim.IsPlaying();
        if (!gaitSwap)
            _anim.SpeedScale = name switch
            {
                "Run" => Mathf.Clamp(CurrentWalkSpeed / _runClipSpeed, 0.6f, 2.2f),
                "Walk" => Mathf.Clamp(CurrentWalkSpeed / _walkClipSpeed, 0.6f, 2.2f),
                _ => action ? _actionSpeed : 1f,
            };
        // Decisão #130: trocas um pouco mais longas, sem tranco. Decisão #178: do parado para o andar a troca é bem curta
        // (StartBlend conta no tempo do clipe, que sai lento: dá uns 0,06 s de relógio), porque enquanto ela dura o pé de
        // apoio ainda está meio na pose de parado e é levado junto com o corpo.
        // Só vale para o modelo que tem o ponto de entrada medido (StartPhasesOf); os outros seguem na troca normal.
        var startPhase = name == "Run" ? _runStartPhase : _walkStartPhase;
        // "Hit" (o tranco de quando apanha parado) também é pose em pé: no campo o herói sai dela quase sempre.
        var starting = name is "Walk" or "Run" && (string?)_anim.CurrentAnimation is "Idle" or "Hit" && startPhase > 0f;
        leavingAction &= startPhase > 0f;
        _anim.Play(name, customBlend: action ? 0.12 : starting ? StartBlend : leavingAction ? LeaveActionBlend : gaitSwap ? _gaitBlendTotal : 0.22);
        if (leavingAction) _anim.Seek(_anim.CurrentAnimationLength * startPhase, true);
        if (gaitSwap)
        {
            var from = name == "Run" ? _walkStartPhase : _runStartPhase;
            _anim.Seek(_anim.CurrentAnimationLength * Mathf.PosMod(stepPhase - from + startPhase, 1f), true);
        }
        // O clipe entra no ponto em que um pé está embaixo do corpo e o outro no ar: é a pose mais perto do parado. Do
        // começo do clipe as pernas já estão abertas no passo, e chegar nelas arrastava os dois pés no chão.
        if (starting && !restart) _anim.Seek(_anim.CurrentAnimationLength * startPhase, true);
        if (restart) _anim.Seek(0, true);
    }

    private void PlayIfIdle()
    {
        if (_dead) return; // caído até renascer
        if (_anim is not null && !_anim.IsPlaying()) Play("Idle"); // pelo Play: volta a velocidade normal depois de um golpe acelerado (#126)
    }

    /// <summary>H: esconde/mostra o elmo equipado (só visual). Tirar o elmo de verdade é pelo inventário.</summary>
    private void ToggleHelmet()
    {
        if ((_helmet is null && _armorPieces.Count == 0) || _inventoryWindow.EquippedIn(Items.Slots.Helm) is null)
        {
            _hud.Log("Nenhum elmo equipado.", UiStyle.TextDim);
            return;
        }
        _helmetHidden = !_helmetHidden;
        ApplyEquipmentVisuals();
        _hud.Log(_helmetHidden ? "Elmo oculto (continua equipado)." : "Elmo visível.", UiStyle.TextDim);
    }

    private void BuildHud()
    {
        _hud = new Hud(this);
        _hud.ChatSubmitted += OnChatSubmitted;
        BuildParty();
        BuildTrade(); // decisão #95
        BuildStore(); // decisão #96
        BuildGuild(); // decisão #97
        BuildSocial(); // decisão #99
        BuildBloodCastle(); // decisão #100
        BuildDevilSquare(); // decisão #101
        BuildChaosCastle(); // decisão #102
        BuildCastleSiege(); // decisão #103
        _hud.CharacterPressed += () => _characterWindow.Toggle();
        _hud.InventoryPressed += () => _inventoryWindow.Toggle();
        _hud.HelmetPressed += ToggleHelmet;

        _characterWindow = new CharacterWindow(new Vector2(16, 46));
        _characterWindow.AddPointRequested += OnAddPointRequested;
        _hud.AddWindow(_characterWindow);

        _inventoryWindow = new InventoryWindow(new Vector2(GetViewport().GetVisibleRect().Size.X - 300 - 8, 40), _stats, _hud);
        _inventoryWindow.MoveToGridRequested += (id, x, y) => _ = RunInventoryActionAsync(() => _inventory.MoveToGridAsync(id, x, y), logSuccess: false);
        _inventoryWindow.EquipRequested += (id, slot) => _ = RunInventoryActionAsync(() => _inventory.EquipAsync(id, slot));
        _inventoryWindow.Notice += text => _hud.Log(text, UiStyle.TextDim);
        _hud.AddWindow(_inventoryWindow);
        BuildEconomy();
        BuildOptions();
        BuildSystemMenu(); // Diretor, 2026-12-09: menu do jogo (Esc) com "Selecionar personagem"
        RefreshStatsUi();
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 LogicalToWorld(int x, int y) => LogicalToWorldF(x, y);

    /// <summary>Unidade lógica do mapa atual → mundo 3D (decisão #117: centro e tamanho de cada mapa).</summary>
    private static Vector3 LogicalToWorldF(float x, float y) => new((x - MapCenter) * WorldScale, 0.1f, (y - MapCenter) * WorldScale * MapYSign);

    private static Vector2I WorldToLogical(Vector3 p)
    {
        var f = WorldToLogicalF(p);
        var max = CurrentMapSize - 1;
        return new(Math.Clamp((int)Math.Round(f.X), 0, max), Math.Clamp((int)Math.Round(f.Y), 0, max));
    }

    /// <summary>
    /// Monstro no mapa. Desde a decisão #65 ele só desenha um <see cref="MonsterState"/>: online o
    /// estado vem do servidor (posição, HP, vivo) e o boneco desliza até lá; offline o mesmo estado
    /// é movido pelo <see cref="MonsterBrain"/> local. Desde a decisão #67 (Era 4c) usa o modelo
    /// 3D animado do tipo (Assets/Models/Monsters/*.glb: Idle/Walk/Attack/Death — o que faltar é
    /// feito por código: bote no ataque, tombar na morte — o Budge Dragon tem os dois animados desde a #125 e a Spider
    /// desde a rodada 167); sem o arquivo, volta à cápsula. Os dourados da invasão são variações de ouro do monstro comum.
    /// </summary>
    private sealed class Monster
    {
        // Arquivo, altura do rótulo e raio/altura da colisão de cada tipo.
        private static readonly Dictionary<string, (string File, float LabelHeight, float Radius, float Height)> Looks = new()
        {
            ["Bull Fighter"] = ("bull_fighter", 2.9f, 0.6f, 2.2f),
            ["Hound"] = ("hound", 2.4f, 0.5f, 1.7f),
            ["Spider"] = ("spider", 1.8f, 0.85f, 1.0f),
            // Noria (decisão #76).
            ["Goblin"] = ("goblin", 2.2f, 0.45f, 1.4f),
            ["Chain Scorpion"] = ("chain_scorpion", 2.4f, 0.9f, 1.5f),
            ["Beetle Monster"] = ("beetle_monster", 2.1f, 1.0f, 1.4f),
            // Devias (decisão #77).
            ["Worm"] = ("worm", 1.6f, 0.8f, 0.9f),
            ["Ice Monster"] = ("ice_monster", 2.6f, 0.5f, 1.9f),
            ["Hommerd"] = ("hommerd", 2.8f, 0.6f, 2.1f),
            // Lorencia do original (decisão #120).
            ["Lich"] = ("lich", 2.6f, 0.5f, 2.0f),
            ["Skeleton Warrior"] = ("skeleton_warrior", 2.4f, 0.5f, 1.8f),
            ["Giant"] = ("giant", 3.6f, 0.9f, 3.0f),
            ["Budge Dragon"] = ("budge_dragon", 2.9f, 0.7f, 2.2f),
            ["Guarda da Cidade"] = ("town_guard", 2.6f, 0.5f, 1.9f),
        };

        // Decisão #120: variações do mesmo modelo (como no original, o Elite Bull Fighter é o Bull Fighter
        // com outra cor e um pouco maior). Gold = pintado de ouro pelo shader monster_gold (a Tint não é usada).
        private static readonly Dictionary<string, (string Base, Color Tint, float Scale, bool Gold)> Variants = new()
        {
            ["Elite Bull Fighter"] = ("Bull Fighter", new Color(0.62f, 0.42f, 0.40f), 1.12f, false),
            // Invasão dourada (decisão #115; rodada 167): no original o dourado é o corpo do monstro comum, de ouro e
            // um pouco maior. Estes dois têm o corpo certo.
            ["Golden Budge Dragon"] = ("Budge Dragon", Colors.White, 1.2f, true),
            ["Golden Goblin"] = ("Goblin", Colors.White, 1.25f, true),
            // PROVISÓRIOS: o corpo próprio destes ainda não existe (Soldier, Titan e os dragões grandes). Usam o
            // corpo mais parecido que há, pra não aparecerem como cápsula. Trocar quando os modelos forem feitos.
            ["Golden Soldier"] = ("Guarda da Cidade", Colors.White, 1.12f, true),
            ["Golden Titan"] = ("Giant", Colors.White, 1.15f, true),
            ["Golden Dragon"] = ("Budge Dragon", Colors.White, 2.0f, true),
            ["Red Dragon"] = ("Budge Dragon", new Color(1.0f, 0.50f, 0.45f), 2.2f, false),
        };

        // Decisão #120: quem voa fica no ar a essa altura (m), balançando; ao morrer, cai no chão.
        private static readonly Dictionary<string, float> Flyers = new()
        {
            ["Budge Dragon"] = 1.1f, ["Golden Budge Dragon"] = 1.2f,
            ["Golden Dragon"] = 1.5f, ["Red Dragon"] = 1.6f, // provisórios (corpo do Budge Dragon ampliado)
        };

        // Instante (s) em que o golpe acerta dentro do clipe "Attack" curto de cada arquivo: o número do dano sai
        // nessa hora. Os valores vêm dos scripts que gravam os clipes (Tools/Blender/monstros/aranha.py e
        // dragaozinho.py, STRIKE_FRAME / 30). Quem não está aqui acerta no começo do clipe, como antes.
        private static readonly Dictionary<string, double> ShortStrikes = new() { ["spider"] = 10 / 30.0, ["budge_dragon"] = 11 / 30.0 };

        // Até onde a cabeça chega (m) no bote do clipe "Attack", no tamanho comum. A variação ampliada leva o bote
        // junto e a distância de ataque não cresce: o dourado atravessava o herói. O corpo recua a diferença durante
        // o golpe, e a mordida pousa onde pousa a do monstro comum.
        private static readonly Dictionary<string, float> BiteReach = new() { ["spider"] = 0.7f, ["budge_dragon"] = 1.18f };

        private readonly StaticBody3D _root;
        private readonly Node3D _visual;
        private readonly Node3D _body; // o modelo dentro do _visual (escala da variação, altura do voo)
        private readonly float _flyHeight;
        private readonly double _strikeAt; // instante do golpe no clipe de ataque curto (0 = no começo)
        private readonly float _biteRecoil; // quanto o corpo ampliado recua no bote (0 = tamanho comum)
        private double _flyTime;
        private readonly AnimationPlayer? _anim;
        private readonly Label3D _label;
        private readonly Game _game;
        private string _lastLabel = "";
        private bool _shownAlive = true;
        private double _busy;       // tempo restante de ataque/morte tocando (não troca pra Idle/Walk)
        private double _hideIn = -1; // morto: some depois da animação de queda
        private readonly List<GeometryInstance3D> _meshes = new();
        private Vector3 _followTarget;
        private float _followSpeed = MinFollowSpeed;

        // Decisão #132: segue a posição do servidor em velocidade constante (chega junto com a próxima atualização).
        private const float MinFollowSpeed = 0.6f, MaxFollowSpeed = 4.5f;
        // Trecho do golpe dentro do clipe de ataque longo (em segundos do clipe) e a velocidade em que ele toca.
        private const double LongAttackClip = 4.0, StrikeFrom = 1.25, StrikeAt = 2.05, StrikeTo = 2.6;
        private const float StrikeSpeed = 2f;
        private float _walkClipSpeed; // m/s do clipe de andar em velocidade normal (0 = não se sabe; toca normal)
        private const float HoldWhileAttacking = 1.5f; // atacando, não sai do lugar se o alvo estiver a menos disso
        private const float SpawnFadeSeconds = 0.5f, DeathFadeSeconds = 0.6f;
        private const float FlyerFallSeconds = 0.6f; // igual a IMPACT_FRAME / 30 de Tools/Blender/monstros/dragaozinho.py
        private Tween? _procedural;
        private bool _wasHolding;

        public MonsterState State { get; }
        public bool TargetingYou { get; set; }
        public int SpawnId => State.SpawnId;
        public string Name => State.Name;
        public int Level => State.Level;
        public int Hp => State.Hp;
        public int MaxHp => State.MaxHp;
        public bool Alive => State.Alive;
        public Vector3 Position => _root.GlobalPosition;

        private readonly string? _owner;

        /// <param name="owner">Decisão #86: é a invocação dessa elfa (rótulo verde, sem clique).</param>
        /// <param name="summonHp">HP máximo da invocação.</param>
        public Monster(Game game, MonsterTemplate template, string? owner = null, int summonHp = 0)
        {
            _game = game;
            _owner = owner;
            State = owner is null ? MonsterState.FromTemplate(template) : new MonsterState
            {
                SpawnId = template.SpawnId, Name = template.Name, Level = template.Level, HomeX = template.HomeX, HomeY = template.HomeY,
                X = template.HomeX, Y = template.HomeY, MaxHp = summonHp, Hp = summonHp,
            };
            var color = template.Name switch
            {
                "Bull Fighter" => new Color(0.55f, 0.30f, 0.18f),
                "Hound" => new Color(0.35f, 0.33f, 0.30f),
                _ => new Color(0.18f, 0.16f, 0.20f),
            };

            var variant = Variants.TryGetValue(template.Name, out var v) ? v : ((string Base, Color Tint, float Scale, bool Gold)?)null;
            (string File, float LabelHeight, float Radius, float Height) look = Looks.TryGetValue(variant?.Base ?? template.Name, out var l) ? l : ("", 2.6f, 0.7f, 1.8f);
            _flyHeight = Flyers.GetValueOrDefault(template.Name);
            if (variant is { } vr)
            {
                // O rótulo do voador conta a altura do voo, que não cresce com o corpo: só a parte do corpo é ampliada.
                var baseFly = Flyers.GetValueOrDefault(vr.Base);
                look = (look.File, (look.LabelHeight - baseFly) * vr.Scale + (baseFly > 0 ? _flyHeight : 0), look.Radius * vr.Scale, look.Height * vr.Scale);
            }
            _strikeAt = ShortStrikes.GetValueOrDefault(look.File);
            _biteRecoil = BiteReach.GetValueOrDefault(look.File) * Math.Max((variant?.Scale ?? 1f) - 1f, 0f);
            // Decisão #132: o monstro fica numa camada só dele — o clique acha, mas o corpo do herói não bate nele.
            // Antes era um obstáculo sólido: ao renascer ou andar pra cima do herói, empurrava ele parado.
            _root = new StaticBody3D { Name = owner is null ? $"Monster_{template.SpawnId}" : $"Summon_{owner}", CollisionLayer = ClickLayer, CollisionMask = 0 };
            if (owner is null) _root.SetMeta("monster", template.SpawnId);
            else _root.CollisionLayer = 0; // invocação: o clique atravessa
            _root.AddChild(new CollisionShape3D
            {
                Shape = new CapsuleShape3D { Radius = look.Radius, Height = Math.Max(look.Height, look.Radius * 2.1f) },
                Position = new Vector3(0, Math.Max(look.Height, look.Radius * 2.1f) / 2, 0),
            });

            // Rodada 167: o modelo vem pelo carregador único (um .glb regravado vale mesmo antes de o editor importar).
            if (look.File != "" && LoadModelScene($"res://Assets/Models/Monsters/{look.File}.glb") is { } model)
            {
                _body = model;
                _anim = _body.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
                if (variant is { } tinted)
                {
                    _body.Scale = Vector3.One * tinted.Scale;
                    if (tinted.Gold) Gild(_body);
                    else Tint(_body, tinted.Tint);
                }
                if (_anim is not null)
                {
                    // Rodada 167: o Godot tira de cada clipe a faixa do osso que fica parado no repouso. Na aranha as
                    // pontas das pernas só mexem no "Death" (encolhem): sem isto, ela renascia e andava com as pontas
                    // ainda encolhidas, porque o "Idle" não tem faixa pra desfazer. Assim, osso sem faixa volta ao repouso.
                    _anim.Deterministic = true;
                    foreach (var loop in new[] { "Idle", "Walk" })
                        if (_anim.HasAnimation(loop)) _anim.GetAnimation(loop).LoopMode = Animation.LoopModeEnum.Linear;
                    if (_anim.HasAnimation("Walk")) _walkClipSpeed = WalkInPlace(_anim.GetAnimation("Walk"));
                    foreach (var once in new[] { "Attack", "Death" })
                        if (_anim.HasAnimation(once)) _anim.GetAnimation(once).LoopMode = Animation.LoopModeEnum.None;
                }
            }
            else
            {
                // Sem modelo: o boneco provisório das Eras 1-4b.
                _body = new Node3D();
                var material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.8f };
                _body.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.6f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0), MaterialOverride = material });
                _body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f }, Position = new Vector3(0, 1.75f, 0.25f), MaterialOverride = material });
            }
            _body.Name = "Body";
            _body.Position = new Vector3(0, _flyHeight, 0);
            _visual = new Node3D { Name = "Visual" };
            _visual.AddChild(_body);
            _root.AddChild(_visual);
            _label = new Label3D { Position = new Vector3(0, look.LabelHeight, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 38, OutlineSize = 9 };
            _root.AddChild(_label);

            // Desempenho: monstro fora da tela não anima. O mapa tem mais de 300 esqueletos tocando ao mesmo tempo, e era
            // isso (não o desenho) que segurava os quadros por segundo. Posição, vida e os relógios do monstro seguem
            // valendo no Tick; só o esqueleto espera ele voltar a aparecer.
            if (_anim is { } anim)
            {
                var reach = Math.Max(look.Radius, 1f) + 3.5f; // folga: a sombra e o golpe passam do corpo
                var seen = new VisibleOnScreenNotifier3D
                {
                    Name = "OnScreen",
                    Aabb = new Aabb(-reach, -0.5f, -reach, 2 * reach, Math.Max(look.Height, 2f) + _flyHeight + 2.5f, 2 * reach),
                };
                anim.ProcessMode = ProcessModeEnum.Disabled;
                seen.ScreenEntered += () => anim.ProcessMode = ProcessModeEnum.Inherit;
                seen.ScreenExited += () => anim.ProcessMode = ProcessModeEnum.Disabled;
                _root.AddChild(seen);
            }

            game.AddChild(_root);
            _root.GlobalPosition = LogicalToWorld(template.HomeX, template.HomeY) with { Y = 0 };
            _followTarget = _root.GlobalPosition;
            foreach (var node in _body.FindChildren("*", "GeometryInstance3D", true, false))
                if (node is GeometryInstance3D g) _meshes.Add(g);
            // O deslocamento do clipe está na medida do esqueleto; no mundo o modelo é maior ou menor.
            if (_walkClipSpeed > 0 && _body.FindChildren("*", "Skeleton3D", true, false).FirstOrDefault() is Skeleton3D skeleton)
                _walkClipSpeed *= skeleton.GlobalBasis.Scale.X;
            UpdateLabel();
            // O esqueleto nasce desligado (fora da tela): já fica na pose de parado, para o monstro não aparecer um
            // quadro na pose de repouso do arquivo quando a câmera chega de salto (entrada no mapa, invocação).
            PlayLoop("Idle", blend: 0);
            SnapPose();
        }

        /// <summary>Põe na hora a pose do clipe que está tocando, mesmo com o esqueleto desligado (monstro fora da tela).</summary>
        private void SnapPose()
        {
            if (_anim is not null && _anim.CurrentAnimation != "") _anim.Seek(_anim.CurrentAnimationPosition, true);
        }

        /// <summary>
        /// Decisão #132: o clipe de andar dos monstros de pé leva o corpo pra frente (uns 3 m por ciclo) e volta de
        /// estalo quando recomeça — o boneco se descolava da posição real e voltava escorregando. Aqui o avanço sai
        /// do clipe (fica andando no lugar; quem anda é o monstro) e vira a velocidade natural do passo, usada pra
        /// acertar o ritmo das pernas com a velocidade real. Devolve 0 quando o clipe já é no lugar.
        /// </summary>
        private static float WalkInPlace(Animation walk)
        {
            const string done = "walk_speed";
            if (walk.HasMeta(done)) return walk.GetMeta(done).AsSingle(); // o clipe é dividido entre os monstros iguais
            var speed = 0f;
            for (var track = 0; track < walk.GetTrackCount(); track++)
            {
                if (walk.TrackGetType(track) != Animation.TrackType.Position3D || walk.TrackIsCompressed(track)) continue;
                var keys = walk.TrackGetKeyCount(track);
                if (keys < 2) continue;
                var (from, to) = (walk.TrackGetKeyTime(track, 0), walk.TrackGetKeyTime(track, keys - 1));
                var travel = walk.TrackGetKeyValue(track, keys - 1).AsVector3() - walk.TrackGetKeyValue(track, 0).AsVector3();
                if (to - from < 0.1 || travel.Length() < 0.1f) continue;
                for (var key = 0; key < keys; key++)
                    walk.TrackSetKeyValue(track, key, walk.TrackGetKeyValue(track, key).AsVector3() - travel * (float)((walk.TrackGetKeyTime(track, key) - from) / (to - from)));
                speed = Math.Max(speed, travel.Length() / (float)(to - from));
            }
            walk.SetMeta(done, speed);
            return speed;
        }

        /// <summary>Decisão #132: 0 = sólido, 1 = invisível (aparece e some aos poucos, não de estalo).</summary>
        private void SetFade(float t)
        {
            foreach (var g in _meshes)
                if (GodotObject.IsInstanceValid(g)) g.Transparency = Mathf.Clamp(t, 0f, 1f);
        }

        /// <summary>Decisão #120: escurece/colore os materiais do modelo (variação do mesmo monstro).</summary>
        private static void Tint(Node node, Color tint)
        {
            if (node is MeshInstance3D mesh && mesh.Mesh is not null)
                for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                    if (mesh.GetActiveMaterial(i)?.Duplicate() is StandardMaterial3D m)
                    {
                        m.AlbedoColor *= tint;
                        mesh.SetSurfaceOverrideMaterial(i, m);
                    }
            foreach (var child in node.GetChildren()) Tint(child, tint);
        }

        // Um material de ouro por textura de origem: os dourados iguais dividem o mesmo.
        private static readonly Dictionary<ulong, ShaderMaterial> GoldMaterials = new();
        private static Shader? _goldShader;

        /// <summary>
        /// Rodada 167: troca os materiais do modelo pelo de ouro (Shaders/monster_gold.gdshader). A textura do monstro
        /// comum continua valendo, mas só pelo claro-escuro: uma tinta por cima (Tint) multiplicaria a cor e daria
        /// amarelo sujo no dragão vermelho e verde-oliva no goblin.
        /// </summary>
        private static void Gild(Node node)
        {
            if (node is MeshInstance3D mesh && mesh.Mesh is not null)
                for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                {
                    var texture = (mesh.GetActiveMaterial(i) as BaseMaterial3D)?.AlbedoTexture;
                    var key = texture?.GetInstanceId() ?? 0;
                    if (!GoldMaterials.TryGetValue(key, out var gold) || !GodotObject.IsInstanceValid(gold))
                    {
                        _goldShader ??= GD.Load<Shader>("res://Shaders/monster_gold.gdshader");
                        gold = new ShaderMaterial { Shader = _goldShader };
                        if (texture is not null) gold.SetShaderParameter("albedo_tex", texture);
                        GoldMaterials[key] = gold;
                    }
                    mesh.SetSurfaceOverrideMaterial(i, gold);
                }
            foreach (var child in node.GetChildren()) Gild(child);
        }

        /// <summary>Invocação (decisão #86): posição, HP e se anda.</summary>
        public void ApplySummon(float x, float y, int hp, bool moving) => (State.X, State.Y, State.Hp, State.Moving) = (x, y, hp, moving);

        public void Free() => _root.QueueFree();

        /// <summary>Online: o que o servidor disse sobre o monstro.</summary>
        public void ApplyServer(MonsterViewData v)
        {
            if (Absent) SetAbsent(false);
            (State.X, State.Y, State.Hp, State.Alive, State.Moving) = (v.X, v.Y, v.Hp, v.Alive, v.Moving);
            TargetingYou = v.TargetingYou;
        }

        /// <summary>Decisão #100: o servidor não mandou (monstro de evento adormecido) — some e não pode ser clicado.</summary>
        public bool Absent { get; private set; }

        public void SetAbsent(bool absent)
        {
            Absent = absent;
            _root.Visible = !absent;
            _root.CollisionLayer = absent ? 0u : ClickLayer;
            if (absent) State.Alive = false;
        }

        /// <summary>Desenha o estado: cai e some quando morre, desliza até a posição lógica, olha pra onde anda, anima.</summary>
        public void Tick(double delta)
        {
            _busy -= delta;
            if (Alive != _shownAlive)
            {
                _shownAlive = Alive;
                _root.GetChild<CollisionShape3D>(0).Disabled = !Alive;
                _label.Visible = Alive;
                if (Alive) Revive();
                else PlayDeath();
            }
            if (!Alive)
            {
                if (_hideIn > 0)
                {
                    _hideIn -= delta;
                    if (_hideIn < DeathFadeSeconds) SetFade(1f - (float)Math.Max(0, _hideIn) / DeathFadeSeconds); // #132: o corpo some aos poucos
                    if (_hideIn <= 0) _root.Visible = false;
                }
                return;
            }

            if (_flyHeight > 0)
            {
                // Voa: sobe e desce devagar e balança as asas de leve (decisão #120).
                _flyTime += delta;
                _body.Position = new Vector3(0, _flyHeight + 0.18f * Mathf.Sin((float)_flyTime * 2.2f), 0);
                _body.Rotation = new Vector3(0.05f * Mathf.Sin((float)_flyTime * 1.7f), 0, 0.08f * Mathf.Sin((float)_flyTime * 1.3f));
            }
            var target = LogicalToWorldF(State.X, State.Y) with { Y = 0 };
            var current = _root.GlobalPosition;
            // Decisão #132: antes a posição era puxada com mais força logo depois de cada atualização do servidor e ia
            // morrendo aos poucos — o monstro andava aos arrancos, com o clipe de andar sempre igual, e ainda rastejava
            // os últimos centímetros parado. Agora anda em velocidade constante, no ritmo que o servidor mandou.
            var gap = current.DistanceTo(target);
            var holding = _busy > 0 && gap < HoldWhileAttacking; // batendo: fica onde está até o golpe acabar
            if (target != _followTarget || _wasHolding != holding)
            {
                _followTarget = target;
                _followSpeed = Mathf.Clamp(gap / (float)MoveSyncInterval, MinFollowSpeed, MaxFollowSpeed);
            }
            _wasHolding = holding;
            if (_busy > 0 && !holding) _busy = 0; // o alvo se afastou: larga o golpe e anda (antes ia atrás na pose de ataque)
            var next = gap > 4f ? target : holding ? current : current.MoveToward(target, _followSpeed * (float)delta);
            var step = new Vector2(next.X - current.X, next.Z - current.Z);
            var moving = !holding && gap > 0.02f;
            if (moving && step.LengthSquared() > 0.000001f)
                _root.Rotation = new Vector3(0, Mathf.LerpAngle(_root.Rotation.Y, Mathf.Atan2(step.X, step.Y), 1f - Mathf.Exp(-12f * (float)delta)), 0); // #116
            _root.GlobalPosition = next;
            if (_busy <= 0) PlayLoop(moving ? "Walk" : "Idle", moving ? _followSpeed : 0f);
            UpdateLabel();
        }

        /// <summary>
        /// O monstro bateu no herói: vira pra ele e toca o ataque (ou dá um bote, se não tiver animação).
        /// Devolve em quantos segundos o golpe acerta, pro número do dano sair nessa hora.
        /// </summary>
        public double PlayAttack(Vector3 victim)
        {
            if (!Alive) return 0;
            var d = new Vector2(victim.X - _root.GlobalPosition.X, victim.Z - _root.GlobalPosition.Z);
            if (d.LengthSquared() > 0.0001f) _root.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Y), 0);
            if (_anim is not null && _anim.HasAnimation("Attack"))
            {
                // Decisão #132: o clipe de ataque dos monstros de pé tem 6,6 s — 0,8 s parado, ergue os braços, bate
                // aos 2,05 s e volta bem devagar. O monstro bate a cada ~1,6 s: o clipe recomeçava antes do golpe e,
                // no fim da luta, ele seguia "atacando" por 6 s, até andando. Toca só o trecho do golpe, acelerado.
                var length = _anim.GetAnimation("Attack").Length;
                var strike = length > LongAttackClip;
                _anim.SpeedScale = strike ? StrikeSpeed : 1f;
                _anim.Play("Attack", customBlend: 0.1);
                _anim.Seek(strike ? StrikeFrom : 0, true);
                _busy = strike ? (StrikeTo - StrikeFrom) / StrikeSpeed : length;
                if (!strike && _biteRecoil > 0.01f)
                {
                    var lands = Math.Clamp(_strikeAt, 0.1, length * 0.6);
                    _procedural?.Kill();
                    _procedural = _visual.CreateTween();
                    _procedural.TweenProperty(_visual, "position", new Vector3(0, 0, -_biteRecoil), lands * 0.7).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                    _procedural.TweenInterval(lands * 0.3 + length * 0.2);
                    _procedural.TweenProperty(_visual, "position", Vector3.Zero, Math.Max(length * 0.8 - lands, 0.1)).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                }
                return strike ? (StrikeAt - StrikeFrom) / StrikeSpeed : Math.Min(_strikeAt, length); // rodada 167: clipe curto com o golpe marcado
            }
            _busy = 0.4;
            _procedural?.Kill();
            _procedural = _visual.CreateTween();
            _procedural.TweenProperty(_visual, "position", new Vector3(0, 0.1f, 0.55f), 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            _procedural.TweenProperty(_visual, "position", Vector3.Zero, 0.25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            return 0.12;
        }

        private void PlayLoop(string name, float speed = 0f, double blend = 0.2)
        {
            if (_anim is null) return;
            var chosen = _anim.HasAnimation(name) ? name : _anim.HasAnimation("Walk") ? "Walk" : null;
            if (chosen is null) return;
            // Sem "Idle" (o quadrúpede só tem o andar da Tripo): parado = andar bem devagar.
            // Decisão #132: o andar acompanha a velocidade real (passeando devagar, perseguindo depressa).
            _anim.SpeedScale = name == "Idle" ? (chosen == "Walk" ? 0.15f : 1f) : speed > 0 && _walkClipSpeed > 0 ? Mathf.Clamp(speed / _walkClipSpeed, 0.5f, 2.4f) : 1f;
            if (_anim.CurrentAnimation != chosen || !_anim.IsPlaying()) _anim.Play(chosen, customBlend: blend);
        }

        private void PlayDeath()
        {
            _procedural?.Kill();
            if (_anim is not null && _anim.HasAnimation("Death"))
            {
                _anim.SpeedScale = 1;
                _anim.Play("Death", customBlend: 0.1);
                _busy = _hideIn = _anim.GetAnimation("Death").Length + 0.6;
                // Decisão #125: o voador tomba no ar (animação) e despenca até o chão enquanto isso. Rodada 167: o clipe
                // novo do Budge Dragon bate no chão aos 0,6 s e a pose caída encosta em y = 0 do modelo (antes parava a 0,25 m).
                if (_flyHeight > 0)
                {
                    _procedural = _visual.CreateTween();
                    _procedural.TweenProperty(_body, "position", Vector3.Zero, FlyerFallSeconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                }
                return;
            }
            // Tomba de lado e afunda no chão.
            _anim?.Pause();
            _busy = _hideIn = 1.3;
            _procedural = _visual.CreateTween().SetParallel();
            if (_flyHeight > 0) _procedural.TweenProperty(_body, "position", new Vector3(0, 0.3f, 0), 0.45).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In); // cai do ar
            _procedural.TweenProperty(_visual, "rotation", new Vector3(0, 0, Mathf.DegToRad(95)), 0.45).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            _procedural.TweenProperty(_visual, "position", new Vector3(0, -0.6f, 0), 0.8).SetDelay(0.5);
        }

        private void Revive()
        {
            _procedural?.Kill();
            (_visual.Position, _visual.Rotation, _visual.Scale) = (Vector3.Zero, Vector3.Zero, Vector3.One);
            _body.Position = new Vector3(0, _flyHeight, 0);
            _root.GlobalPosition = LogicalToWorld((int)State.X, (int)State.Y) with { Y = 0 };
            _followTarget = _root.GlobalPosition;
            _root.Visible = true;
            (_busy, _hideIn) = (0, -1);
            // Decisão #132: renasce já em pé e aparece aos poucos. Antes surgia de estalo ainda na pose de morto e
            // "levantava" em 0,2 s, misturando a queda com o parado.
            _anim?.Stop();
            PlayLoop("Idle", blend: 0);
            SnapPose(); // em pé já neste quadro, com o esqueleto ligado ou não
            SetFade(1f);
            _procedural = _visual.CreateTween();
            _procedural.TweenMethod(Callable.From<float>(SetFade), 1f, 0f, SpawnFadeSeconds);
        }

        public void ShowDamage(int damage, bool critical, bool excellent)
        {
            if (!GodotObject.IsInstanceValid(_root)) return; // #126: o número espera a arma acertar; o monstro pode ter saído
            var text = new Label3D
            {
                Text = damage <= 0 ? "Errou" : damage + (critical ? "!" : "") + (excellent ? "★" : ""), // decisão #109: errou pela taxa de defesa
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = damage <= 0 ? 44 : critical || excellent ? 72 : 56,
                OutlineSize = 12,
                Modulate = damage <= 0 ? new Color(0.8f, 0.8f, 0.8f) : excellent ? new Color(0.4f, 1f, 0.4f) : critical ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.85f, 0.2f),
            };
            _game.AddChild(text);
            text.GlobalPosition = _root.GlobalPosition + new Vector3(0, _label.Position.Y - 0.4f, 0);

            // Tremidinha de quem levou o golpe.
            if (Alive && _busy <= 0)
            {
                var pulse = _visual.CreateTween();
                pulse.TweenProperty(_visual, "scale", new Vector3(1.08f, 0.94f, 1.08f), 0.06);
                pulse.TweenProperty(_visual, "scale", Vector3.One, 0.12);
            }
            var tween = text.CreateTween();
            tween.TweenProperty(text, "global_position", text.GlobalPosition + new Vector3(0, 1.5f, 0), 0.8);
            tween.Parallel().TweenProperty(text, "modulate:a", 0f, 0.8);
            tween.TweenCallback(Callable.From(text.QueueFree));
        }

        private void UpdateLabel()
        {
            var text = _owner is null ? $"{Name} (nv {Level})\n{Hp}/{MaxHp}" : $"{Name} de {_owner}\n{Hp}/{MaxHp}";
            if (text != _lastLabel)
            {
                _lastLabel = text;
                _label.Text = text;
            }
            _label.Modulate = _owner is not null ? new Color(0.55f, 1f, 0.6f) : TargetingYou ? new Color(1f, 0.55f, 0.5f) : Colors.White; // vermelho = está atrás de você; verde = invocação
        }
    }
}
