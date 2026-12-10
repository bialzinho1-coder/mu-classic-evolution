using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace MUClassicEvolution.Client.Effects.Composicao;

// Leitura de uma composição de efeitos da Bancada de Animação (Tools/Bancada/composicoes/<nome>.json, formato
// "bancada-composicao" versão 1) e a passagem dela para o mundo do Godot. A composição diz onde ficam as âncoras, quando
// cada efeito liga e quanto dura; a aparência final só se aprova no jogo.
// Aqui se confere só o formato, a versão e os campos usados: a validação completa é da bancada (composicao.js validar).
// Espelho de composicao.js (campos), ancoras.js (âncoras) e rajada.js (disparo): mudou aqui ou lá, rode
// `node Tools/Bancada/cli.mjs comparar-godot` (as contas puras, de CompositionMath.cs, têm também um teste que não
// precisa do Godot: Tools/Efeitos/TesteComposicao).
// Ninguém no jogo chama estas classes ainda: quem as usa é o ajudante de teste (Tools/Efeitos/AjudanteComposicao.cs).
// O que ele grava no medido.json como fitas e partículas é lido do que foi DESENHADO (os vértices do ComposedTrailMesh e
// as instâncias do ComposedBurstView), em float32 no mundo do Godot: contra a conta em double da bancada, a diferença
// esperada é da ordem de 1e-7 m. Só a parte de cima deste arquivo (até a marca da ponte) é conta em double.

/// <summary>A composição não pôde ser lida (formato, versão ou um campo usado).</summary>
public sealed class CompositionException(string message) : Exception(message);

public enum AnchorKind { Bone, Hand, Weapon, Target, World, Unknown }

/// <summary>
/// Uma âncora: ponto preso a um osso, à mão, à arma (fração da lâmina: 0 = base, 1 = ponta), ao alvo ou ao mundo.
/// <see cref="Problem"/> preenchido = valor que este leitor não conhece: a âncora é conservada mas não resolve.
/// </summary>
public sealed record AnchorDef(string Id, AnchorKind Kind)
{
    public string Bone { get; init; } = "";
    public bool Right { get; init; } = true;
    public double Fraction { get; init; }
    public string TargetPoint { get; init; } = "";
    public Vec3? Offset { get; init; }
    public Vec3 Position { get; init; }
    public string? Problem { get; init; }
}

/// <summary>O alvo de treino (boneco): cilindro em pé a <c>Distance</c> m à frente do herói e <c>Lateral</c> m à direita.</summary>
public sealed record TargetDef(bool On, double Distance, double Lateral, double Height, double Radius)
{
    public TargetBody Body => new(Distance, Lateral, Radius, Height);
}

/// <summary>Rastro: fita entre duas âncoras durante a janela (frações do clipe), cada pedaço sumindo em <c>Keep</c> s.</summary>
public sealed record TrailDef(string Id, string From, string To, double Start, double End, double Keep,
    double R, double G, double B, double Opacity, double Power);

public enum BurstDirection { TargetNormal, AgainstBlade, Up, Vector }

/// <summary>
/// Rajada: disparo único de partículas. Quando: fração do clipe (<c>AtFraction</c>) ou um evento mais atraso em s.
/// Onde: uma âncora, ou o contato da lâmina do lado com o alvo (de <c>CutFrom</c> da lâmina até a ponta).
/// </summary>
public sealed record BurstDef(string Id)
{
    public double? AtFraction { get; init; }
    public string EventId { get; init; } = "";
    public double DelaySeconds { get; init; }
    public string? AnchorId { get; init; }
    public bool? ContactRight { get; init; }
    public double CutFrom { get; init; }
    public int Count { get; init; }
    public double Life { get; init; }
    public BurstDirection Direction { get; init; }
    public Vec3 DirectionVector { get; init; }
    public double Opening { get; init; }
    public double SpeedMin { get; init; }
    public double SpeedMax { get; init; }
    public double Gravity { get; init; }
    public double SizeMin { get; init; }
    public double SizeMax { get; init; }
    public double SizeEnd { get; init; }
    public Vec3 ColorStart { get; init; }
    public Vec3 ColorEnd { get; init; }
    public double OpacityStart { get; init; }
    public double OpacityEnd { get; init; }
    public uint Seed { get; init; }

