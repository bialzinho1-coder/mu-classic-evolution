using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using MUClassicEvolution.Client.Effects.Composicao;

// Teste permanente (VFX, 2026-12-10, Entrega 4 da Bancada de Animação): a conta em C# de
// Client/Scripts/Effects/Composicao/CompositionMath.cs dá o mesmo número que o JavaScript da bancada?
// Os números da bancada estão em esperado.json, gerado por gerar_esperado.mjs. Aqui não há conta nenhuma copiada: só se
// chama o CompositionMath com as entradas do arquivo e se compara com as saídas do arquivo.
//
// COMO RODAR, a partir da raiz do repositório. A saída da compilação vai para a pasta temporária do sistema: não fica
// bin/ nem obj/ dentro do repositório.
//     Git Bash:     dotnet run --project Tools/Efeitos/TesteComposicao --artifacts-path "$TEMP/teste-composicao"
//     PowerShell:   dotnet run --project Tools/Efeitos/TesteComposicao --artifacts-path "$env:TEMP/teste-composicao"
// Uma linha por conferência; código de saída 0 (tudo igual à bancada) ou 1 (alguma falha).
//
// MUDOU A CONTA NA BANCADA (rajada.js, rastro.js, alvo.js)? Regrave os números e rode o teste de novo:
//     node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs
// (com a palavra "conferir" no fim, só diz se o esperado.json está em dia, sem regravar.)
//
// CONFERIR OUTRA CÓPIA das contas (por exemplo, uma cópia alterada de propósito, para ver o teste falhar): acrescente
//     -p:FonteDasContas=<caminho completo de um CompositionMath.cs>
//
// Três rigores:
//  - "iguais": o mesmo double (sorteio, grade de instantes, vida da fita, velocidade e tamanho: só soma, produto e divisão);
//  - até 1e-12: onde entram seno, cosseno e hipotenusa, que o JavaScript e o .NET arredondam no último bit cada um do seu jeito;
//  - até 1e-6 (fração e pontos do contato): a busca ternária compara distâncias quase iguais perto do mínimo, e ali o último
//    bit decide para que lado ela anda. A distância achada confere até 1e-9.
// Trocar a ordem dos sorteios, o sinal ou o ½ da gravidade muda os números em milímetros ou mais: falha em qualquer rigor.

const double Conta = 1e-12, Busca = 1e-6, Distancia = 1e-9;

JsonDocument doc;
try
{
    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("esperado.json")
        ?? throw new InvalidDataException("o esperado.json não foi embutido no programa");
    using var reader = new StreamReader(stream);
    doc = JsonDocument.Parse(reader.ReadToEnd());
    var formato = doc.RootElement.TryGetProperty("formato", out var f) ? f.GetString() : null;
    var versao = doc.RootElement.TryGetProperty("versao", out var v) && v.TryGetInt32(out var n) ? n : 0;
    if (formato != "teste-composicao-esperado" || versao != 1)
        throw new InvalidDataException($"esperado.json com formato \"{formato}\" versão {versao}: este teste lê \"teste-composicao-esperado\" versão 1");
}
catch (Exception e) when (e is InvalidDataException or JsonException)
{
    Console.WriteLine("FALHA  esperado.json: " + e.Message);
    return 1;
}

var root = doc.RootElement;
var step = root.GetProperty("passo").GetDouble();
var checks = 0;
var failed = 0;
void Close(Check c)
{
    checks++;
    if (!c.Close()) failed++;
}

// ---- sorteio (rajada.js sorteio) -------------------------------------------------------------------------------------------
{
    var c = new Check("sorteio com semente (mulberry32), 8 primeiros valores de cada semente");
    foreach (var caso in root.GetProperty("sorteio").EnumerateArray())
    {
        var seed = caso.GetProperty("semente").GetUInt32();
        var got = Mulberry32.First(seed, 8);
        var i = 0;
        foreach (var want in caso.GetProperty("valores").EnumerateArray()) c.Number(want.GetDouble(), got[i], $"semente {seed}, valor {i++}");
    }
    Close(c);
}

// ---- nascimentos (rajada.js nascimentos) -----------------------------------------------------------------------------------
ParticleBirth[] BirthsOf(JsonElement e) => CompositionMath.Births(e.GetProperty("semente").GetUInt32(), e.GetProperty("quantidade").GetInt32(),
    D(e, "abertura"), D(e, "velocidade_min"), D(e, "velocidade_max"), D(e, "tamanho_min"), D(e, "tamanho_max"), V(e.GetProperty("dir")));
{
    var count = new Check("nascimentos: quantas partículas");
    var draws = new Check("nascimentos: velocidade e tamanho (a ordem dos 4 sorteios)");
    var dirs = new Check("nascimentos: direção dentro do cone", Conta);
    foreach (var caso in root.GetProperty("nascimentos").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var name = e.GetProperty("nome").GetString();
        var got = BirthsOf(e);
        var want = caso.GetProperty("saida");
        if (!count.Count(want.GetArrayLength(), got.Length, $"\"{name}\"")) continue;
        for (var i = 0; i < got.Length; i++)
        {
            draws.Number(D(want[i], "v"), got[i].Speed, $"\"{name}\", partícula {i}, velocidade");
            draws.Number(D(want[i], "tam"), got[i].Size, $"\"{name}\", partícula {i}, tamanho");
            dirs.Point(want[i].GetProperty("d"), got[i].Dir, $"\"{name}\", partícula {i}, direção");
        }
    }
    Close(count);
    Close(draws);
    Close(dirs);
}

