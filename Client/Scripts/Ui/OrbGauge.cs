using Godot;

namespace MUClassicEvolution.Client.Ui;

/// <summary>Esfera de HP ou MP (shader orb.gdshader) com o valor escrito no meio.</summary>
public sealed class OrbGauge
{
    private static Shader? _shader;
    private readonly ShaderMaterial _material;
    private readonly Label _value;
    private float _shownFill = 1f;
    private float _targetFill = 1f;

    public Control Root { get; }

    public OrbGauge(string caption, Color liquid, float diameter)
    {
        Root = new Control { Size = new Vector2(diameter, diameter), MouseFilter = Control.MouseFilterEnum.Stop, TooltipText = caption };

        _shader ??= GD.Load<Shader>("res://Shaders/orb.gdshader");
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("liquid_color", liquid);
        _material.SetShaderParameter("rim_color", UiStyle.Gold);

        var orb = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore, Size = Root.Size };
        Root.AddChild(orb);

        var name = UiStyle.Label(caption, 12, UiStyle.Text, outline: true);
        name.Size = new Vector2(diameter, 20);
        name.Position = new Vector2(0, diameter / 2 - 22);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        Root.AddChild(name);

        _value = UiStyle.Label("", 13, outline: true);
        _value.Size = new Vector2(diameter, 20);
        _value.Position = new Vector2(0, diameter / 2 - 2);
        _value.HorizontalAlignment = HorizontalAlignment.Center;
        Root.AddChild(_value);
    }

    public string ValueText => _value.Text;

    public void SetValue(int current, int max)
    {
        _targetFill = max <= 0 ? 0 : Mathf.Clamp((float)current / max, 0, 1);
        _value.Text = $"{current}/{max}";
    }

    /// <summary>Líquido desce/sobe suave em vez de pular.</summary>
    public void Tick(double delta)
    {
        _shownFill = Mathf.MoveToward(_shownFill, _targetFill, (float)delta * 1.5f);
        _material.SetShaderParameter("fill", _shownFill);
    }
}
