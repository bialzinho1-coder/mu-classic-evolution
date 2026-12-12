using System;
using System.Collections.Generic;

namespace MUClassicEvolution.Client.Effects.Composicao;

// Espelho de Tools/Bancada/pagina/rajada.js, rastro.js, alvo.js, tempo.js, desde a F2-E2 curvas.js e clarao.js (a
// CURVA de chaves e o clarão) e, desde a F2-E3, peca.js (o relógio da peça, o laço da curva, o gradiente, a
// transformação da peça e o quadro canônico da arma). Mudou aqui ou lá, rode os dois:
//  - o teste permanente desta conta, que não precisa do Godot: Tools/Efeitos/TesteComposicao (o comando está no cabeçalho
//    de Program.cs; os números da bancada ficam em esperado.json, regravado por gerar_esperado.mjs);
//  - `node Tools/Bancada/cli.mjs comparar-godot`, depois de medir de novo no Godot (Tools/Efeitos/composicao_godot.gd).
//
// Só contas, sem nó do Godot: tudo em double, nos eixos da composição (+X frente do herói, +Y alto, +Z direita), em
// metros do jogo. A ordem das operações segue a do JavaScript, para dar o mesmo número.
//
// TEMPO (F2-E0). Todo instante (t, disparo, duração, os instantes da fita) é segundo do CLIPE. A persistência do rastro
// e a vida das partículas são segundos de TEMPO REAL (é o que o formato da composição diz), e as partículas voam no
// tempo real (m/s, m/s²). Quem liga os dois é a VELOCIDADE DO GOLPE v, o fator com que o jogo toca o clipe
// (AnimationRules.ActionSpeed; no cliente, o SpeedScale do AnimationPlayer): em 1 s de tempo real passam v s do clipe.
// As funções que dependem disso recebem v no parâmetro strikeSpeed, padrão 1. A 1× dão os mesmos números de antes do
// parâmetro, bit a bit (x · 1 e x ÷ 1 são exatos). Não há faixa de v aqui: a conta vale para qualquer v finito e maior
// que 0, e o que não é isso é recusado (como o conferirVelocidade do tempo.js). A faixa que o jogo usa é a do
// AnimationRules (MinActionSpeed a MaxActionSpeed) e não é conferida nestas contas.

/// <summary>Ponto ou direção nos eixos da composição (double, como a bancada).</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public static readonly Vec3 Zero = new(0, 0, 0);
    public static readonly Vec3 Up = new(0, 1, 0);

    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator *(Vec3 a, double k) => new(a.X * k, a.Y * k, a.Z * k);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public double Dot(Vec3 b) => X * b.X + Y * b.Y + Z * b.Z;
    public Vec3 Cross(Vec3 b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
    public Vec3 Lerp(Vec3 to, double f) => new(X + (to.X - X) * f, Y + (to.Y - Y) * f, Z + (to.Z - Z) * f);
    public double DistanceTo(Vec3 b) => (this - b).Length;

    /// <summary>O vetor com comprimento 1, ou nulo se ele é (quase) zero (o <c>norm</c> do rajada.js).</summary>
    public Vec3? Normalized()
    {
        var l = Length;
        return l > 1e-12 ? new Vec3(X / l, Y / l, Z / l) : null;
    }

    public double[] ToArray() => [X, Y, Z];
}

/// <summary>
/// Matriz 3×3 em double, guardada por COLUNAS (X, Y, Z = para onde vão os três eixos). É a parte linear da transformação
/// da peça (F2-E3): giro e escala, nos eixos da composição.
/// </summary>
public readonly record struct Mat3(Vec3 X, Vec3 Y, Vec3 Z)
{
    public static readonly Mat3 Identity = new(new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1));

    /// <summary>A matriz escrita por linhas, como no contrato (<c>[[a,b,c],[d,e,f],[g,h,i]]</c>).</summary>
    public static Mat3 FromRows(Vec3 r0, Vec3 r1, Vec3 r2) => new(new Vec3(r0.X, r1.X, r2.X), new Vec3(r0.Y, r1.Y, r2.Y), new Vec3(r0.Z, r1.Z, r2.Z));

    /// <summary>A linha i (0, 1 ou 2).</summary>
    public Vec3 Row(int i) => i switch { 0 => new Vec3(X.X, Y.X, Z.X), 1 => new Vec3(X.Y, Y.Y, Z.Y), _ => new Vec3(X.Z, Y.Z, Z.Z) };

    public static Vec3 operator *(Mat3 m, Vec3 v) => m.X * v.X + m.Y * v.Y + m.Z * v.Z;
    public static Mat3 operator *(Mat3 a, Mat3 b) => new(a * b.X, a * b.Y, a * b.Z);
    public static Mat3 operator *(Mat3 m, double k) => new(m.X * k, m.Y * k, m.Z * k);
}