// ---- partículas num instante (rajada.js particulas) ------------------------------------------------------------------------
{
    var alive = new Check("partículas: quantas vivas (antes do disparo, na vida, no fim exato, depois)");
    var where = new Check("partículas: posição no instante (velocidade e gravidade)", Conta);
    var size = new Check("partículas: tamanho no instante", Conta);
    var births = root.GetProperty("nascimentos");
    foreach (var caso in root.GetProperty("particulas").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var name = e.GetProperty("nome").GetString();
        var born = BirthsOf(births[e.GetProperty("nascimentos").GetInt32()].GetProperty("entrada"));
        var got = CompositionMath.Particles(V(e.GetProperty("ponto")), D(e, "disparo_s"), D(e, "t"), D(e, "vida"), D(e, "gravidade"), D(e, "tamanho_fim"), born);
        var want = caso.GetProperty("saida");
        if (!alive.Count(want.GetArrayLength(), got.Length, $"\"{name}\"")) continue;
        for (var i = 0; i < got.Length; i++)
        {
            where.Point(want[i].GetProperty("p"), got[i].P, $"\"{name}\", partícula {i}");
            size.Number(D(want[i], "tam"), got[i].Size, $"\"{name}\", partícula {i}");
        }
    }
    Close(alive);
    Close(where);
    Close(size);
}

// ---- grade de instantes e fita (rastro.js instantes e fita) ----------------------------------------------------------------
{
    var grid = new Check("rastro: grade de instantes (quantos e quais)");
    foreach (var caso in root.GetProperty("instantes").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var name = e.GetProperty("nome").GetString();
        var got = CompositionMath.Instants(D(e, "t"), D(e, "inicio"), D(e, "fim"), D(e, "persistencia"), D(e, "duracao"), step);
        var want = caso.GetProperty("saida");
        if (!grid.Count(want.GetArrayLength(), got.Count, $"\"{name}\"")) continue;
        for (var i = 0; i < got.Count; i++) grid.Number(want[i].GetDouble(), got[i], $"\"{name}\", instante {i}");
    }
    Close(grid);

    var ribbon = new Check("rastro: vida e opacidade (vida²) de cada amostra da fita");
    foreach (var caso in root.GetProperty("fita").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var name = e.GetProperty("nome").GetString();
        var resolves = e.GetProperty("ate").GetString() == "b";
        var instants = CompositionMath.Instants(D(e, "t"), D(e, "inicio"), D(e, "fim"), D(e, "persistencia"), D(e, "duracao"), step);
        var got = CompositionMath.Ribbon(instants, D(e, "t"), D(e, "persistencia"), _ => resolves ? (new Vec3(0.5, 1, 0), new Vec3(1.5, 1.2, 0.3)) : null);
        var want = caso.GetProperty("saida");
        if (want.ValueKind == JsonValueKind.Null || got is null)
        {
            ribbon.Count(want.ValueKind == JsonValueKind.Null ? -1 : want.GetArrayLength(), got?.Count ?? -1, $"\"{name}\" (−1 = a fita não resolve)");
            continue;
        }
        if (!ribbon.Count(want.GetArrayLength(), got.Count, $"\"{name}\"")) continue;
        for (var i = 0; i < got.Count; i++)
        {
            ribbon.Number(D(want[i], "s"), got[i].S, $"\"{name}\", amostra {i}, s");
            ribbon.Number(D(want[i], "vida"), got[i].Life, $"\"{name}\", amostra {i}, vida");
            ribbon.Number(D(want[i], "alfa"), got[i].Alpha, $"\"{name}\", amostra {i}, opacidade");
        }
    }
    Close(ribbon);
}

