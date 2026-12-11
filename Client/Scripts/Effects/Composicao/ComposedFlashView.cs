using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// O clarão de uma composição da bancada (F2-E2): SÓ A LUZ de um disparo, a mesma do jogo (<see cref="Vfx.Flash"/>: um
/// OmniLight3D sem sombra), num ponto fixo do mundo, com a energia dada pela CURVA da composição
/// (<see cref="CompositionMath.FlashEnergy"/>). A esfera do halo e o brilho de tela não são daqui.
/// Função do tempo do clipe, como a rajada composta: o mesmo instante dá sempre a mesma energia, para a frente ou para
/// trás. Tempo: t e o disparo são s do clipe; as chaves da curva são s de tempo real. Com o golpe a v×
/// (<see cref="StrikeSpeed"/>, padrão 1) a idade é (t − disparo) ÷ v: o clarão nasce no mesmo instante do clipe e dura
/// T da última chave·v segundos dele.
/// Fica no mundo (TopLevel), sem giro nem escala: o alcance da composição (m do jogo) é o alcance da luz.
/// Some sozinho: no primeiro <see cref="Show"/> com t depois de <see cref="End"/> o nó sai da cena, e a luz, que é filha
/// dele, vai junto.
/// SEM LUZ ABAIXO DO ALTO: nas opções de gráficos Baixo e Médio o <see cref="Vfx.Flash"/> não cria luz
/// (<see cref="Vfx.Lights"/>). Aí este nó existe vazio, só com o relógio: <see cref="HasLight"/> é falso,
/// <see cref="Energy"/> continua dizendo a energia calculada (o que a luz teria) e ele sai da cena do mesmo jeito.
/// NINGUÉM NO JOGO ACENDE ESTE CLARÃO: só o ajudante de teste (Tools/Efeitos/AjudanteComposicao.cs). Se um golpe ganha
/// clarão é mudança de jogo, decisão do Diretor.
/// </summary>
public partial class ComposedFlashView : Node3D
{
    private FlashDef _flash = null!;
    private FlashShot _shot = null!;
    private OmniLight3D? _light;

    public string FlashId => _flash.Id;

    /// <summary>A velocidade do golpe com que o clarão foi armado (1 = o clipe a 1×).</summary>
    public double StrikeSpeed { get; private set; } = CompositionMath.DefaultStrikeSpeed;

    /// <summary>s do clipe em que o clarão acaba: disparo + T da última chave·v (as chaves são tempo real).</summary>
    public double End => EffectComposition.FlashEnd(_flash, _shot, StrikeSpeed);

    /// <summary>Há luz de verdade? Falso nas opções de gráficos abaixo do Alto.</summary>
    public bool HasLight => _light is not null && IsInstanceValid(_light);

    /// <summary>Aceso no último <see cref="Show"/> (0 ≤ idade ≤ T da última chave)?</summary>
    public bool Lit { get; private set; }

    /// <summary>A energia CALCULADA no último <see cref="Show"/> (a conta, em double), haja luz ou não; 0 quando apagado.</summary>
    public double Energy { get; private set; }

    /// <summary>A energia que a luz tem de fato agora (float32, lida do OmniLight3D); nulo sem luz.</summary>
    public float? LightEnergy => HasLight ? _light!.LightEnergy : null;

    /// <summary>A cor que a luz tem de fato; nulo sem luz.</summary>
    public Color? LightColor => HasLight ? _light!.LightColor : null;

    /// <summary>O alcance que a luz tem de fato (m); nulo sem luz.</summary>
    public float? LightRange => HasLight ? _light!.OmniRange : null;

    /// <summary>Onde a luz está de fato, NO MUNDO; nulo sem luz.</summary>
    public Vector3? LightPosition => HasLight ? _light!.GlobalPosition : null;

    /// <summary>
    /// Arma o clarão no ponto e no instante do disparo (<see cref="EffectComposition.Flash"/>, sem erro). A luz nasce com
    /// energia 0: nada acende até o <see cref="Show"/> de um instante em que a curva não é zero.
    /// <paramref name="strikeSpeed"/>: a velocidade do golpe (o SpeedScale com que o clipe toca); tem de ser finita e
    /// maior que 0. Sem dizer, 1×.
    /// </summary>
    public static ComposedFlashView Fire(Node parent, FlashDef flash, FlashShot shot, CompositionSpace space,
        double strikeSpeed = CompositionMath.DefaultStrikeSpeed)
    {
        strikeSpeed = CompositionMath.CheckSpeed(strikeSpeed); // antes de criar o nó: velocidade que não serve não deixa nó solto
        var view = new ComposedFlashView
        {
            Name = Vfx.Prefix + "ComposedFlash_" + flash.Id, TopLevel = true,
            _flash = flash, _shot = shot, StrikeSpeed = strikeSpeed,
        };
        parent.AddChild(view);
        view.GlobalTransform = new Transform3D(Basis.Identity, space.ToWorld(shot.P));
        // nulo abaixo do Alto: fica só este nó, que sai da cena no fim como os outros
        view._light = Vfx.Flash(view, Vector3.Zero, new Color((float)flash.Color.X, (float)flash.Color.Y, (float)flash.Color.Z), (float)flash.Range);
        return view;
    }

    /// <summary>
    /// Põe na luz a energia do instante t (s do clipe). Devolve falso quando o clarão já acabou (o nó sai da cena).
    /// </summary>
    public bool Show(double t)
    {
        if (t > End)
        {
            (Lit, Energy) = (false, 0);
            if (HasLight) _light!.LightEnergy = 0;
            Visible = false;
            QueueFree();
            return false;
        }
        Lit = CompositionMath.FlashLit(_flash.Energy, _shot.S, t, StrikeSpeed);
        Energy = CompositionMath.FlashEnergy(_flash.Energy, _shot.S, t, StrikeSpeed);
        if (HasLight) _light!.LightEnergy = (float)Energy;
        return true;
    }
}
