using System.Collections.Generic;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Cena de demonstração do Dark Knight novo (decisão #127): o corpo sem armadura e as cinco peças
/// independentes, fora do jogo. Teclas: 1–5 põem e tiram elmo, armadura, calça, luvas e botas; 0 põe ou
/// tira tudo; E mostra/esconde a arma; ← → trocam a animação; Espaço repete; A e D giram o personagem.
/// Abrir com: godot --path Client res://Scenes/DarkKnightDemo.tscn
/// </summary>
public partial class DarkKnightDemo : Node3D
{
    private static readonly string[] PieceNames = ["Elmo", "Armadura", "Calça", "Luvas", "Botas"];

    private readonly bool[] _equipped = new bool[ArmorSetRules.Pieces.Length];
    private Dictionary<(int Tier, EquipmentSlot Slot), List<Node3D>> _pieces = new();
    private Node3D _pivot = null!;
    private Node3D? _weapon;
    private AnimationPlayer? _anim;
    private string[] _clips = [];
    private int _clip;
    private Label _label = null!;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.16f, 0.17f, 0.2f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.78f, 0.85f),
                AmbientLightEnergy = 0.7f, TonemapMode = Godot.Environment.ToneMapper.Filmic,
            },
        });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-45, 35, 0), LightEnergy = 1.6f, ShadowEnabled = true });
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(8, 8) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.23f, 0.26f), Roughness = 1f },
        });

        _pivot = new Node3D { Name = "Pivot" };
        AddChild(_pivot);
        // Mesmo ajuste do jogo: o modelo vem com 1 m olhando pro +X; vira 1,8 m olhando pro +Z.
        var model = Game.LoadModelScene("res://Assets/Models/hero_knight.glb") ?? new Node3D(); // .glb regravado vale mais que a importação
        model.RotationDegrees = new Vector3(0, -90, 0);
        model.Scale = Vector3.One * 1.8f;
        _pivot.AddChild(model);
        _pieces = Game.CollectArmorPieces(model);
        _weapon = model.FindChild("Weapon_*", true, false) as Node3D;
        _anim = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        if (_anim is not null)
        {
            _clips = _anim.GetAnimationList();
            foreach (var name in _clips)
                _anim.GetAnimation(name).LoopMode = name is "Idle" or "Walk" or "Run" ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
            _clip = System.Math.Max(0, System.Array.IndexOf(_clips, "Idle"));
        }

        var camera = new Camera3D { Fov = 30 };
        AddChild(camera);
        camera.LookAtFromPosition(new Vector3(0, 1.5f, 5.6f), new Vector3(0, 0.95f, 0));
        camera.Current = true;

        var layer = new CanvasLayer();
        AddChild(layer);
        _label = new Label { Position = new Vector2(16, 12) };
        _label.AddThemeFontSizeOverride("font_size", 18);
        layer.AddChild(_label);

        Refresh();
        Play();
    }

    public override void _Process(double delta)
    {
        var turn = (Input.IsKeyPressed(Key.D) ? 1f : 0f) - (Input.IsKeyPressed(Key.A) ? 1f : 0f);
        _pivot.RotateY(turn * 2.2f * (float)delta);
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.Keycode)
        {
            case >= Key.Key1 and <= Key.Key5:
                var i = key.Keycode - Key.Key1;
                _equipped[i] = !_equipped[i];
                break;
            case Key.Key0:
                var all = System.Array.TrueForAll(_equipped, on => on);
                System.Array.Fill(_equipped, !all);
                break;
            case Key.E when _weapon is not null:
                _weapon.Visible = !_weapon.Visible;
                break;
            case Key.Right when _clips.Length > 0:
                _clip = (_clip + 1) % _clips.Length;
                Play();
                break;
            case Key.Left when _clips.Length > 0:
                _clip = (_clip + _clips.Length - 1) % _clips.Length;
                Play();
                break;
            case Key.Space:
                Play();
                break;
            default:
                return;
        }
        Refresh();
    }

    private void Play()
    {
        if (_anim is null || _clips.Length == 0) return;
        _anim.Stop();
        _anim.Play(_clips[_clip]);
    }

    /// <summary>Mesma regra do jogo: peça equipada mostra o set (o mais alto que o modelo tiver), sem peça mostra o corpo.</summary>
    private void Refresh()
    {
        var best = ArmorSetRules.TierLevels.Length - 1;
        Game.ShowArmorTiers(_pieces, slot => _equipped[System.Array.IndexOf(ArmorSetRules.Pieces, slot)] ? best : ArmorSetRules.NoTier);
        var lines = new List<string> { "Dark Knight — demonstração (decisão #127)" };
        for (var i = 0; i < PieceNames.Length; i++) lines.Add($"[{i + 1}] {PieceNames[i]}: {(_equipped[i] ? "equipado" : "corpo")}");
        lines.Add("[0] tudo   [E] arma   [A/D] girar");
        lines.Add($"[← →] animação: {(_clips.Length > 0 ? _clips[_clip] : "—")}   [Espaço] repetir");
        _label.Text = string.Join("\n", lines);
    }
}