/// <summary>O relógio de uma peça: s de tempo real desde o disparo ("real_s") ou fração do clipe desde o disparo ("fracao_clipe").</summary>
public enum PieceClock { RealSeconds, ClipFraction }

/// <summary>
/// O quadro canônico da arma (<see cref="CompositionMath.BladeFrame"/>): <c>Axis</c> = o eixo da lâmina no espaço da
/// malha (0 = X, 1 = Y, 2 = Z), <c>Sense</c> = 1 se a ponta está no lado positivo dele e −1 se no negativo, <c>Pc</c> =
/// a matriz que leva a lâmina para o +Y da peça, <c>Pivot</c> = o ponto da lâmina em torno do qual a cópia gira (espaço da malha).
/// </summary>
public readonly record struct WeaponFrame(int Axis, int Sense, Mat3 Pc, Vec3 Pivot);

/// <summary>O que a transformação da peça precisa da arma: <c>K</c> = o tamanho dela no mundo do herói, mais <c>Pc</c> e <c>Pivot</c> do <see cref="WeaponFrame"/>.</summary>
public readonly record struct WeaponFit(double K, Mat3 Pc, Vec3 Pivot);

/// <summary>Sorteio com semente (mulberry32, inteiros de 32 bits sem sinal): a mesma sequência do <c>sorteio</c> do rajada.js.</summary>
public sealed class Mulberry32(uint seed)
{
    private uint _a = seed;

    /// <summary>O próximo valor, em [0, 1).</summary>
    public double Next()
    {
        unchecked
        {
            _a += 0x6d2b79f5u;
            var t = _a;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }

    public static double[] First(uint seed, int count)
    {
        var rnd = new Mulberry32(seed);
        var values = new double[count];
        for (var i = 0; i < count; i++) values[i] = rnd.Next();
        return values;
    }
}

/// <summary>O corpo do alvo de treino: cilindro em pé, centro no chão (alvo.js <c>corpo</c>).</summary>
public readonly record struct TargetBody(double CenterX, double CenterZ, double Radius, double Height);

/// <summary>O ponto da lâmina mais perto do alvo (alvo.js <c>maisPerto</c>): F 0 = base, 1 = ponta; D com sinal (negativa = dentro).</summary>
public readonly record struct BladeContact(double F, Vec3 OnBlade, double D, Vec3 OnTarget, Vec3 Normal);

/// <summary>Uma amostra da fita do rastro: instante, base e ponta, vida (1 = nova, 0 = sumiu) e opacidade (vida²).</summary>
public readonly record struct RibbonPoint(double S, Vec3 Base, Vec3 Tip, double Life, double Alpha);

/// <summary>O nascimento de uma partícula: direção unitária dentro do cone, velocidade (m/s) e tamanho (m, diâmetro).</summary>
public readonly record struct ParticleBirth(Vec3 Dir, double Speed, double Size);

/// <summary>Uma partícula viva num instante: posição e tamanho (m, diâmetro).</summary>
public readonly record struct ParticleAt(Vec3 P, double Size);

/// <summary>A forma do trecho de uma CURVA que COMEÇA numa chave: reta ("linear", o padrão) ou "sai_cubica".</summary>
public enum CurveShape { Linear, EaseOutCubic }

/// <summary>
/// Uma chave de uma CURVA da composição: no instante <c>T</c> (s de tempo real desde o disparo) a curva vale <c>V</c>;
/// <c>Shape</c> vale para o trecho que começa aqui (na última chave não tem efeito).
/// </summary>
public readonly record struct CurveKey(double T, double V, CurveShape Shape = CurveShape.Linear);

public static class CompositionMath
{
    /// <summary>
    /// Onde começa a parte que corta da lâmina (fração: 0 cabo, 1 ponta) quando o "onde" da rajada não traz <c>desde</c>:
    /// o <c>CORTE</c> do rajada.js, que é o <c>from</c> padrão do <c>WeaponTrail.Follow</c> do jogo. São três lugares com
    /// o mesmo número: Tools/Efeitos/TesteComposicao amarra este ao da bancada, e
    /// Tools/Bancada/testes/validar_composicao.mjs amarra o da bancada ao do WeaponTrail.
    /// </summary>
    public const double DefaultCutFrom = 0.35;

    /// <summary>s do quadro k: k/fps, preso à duração do clipe (esperado.js <c>instanteDoQuadro</c>).</summary>
    public static double FrameTime(int frame, double fps, double duration) => Math.Min(frame / fps, duration);

