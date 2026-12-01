using Godot;

namespace MUClassicEvolution.Client.Effects;

/// <summary>
/// Efeitos visuais das habilidades (decisão #66, Era 4b) — feitos só com malhas simples, brilho
/// aditivo e partículas de CPU (nada de textura de terceiros). Cada efeito se apaga sozinho.
/// </summary>
public static class SkillEffects
{
    private static StandardMaterial3D Glow(Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        AlbedoColor = color,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = false,
    };

    private static void FadeAndFree(Node3D node, StandardMaterial3D material, double seconds, Vector3? endScale = null)
    {
        var tween = node.CreateTween().SetParallel();
        tween.TweenProperty(material, "albedo_color:a", 0f, seconds).SetEase(Tween.EaseType.In);
        if (endScale is { } scale) tween.TweenProperty(node, "scale", scale, seconds).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.Chain().TweenCallback(Callable.From(node.QueueFree));
    }

    /// <summary>Arco de corte na frente do alvo (habilidades de golpe).</summary>
    public static void Slash(Node parent, Vector3 at, Vector3 from, Color color, float size = 1.6f)
    {
        var material = Glow(color);
        var arc = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f, Rings = 32, RingSegments = 6 },
            MaterialOverride = material, Scale = new Vector3(size, size * 0.15f, size) * 0.4f,
        };
        parent.AddChild(arc);
        arc.GlobalPosition = at + Vector3.Up * 1.1f;
        var dir = at - from;
        arc.Rotation = new Vector3(Mathf.DegToRad(70), Mathf.Atan2(dir.X, dir.Z), Mathf.DegToRad(-25));
        FadeAndFree(arc, material, 0.35, new Vector3(size, size * 0.15f, size));
        Burst(parent, at + Vector3.Up * 1.1f, color, 18, 0.35f);
    }

    /// <summary>Anel que se espalha pelo chão (habilidade em área).</summary>
    public static void Ring(Node parent, Vector3 center, Color color, float radius)
    {
        var material = Glow(color * new Color(1, 1, 1, 0.75f));
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.85f, OuterRadius = 1f, Rings = 48, RingSegments = 6 },
            MaterialOverride = material, Scale = new Vector3(0.3f, 0.3f, 0.3f),
        };
        parent.AddChild(ring);
        ring.GlobalPosition = center + Vector3.Up * 0.15f;
        FadeAndFree(ring, material, 0.7, new Vector3(radius, 0.4f, radius));

        var disc = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 0.02f }, MaterialOverride = Glow(color * new Color(0.6f, 0.6f, 0.6f, 0.12f)) };
        parent.AddChild(disc);
        disc.GlobalPosition = center + Vector3.Up * 0.05f;
        disc.Scale = new Vector3(0.2f, 1, 0.2f);
        FadeAndFree(disc, (StandardMaterial3D)disc.MaterialOverride, 0.6, new Vector3(radius, 1, radius));
        Burst(parent, center + Vector3.Up * 0.5f, color, 40, 0.6f, spread: radius * 0.6f);
    }

    /// <summary>Explosão de faíscas + clarão.</summary>
    public static void Burst(Node parent, Vector3 at, Color color, int amount = 30, float lifetime = 0.5f, float spread = 1.5f)
    {
        var particles = new CpuParticles3D
        {
            Emitting = false, OneShot = true, Explosiveness = 0.95f, Amount = amount, Lifetime = lifetime,
            Mesh = new SphereMesh { Radius = 0.05f, Height = 0.1f, RadialSegments = 6, Rings = 3 },
            MaterialOverride = Glow(color),
            Direction = Vector3.Up, Spread = 180, InitialVelocityMin = spread * 1.5f, InitialVelocityMax = spread * 3f,
            Gravity = new Vector3(0, -4, 0), ScaleAmountMin = 0.6f, ScaleAmountMax = 1.4f,
        };
        parent.AddChild(particles);
        particles.GlobalPosition = at;
        particles.Emitting = true;
        particles.GetTree().CreateTimer(lifetime + 0.2).Timeout += particles.QueueFree;

        var material = Glow(color * new Color(1, 1, 1, 0.8f));
        var flash = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.5f, Height = 1f }, MaterialOverride = material, Scale = Vector3.One * 0.3f };
        parent.AddChild(flash);
        flash.GlobalPosition = at;
        FadeAndFree(flash, material, 0.25, Vector3.One * 1.6f);
    }

    /// <summary>Coluna de luz que sobe em volta do personagem (buff).</summary>
    public static void Aura(Node parent, Vector3 feet, Color color)
    {
        var material = Glow(color * new Color(1, 1, 1, 0.55f));
        var column = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.9f, Height = 2.6f, CapTop = false, CapBottom = false },
            MaterialOverride = material, Scale = new Vector3(1, 0.1f, 1),
        };
        parent.AddChild(column);
        column.GlobalPosition = feet + Vector3.Up * 1.3f;
        FadeAndFree(column, material, 1.1, new Vector3(1.3f, 1f, 1.3f));
        Ring(parent, feet, color, 2.2f);
    }
}
