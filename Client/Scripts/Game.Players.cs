using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Outros jogadores (decisão #72, Era 6a). Chegam na mesma consulta dos monstros (~5×/s): quem
/// está no mesmo mapa e perto. Cada um é desenhado com o modelo do herói (as outras classes ganham
/// modelo próprio na Era 7), nome e classe/nível em cima, deslizando até a posição que o servidor
/// diz e tocando andar/parado/morte. Quem sai da área (ou do jogo) some aos poucos.
/// </summary>
public partial class Game
{
    private const string HeroScene = "res://Assets/Models/hero_knight.glb";
    private readonly Dictionary<Guid, OtherPlayer> _others = new();

    /// <summary>Lista nova do servidor: cria quem chegou, atualiza quem continua, apaga quem saiu.</summary>
    private void ApplyOtherPlayers(List<PlayerViewData> players)
    {
        var seen = new HashSet<Guid>();
        foreach (var view in players)
        {
            seen.Add(view.CharacterId);
            if (!_others.TryGetValue(view.CharacterId, out var other))
            {
                other = new OtherPlayer(this, view);
                _others[view.CharacterId] = other;
                _hud.Log($"{view.Name} está por perto.", UiStyle.TextDim);
            }
            other.Apply(view);
        }
        foreach (var gone in _others.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            _others[gone].FadeOut();
            _others.Remove(gone);
        }
    }

    private void TickOtherPlayers(double delta)
    {
        foreach (var other in _others.Values) other.Tick(delta);
    }

    /// <summary>Modelo de cada classe (decisões #78/#81): DW, FE, MG e DL têm o próprio; as outras usam o do cavaleiro.</summary>
    private static string HeroModelFor(byte classId)
    {
        var path = classId switch
        {
            (byte)CharacterClass.DarkWizard => "res://Assets/Models/hero_wizard.glb",
            (byte)CharacterClass.FairyElf => "res://Assets/Models/hero_elf.glb",
            (byte)CharacterClass.MagicGladiator => "res://Assets/Models/hero_gladiator.glb", // decisão #81
            (byte)CharacterClass.DarkLord => "res://Assets/Models/hero_lord.glb",
            _ => HeroScene,
        };
        return ResourceLoader.Exists(path) ? path : HeroScene;
    }

    /// <summary>
    /// Quanto chão o andar e a corrida do modelo cobrem por segundo. O conjunto base de movimento (o do Dark Knight,
    /// que o Diretor mandou valer para todas as classes) é feito na velocidade do jogo, então toca sem acelerar;
    /// os modelos que ainda não receberam o conjunto base seguem com os clipes antigos (decisão #126).
    /// </summary>
    private static (float Walk, float Run) ClipSpeedsOf(string modelPath) => modelPath == HeroScene
        ? (MovementRules.TownWalkSpeed, MovementRules.RunSpeed)
        : (WalkAnimationSpeed, RunAnimationSpeed);

    /// <summary>
    /// Decisão #178: em que fração dos clipes de andar e de correr um pé está embaixo do corpo e o outro passa no ar.
    /// Medido nos clipes do conjunto base do Dark Knight (`Tools/Blender/heroi/movimentos.py`): se a passada desses clipes
    /// for refeita, medir de novo. Os modelos que ainda não receberam o conjunto base entram pelo começo do clipe (zero).
    /// </summary>
    private static (float Walk, float Run) StartPhasesOf(string modelPath) => modelPath == HeroScene ? (0.27f, 0.10f) : (0f, 0f);

    /// <summary>
    /// Troca o modelo do herói da cena (o do cavaleiro) pelo da classe do personagem. O modelo abre por
    /// <see cref="LoadModelScene"/>: se o .glb foi regravado depois da última importação do editor (animações novas),
    /// vale o arquivo. Isso inclui o próprio cavaleiro, que na cena vem preso à importação antiga.
    /// </summary>
    private Node3D SwapHeroModel()
    {
        var old = GetNode<Node3D>("Player/Model/Hero");
        var path = HeroModelFor(GameSession.ActiveCharacterClass);
        if (path == HeroScene && !ImportedSceneIsStale(path)) return old;
        if (LoadModelScene(path) is not { } hero) return old;
        var parent = old.GetParent();
        parent.RemoveChild(old);
        old.QueueFree();
        hero.Name = "Hero";
        parent.AddChild(hero);
        return hero;
    }

    private bool HasBow => _inventoryWindow.EquippedIn(Items.Slots.Weapon) is { } w && ArcheryRules.IsBow(w.TemplateId);

    private bool HasArrows => _inventoryWindow.EquippedIn(Items.Slots.Shield) is { TemplateId: ArcheryRules.Arrows, Quantity: > 0 };

    /// <summary>A flecha voando do arco até o monstro (só visual; o dano vem do servidor ou da regra offline).</summary>
    private void ShootArrowVisual(Monster target)
    {
        ClassSkillEffects.Arrow(this, _player.GlobalPosition + Vector3.Up * 1.35f, target.Position + Vector3.Up * 1.0f, 0.55);
    }

    /// <summary>Decisão #94: cor do nome pelo degrau de PK, como no original.</summary>
    public static Color PkColor(int pkLevel) => pkLevel switch
    {
        PkRules.Warning => new Color(1f, 0.65f, 0.25f),
        PkRules.Outlaw1 => new Color(1f, 0.4f, 0.25f),
        PkRules.Outlaw2 => new Color(1f, 0.18f, 0.15f),
        _ => new Color(0.95f, 0.95f, 0.88f),
    };

    private static string ClassDisplayName(byte classId) =>
        Enum.IsDefined(typeof(CharacterClass), (int)classId)
            ? System.Text.RegularExpressions.Regex.Replace(((CharacterClass)classId).ToString(), "(?<=[a-z])(?=[A-Z])", " ")
            : "?";

    private sealed class OtherPlayer
    {
        private readonly Node3D _root;
        private readonly AnimationPlayer? _anim;
        private readonly Label3D _label;
        private readonly Sprite3D _emblem; // decisão #97: emblema da guilda em cima do nome
        private Vector3 _target;
        private float _speed = 4.5f;
        private MovementRules.Momentum _momentum; // DEC-182
        private float _seenSpeed; // DEC-182: a velocidade com que ele vem de verdade, amortecida
        private readonly (float Walk, float Run) _clipSpeeds;
        private bool _dead;
        private bool _placed;

        public string Name { get; private set; } = "";
        public bool Dead => _dead;
        public string StoreName { get; private set; } = ""; // decisão #96
        public Vector3 Position => _root.GlobalPosition;
        public Node3D Root => _root;

        public OtherPlayer(Game game, PlayerViewData view)
        {
            _root = new Node3D { Name = $"Player_{view.Name}" };
            // Mesmo ajuste do herói local: o modelo vem com 1 m olhando pro +X; vira 1,8 m olhando pro +Z.
            var model = LoadModelScene(HeroModelFor(view.ClassId)) ?? new Node3D(); // .glb regravado vale mais que a importação
            _clipSpeeds = ClipSpeedsOf(HeroModelFor(view.ClassId));
            model.Name = "Visual";
            model.RotationDegrees = new Vector3(0, -90, 0);
            model.Scale = Vector3.One * 1.8f;
            _root.AddChild(model);
            _anim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            // Decisão #80: o equipamento dos outros ainda não vem do servidor — mostra o set inicial da classe
            // (o Dark Knight novo, decisão #127, aparece com o corpo sem armadura).
            ShowArmorTiers(CollectArmorPieces(model), _ => ArmorSetRules.NoTier);
            if (_anim is not null)
            {
                foreach (var loop in new[] { "Idle", "Walk", "Run" })
                    if (_anim.HasAnimation(loop)) _anim.GetAnimation(loop).LoopMode = Animation.LoopModeEnum.Linear;
                if (_anim.HasAnimation("Death")) _anim.GetAnimation("Death").LoopMode = Animation.LoopModeEnum.None;
            }

            // Corpo só pra ser clicado (camada 2): o herói não esbarra nele, o clique acha (decisão #74).
            var body = new StaticBody3D { Name = "ClickBody", CollisionLayer = 2, CollisionMask = 0 };
            body.SetMeta("player", view.Name);
            body.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.45f, Height = 1.9f }, Position = new Vector3(0, 0.95f, 0) });
            _root.AddChild(body);

            _label = new Label3D
            {
                Position = new Vector3(0, 2.35f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 34, OutlineSize = 9, NoDepthTest = true, Modulate = new Color(0.95f, 0.95f, 0.88f),
            };
            _root.AddChild(_label);
            _emblem = new Sprite3D
            {
                Position = new Vector3(0, 3.35f, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = 0.06f,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, NoDepthTest = true, Visible = false,
            };
            _root.AddChild(_emblem);
            game.AddChild(_root);
        }

        public void Apply(PlayerViewData view)
        {
            Name = view.Name;
            StoreName = view.StoreName;
            _emblem.Texture = view.GuildEmblem != "" ? Ui.GuildEmblem.Texture(view.GuildEmblem) : null;
            _emblem.Visible = _emblem.Texture is not null;
            var siege = SiegeTag(view.GuildName); // decisão #103: o lado no cerco
            _label.Text = (siege?.Tag ?? "") + (view.StoreName != "" ? $"[Loja] {view.StoreName}\n" : "") // decisão #96: nome da loja em cima, como no original
                          + (view.GuildName != "" ? $"<{view.GuildName}>\n" : "") // decisão #97
                          + $"{view.Name}\n{QuestRules.EvolvedName((CharacterClass)view.ClassId, view.QuestState) ?? ClassDisplayName(view.ClassId)} · Nv. {view.Level}" + (view.PkLevel > 0 ? $"\n{PkRules.Label(view.PkLevel)}" : "");
            _label.Modulate = siege?.Color ?? (view.GuildName != "" && view.GuildName == _warEnemy ? new Color(1f, 0.3f, 0.5f)
                : view.GuildName != "" && _hostileGuilds.Contains(view.GuildName) ? new Color(1f, 0.55f, 0.1f) // #111 hostilidade
                : PkColor(view.PkLevel)); // #103 cerco; #98 guerra; #94 PK
            var target = LogicalToWorld((int)MathF.Round(view.X), (int)MathF.Round(view.Y)) with { Y = 0 };
            if (target != _target) // decisão #132: velocidade constante até a próxima atualização (antes 6,5 m/s fixos: andava aos arrancos)
                _speed = Mathf.Clamp(_root.GlobalPosition.DistanceTo(target) / (float)MoveSyncInterval, 1.2f, 7f);
            _target = target;
            if (!_placed)
            {
                _root.GlobalPosition = _target;
                _placed = true;
            }
            if (view.Dead != _dead)
            {
                _dead = view.Dead;
                if (_dead) Play("Death", restart: true);
                else
                {
                    _root.GlobalPosition = _target; // renasceu na cidade: aparece lá direto
                    Play("Idle", restart: true);
                }
            }
        }

        /// <summary>Desliza até a posição do servidor e anima (andar enquanto se move, parado quando chega).</summary>
        public void Tick(double delta)
        {
            if (_dead) return;
            var current = _root.GlobalPosition;
            var next = current.DistanceTo(_target) > 6f ? _target : current.MoveToward(_target, _speed * (float)delta);
            var step = new Vector2(next.X - current.X, next.Z - current.Z);
            var moving = step.LengthSquared() > 0.000004f;
            if (moving) _root.Rotation = new Vector3(0, Mathf.LerpAngle(_root.Rotation.Y, Mathf.Atan2(step.X, step.Y), 1f - Mathf.Exp(-14f * (float)delta)), 0); // #116: vira suave
            _root.GlobalPosition = next;
            var logical = WorldToLogical(next);
            // decisões #123/#124 e DEC-182: como o herói, anda na cidade; fora dela anda até embalar e então corre.
            // O embalo é contado aqui, pelo tempo que ele se move sem parar; não vem do servidor. Quem já chega correndo
            // (entrou na tela correndo, ou a rede atrasou e o relógio zerou) é visto pela velocidade e corre logo.
            _seenSpeed = Mathf.Lerp(_seenSpeed, moving ? _speed : 0f, 1f - Mathf.Exp(-8f * (float)delta));
            _momentum.Advance((float)delta, moving, MovementRules.WalksAt(GameSession.MapId, logical.X, logical.Y), _seenSpeed);
            if (moving) Play(_momentum.Running && _anim?.HasAnimation("Run") == true ? "Run" : "Walk");
            // Chegou ao ponto um quadro antes da atualização seguinte do servidor: não é parada, segue no passo
            // (indo ao parado e voltando, o clipe recomeçava do zero a cada atualização).
            else if (_momentum.StoppedFor > MovementRules.MomentumStopGrace || (string?)_anim?.CurrentAnimation is not ("Walk" or "Run")) Play("Idle");
        }

        public void FadeOut()
        {
            var tween = _root.CreateTween();
            tween.TweenProperty(_label, "modulate:a", 0f, 0.4);
            tween.TweenCallback(Callable.From(_root.QueueFree));
        }

        private void Play(string name, bool restart = false)
        {
            if (_anim is null || !_anim.HasAnimation(name)) return;
            if (restart || _anim.CurrentAnimation != name) _anim.Play(name, customBlend: 0.2);
            // Decisão #124: o mesmo ritmo do herói (corrida 4,5 m/s, andar na cidade 2,2 m/s) pra os pés não escorregarem.
            _anim.SpeedScale = name switch
            {
                "Run" => MovementRules.RunSpeed / _clipSpeeds.Run,
                "Walk" => MovementRules.TownWalkSpeed / _clipSpeeds.Walk,
                _ => 1f,
            };
        }
    }
}
