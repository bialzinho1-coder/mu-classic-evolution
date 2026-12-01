using System;
using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Efeitos das habilidades do Dark Wizard e da Fairy Elf (decisão #79, Era 7b): bola de energia
/// voando do cajado, raio, anel de gelo, flechas voando e chuva de flechas. Mesma receita do
/// <see cref="SkillEffects"/>: malhas simples com brilho aditivo, cada efeito se apaga sozinho.
/// </summary>
public static class ClassSkillEffects
{
    private static readonly Random Rng = new();

    private static StandardMaterial3D Glow(Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        AlbedoColor = color,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>Esfera brilhante que voa de <paramref name="from"/> até <paramref name="to"/> e explode.</summary>
    public static void Orb(Node parent, Vector3 from, Vector3 to, Color color, float radius = 0.22f, double delay = 0.3)
    {
        var orb = new Node3D { Visible = false };
        var core = new MeshInstance3D { Mesh = new SphereMesh { Radius = radius, Height = radius * 2 }, MaterialOverride = Glow(new Color(1, 1, 1, 0.9f)) };
        var halo = new MeshInstance3D { Mesh = new SphereMesh { Radius = radius * 1.9f, Height = radius * 3.8f }, MaterialOverride = Glow(color * new Color(1, 1, 1, 0.55f)) };
        orb.AddChild(core);
        orb.AddChild(halo);
        orb.AddChild(new OmniLight3D { LightColor = color, LightEnergy = 2.5f, OmniRange = 3.5f });
        var trail = new CpuParticles3D
        {
            Amount = 24, Lifetime = 0.3f, LocalCoords = false,
            Mesh = new SphereMesh { Radius = radius * 0.35f, Height = radius * 0.7f, RadialSegments = 6, Rings = 3 },
            MaterialOverride = Glow(color), Spread = 180, InitialVelocityMin = 0.2f, InitialVelocityMax = 0.6f, Gravity = Vector3.Zero,
            ScaleAmountMin = 0.5f, ScaleAmountMax = 1.0f,
        };
        orb.AddChild(trail);
        parent.AddChild(orb);
        orb.GlobalPosition = from;
        var tween = orb.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => orb.Visible = true));
        tween.TweenProperty(orb, "global_position", to, Math.Max(0.12, from.DistanceTo(to) / 18.0)).SetTrans(Tween.TransitionType.Sine);
        tween.TweenCallback(Callable.From(() =>
        {
            SkillEffects.Burst(parent, to, color, 36, 0.5f, 1.8f);
            orb.QueueFree();
        }));
    }

    /// <summary>Raio em zigue-zague do cajado até o alvo, que pisca e some.</summary>
    public static void Bolt(Node parent, Vector3 from, Vector3 to, Color color, double delay = 0.3)
    {
        var bolt = new Node3D { Visible = false };
        parent.AddChild(bolt);
        var material = Glow(color);
        var points = 9;
        var prev = from;
        for (var i = 1; i <= points; i++)
        {
            var t = i / (float)points;
            var p = from.Lerp(to, t);
            if (i < points) p += new Vector3((float)(Rng.NextDouble() - 0.5), (float)(Rng.NextDouble() - 0.5) * 0.6f, (float)(Rng.NextDouble() - 0.5)) * 0.45f;
            var length = prev.DistanceTo(p);
            var segment = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.07f, length) }, MaterialOverride = material };
            bolt.AddChild(segment);
            segment.Position = (prev + p) / 2;
            if (length > 0.01f) segment.LookAtFromPosition(segment.Position, p, Mathf.Abs((p - prev).Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up);
            prev = p;
        }
        bolt.AddChild(new OmniLight3D { Position = to, LightColor = color, LightEnergy = 4f, OmniRange = 5f });
        var tween = bolt.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() =>
        {
            bolt.Visible = true;
            SkillEffects.Burst(parent, to, color, 30, 0.4f, 1.6f);
        }));
        tween.TweenProperty(material, "albedo_color:a", 0f, 0.35);
        tween.TweenCallback(Callable.From(bolt.QueueFree));
    }

    /// <summary>Anel de gelo: espinhos de cristal sobem em volta e se desfazem.</summary>
    public static void IceNova(Node parent, Vector3 center, float radius)
    {
        var ice = new Color(0.55f, 0.85f, 1f);
        SkillEffects.Ring(parent, center, ice, radius);
        for (var i = 0; i < 14; i++)
        {
            var angle = i / 14f * Mathf.Tau + (float)Rng.NextDouble() * 0.3f;
            var r = radius * (0.55f + (float)Rng.NextDouble() * 0.4f);
            var material = Glow(ice * new Color(1, 1, 1, 0.85f));
            var spike = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = 0.22f, Height = 1.2f, RadialSegments = 5 },
                MaterialOverride = material, Scale = new Vector3(1, 0.05f, 1),
            };
            parent.AddChild(spike);
            spike.GlobalPosition = center + new Vector3(Mathf.Cos(angle) * r, 0.5f, Mathf.Sin(angle) * r);
            spike.RotationDegrees = new Vector3((float)(Rng.NextDouble() - 0.5) * 30, 0, (float)(Rng.NextDouble() - 0.5) * 30);
            var tween = spike.CreateTween();
            tween.TweenProperty(spike, "scale", Vector3.One, 0.18).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenInterval(0.35);
            tween.TweenProperty(material, "albedo_color:a", 0f, 0.4);
            tween.TweenCallback(Callable.From(spike.QueueFree));
        }
    }

    /// <summary>Uma flecha voando (com brilho opcional, pras flechas de habilidade).</summary>
    public static void Arrow(Node parent, Vector3 from, Vector3 to, double delay, Color? glow = null)
    {
        var arrow = new Node3D { Name = "Arrow", Visible = false };
        arrow.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.018f, BottomRadius = 0.018f, Height = 0.75f, RadialSegments = 6 },
            RotationDegrees = new Vector3(90, 0, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.38f, 0.2f) },
        });
        arrow.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 0.04f, Height = 0.12f, RadialSegments = 6 },
            RotationDegrees = new Vector3(-90, 0, 0), Position = new Vector3(0, 0, -0.42f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.82f, 0.85f), Metallic = 0.6f },
        });
        arrow.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.005f, 0.14f) }, Position = new Vector3(0, 0, 0.32f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.7f, 0.3f) },
        });
        if (glow is { } g)
        {
            arrow.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.08f, Height = 0.9f }, RotationDegrees = new Vector3(90, 0, 0), MaterialOverride = Glow(g * new Color(1, 1, 1, 0.6f)) });
            arrow.AddChild(new OmniLight3D { LightColor = g, LightEnergy = 1.5f, OmniRange = 2.5f });
        }
        parent.AddChild(arrow);
        arrow.GlobalPosition = from;
        if (from.DistanceTo(to) > 0.05f) arrow.LookAt(to, Mathf.Abs((to - from).Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up);
        var tween = arrow.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenCallback(Callable.From(() => arrow.Visible = true));
        tween.TweenProperty(arrow, "global_position", to, Math.Max(0.08, from.DistanceTo(to) / 40.0));
        tween.TweenCallback(Callable.From(() =>
        {
            if (glow is { } c) SkillEffects.Burst(parent, to, c, 20, 0.35f, 1.2f);
            arrow.QueueFree();
        }));
    }

    /// <summary>Chuva de flechas caindo do céu dentro do raio.</summary>
    public static void ArrowRain(Node parent, Vector3 center, float radius, int count, double delay, Color glow)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (float)Rng.NextDouble() * Mathf.Tau;
            var r = radius * Mathf.Sqrt((float)Rng.NextDouble());
            var ground = center + new Vector3(Mathf.Cos(angle) * r, 0.1f, Mathf.Sin(angle) * r);
            var sky = ground + new Vector3(0.6f, 7f, 0.4f);
            Arrow(parent, sky, ground, delay + Rng.NextDouble() * 0.5, i % 4 == 0 ? glow : null);
        }
        var timer = parent.GetTree().CreateTimer(delay + 0.4);
        timer.Timeout += () => SkillEffects.Ring(parent, center, glow, radius);
    }
}