    // ---- tempo real × tempo do clipe (tempo.js) ------------------------------------------------------------------------

    /// <summary>Sem velocidade dita, o golpe está a 1×: tempo do clipe = tempo real (<c>VELOCIDADE_PADRAO</c>).</summary>
    public const double DefaultStrikeSpeed = 1;

    /// <summary>
    /// A velocidade do golpe conferida: número finito maior que 0 (1 = o clipe a 1×). O que não é isso não tem conta
    /// (dividiria por zero ou andaria para trás): <see cref="ArgumentOutOfRangeException"/>. (<c>conferirVelocidade</c>)
    /// </summary>
    public static double CheckSpeed(double strikeSpeed) => double.IsFinite(strikeSpeed) && strikeSpeed > 0
        ? strikeSpeed
        : throw new ArgumentOutOfRangeException(nameof(strikeSpeed), strikeSpeed, "velocidade do golpe: número maior que 0 (1 = o clipe a 1×)");

    /// <summary>Quantos segundos do CLIPE passam em <paramref name="realSeconds"/> de tempo real com o golpe a v×: s × v. (<c>paraClipe</c>)</summary>
    public static double ToClip(double realSeconds, double strikeSpeed = DefaultStrikeSpeed) => realSeconds * CheckSpeed(strikeSpeed);

    /// <summary>Quantos segundos de TEMPO REAL dura um trecho de <paramref name="clipSeconds"/> do clipe com o golpe a v×: s ÷ v. (<c>paraReal</c>)</summary>
    public static double ToReal(double clipSeconds, double strikeSpeed = DefaultStrikeSpeed) => clipSeconds / CheckSpeed(strikeSpeed);

    // ---- rastro (rastro.js) --------------------------------------------------------------------------------------------

    /// <summary>
    /// Os instantes amostrados do rastro em t (s do clipe): a grade fixa k·passo dentro de [a, b], mais as duas pontas,
    /// com a = max(t − persistência·v, início·T) e b = min(t, fim·T). Vazio se b ≤ a. <paramref name="keep"/> é a
    /// persistência em s de tempo real; com o golpe a v× ela cobre persistência·v segundos do clipe. (<c>instantes</c>)
    /// </summary>
    public static List<double> Instants(double t, double startFraction, double endFraction, double keep, double duration, double step,
        double strikeSpeed = DefaultStrikeSpeed)
    {
        var ini = Math.Max(0, startFraction * duration);
        var fim = Math.Min(duration, endFraction * duration);
        var a = Math.Max(t - ToClip(keep, strikeSpeed), ini);
        var b = Math.Min(t, fim);
        var instants = new List<double>();
        if (!(b > a)) return instants;
        instants.Add(a);
        for (var k = (long)Math.Floor(a / step) + 1; k * step < b - 1e-9; k++)
            if (k * step > a + 1e-9) instants.Add(k * step);
        instants.Add(b);
        return instants;
    }

    /// <summary>
    /// A fita no instante t (s do clipe): uma amostra por instante, vida = 1 − (t − s) ÷ (persistência·v), presa a 0–1
    /// ((t − s) ÷ v é a idade da amostra em tempo real); opacidade = vida². <paramref name="keep"/> é a persistência em s
    /// de tempo real; <paramref name="instants"/> são os de <see cref="Instants"/> com a MESMA velocidade.
    /// <paramref name="blade"/> dá a base e a ponta no instante pedido; nulo em qualquer um = a fita não resolve (nulo).
    /// Entre amostras a fita é um segmento reto. (<c>fita</c>)
    /// </summary>
    public static List<RibbonPoint>? Ribbon(IReadOnlyList<double> instants, double t, double keep, Func<double, (Vec3 Base, Vec3 Tip)?> blade,
        double strikeSpeed = DefaultStrikeSpeed)
    {
        var keepInClip = ToClip(keep, strikeSpeed);
        var points = new List<RibbonPoint>(instants.Count);
        foreach (var s in instants)
        {
            if (blade(s) is not { } at) return null;
            var life = Math.Max(0, Math.Min(1, 1 - (t - s) / keepInClip));
            points.Add(new RibbonPoint(s, at.Base, at.Tip, life, life * life));
        }
        return points;
    }

    // ---- alvo (alvo.js) ------------------------------------------------------------------------------------------------

    /// <summary>Altura de cada ponto do alvo, em fração da altura (<c>ALTURAS</c>); nulo = ponto que a bancada não conhece.</summary>
    public static double? TargetHeight(string point) => point switch
    {
        "base" => 0,
        "centro" => 0.5,
        "peito" => 0.72,
        "cabeca" => 0.92,
        _ => null,
    };