    /// <summary>O instante do disparo em s do clipe (rajada.js <c>instante</c>); nulo se o evento não existe.</summary>
    public double? ShotTime(EffectComposition c, double duration)
    {
        if (AtFraction is { } at) return at * duration;
        return c.Events.FirstOrDefault(e => e.Id == EventId)?.At is { } ev ? ev * duration + DelaySeconds : null;
    }

    public ParticleBirth[] Births(Vec3 dir) => CompositionMath.Births(Seed, Count, Opening, SpeedMin, SpeedMax, SizeMin, SizeMax, dir);
}

/// <summary>Um evento do clipe; <c>At</c> em fração do clipe (o acerto do golpe).</summary>
public sealed record EventDef(string Id, string Kind, double? At);

/// <summary>Onde e quando uma rajada dispara: instante, ponto, normal para fora do alvo e direção de base; ou o erro.</summary>
public sealed record BurstShot(double S, Vec3 P, Vec3 N, Vec3 Dir, string? Error = null);

/// <summary>
/// O herói num instante do clipe, já nos eixos da composição: cada âncora (nulo = não resolve) e a lâmina de cada mão
/// (do cabo, fração 0, à ponta).
/// </summary>
public sealed record PoseSample(double S, IReadOnlyDictionary<string, Vec3?> Anchors, (Vec3 Grip, Vec3 Tip)? Right, (Vec3 Grip, Vec3 Tip)? Left)
{
    /// <summary>A lâmina do lado, de <paramref name="from"/> (fração a partir do cabo) até a ponta (rajada.js <c>lamina</c>).</summary>
    public (Vec3 Base, Vec3 Tip)? Blade(bool right, double from = 0) =>
        (right ? Right : Left) is { } b ? (b.Grip.Lerp(b.Tip, from), b.Tip) : null;
}

public sealed class EffectComposition
{
    public const string Format = "bancada-composicao";
    public const int Version = 1;
    /// <summary>Teto de partículas por rajada (composicao.js <c>MAX.particulas</c>).</summary>
    public const int MaxParticles = 512;

    public string Name { get; private init; } = "";
    public int Revision { get; private init; } = 1;
    public string Clip { get; private init; } = "";
    public string GameName { get; private init; } = "";
    public int? RightWeapon { get; private init; }
    public int? LeftWeapon { get; private init; }
    public TargetDef? Target { get; private init; }
    public IReadOnlyList<AnchorDef> Anchors { get; private init; } = [];
    /// <summary>Só as trilhas ligadas e conhecidas (as outras são da bancada: conservadas lá, não desenhadas aqui).</summary>
    public IReadOnlyList<TrailDef> Trails { get; private init; } = [];
    public IReadOnlyList<BurstDef> Bursts { get; private init; } = [];
    public IReadOnlyList<EventDef> Events { get; private init; } = [];
    /// <summary>O que foi pulado ou lido com ressalva (bloco desconhecido, versão menor mais nova...).</summary>
    public IReadOnlyList<string> Warnings { get; private init; } = [];

    /// <summary>O acerto do golpe, em fração do clipe (o evento de tipo "acerto"); nulo se a composição não tem.</summary>
    public double? Impact => Events.FirstOrDefault(e => e.Kind == "acerto")?.At;

    public AnchorDef? Anchor(string id) => Anchors.FirstOrDefault(a => a.Id == id);

    /// <summary>O corpo do alvo, só se ele existe e está ligado (rajada.js <c>alvoLigado</c>).</summary>
    public TargetBody? LiveTarget => Target is { On: true } t ? t.Body : null;

    // ---- leitura -------------------------------------------------------------------------------------------------------

    /// <summary>Lê o texto JSON de uma composição. Erro de formato, de versão ou de campo usado: <see cref="CompositionException"/>.</summary>
    public static EffectComposition Parse(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException e) { throw new CompositionException("JSON inválido: " + e.Message); }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new CompositionException("a composição tem de ser um objeto");
            if (Text(root, "formato") != Format) throw new CompositionException($"formato tem de ser \"{Format}\"");
            if (!root.TryGetProperty("versao", out var version) || version.ValueKind != JsonValueKind.Number || version.GetDouble() != Version)
                throw new CompositionException($"versão principal não suportada: este leitor lê a versao {Version}");
            var warnings = new List<string>();
            if (root.TryGetProperty("versao_menor", out var minor) && minor.ValueKind == JsonValueKind.Number && minor.GetDouble() > 1)
                warnings.Add($"versao_menor {minor.GetDouble()} é mais nova que a deste leitor (1): o que ele não conhece fica de fora");

