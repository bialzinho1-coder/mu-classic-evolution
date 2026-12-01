using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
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

    /// <summary>Modelo de cada classe (decisão #78): Dark Wizard e Fairy Elf têm o próprio; as outras usam o do cavaleiro.</summary>
    private static string HeroModelFor(byte classId)
    {
        var path = classId switch
        {
            (byte)CharacterClass.DarkWizard => "res://Assets/Models/hero_wizard.glb",
            (byte)CharacterClass.FairyElf => "res://Assets/Models/hero_elf.glb",
            _ => HeroScene,
        };
        return ResourceLoader.Exists(path) ? path : HeroScene;
    }

    /// <summary>Troca o modelo do herói da cena (o do cavaleiro) pelo da classe do personagem.</summary>
    private Node3D SwapHeroModel()
    {
        var old = GetNode<Node3D>("Player/Model/Hero");
        var path = HeroModelFor(GameSession.ActiveCharacterClass);
        if (path == HeroScene) return old;
        var parent = old.GetParent();
        parent.RemoveChild(old);
        old.QueueFree();
        var hero = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        hero.Name = "Hero";
        parent.AddChild(hero);
        return hero;
    }

    private bool HasBow => _inventoryWindow.EquippedIn(Items.Slots.Weapon) is { } w && ArcheryRules.IsBow(w.TemplateId);

    private bool HasArrows => _inventoryWindow.EquippedIn(Items.Slots.Shield) is { TemplateId: ArcheryRules.Arrows, Quantity: > 0 };

    /// <summary>A flecha voando do arco até o monstro (só visual; o dano vem do servidor ou da regra offline).</summary>
    private void ShootArrowVisual(Monster target)
    {
        var arrow = new Node3D { Name = "Arrow", Visible = false };
        var shaft = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.018f, BottomRadius = 0.018f, Height = 0.75f, RadialSegments = 6 },
            RotationDegrees = new Vector3(90, 0, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.38f, 0.2f) },
        };
        var tip = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.04f, Height = 0.12f, RadialSegments = 6 },
            RotationDegrees = new Vector3(-90, 0, 0), Position = new Vector3(0, 0, -0.42f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.82f, 0.85f), Metallic = 0.6f },
        };
        var fletch = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.005f, 0.14f) }, Position = new Vector3(0, 0, 0.32f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.7f, 0.3f) },
        };
        arrow.AddChild(shaft);
        arrow.AddChild(tip);
        arrow.AddChild(fletch);
        AddChild(arrow);
        var start = _player.GlobalPosition + Vector3.Up * 1.35f;
        var end = target.Position + Vector3.Up * 1.0f;
        arrow.GlobalPosition = start;
        if (start.DistanceTo(end) > 0.05f) arrow.LookAt(end, Vector3.Up);
        var tween = CreateTween();
        tween.TweenInterval(0.55); // a flecha sai quando a elfa solta a corda (meio da animação)
        tween.TweenCallback(Callable.From(() => arrow.Visible = true));
        tween.TweenProperty(arrow, "global_position", end, Math.Max(0.08, start.DistanceTo(end) / 40.0));
        tween.TweenCallback(Callable.From(arrow.QueueFree));
    }

    private static string ClassDisplayName(byte classId) =>
        Enum.IsDefined(typeof(CharacterClass), (int)classId)
            ? System.Text.RegularExpressions.Regex.Replace(((CharacterClass)classId).ToString(), "(?<=[a-z])(?=[A-Z])", " ")
            : "?";

    private sealed class OtherPlayer
    {
        private readonly Node3D _root;
        private readonly AnimationPlayer? _anim;
        private readonly Label3D _label;
        private Vector3 _target;
        private bool _dead;
        private bool _placed;

        public string Name { get; private set; } = "";
        public Vector3 Position => _root.GlobalPosition;
        public Node3D Root => _root;

        public OtherPlayer(Game game, PlayerViewData view)
        {
            _root = new Node3D { Name = $"Player_{view.Name}" };
            // Mesmo ajuste do herói local: o modelo vem com 1 m olhando pro +X; vira 1,8 m olhando pro +Z.
            var model = GD.Load<PackedScene>(HeroModelFor(view.ClassId)).Instantiate<Node3D>();
            model.Name = "Visual";
            model.RotationDegrees = new Vector3(0, -90, 0);
            model.Scale = Vector3.One * 1.8f;
            _root.AddChild(model);
            _anim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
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
            game.AddChild(_root);
        }

        public void Apply(PlayerViewData view)
        {
            Name = view.Name;
            _label.Text = $"{view.Name}\n{ClassDisplayName(view.ClassId)} · Nv. {view.Level}";
            _target = LogicalToWorld((int)MathF.Round(view.X), (int)MathF.Round(view.Y)) with { Y = 0 };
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
            var next = current.DistanceTo(_target) > 6f ? _target : current.MoveToward(_target, (float)(delta * 6.5));
            var step = new Vector2(next.X - current.X, next.Z - current.Z);
            var moving = step.LengthSquared() > 0.000004f;
            if (moving) _root.Rotation = new Vector3(0, Mathf.Atan2(step.X, step.Y), 0);
            _root.GlobalPosition = next;
            Play(moving ? "Walk" : "Idle");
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
        }
    }
}