    /// <summary>Um ponto do alvo, no eixo dele (<c>pontoDoAlvo</c>).</summary>
    public static Vec3 TargetPoint(TargetBody k, double heightFraction) => new(k.CenterX, heightFraction * k.Height, k.CenterZ);

    /// <summary>Distância com sinal do ponto ao cilindro (negativa = dentro). (<c>distancia</c>)</summary>
    public static double Distance(Vec3 q, TargetBody k)
    {
        var rad = Hypot(q.X - k.CenterX, q.Z - k.CenterZ) - k.Radius;
        var alt = Math.Max(-q.Y, q.Y - k.Height);
        return Math.Min(Math.Max(rad, alt), 0) + Hypot(Math.Max(rad, 0), Math.Max(alt, 0));
    }

    /// <summary>
    /// O ponto da superfície do alvo mais perto de q e a normal para fora ali. Dentro: o empurrão mais curto (lado, topo
    /// ou chão). No eixo, a normal aponta para o herói. (<c>superficie</c>)
    /// </summary>
    public static (Vec3 P, Vec3 N) Surface(Vec3 q, TargetBody k)
    {
        double dx = q.X - k.CenterX, dz = q.Z - k.CenterZ, rh = Hypot(dx, dz);
        var rx = rh > 1e-9 ? dx / rh : k.CenterX < 0 ? 1.0 : -1.0;
        var rz = rh > 1e-9 ? dz / rh : 0.0;
        var y = Math.Min(k.Height, Math.Max(0, q.Y));
        if (Distance(q, k) > 0)
        {
            var reach = Math.Min(rh, k.Radius);
            var p = new Vec3(k.CenterX + rx * reach, y, k.CenterZ + rz * reach);
            var d = q - p;
            var l = d.Length;
            return (p, l > 1e-9 ? new Vec3(d.X / l, d.Y / l, d.Z / l) : new Vec3(rx, 0, rz));
        }
        double toSide = k.Radius - rh, toTop = k.Height - q.Y, toFloor = q.Y;
        if (toSide <= toTop && toSide <= toFloor) return (new Vec3(k.CenterX + rx * k.Radius, y, k.CenterZ + rz * k.Radius), new Vec3(rx, 0, rz));
        if (toTop <= toFloor) return (new Vec3(q.X, k.Height, q.Z), new Vec3(0, 1, 0));
        return (new Vec3(q.X, 0, q.Z), new Vec3(0, -1, 0));
    }

    /// <summary>
    /// O ponto do segmento a→b (a parte que corta da lâmina) mais perto do alvo: busca ternária na distância com sinal
    /// (convexa), 80 passos, e depois as duas pontas. (<c>maisPerto</c>)
    /// </summary>
    public static BladeContact Closest(Vec3 a, Vec3 b, TargetBody k)
    {
        Vec3 At(double f) => new(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f, a.Z + (b.Z - a.Z) * f);
        double lo = 0, hi = 1;
        for (var i = 0; i < 80; i++)
        {
            double m1 = lo + (hi - lo) / 3, m2 = hi - (hi - lo) / 3;
            if (Distance(At(m1), k) <= Distance(At(m2), k)) hi = m2;
            else lo = m1;
        }
        var f = (lo + hi) / 2;
        foreach (var end in new[] { 0.0, 1.0 })
            if (Distance(At(end), k) < Distance(At(f), k)) f = end;
        var q = At(f);
        var (p, n) = Surface(q, k);
        return new BladeContact(f, q, Distance(q, k), p, n);
    }

    // ---- disparo, curva e clarão (rajada.js instante; curvas.js; clarao.js) ---------------------------------------------

    /// <summary>O disparo de um efeito preso a uma fração do clipe ("em"), em s do clipe: fração·duração.</summary>
    public static double ShotTime(double fraction, double duration) => fraction * duration;

    /// <summary>
    /// O disparo de um efeito preso a um evento (o acerto), em s do clipe: fração do evento·duração + atraso. O atraso é s
    /// do clipe a 1× (anda com o clipe). É a regra da rajada, que o clarão usa igual.
    /// </summary>
    public static double ShotTime(double eventFraction, double duration, double delaySeconds) => eventFraction * duration + delaySeconds;