            var clip = Text(root, "clipe");
            if (clip.Length == 0) throw new CompositionException("falta o clipe");
            var weapons = root.TryGetProperty("armas", out var w) && w.ValueKind == JsonValueKind.Object ? w : default;

            var events = new List<EventDef>();
            foreach (var e in Items(root, "eventos"))
                events.Add(new EventDef(Text(e, "id"), Text(e, "tipo"), e.TryGetProperty("em", out var em) && em.ValueKind == JsonValueKind.Object ? Value(e, "em", "evento " + Text(e, "id")) : null));

            var anchors = Items(root, "ancoras").Select(ReadAnchor).ToList();
            var trails = new List<TrailDef>();
            var bursts = new List<BurstDef>();
            foreach (var t in Items(root, "trilhas"))
            {
                var id = Text(t, "id");
                if (!(t.TryGetProperty("ligado", out var on) && on.ValueKind == JsonValueKind.True)) continue;
                switch (Text(t, "bloco"))
                {
                    case "rastro": trails.Add(ReadTrail(t, id)); break;
                    case "rajada":
                        if (ReadBurst(t, id, out var problem) is { } burst) bursts.Add(burst);
                        else warnings.Add($"rajada {id}: {problem} (conservada pela bancada, não desenhada)");
                        break;
                    default: warnings.Add($"trilha {id}: bloco \"{Text(t, "bloco")}\" desconhecido, não desenhado"); break;
                }
            }

