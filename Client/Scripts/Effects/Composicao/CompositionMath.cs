using System;
using System.Collections.Generic;

namespace MUClassicEvolution.Client.Effects.Composicao;

// Espelho de Tools/Bancada/pagina/rajada.js, rastro.js e alvo.js. Mudou aqui ou lá, rode os dois:
//  - o teste permanente desta conta, que não precisa do Godot: Tools/Efeitos/TesteComposicao (o comando está no cabeçalho
//    de Program.cs; os números da bancada ficam em esperado.json, regravado por gerar_esperado.mjs);
//  - `node Tools/Bancada/cli.mjs comparar-godot`, depois de medir de novo no Godot (Tools/Efeitos/composicao_godot.gd).
//
// Só contas, sem nó do Godot: tudo em double, nos eixos da composição (+X frente do herói, +Y alto, +Z direita), em
// metros do jogo e segundos do clipe a 1×. A ordem das operações segue a do JavaScript, para dar o mesmo número.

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

    // ---- rastro (rastro.js) --------------------------------------------------------------------------------------------

    /// <summary>
    /// Os instantes amostrados do rastro em t: a grade fixa k·passo dentro de [a, b], mais as duas pontas, com
    /// a = max(t − persistência, início·T) e b = min(t, fim·T). Vazio se b ≤ a. (<c>instantes</c>)
    /// </summary>
    public static List<double> Instants(double t, double startFraction, double endFraction, double keep, double duration, double step)
    {
        var ini = Math.Max(0, startFraction * duration);
        var fim = Math.Min(duration, endFraction * duration);
        var a = Math.Max(t - keep, ini);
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
    /// A fita no instante t: uma amostra por instante, vida = 1 − idade/persistência (presa a 0–1), opacidade = vida².
    /// <paramref name="blade"/> dá a base e a ponta no instante pedido; nulo em qualquer um = a fita não resolve (nulo).
    /// Entre amostras a fita é um segmento reto. (<c>fita</c>)
    /// </summary>
    public static List<RibbonPoint>? Ribbon(IReadOnlyList<double> instants, double t, double keep, Func<double, (Vec3 Base, Vec3 Tip)?> blade)
    {
        var points = new List<RibbonPoint>(instants.Count);
        foreach (var s in instants)
        {
            if (blade(s) is not { } at) return null;
            var life = Math.Max(0, Math.Min(1, 1 - (t - s) / keep));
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

    /// <summary>A rajada está viva em t? Viva de disparo até disparo + vida, as duas pontas incluídas.</summary>
    public static bool Alive(double t, double shot, double life) => t - shot >= 0 && t - shot <= life;

    /// <summary>Quanto da vida já passou (0 no disparo, 1 no fim): a rampa de cor, opacidade e tamanho.</summary>
    public static double LifeFraction(double t, double shot, double life) => life > 0 ? (t - shot) / life : 0;

    /// <summary>
    /// As partículas vivas no instante t, em forma fechada, na ordem de nascimento:
    /// p = ponto + direção·velocidade·idade − ½·gravidade·idade² (em Y); tamanho = tamanho₀·(1 + (tamanho_fim − 1)·idade/vida).
    /// Antes do disparo ou depois da vida: nenhuma. (<c>particulas</c>)
    /// </summary>
    public static ParticleAt[] Particles(Vec3 point, double shot, double t, double life, double gravity, double sizeEnd, ParticleBirth[] births)
    {
        if (!Alive(t, shot, life)) return [];
        var age = t - shot;
        var scale = 1 + (sizeEnd - 1) * LifeFraction(t, shot, life);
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