    /// <summary>
    /// O valor de uma CURVA de chaves em u (a mesma unidade dos <c>T</c>; no clarão, s de tempo real desde o disparo).
    /// u ≤ t₀ → v₀; u ≥ tₙ → vₙ; senão o trecho i com tᵢ ≤ u &lt; tᵢ₊₁: x = (u − tᵢ)/(tᵢ₊₁ − tᵢ), f = x (linear) ou
    /// f = 1 − (1−x)·(1−x)·(1−x) (sai_cubica: o produto nessa ordem, sem potência), e o valor é vᵢ + (vᵢ₊₁ − vᵢ)·f.
    /// As chaves vêm em ordem estritamente crescente de T e são pelo menos uma (quem lê a composição confere). (<c>curva</c>)
    /// </summary>
    public static double Curve(IReadOnlyList<CurveKey> keys, double u)
    {
        if (keys.Count == 0) throw new ArgumentException("a curva pede pelo menos uma chave", nameof(keys));
        if (double.IsNaN(u)) return double.NaN;
        if (u <= keys[0].T) return keys[0].V;
        var last = keys[keys.Count - 1];
        if (u >= last.T) return last.V;
        var i = 0;
        while (i < keys.Count - 2 && !(u < keys[i + 1].T)) i++;
        var (a, b) = (keys[i], keys[i + 1]);
        var x = (u - a.T) / (b.T - a.T);
        var f = a.Shape == CurveShape.EaseOutCubic ? 1 - (1 - x) * (1 - x) * (1 - x) : x;
        return a.V + (b.V - a.V) * f;
    }

    /// <summary>
    /// O clarão está aceso em t (s do clipe)? Aceso enquanto 0 ≤ idade ≤ T da última chave, com idade = (t − disparo) ÷ v
    /// em s de tempo real (<see cref="Age"/>). É a pergunta do <see cref="Alive"/> com a última chave no lugar da vida
    /// (e com a mesma ressalva da ponta final fora de 1×).
    /// </summary>
    public static bool FlashLit(IReadOnlyList<CurveKey> keys, double shot, double t, double strikeSpeed = DefaultStrikeSpeed) =>
        Alive(t, shot, keys[keys.Count - 1].T, strikeSpeed);

    /// <summary>A energia da luz do clarão em t (s do clipe): a curva na idade real quando aceso, 0 quando não.</summary>
    public static double FlashEnergy(IReadOnlyList<CurveKey> keys, double shot, double t, double strikeSpeed = DefaultStrikeSpeed) =>
        FlashLit(keys, shot, t, strikeSpeed) ? Curve(keys, Age(t, shot, strikeSpeed)) : 0;

    /// <summary>s do clipe em que o clarão acaba: disparo + T da última chave·v (o <see cref="BurstEnd"/> com essa vida).</summary>
    public static double FlashEnd(IReadOnlyList<CurveKey> keys, double shot, double strikeSpeed = DefaultStrikeSpeed) =>
        BurstEnd(shot, keys[keys.Count - 1].T, strikeSpeed);

    // ---- peça (peca.js; contrato da F2-E3, seção 2) --------------------------------------------------------------------

    /// <summary>O relógio pelo nome do formato ("real_s" ou "fracao_clipe"); nulo se o nome é outro.</summary>
    public static PieceClock? ClockOf(string name) => name switch { "real_s" => PieceClock.RealSeconds, "fracao_clipe" => PieceClock.ClipFraction, _ => null };

    /// <summary>
    /// O tempo da peça em t (s do clipe), no relógio dela. "real_s": u = (t − disparo) ÷ v, s de tempo real (a
    /// <see cref="Age"/> do clarão). "fracao_clipe": u = (t − disparo) ÷ T, fração do clipe desde o disparo, com T = a
    /// duração do clipe a 1× (anda com o golpe: não depende de v).
    /// </summary>
    public static double PieceTime(double t, double shot, PieceClock clock, double clipDuration, double strikeSpeed = DefaultStrikeSpeed)
    {
        strikeSpeed = CheckSpeed(strikeSpeed);
        return clock == PieceClock.ClipFraction ? (t - shot) / clipDuration : Age(t, shot, strikeSpeed);
    }

    /// <summary>A peça está viva no tempo u dela? 0 ≤ u ≤ duração (as duas pontas contam).</summary>
    public static bool PieceAlive(double u, double duration) => u >= 0 && u <= duration;

    /// <summary>s do clipe em que a peça acaba: disparo + duração·v ("real_s") ou disparo + duração·T ("fracao_clipe").</summary>
    public static double PieceEnd(double shot, double duration, PieceClock clock, double clipDuration, double strikeSpeed = DefaultStrikeSpeed)
    {
        strikeSpeed = CheckSpeed(strikeSpeed);
        return clock == PieceClock.ClipFraction ? shot + duration * clipDuration : BurstEnd(shot, duration, strikeSpeed);
    }

