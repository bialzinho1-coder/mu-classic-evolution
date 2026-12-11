using System;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// A rajada de partículas de uma composição da bancada: disparo único num instante e num ponto, cada partícula com
/// direção, velocidade e tamanho sorteados pela semente (mulberry32) e a posição em forma fechada
/// (<see cref="CompositionMath.Particles"/>): ponto + direção·velocidade·idade − ½·gravidade·idade². Por isso o mesmo
/// instante dá sempre o mesmo desenho, para a frente ou para trás, e bate partícula a partícula com a bancada. Não é
/// CPUParticles3D (o sorteio do motor é outro e ele não volta no tempo).
/// Uma MultiMesh com uma esfera de 1 m de diâmetro: a escala de cada instância é o tamanho da partícula em metros.
/// Fica no mundo (TopLevel): depois de nascer, as partículas não acompanham a arma nem o herói.
/// Some sozinha: no primeiro <see cref="Show"/> com t depois de <see cref="End"/> o nó sai da cena.
/// Tempo: t e o disparo são s do clipe; a vida é s de tempo real. Com o golpe a v× (<see cref="StrikeSpeed"/>, padrão 1)
/// a idade é (t − disparo) ÷ v: a rajada nasce no mesmo instante do clipe e dura vida·v segundos dele.
/// NINGUÉM NO JOGO DISPARA ESTA RAJADA: só o ajudante de teste (Tools/Efeitos/AjudanteComposicao.cs). As rajadas que as
/// composições exportadas trazem são proposta que o Diretor ainda não viu no jogo; ligá-las é mudança de jogo, decisão dele.
/// </summary>
public partial class ComposedBurstView : MultiMeshInstance3D
{
    private BurstDef _burst = null!;
    private BurstShot _shot = null!;
    private ParticleBirth[] _births = [];
    private CompositionSpace _space;
    private float _amount = 1f;

    public string BurstId => _burst.Id;

    /// <summary>A velocidade do golpe com que a rajada foi armada (1 = o clipe a 1×).</summary>
    public double StrikeSpeed { get; private set; } = CompositionMath.DefaultStrikeSpeed;

    /// <summary>s do clipe em que a última partícula some: disparo + vida·v (a vida é tempo real).</summary>
    public double End => EffectComposition.BurstEnd(_burst, _shot, StrikeSpeed);

    /// <summary>Quantas partículas estão desenhadas agora (0 antes do disparo e depois da vida).</summary>
    public int Alive => Multimesh.VisibleInstanceCount;

    private static Mesh UnitSpark => Vfx.Cached("composed-spark", () => new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 6, Rings = 3 });

    /// <summary>
    /// Arma a rajada no ponto e no instante do disparo (<see cref="EffectComposition.Shot"/>, sem erro). Nada aparece
    /// até o <see cref="Show"/> de um instante dentro da vida.
    /// <paramref name="amount"/>: fração das partículas a desenhar (as opções de gráficos, <see cref="Vfx.Amount"/>); as
    /// que ficam são as primeiras da mesma sequência, então a conta de cada uma não muda.
    /// <paramref name="strikeSpeed"/>: a velocidade do golpe (o SpeedScale com que o clipe toca); tem de ser finita e
    /// maior que 0. Sem dizer, 1×: o desenho de sempre.
    /// </summary>
    public static ComposedBurstView Fire(Node parent, BurstDef burst, BurstShot shot, CompositionSpace space, float amount = 1f,
        double strikeSpeed = CompositionMath.DefaultStrikeSpeed)
    {
        strikeSpeed = CompositionMath.CheckSpeed(strikeSpeed); // antes de criar o nó: velocidade que não serve não deixa nó solto
        var view = new ComposedBurstView
        {
            Name = Vfx.Prefix + "ComposedBurst_" + burst.Id, TopLevel = true, CastShadow = ShadowCastingSetting.Off,
            MaterialOverride = Vfx.Glow(0f, 0f),
            _burst = burst, _shot = shot, _space = space, _births = burst.Births(shot.Dir), _amount = Math.Clamp(amount, 0f, 1f),
            StrikeSpeed = strikeSpeed,
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = UnitSpark,
                InstanceCount = burst.Count, VisibleInstanceCount = 0,
            },
        };
        parent.AddChild(view);
        view.GlobalTransform = Transform3D.Identity;
        return view;
    }

    /// <summary>
    /// Põe as partículas onde estão no instante t (s do clipe). Devolve falso quando a rajada já acabou (o nó sai da cena).
    /// </summary>
    public bool Show(double t)
    {
        if (t > End)
        {
            Visible = false;
            QueueFree();
            return false;
        }
        var particles = CompositionMath.Particles(_shot.P, _shot.S, t, _burst.Life, _burst.Gravity, _burst.SizeEnd, _births, StrikeSpeed);
        var shown = Math.Min(particles.Length, (int)MathF.Round(particles.Length * _amount));
        Multimesh.VisibleInstanceCount = shown;
        if (shown == 0) return true;
        var l = CompositionMath.LifeFraction(t, _shot.S, _burst.Life, StrikeSpeed);
        var rgb = _burst.ColorStart.Lerp(_burst.ColorEnd, l);
        var color = new Color((float)rgb.X, (float)rgb.Y, (float)rgb.Z, (float)(_burst.OpacityStart + (_burst.OpacityEnd - _burst.OpacityStart) * l));
        for (var i = 0; i < shown; i++)
        {
            Multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * (float)particles[i].Size), _space.ToWorld(particles[i].P)));
            Multimesh.SetInstanceColor(i, color);
        }
        return true;
    }

    /// <summary>A partícula i como está desenhada: posição NO MUNDO e tamanho (m), lidos da instância da MultiMesh.</summary>
    public (Vector3 At, float Size) Drawn(int i)
    {
        var t = Multimesh.GetInstanceTransform(i);
        return (t.Origin, t.Basis.X.Length());
    }
}