            return new EffectComposition
            {
                Name = Text(root, "nome"), Clip = clip,
                GameName = Text(root, "nome_no_jogo") is { Length: > 0 } game ? game : clip,
                Revision = root.TryGetProperty("revisao", out var rev) && rev.ValueKind == JsonValueKind.Number ? (int)Math.Round(rev.GetDouble()) : 1,
                RightWeapon = Id(weapons, "direita"), LeftWeapon = Id(weapons, "esquerda"),
                Target = ReadTarget(root), Anchors = anchors, Trails = trails, Bursts = bursts, Events = events, Warnings = warnings,
            };
        }
    }

    private static TargetDef? ReadTarget(JsonElement root)
    {
        if (!root.TryGetProperty("alvo", out var a) || a.ValueKind != JsonValueKind.Object || Text(a, "tipo") != "boneco") return null;
        return new TargetDef(a.TryGetProperty("ligado", out var on) && on.ValueKind == JsonValueKind.True,
            Value(a, "distancia", "alvo"), Value(a, "lateral", "alvo"), Value(a, "altura", "alvo"), Value(a, "raio", "alvo"));
    }

    private static AnchorDef ReadAnchor(JsonElement a)
    {
        var id = Text(a, "id");
        var where = "âncora " + id;
        var offset = a.TryGetProperty("deslocamento", out var d) ? Triple(d, where + ": deslocamento") : (Vec3?)null;
        switch (Text(a, "tipo"))
        {
            case "osso":
                return new AnchorDef(id, AnchorKind.Bone) { Bone = Text(a, "osso"), Offset = offset };
            case "mao":
                return new AnchorDef(id, AnchorKind.Hand) { Right = Text(a, "mao") == "direita", Offset = offset, Problem = Side(Text(a, "mao"), "mão") };
            case "arma":
                var point = Text(a, "ponto");
                return new AnchorDef(id, AnchorKind.Weapon)
                {
                    Right = Text(a, "arma") == "direita", Offset = offset,
                    Fraction = point == "base" ? 0 : point == "ponta" ? 1 : point == "lamina" ? Value(a, "fracao", where) : 0,
                    Problem = Side(Text(a, "arma"), "arma") ?? (point is "base" or "ponta" or "lamina" ? null : $"ponto da arma \"{point}\" desconhecido"),
                };
            case "alvo":
                var at = Text(a, "ponto");
                return new AnchorDef(id, AnchorKind.Target)
                {
                    TargetPoint = at, Offset = offset,
                    Problem = CompositionMath.TargetHeight(at) is null ? $"ponto do alvo \"{at}\" desconhecido" : null,
                };
            case "mundo":
                return new AnchorDef(id, AnchorKind.World) { Position = a.TryGetProperty("posicao", out var p) ? Triple(p, where + ": posicao") : throw new CompositionException(where + ": falta a posicao") };
            default:
                return new AnchorDef(id, AnchorKind.Unknown) { Problem = $"tipo de âncora desconhecido: {Text(a, "tipo")}" };
        }
    }

    private static string? Side(string side, string what) => side is "direita" or "esquerda" ? null : $"{what} \"{side}\" desconhecida";

    private static TrailDef ReadTrail(JsonElement t, string id)
    {
        var where = "rastro " + id;
        var color = Rgb(t, "cor", where);
        return new TrailDef(id, Text(t, "de"), Text(t, "ate"), Value(t, "inicio", where), Value(t, "fim", where), Value(t, "persistencia", where),
            color.X, color.Y, color.Z, Value(t, "opacidade", where), Value(t, "forca", where));
    }

    /// <summary>A rajada, ou nulo com o motivo se tem um valor que este leitor não conhece (composicao.js <c>desconhecidoNaTrilha</c>).</summary>
    private static BurstDef? ReadBurst(JsonElement t, string id, out string? problem)
    {
        var where = "rajada " + id;
        problem = null;
        var when = t.TryGetProperty("quando", out var q) && q.ValueKind == JsonValueKind.Object ? q : throw new CompositionException(where + ": falta o quando");
        var place = t.TryGetProperty("onde", out var o) && o.ValueKind == JsonValueKind.Object ? o : throw new CompositionException(where + ": falta o onde");
        bool hasAt = when.TryGetProperty("em", out _), hasEvent = when.TryGetProperty("evento", out _);
        bool hasAnchor = place.TryGetProperty("ancora", out _), hasContact = place.TryGetProperty("contato", out _);
        if (!hasAt && !hasEvent) problem = "forma do \"quando\" desconhecida";
        else if (!hasAnchor && !hasContact) problem = "forma do \"onde\" desconhecida";
        else if (hasContact && Side(Text(place, "contato"), "lado do contato") is { } side) problem = side;
        var direction = BurstDirection.Vector;
        var vector = Vec3.Zero;
        if (!t.TryGetProperty("direcao", out var dir) || dir.ValueKind != JsonValueKind.Object || !dir.TryGetProperty("valor", out var dv))
            throw new CompositionException(where + ": falta direcao.valor");
        if (dv.ValueKind == JsonValueKind.String)
        {
            switch (dv.GetString())
            {
                case "normal_do_alvo": direction = BurstDirection.TargetNormal; break;
                case "contra_a_lamina": direction = BurstDirection.AgainstBlade; break;
                case "para_cima": direction = BurstDirection.Up; break;
                default: problem ??= $"direção \"{dv.GetString()}\" desconhecida"; break;
            }
        }
        else vector = Triple(dv, where + ": direcao");
        if (problem is not null) return null;

        var count = Value(t, "quantidade", where);
        if (!(count >= 0 && count <= MaxParticles)) throw new CompositionException($"{where}: quantidade fora de 0 a {MaxParticles}");
        var seed = Value(t, "semente", where);
        if (!(seed >= 0 && seed <= uint.MaxValue)) throw new CompositionException(where + ": semente fora de 0 a 2^32 − 1");
        return new BurstDef(id)
        {
            AtFraction = hasAt ? Value(when, "em", where) : null,
            EventId = hasAt ? "" : Text(when, "evento"),
            DelaySeconds = hasAt ? 0 : Value(when, "atraso_s", where),
            ContactRight = hasContact ? Text(place, "contato") == "direita" : null,
            AnchorId = hasContact ? null : Text(place, "ancora"),
            // sem "desde" vale o padrão da bancada (LEIA: "arquivo sem desde usa 0,35"), conferido contra ela por teste
            CutFrom = hasContact && place.TryGetProperty("desde", out _) ? Value(place, "desde", where) : CompositionMath.DefaultCutFrom,
            Count = (int)Math.Round(count), Life = Value(t, "vida", where),
            Direction = direction, DirectionVector = vector, Opening = Value(t, "abertura", where),
            SpeedMin = Value(t, "velocidade_min", where), SpeedMax = Value(t, "velocidade_max", where), Gravity = Value(t, "gravidade", where),
            SizeMin = Value(t, "tamanho_min", where), SizeMax = Value(t, "tamanho_max", where), SizeEnd = Value(t, "tamanho_fim", where),
            ColorStart = Rgb(t, "cor_inicio", where), ColorEnd = Rgb(t, "cor_fim", where),
            OpacityStart = Value(t, "opacidade_inicio", where), OpacityEnd = Value(t, "opacidade_fim", where),
            Seed = (uint)Math.Round(seed),
        };
    }

    private static IEnumerable<JsonElement> Items(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out var list) || list.ValueKind != JsonValueKind.Array) throw new CompositionException($"falta a lista {key}");
        return list.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object);
    }

    private static string Text(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int? Id(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? (int)Math.Round(v.GetDouble()) : null;

    /// <summary>O número de um campo { valor, origem }.</summary>
    private static double Value(JsonElement owner, string key, string where)
    {
        if (owner.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object && v.TryGetProperty("valor", out var n) && n.ValueKind == JsonValueKind.Number)
            return n.GetDouble();
        throw new CompositionException($"{where}: falta o número {key}.valor");
    }

    private static Vec3 Triple(JsonElement list, string where)
    {
        if (list.ValueKind == JsonValueKind.Array && list.GetArrayLength() == 3 && list.EnumerateArray().All(x => x.ValueKind == JsonValueKind.Number))
            return new Vec3(list[0].GetDouble(), list[1].GetDouble(), list[2].GetDouble());
        throw new CompositionException($"{where}: esperava três números");
    }

    /// <summary>Cor "#rrggbb" de um campo { valor }, em 0–1 por canal (rajada.js <c>hexRgb</c>).</summary>
    private static Vec3 Rgb(JsonElement owner, string key, string where)
    {
        var hex = owner.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object ? Text(v, "valor") : "";
        if (hex.Length == 7 && hex[0] == '#' && int.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            return new Vec3(((rgb >> 16) & 255) / 255.0, ((rgb >> 8) & 255) / 255.0, (rgb & 255) / 255.0);
        throw new CompositionException($"{where}: falta a cor {key}.valor (#rrggbb)");
    }

    // ---- as contas que dependem da pose (a pose vem de fora: quem chama amostra o clipe) ----------------------------------

    /// <summary>Os instantes da fita do rastro em t (rastro.js <c>instantes</c>).</summary>
    public static List<double> TrailInstants(TrailDef trail, double t, double duration, double step) =>
        CompositionMath.Instants(t, trail.Start, trail.End, trail.Keep, duration, step);

    /// <summary>A fita do rastro em t, ou nulo se uma das âncoras não resolve (rastro.js <c>fita</c>).</summary>
    public static List<RibbonPoint>? Ribbon(TrailDef trail, double t, double duration, double step, Func<double, PoseSample> poseAt) =>
        CompositionMath.Ribbon(TrailInstants(trail, t, duration, step), t, trail.Keep, s =>
        {
            var pose = poseAt(s);
            return pose.Anchors.GetValueOrDefault(trail.From) is { } from && pose.Anchors.GetValueOrDefault(trail.To) is { } to ? (from, to) : null;
        });

    /// <summary>O instante em que o rastro já apagou todo: fim da janela (preso ao clipe) + persistência.</summary>
    public static double TrailEnd(TrailDef trail, double duration) => Math.Min(duration, trail.End * duration) + trail.Keep;

    /// <summary>Em que instantes do clipe o disparo desta rajada precisa da pose (para quem amostra antes de calcular).</summary>
    public IEnumerable<double> ShotInstants(BurstDef burst, double duration, double step)
    {
        if (burst.ShotTime(this, duration) is not { } s) yield break;
        yield return Math.Clamp(s, 0, duration);
        if (burst.Direction != BurstDirection.AgainstBlade) yield break;
        yield return Math.Clamp(Math.Max(0, s - step), 0, duration);
        yield return Math.Clamp(Math.Min(duration, s + step), 0, duration);
    }

    /// <summary>
    /// Onde e quando a rajada dispara (rajada.js <c>disparo</c>). Contato: o ponto do alvo mais perto da parte que corta da
    /// lâmina no disparo, e a normal para fora ali. Direção: a normal (padrão), para cima, contra a velocidade da ponta da
    /// lâmina, ou o vetor dado. <paramref name="poseAt"/> recebe o instante já preso ao clipe.
    /// </summary>
    public BurstShot Shot(BurstDef burst, double duration, double step, Func<double, PoseSample> poseAt)
    {
        BurstShot Fail(double s, string error) => new(s, Vec3.Zero, Vec3.Zero, Vec3.Zero, error);
        PoseSample At(double s) => poseAt(Math.Clamp(s, 0, duration));
        if (burst.ShotTime(this, duration) is not { } shot) return Fail(double.NaN, $"o evento {burst.EventId} não existe");
        var body = LiveTarget;
        Vec3 p, n;
        bool? side = null;
        if (burst.ContactRight is { } right)
        {
            side = right;
            if (Target is null) return Fail(shot, "contato pede um alvo");
            if (body is not { } k) return Fail(shot, "contato pede o alvo ligado");
            if (At(shot).Blade(right, burst.CutFrom) is not { } blade) return Fail(shot, $"não há arma na mão {(right ? "direita" : "esquerda")}");
            var contact = CompositionMath.Closest(blade.Base, blade.Tip, k);
            (p, n) = (contact.OnTarget, contact.Normal);
        }
        else
        {
            var anchor = Anchor(burst.AnchorId ?? "");
            if (anchor is { Kind: AnchorKind.Target } && Target is not null && body is null) return Fail(shot, $"a âncora {anchor.Id} está no alvo: pede o alvo ligado");
            if (anchor is null) return Fail(shot, "âncora que não existe");
            if (At(shot).Anchors.GetValueOrDefault(anchor.Id) is not { } at) return Fail(shot, anchor.Problem ?? $"a âncora {anchor.Id} não resolve");
            p = at;
            if (body is { } k)
            {
                var surface = CompositionMath.Surface(p, k);
                n = CompositionMath.Distance(p, k) > 1e-6 ? surface.N : new Vec3(surface.N.X, 0, surface.N.Z);
            }
            else n = new Vec3(-1, 0, 0);
            if (anchor.Kind == AnchorKind.Weapon) side = anchor.Right;
        }
        var dir = n;
        switch (burst.Direction)
        {
            case BurstDirection.Vector: dir = burst.DirectionVector.Normalized() ?? n; break;
            case BurstDirection.Up: dir = Vec3.Up; break;
            case BurstDirection.AgainstBlade when side is { } s:
                var before = At(Math.Max(0, shot - step)).Blade(s);
                var after = At(Math.Min(duration, shot + step)).Blade(s);
                if (before is { } a && after is { } b) dir = (a.Tip - b.Tip).Normalized() ?? n;
                break;
        }
        return new BurstShot(shot, p, n, dir);
    }
}

// ==== daqui para baixo: a ponte com o Godot (nós, ossos, eixos) ============================================================

/// <summary>
/// Passagem entre o mundo do Godot e os eixos da composição (+X frente do herói, +Y alto, +Z direita; origem nos pés;
/// metros do jogo). Os eixos são os do nó do modelo do herói no mundo, sem a escala: composição = base⁻¹ · (mundo −
/// origem). Nenhum eixo é escrito à mão: se o jogo virar ou mudar a escala do herói, a conta acompanha.
/// </summary>
public readonly struct CompositionSpace
{
    private readonly Vec3 _x, _y, _z, _origin;

    public CompositionSpace(Node3D model)
    {
        var t = model.GlobalTransform;
        var b = t.Basis.Orthonormalized();
        (_x, _y, _z, _origin) = (Wide(b.X), Wide(b.Y), Wide(b.Z), Wide(t.Origin));
    }

    public static Vec3 Wide(Vector3 v) => new(v.X, v.Y, v.Z);
    private static Vector3 Narrow(Vec3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    public Vec3 FromWorld(Vector3 world) => DirectionFromWorld(Wide(world) - _origin);
    public Vec3 DirectionFromWorld(Vector3 world) => DirectionFromWorld(Wide(world));
    public Vector3 ToWorld(Vec3 c) => Narrow(_origin + _x * c.X + _y * c.Y + _z * c.Z);
    public Vector3 DirectionToWorld(Vec3 c) => Narrow(_x * c.X + _y * c.Y + _z * c.Z);

    private Vec3 DirectionFromWorld(Vec3 d) => new(d.Dot(_x), d.Dot(_y), d.Dot(_z));
}

/// <summary>
/// O herói montado no Godot, visto pela composição: esqueleto, a arma de cada mão e a lâmina dela
/// (<see cref="WeaponTrail.BladeAxis"/>). Resolve cada âncora na pose em que o esqueleto está agora.
/// Arma da direita = o nó <c>Weapon_*</c> do modelo; da esquerda = o filho de <c>Gear_LeftHand</c> (HeroGearView).
/// Monte depois de pôr as armas (HeroGearView.Show): a lâmina é medida uma vez, aqui.
/// </summary>
public sealed class CompositionRig
{
    private sealed record Hand(Node3D Weapon, Vector3 Grip, Vector3 Tip, int Bone, Transform3D Mount);

    private readonly Hand? _right, _left;
    private readonly Dictionary<string, int> _bones = new();

    public Node3D Model { get; }
    public Skeleton3D? Skeleton { get; }

    /// <summary>
    /// Falso (padrão): a arma vale o que o nó dela diz (GlobalTransform), como o rastro do jogo. Verdadeiro: pose do osso
    /// da mão × o encaixe medido uma vez, para quando o nó preso ao osso ainda não acompanhou a pose (logo depois de um
    /// salto no clipe).
    /// </summary>
    public bool FromBones { get; set; }

    public CompositionRig(Node3D model)
    {
        Model = model;
        var right = model.FindChild("Weapon_*", true, false) as Node3D;
        Skeleton3D? skeleton = null;
        for (Node? n = right; n is not null && skeleton is null; n = n.GetParent()) skeleton = n as Skeleton3D;
        Skeleton = skeleton ?? model.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().FirstOrDefault();
        var left = Skeleton?.GetNodeOrNull("Gear_LeftHand")?.GetChildren().OfType<Node3D>().FirstOrDefault();
        _right = HandOf(right);
        _left = HandOf(left);
    }

    /// <summary>Há arma (visível, com malha) nessa mão?</summary>
    public bool HasWeapon(bool right) => (right ? _right : _left) is not null;

    /// <summary>A lâmina no espaço da arma (base e ponta), como o <see cref="WeaponTrail.BladeAxis"/> devolve; nulo sem arma.</summary>
    public (Vector3 Grip, Vector3 Tip)? BladeAxis(bool right) => (right ? _right : _left) is { } h ? (h.Grip, h.Tip) : null;

    /// <summary>O osso em que a arma está presa tem leitura direta (para o caminho de reserva)?</summary>
    public bool CanUseBones(bool right) => (right ? _right : _left) is { Bone: >= 0 } && Skeleton is not null;

    private Hand? HandOf(Node3D? weapon)
    {
        if (weapon is null || !weapon.Visible) return null;
        var hasMesh = weapon is MeshInstance3D { Mesh: not null } || weapon.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Any(m => m.Mesh is not null);
        if (!hasMesh) return null;
        var (grip, tip) = WeaponTrail.BladeAxis(weapon);
        // o encaixe: da arma até o nó preso ao osso, só pelas matrizes locais (não depende da pose)
        var mount = Transform3D.Identity;
        Node? at = weapon;
        for (; at is Node3D n and not BoneAttachment3D; at = n.GetParent()) mount = n.Transform * mount;
        var bone = at is BoneAttachment3D attachment && Skeleton is not null
            ? attachment.BoneIdx >= 0 ? attachment.BoneIdx : Skeleton.FindBone(attachment.BoneName)
            : -1;
        return new Hand(weapon, grip, tip, bone, mount);
    }

    /// <summary>A arma no mundo, pelo caminho em uso (nó ou osso × encaixe); nulo sem arma.</summary>
    public Transform3D? WeaponWorld(bool right) => WeaponWorld(right, FromBones);

    public Transform3D? WeaponWorld(bool right, bool fromBones)
    {
        if ((right ? _right : _left) is not { } h) return null;
        if (!fromBones) return h.Weapon.GlobalTransform;
        return Skeleton is not null && h.Bone >= 0 ? Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(h.Bone) * h.Mount : null;
    }

    /// <summary>A lâmina da mão no mundo (cabo e ponta), pelo caminho pedido; nulo sem arma.</summary>
    public (Vector3 Grip, Vector3 Tip)? BladeWorld(bool right, bool fromBones) =>
        WeaponWorld(right, fromBones) is { } w && (right ? _right : _left) is { } h ? (w * h.Grip, w * h.Tip) : null;

    /// <summary>O osso com este nome (o do .glb sem o prefixo: "RightHand" acha "mixamorig_RightHand"); -1 se não existe.</summary>
    public int BoneIndex(string name)
    {
        if (Skeleton is null || name.Length == 0) return -1;
        if (_bones.TryGetValue(name, out var known)) return known;
        var index = Skeleton.FindBone(name);
        for (var i = 0; i < Skeleton.GetBoneCount() && index < 0; i++)
        {
            var bone = Skeleton.GetBoneName(i);
            if (bone.EndsWith(":" + name, StringComparison.Ordinal) || bone.EndsWith("_" + name, StringComparison.Ordinal)) index = i;
        }
        return _bones[name] = index;
    }

    /// <summary>
    /// Onde está a âncora agora, nos eixos da composição e em metros do jogo (ancoras.js <c>posicao</c>); nulo = não
    /// resolve. Arma: arma no mundo × (base + (ponta − base) · fração). O deslocamento gira com o osso ou com a arma.
    /// </summary>
    public Vec3? Resolve(AnchorDef anchor, TargetDef? target, CompositionSpace space)
    {
        if (anchor.Problem is not null) return null;
        switch (anchor.Kind)
        {
            case AnchorKind.World:
                return anchor.Position;
            case AnchorKind.Target:
                if (target is null || CompositionMath.TargetHeight(anchor.TargetPoint) is not { } height) return null;
                return CompositionMath.TargetPoint(target.Body, height) + (anchor.Offset ?? Vec3.Zero); // o alvo não gira
            case AnchorKind.Bone:
            case AnchorKind.Hand:
                var bone = BoneIndex(anchor.Kind == AnchorKind.Hand ? (anchor.Right ? "RightHand" : "LeftHand") : anchor.Bone);
                if (bone < 0 || Skeleton is null) return null;
                return Place(Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(bone), Vector3.Zero, anchor.Offset, space);
            case AnchorKind.Weapon:
                if (WeaponWorld(anchor.Right) is not { } weapon || BladeAxis(anchor.Right) is not { } blade) return null;
                return Place(weapon, blade.Grip.Lerp(blade.Tip, (float)anchor.Fraction), anchor.Offset, space);
            default:
                return null;
        }
    }

    private static Vec3 Place(Transform3D frame, Vector3 local, Vec3? offset, CompositionSpace space)
    {
        var at = space.FromWorld(frame * local);
        if (offset is not { } o) return at;
        // só o giro (colunas normalizadas), como o giroDe do ancoras.js
        var b = frame.Basis;
        var turned = b.X.Normalized() * (float)o.X + b.Y.Normalized() * (float)o.Y + b.Z.Normalized() * (float)o.Z;
        return at + space.DirectionFromWorld(turned);
    }

    /// <summary>A pose de agora vista pela composição: todas as âncoras e a lâmina de cada mão.</summary>
    public PoseSample Snapshot(EffectComposition composition, double s)
    {
        var space = new CompositionSpace(Model);
        var anchors = new Dictionary<string, Vec3?>();
        foreach (var a in composition.Anchors) anchors[a.Id] = Resolve(a, composition.Target, space);
        (Vec3, Vec3)? Blade(bool right) => BladeWorld(right, FromBones) is { } b ? (space.FromWorld(b.Grip), space.FromWorld(b.Tip)) : null;
        return new PoseSample(s, anchors, Blade(true), Blade(false));
    }
}