    /// <summary>
    /// O laço de uma curva com <c>repetir</c>: com P = tₙ − t₀, se u &gt; tₙ então k = floor((u − t₀) ÷ P) e u' = u − k·P;
    /// senão u' = u. Devolve u'. Antes da primeira chave não há laço para trás. P tem de ser maior que 0 (quem lê a
    /// composição confere): depois da última chave, o laço sem período é recusado, como no <c>uNoLaco</c> do curvas.js.
    /// </summary>
    public static double LoopTime(IReadOnlyList<CurveKey> keys, double u)
    {
        if (keys.Count == 0) throw new ArgumentException("a curva pede pelo menos uma chave", nameof(keys));
        var (first, last) = (keys[0].T, keys[keys.Count - 1].T);
        if (!(u > last)) return u;
        var period = last - first;
        if (!(period > 0)) throw new ArgumentException("a curva com repetir pede período maior que 0 (pelo menos duas chaves)", nameof(keys));
        var k = Math.Floor((u - first) / period);
        return u - k * period;
    }

    /// <summary>A curva de chaves com ou sem laço: com <paramref name="repeat"/>, a <see cref="Curve(IReadOnlyList{CurveKey}, double)"/> no tempo do <see cref="LoopTime"/>.</summary>
    public static double Curve(IReadOnlyList<CurveKey> keys, double u, bool repeat) => Curve(keys, repeat ? LoopTime(keys, u) : u);

    /// <summary>Um canal de "#rrggbb" (0 = rr, 1 = gg, 2 = bb) em 0–1: byte ÷ 255. Nulo se o texto não é uma cor assim.</summary>
    public static Vec3? HexColor(string? hex)
    {
        if (hex is null || hex.Length != 7 || hex[0] != '#') return null;
        for (var i = 1; i < 7; i++) if (!Uri.IsHexDigit(hex[i])) return null;
        var rgb = Convert.ToInt32(hex.Substring(1), 16);
        return new Vec3(((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0);
    }

    /// <summary>
    /// O gradiente em u: a curva aplicada a cada canal (as três listas têm os mesmos instantes e formas; os valores são
    /// o r, o g e o b de cada chave, de 0 a 1), com o mesmo laço.
    /// </summary>
    public static Vec3 Gradient(IReadOnlyList<CurveKey> red, IReadOnlyList<CurveKey> green, IReadOnlyList<CurveKey> blue, double u, bool repeat) =>
        new(Curve(red, u, repeat), Curve(green, u, repeat), Curve(blue, u, repeat));

    /// <summary>Graus em radianos: graus·π ÷ 180.</summary>
    public static double Radians(double degrees) => degrees * Math.PI / 180;

    /// <summary>Giro em torno de X, em graus: linhas [[1,0,0],[0,c,−s],[0,s,c]].</summary>
    public static Mat3 RotX(double degrees)
    {
        var (c, s) = (Math.Cos(Radians(degrees)), Math.Sin(Radians(degrees)));
        return Mat3.FromRows(new Vec3(1, 0, 0), new Vec3(0, c, -s), new Vec3(0, s, c));
    }

    /// <summary>Giro em torno de Y, em graus: linhas [[c,0,s],[0,1,0],[−s,0,c]].</summary>
    public static Mat3 RotY(double degrees)
    {
        var (c, s) = (Math.Cos(Radians(degrees)), Math.Sin(Radians(degrees)));
        return Mat3.FromRows(new Vec3(c, 0, s), new Vec3(0, 1, 0), new Vec3(-s, 0, c));
    }

    /// <summary>Giro em torno de Z, em graus: linhas [[c,−s,0],[s,c,0],[0,0,1]].</summary>
    public static Mat3 RotZ(double degrees)
    {
        var (c, s) = (Math.Cos(Radians(degrees)), Math.Sin(Radians(degrees)));
        return Mat3.FromRows(new Vec3(c, -s, 0), new Vec3(s, c, 0), new Vec3(0, 0, 1));
    }

    /// <summary>Giro em torno do eixo de número <paramref name="axis"/> (0 = X, 1 = Y, 2 = Z), em graus.</summary>
    public static Mat3 Rot(int axis, double degrees) => axis switch
    {
        0 => RotX(degrees), 1 => RotY(degrees), 2 => RotZ(degrees),
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "o eixo é 0 (X), 1 (Y) ou 2 (Z)"),
    };

    /// <summary>O número do eixo pelo nome do formato ("x", "y", "z"); nulo se o nome é outro.</summary>
    public static int? AxisOf(string name) => name switch { "x" => 0, "y" => 1, "z" => 2, _ => null };

    /// <summary>
    /// <c>Pc</c>, a permutação cíclica que leva o eixo da lâmina para o +Y da peça conservando a mão direita. Eixo Y:
    /// identidade. Eixo X: Pc·q = [q_z, q_x, q_y]. Eixo Z: Pc·q = [q_y, q_z, q_x]. Com a ponta no sentido negativo do
    /// eixo (<paramref name="sense"/> −1), depois da permutação vem meia-volta em torno de X' ([x, −y, −z]), para a ponta
    /// ficar em +Y'.
    /// </summary>
    public static Mat3 BladeCanon(int axis, int sense)
    {
        var (r0, r1, r2) = axis switch
        {
            0 => (new Vec3(0, 0, 1), new Vec3(1, 0, 0), new Vec3(0, 1, 0)),
            1 => (new Vec3(1, 0, 0), new Vec3(0, 1, 0), new Vec3(0, 0, 1)),
            2 => (new Vec3(0, 1, 0), new Vec3(0, 0, 1), new Vec3(1, 0, 0)),
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "o eixo é 0 (X), 1 (Y) ou 2 (Z)"),
        };
        return sense < 0 ? Mat3.FromRows(r0, Vec3.Zero - r1, Vec3.Zero - r2) : Mat3.FromRows(r0, r1, r2);
    }