// ---- alvo (alvo.js) --------------------------------------------------------------------------------------------------------
{
    var alvo = root.GetProperty("alvo");
    TargetBody Body(JsonElement caso)
    {
        var k = alvo.GetProperty("corpos")[caso.GetProperty("corpo").GetInt32()];
        return new TargetBody(D(k, "distancia"), D(k, "lateral"), D(k, "raio"), D(k, "altura"));
    }

    var points = new Check("alvo: alturas e pontos (base, centro, peito, cabeça)");
    foreach (var h in root.GetProperty("alturas").EnumerateObject())
        points.Number(h.Value.GetDouble(), CompositionMath.TargetHeight(h.Name) ?? double.NaN, $"altura de \"{h.Name}\"");
    foreach (var caso in alvo.GetProperty("pontos").EnumerateArray())
    {
        var name = caso.GetProperty("ponto").GetString()!;
        points.Point(caso.GetProperty("p"), CompositionMath.TargetPoint(Body(caso), CompositionMath.TargetHeight(name) ?? double.NaN), $"ponto \"{name}\"");
    }
    Close(points);

    var distance = new Check("alvo: distância com sinal ao cilindro", Conta);
    var surface = new Check("alvo: ponto da superfície e normal para fora", Conta);
    foreach (var caso in alvo.GetProperty("superficie").EnumerateArray())
    {
        var name = caso.GetProperty("nome").GetString();
        var q = V(caso.GetProperty("q"));
        distance.Number(D(caso, "d"), CompositionMath.Distance(q, Body(caso)), $"\"{name}\"");
        var (p, n) = CompositionMath.Surface(q, Body(caso));
        surface.Point(caso.GetProperty("p"), p, $"\"{name}\", ponto");
        surface.Point(caso.GetProperty("n"), n, $"\"{name}\", normal");
    }
    Close(distance);
    Close(surface);

    var search = new Check("contato da lâmina com o alvo: fração da lâmina, pontos e normal (busca ternária)", Busca);
    var gap = new Check("contato da lâmina com o alvo: distância com sinal", Distancia);
    foreach (var caso in alvo.GetProperty("contato").EnumerateArray())
    {
        var name = caso.GetProperty("nome").GetString();
        var m = CompositionMath.Closest(V(caso.GetProperty("a")), V(caso.GetProperty("b")), Body(caso));
        search.Number(D(caso, "f"), m.F, $"\"{name}\", fração");
        search.Point(caso.GetProperty("q"), m.OnBlade, $"\"{name}\", ponto na lâmina");
        search.Point(caso.GetProperty("p"), m.OnTarget, $"\"{name}\", ponto no alvo");
        search.Point(caso.GetProperty("n"), m.Normal, $"\"{name}\", normal");
        gap.Number(D(caso, "d"), m.D, $"\"{name}\"");
    }
    Close(search);
    Close(gap);
}

// ---- s do quadro (esperado.js instanteDoQuadro) e a parte que corta (rajada.js CORTE) --------------------------------------
{
    var frames = new Check("s do quadro k (k/fps, preso à duração)");
    foreach (var caso in root.GetProperty("quadros").EnumerateArray())
        frames.Number(D(caso, "s"), CompositionMath.FrameTime(caso.GetProperty("k").GetInt32(), D(caso, "fps"), D(caso, "duracao")), $"quadro {caso.GetProperty("k").GetInt32()}");
    Close(frames);

    var cut = new Check("parte que corta da lâmina quando o \"onde\" não diz (0,35: CORTE do rajada.js)");
    cut.Number(D(root, "corte"), CompositionMath.DefaultCutFrom, "CompositionMath.DefaultCutFrom");
    Close(cut);
}

Console.WriteLine(failed == 0
    ? $"{checks} conferências, todas iguais à bancada"
    : $"{checks} conferências, {failed} com FALHA: o C# e o JavaScript da bancada não dão o mesmo número");
return failed == 0 ? 0 : 1;

static double D(JsonElement e, string key) => e.GetProperty(key).GetDouble();
static Vec3 V(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble());

/// <summary>Uma conferência: junta as comparações, guarda a maior diferença e a primeira que falhou, e escreve uma linha.</summary>
internal sealed class Check(string name, double tolerance = 0)
{
    private int _total, _bad;
    private double _largest;
    private string? _first;

    /// <summary>Um número. Sem tolerância: o mesmo double (0 e −0 contam como iguais; NaN nunca passa).</summary>
    public void Number(double want, double got, string where)
    {
        _total++;
        var diff = Math.Abs(want - got);
        if (diff > _largest) _largest = diff;
        if (tolerance == 0 ? want == got : diff <= tolerance) return;
        _bad++;
        _first ??= $"{where}: esperado {Text(want)}, veio {Text(got)}";
    }

    public void Point(JsonElement want, Vec3 got, string where)
    {
        Number(want[0].GetDouble(), got.X, where + " x");
        Number(want[1].GetDouble(), got.Y, where + " y");
        Number(want[2].GetDouble(), got.Z, where + " z");
    }

    /// <summary>Uma contagem; falso = não bate (e não adianta comparar os itens).</summary>
    public bool Count(int want, int got, string where)
    {
        _total++;
        if (want == got) return true;
        _bad++;
        _first ??= $"{where}: esperado {want}, veio {got}";
        return false;
    }

    public bool Close()
    {
        var rule = tolerance == 0 ? "iguais" : $"maior diferença {Text(_largest)} (tolerância {Text(tolerance)})";
        Console.WriteLine(_bad == 0
            ? $"ok     {name}: {(_total == 1 ? "1 número" : $"{_total} números")}, {rule}"
            : $"FALHA  {name}: {_bad} de {_total} não batem{(tolerance == 0 ? "" : $" (tolerância {Text(tolerance)})")}; o primeiro: {_first}");
        return _bad == 0;
    }

    private static string Text(double x) => x.ToString("R", CultureInfo.InvariantCulture);
}