    /// <summary>
    /// O quadro canônico da arma a partir da lâmina no espaço da malha (base e ponta, como o WeaponTrail.BladeAxis e o
    /// <c>eixoDaLamina</c> do ancoras.js as dão). O eixo é o de maior |ponta − base|, com o desempate do jogo (Y, depois
    /// X, depois Z); o sentido é o sinal dessa diferença; pivô = base + (ponta − base)·<paramref name="pivot"/>
    /// (0 = base, 1 = ponta).
    /// </summary>
    public static WeaponFrame BladeFrame(Vec3 grip, Vec3 tip, double pivot)
    {
        var d = tip - grip;
        var (ax, ay, az) = (Math.Abs(d.X), Math.Abs(d.Y), Math.Abs(d.Z));
        var axis = ay >= ax && ay >= az ? 1 : ax >= az ? 0 : 2;
        var sense = (axis == 0 ? d.X : axis == 1 ? d.Y : d.Z) < 0 ? -1 : 1;
        return new WeaponFrame(axis, sense, BladeCanon(axis, sense), grip + d * pivot);
    }

    /// <summary>
    /// A transformação da peça nos eixos da composição (m do jogo), com os valores das curvas já avaliados no instante
    /// (m e graus). θ = ângulo, r = raio, h = altura: p = [r·cos θ, h, r·sin θ] e R_o = Ry(−θ) (leva +X para a direção
    /// radial); R_base = Ry(ry)·Rx(rx)·Rz(rz), com <paramref name="baseDegrees"/> = (rx, ry, rz); R_giro em torno do
    /// eixo <paramref name="spinAxis"/> da peça; s = escala. Um ponto q da malha vai para
    ///   catálogo: A + p + R_o·R_base·R_giro·(s·q);
    ///   arma:     A + p + R_o·R_base·R_giro·(s·k·Pc·(q − pivô)).
    /// Devolve a origem (M·0) e a parte linear (as três colunas, com a escala).
    /// </summary>
    public static (Vec3 Origin, Mat3 Basis) PieceTransform(Vec3 anchor, double radius, double height, double angle, Vec3 baseDegrees,
        int spinAxis, double spin, double scale, WeaponFit? weapon = null)
    {
        var theta = Radians(angle);
        var p = new Vec3(radius * Math.Cos(theta), height, radius * Math.Sin(theta));
        var turn = RotY(-angle) * (RotY(baseDegrees.Y) * RotX(baseDegrees.X) * RotZ(baseDegrees.Z)) * Rot(spinAxis, spin);
        if (weapon is not { } w) return (anchor + p, turn * scale);
        var linear = turn * (scale * w.K) * w.Pc;
        return (anchor + p + linear * (Vec3.Zero - w.Pivot), linear);
    }

    // ---- rajada (rajada.js) --------------------------------------------------------------------------------------------

    /// <summary>
    /// O nascimento de cada partícula, 4 sorteios por partícula nesta ordem: cosseno dentro da calota, volta, velocidade e
    /// tamanho. Direções uniformes na calota de meia-abertura <paramref name="openingDegrees"/> em volta de
    /// <paramref name="dir"/> (unitária). (<c>nascimentos</c>)
    /// </summary>
    public static ParticleBirth[] Births(uint seed, int count, double openingDegrees, double speedMin, double speedMax,
        double sizeMin, double sizeMax, Vec3 dir)
    {
        var rnd = new Mulberry32(seed);
        var ab = Math.Min(180, Math.Max(0, openingDegrees)) * Math.PI / 180;
        var reference = Math.Abs(dir.Y) < 0.9 ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
        var u = dir.Cross(reference).Normalized() ?? new Vec3(0, 0, 1);
        var w = dir.Cross(u);
        var births = new ParticleBirth[Math.Max(0, count)];
        for (var i = 0; i < births.Length; i++)
        {
            var c = 1 - rnd.Next() * (1 - Math.Cos(ab));
            var sn = Math.Sqrt(Math.Max(0, 1 - c * c));
            var f = 2 * Math.PI * rnd.Next();
            double cf = Math.Cos(f), sf = Math.Sin(f);
            var d = new Vec3(dir.X * c + (u.X * cf + w.X * sf) * sn, dir.Y * c + (u.Y * cf + w.Y * sf) * sn, dir.Z * c + (u.Z * cf + w.Z * sf) * sn);
            var speed = speedMin + (speedMax - speedMin) * rnd.Next();
            var size = sizeMin + (sizeMax - sizeMin) * rnd.Next();
            births[i] = new ParticleBirth(d, speed, size);
        }
        return births;
    }

    /// <summary>
    /// A idade da rajada em t, em s de TEMPO REAL: (t − disparo) ÷ v, com t e o disparo em s do clipe. O disparo anda com o
    /// clipe (nasce no mesmo instante do clipe em qualquer velocidade); depois dele as partículas voam no tempo real.
    /// </summary>
    public static double Age(double t, double shot, double strikeSpeed = DefaultStrikeSpeed) => ToReal(t - shot, strikeSpeed);

    /// <summary>
    /// A rajada está viva em t (s do clipe)? Viva enquanto 0 ≤ idade ≤ vida, as duas pontas incluídas; a vida é em s de
    /// tempo real, então no clipe ela vai do disparo até disparo + vida·v. A ponta final só é exata a 1×: com v ≠ 1 o
    /// arredondamento de (t − disparo) ÷ v pode passar da vida no último bit (disparo 0,25, vida 0,5, v 0,85: em
    /// t = BurstEnd a idade dá 0,5000000000000001 e nada sobra). O rajada.js faz as mesmas operações e dá o mesmo.
    /// </summary>
    public static bool Alive(double t, double shot, double life, double strikeSpeed = DefaultStrikeSpeed)
    {
        var age = Age(t, shot, strikeSpeed);
        return age >= 0 && age <= life;
    }

    /// <summary>s do clipe em que a vida da rajada acaba: disparo + vida·v (a última partícula some aí).</summary>
    public static double BurstEnd(double shot, double life, double strikeSpeed = DefaultStrikeSpeed) => shot + ToClip(life, strikeSpeed);

    /// <summary>Quanto da vida já passou (0 no disparo, 1 no fim), idade ÷ vida: a rampa de cor, opacidade e tamanho.</summary>
    public static double LifeFraction(double t, double shot, double life, double strikeSpeed = DefaultStrikeSpeed) =>
        life > 0 ? Age(t, shot, strikeSpeed) / life : 0;

    /// <summary>
    /// As partículas vivas no instante t (s do clipe), em forma fechada, na ordem de nascimento, com idade = (t − disparo) ÷ v
    /// (s de tempo real; <see cref="Age"/>):
    /// p = ponto + direção·velocidade·idade − ½·gravidade·idade² (em Y); tamanho = tamanho₀·(1 + (tamanho_fim − 1)·idade/vida).
    /// Antes do disparo ou depois da vida (s de tempo real): nenhuma. (<c>particulas</c>)
    /// </summary>
    public static ParticleAt[] Particles(Vec3 point, double shot, double t, double life, double gravity, double sizeEnd, ParticleBirth[] births,
        double strikeSpeed = DefaultStrikeSpeed)
    {
        if (!Alive(t, shot, life, strikeSpeed)) return [];
        var age = Age(t, shot, strikeSpeed);
        var scale = 1 + (sizeEnd - 1) * LifeFraction(t, shot, life, strikeSpeed);
        var particles = new ParticleAt[births.Length];
        for (var i = 0; i < births.Length; i++)
        {
            var q = births[i];
            particles[i] = new ParticleAt(new Vec3(
                point.X + q.Dir.X * q.Speed * age,
                point.Y + q.Dir.Y * q.Speed * age - 0.5 * gravity * age * age,
                point.Z + q.Dir.Z * q.Speed * age), q.Size * scale);
        }
        return particles;
    }

    private static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);
}
