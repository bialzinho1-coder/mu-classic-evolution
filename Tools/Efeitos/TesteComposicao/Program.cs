using System;
using System.Collections.Generic;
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
// MUDOU A CONTA NA BANCADA (rajada.js, rastro.js, alvo.js, tempo.js, curvas.js, clarao.js, peca.js)? Regrave os números e rode o teste de novo:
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
//
// VELOCIDADE DO GOLPE (F2-E0). Os grupos de sempre do esperado.json são todos a 1× e não trazem o campo. Os casos com o
// golpe mais rápido ou mais lento estão no grupo "com_velocidade" (particulas, instantes, fita), que diz as unidades
// dentro dele: t, disparo_s, duracao e os instantes em s do clipe; vida e persistencia em s de tempo real;
// velocidade_do_golpe = v (1 s real = v s do clipe). Para esses, as mesmas funções do CompositionMath são chamadas com v
// no parâmetro strikeSpeed, e conferem-se também as conversões que o arquivo traz prontas (idade em tempo real, fim da
// vida no clipe, persistência no clipe). Sem o grupo no arquivo o teste falha logo, dizendo o que falta.
// A última conferência desse bloco não vem do arquivo: a velocidade que não serve (0, negativa, NaN, infinita) tem de ser
// recusada, como o conferirVelocidade do tempo.js recusa.
//
// CURVA E CLARÃO (F2-E2). Dois grupos no fim do esperado.json, cada um uma lista de { entrada, saida }:
//  - "curvas": { nome, chaves, u } → { v }. chaves = [[t, v, forma?], …], t em s de tempo real, forma "linear" (padrão) ou
//    "sai_cubica" valendo para o trecho que começa na chave. Confere CompositionMath.Curve.
//  - "clarao": { nome, acerto, duracao, atraso_s ou em, chaves, velocidade_do_golpe, t } → { disparo_s, idade_s, aceso,
//    energia, fim_s }. t, disparo_s e fim_s em s do clipe; chaves e idade_s em s de tempo real. Confere ShotTime, Age,
//    FlashLit, FlashEnergy e FlashEnd, encadeados como o adaptador os chama (o disparo que entra nas outras é o do C#;
//    o jogo ainda não chama nenhuma destas contas).
// Rigor "iguais" nos dois: a conta é só soma, produto e divisão, na mesma ordem dos dois lados (a sai_cubica é o produto
// (1−x)·(1−x)·(1−x), sem potência). Sem um dos grupos no arquivo o teste falha logo, dizendo o que falta.
// Duas conferências desse bloco não vêm do arquivo: a curva sem chave é recusada (o curvas.js também recusa) e as contas
// do clarão recusam a velocidade que não serve.
// O grupo "cor_viva" do arquivo NÃO é lido aqui: a referência dele é o WeaponTrail.Vivid do jogo, que só existe dentro do
// Godot (Tools/Efeitos/AjudanteComposicao.cs o confere, até 1e-6).
//
// PEÇA (F2-E3). Cinco grupos, cada um uma lista de { entrada, saida } (as formas são as do contrato da F2-E3):
//  - "peca_tempo": { nome, acerto, duracao_clipe, atraso_s ou em, relogio, duracao_peca, velocidade_do_golpe, t } →
//    { disparo_s, u, viva, fim_s }. relogio "real_s" (u em s de tempo real) ou "fracao_clipe" (u em fração do clipe desde
//    o disparo); t, disparo_s e fim_s em s do clipe. Confere ShotTime, PieceTime, PieceAlive e PieceEnd. Rigor "iguais".
//  - "curvas_repetir": { nome, chaves, u } → { v }: a curva com laço (Curve com repeat). Rigor "iguais".
//  - "gradiente": { nome, chaves: [[t, "#rrggbb", forma?]], repetir, u } → { rgb }: HexColor e Gradient. Rigor "iguais".
//  - "peca_transformacao": { nome, ancora, raio, altura, angulo, base: [rx, ry, rz], eixo_do_giro, giro, escala,
//    arma?: { k, eixo_da_lamina, sentido, pivo: [3] } } (m e graus) → { origem, colunas }: PieceTransform, com o Pc do
//    BladeCanon quando há arma. Até 1e-12: entram seno e cosseno, e o produto das matrizes não tem ordem única.
//  - "arma_quadro": { nome, base, ponta, pivo } → { eixo_da_lamina, sentido, pc (as três LINHAS), pivo: [3] }:
//    BladeFrame. Rigor "iguais".
// Sem um dos grupos, ou sem a variedade que faz a conferência valer (os dois relógios, velocidade fora de 1×, u depois
// da última chave, gradiente com laço, transformação com e sem arma, os três eixos nos dois sentidos), o teste falha
// logo, dizendo o que falta. A última conferência não vem do arquivo: o que as contas da peça recusam (laço sem
// período, velocidade que não serve), os nomes que não conhecem (relógio, eixo, cor) e UM LAÇO FEITO À MÃO, com números
// exatos em binário: chaves [[0,25, 10], [0,75, 30]] e u = 1,125 dão u' = 0,625 e v = 25. É o caso que separa
// floor((u − t₀) ÷ P) de floor(u ÷ P) (a primeira chave fora do zero e u quase no fim de uma volta). O grupo
// "curvas_repetir" também tem de trazer pelo menos um caso assim: sem ele o teste falha logo, dizendo o que falta.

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
    // os casos com a velocidade do golpe: sem eles o teste passaria sem conferir a velocidade
    const string regrave = "regrave com `node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs` (a bancada de hoje grava esse grupo)";
    if (!doc.RootElement.TryGetProperty("com_velocidade", out var fast) || fast.ValueKind != JsonValueKind.Object)
        throw new InvalidDataException("falta a chave \"com_velocidade\" (os casos com a velocidade do golpe diferente de 1×): " + regrave);
    foreach (var grupo in new[] { "particulas", "instantes", "fita" })
    {
        if (!fast.TryGetProperty(grupo, out var casos) || casos.ValueKind != JsonValueKind.Array || casos.GetArrayLength() == 0)
            throw new InvalidDataException($"falta a lista \"com_velocidade.{grupo}\", ou ela está vazia: " + regrave);
        var outras = 0;
        foreach (var caso in casos.EnumerateArray())
        {
            if (caso.ValueKind != JsonValueKind.Object || !caso.TryGetProperty("entrada", out var e) || e.ValueKind != JsonValueKind.Object
                || !e.TryGetProperty("velocidade_do_golpe", out var vel) || vel.ValueKind != JsonValueKind.Number)
                throw new InvalidDataException($"\"com_velocidade.{grupo}\" tem um caso sem o número entrada.velocidade_do_golpe: " + regrave);
            if (vel.GetDouble() != 1) outras++;
        }
        if (outras == 0)
            throw new InvalidDataException($"\"com_velocidade.{grupo}\" só tem casos a 1×: não confere a velocidade do golpe; " + regrave);
    }
    // a curva e o clarão (F2-E2): sem os grupos, ou sem um trecho sai_cubica e sem velocidade fora de 1×, o teste passaria sem conferir
    foreach (var grupo in new[] { "curvas", "clarao" })
    {
        if (!doc.RootElement.TryGetProperty(grupo, out var casos) || casos.ValueKind != JsonValueKind.Array || casos.GetArrayLength() == 0)
            throw new InvalidDataException($"falta a lista \"{grupo}\" (a curva de chaves e o clarão), ou ela está vazia: " + regrave);
        int cubicas = 0, outras = 0;
        foreach (var caso in casos.EnumerateArray())
        {
            if (caso.ValueKind != JsonValueKind.Object || !caso.TryGetProperty("entrada", out var e) || e.ValueKind != JsonValueKind.Object
                || !caso.TryGetProperty("saida", out var s) || s.ValueKind != JsonValueKind.Object || !e.TryGetProperty("chaves", out var chaves))
                throw new InvalidDataException($"\"{grupo}\" tem um caso sem entrada, sem saida ou sem entrada.chaves: " + regrave);
            foreach (var k in Keys(chaves, grupo))
                if (k.Shape == CurveShape.EaseOutCubic) cubicas++;
            if (grupo != "clarao") continue;
            if (!e.TryGetProperty("velocidade_do_golpe", out var vel) || vel.ValueKind != JsonValueKind.Number)
                throw new InvalidDataException("\"clarao\" tem um caso sem o número entrada.velocidade_do_golpe: " + regrave);
            if (vel.GetDouble() != 1) outras++;
        }
        if (cubicas == 0)
            throw new InvalidDataException($"\"{grupo}\" não tem nenhum trecho \"sai_cubica\": não confere essa forma; " + regrave);
        if (grupo == "clarao" && outras == 0)
            throw new InvalidDataException("\"clarao\" só tem casos a 1×: não confere a velocidade do golpe; " + regrave);
    }
    // a peça (F2-E3): os cinco grupos, com a variedade que faz cada conferência valer
    {
        JsonElement Grupo(string nome, params string[] daEntrada)
        {
            if (!doc.RootElement.TryGetProperty(nome, out var casos) || casos.ValueKind != JsonValueKind.Array || casos.GetArrayLength() == 0)
                throw new InvalidDataException($"falta a lista \"{nome}\" (as contas da peça, F2-E3), ou ela está vazia: " + regrave);
            foreach (var caso in casos.EnumerateArray())
            {
                if (caso.ValueKind != JsonValueKind.Object || !caso.TryGetProperty("entrada", out var e) || e.ValueKind != JsonValueKind.Object
                    || !caso.TryGetProperty("saida", out var s) || s.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException($"\"{nome}\" tem um caso sem entrada ou sem saida: " + regrave);
                foreach (var campo in daEntrada)
                    if (!e.TryGetProperty(campo, out _)) throw new InvalidDataException($"\"{nome}\" tem um caso sem entrada.{campo}: " + regrave);
            }
            return casos;
        }
        void Exige(bool tem, string grupo, string falta)
        {
            if (!tem) throw new InvalidDataException($"\"{grupo}\" não tem {falta}: a conferência passaria sem conferir isso; " + regrave);
        }
        bool Algum(JsonElement casos, Func<JsonElement, bool> serve)
        {
            foreach (var caso in casos.EnumerateArray()) if (serve(caso.GetProperty("entrada"))) return true;
            return false;
        }

        var tempos = Grupo("peca_tempo", "duracao_clipe", "relogio", "duracao_peca", "velocidade_do_golpe", "t");
        foreach (var relogio in new[] { "real_s", "fracao_clipe" })
        {
            Exige(Algum(tempos, e => Text0(e, "relogio") == relogio), "peca_tempo", $"caso com o relógio \"{relogio}\"");
            Exige(Algum(tempos, e => Text0(e, "relogio") == relogio && D(e, "velocidade_do_golpe") != 1), "peca_tempo", $"caso com o relógio \"{relogio}\" e a velocidade do golpe fora de 1×");
        }
        foreach (var caso in tempos.EnumerateArray())
            if (CompositionMath.ClockOf(Text0(caso.GetProperty("entrada"), "relogio")) is null)
                throw new InvalidDataException($"\"peca_tempo\" tem um caso com o relógio \"{Text0(caso.GetProperty("entrada"), "relogio")}\": este teste confere \"real_s\" e \"fracao_clipe\"");

        var lacos = Grupo("curvas_repetir", "chaves", "u");
        Exige(Algum(lacos, e => Keys(e.GetProperty("chaves"), "curvas_repetir") is var k && D(e, "u") > k[^1].T), "curvas_repetir", "caso com u depois da última chave (é aí que o laço age)");
        Exige(Algum(lacos, e => Keys(e.GetProperty("chaves"), "curvas_repetir") is var k && D(e, "u") < k[0].T), "curvas_repetir", "caso com u antes da primeira chave");
        // o caso que separa "voltas contadas desde a primeira chave" de "voltas contadas desde o zero": com t0 = a primeira chave,
        // tn = a última e P = tn − t0, pede t0 ≠ 0, u > tn e floor((u − t0) ÷ P) ≠ floor(u ÷ P) (u quase no fim de uma volta)
        Exige(Algum(lacos, e =>
        {
            var k = Keys(e.GetProperty("chaves"), "curvas_repetir");
            var (t0, tn, u) = (k[0].T, k[^1].T, D(e, "u"));
            return t0 != 0 && tn - t0 > 0 && u > tn && Math.Floor((u - t0) / (tn - t0)) != Math.Floor(u / (tn - t0));
        }), "curvas_repetir", "caso com a primeira chave fora do zero e u quase no fim de uma volta, em que floor((u − t0) ÷ P) é diferente de floor(u ÷ P) "
            + "(exemplo: chaves [[0.25, 10], [0.75, 30]] e u = 1.125, que dá v = 25)");

        var cores = Grupo("gradiente", "chaves", "repetir", "u");
        foreach (var caso in cores.EnumerateArray()) GradientKeys(caso.GetProperty("entrada").GetProperty("chaves"));
        Exige(Algum(cores, e => e.GetProperty("repetir").ValueKind == JsonValueKind.True && D(e, "u") > GradientKeys(e.GetProperty("chaves")).Red[^1].T), "gradiente", "caso com repetir e u depois da última chave");
        Exige(Algum(cores, e => e.GetProperty("repetir").ValueKind != JsonValueKind.True), "gradiente", "caso sem repetir");

        var formas = Grupo("peca_transformacao", "ancora", "raio", "altura", "angulo", "base", "eixo_do_giro", "giro", "escala");
        foreach (var eixo in new[] { "x", "y", "z" })
            Exige(Algum(formas, e => Text0(e, "eixo_do_giro") == eixo && D(e, "giro") != 0), "peca_transformacao", $"caso com giro em torno do eixo \"{eixo}\"");
        Exige(Algum(formas, e => !e.TryGetProperty("arma", out var a) || a.ValueKind != JsonValueKind.Object), "peca_transformacao", "caso de peça do catálogo (sem \"arma\")");
        foreach (var eixo in new[] { "x", "y", "z" })
            foreach (var sentido in new[] { 1, -1 })
                Exige(Algum(formas, e => e.TryGetProperty("arma", out var a) && a.ValueKind == JsonValueKind.Object && Text0(a, "eixo_da_lamina") == eixo && D(a, "sentido") == sentido),
                    "peca_transformacao", $"caso de arma com a lâmina no eixo \"{eixo}\", sentido {sentido}");

        var quadros = Grupo("arma_quadro", "base", "ponta", "pivo");
        foreach (var eixo in new[] { "x", "y", "z" })
            foreach (var sentido in new[] { 1, -1 })
            {
                var achou = false;
                foreach (var caso in quadros.EnumerateArray())
                    achou |= Text0(caso.GetProperty("saida"), "eixo_da_lamina") == eixo && D(caso.GetProperty("saida"), "sentido") == sentido;
                Exige(achou, "arma_quadro", $"caso com a lâmina no eixo \"{eixo}\", sentido {sentido}");
            }
    }
}
catch (Exception e) when (e is InvalidDataException or JsonException)
{
    Console.WriteLine("FALHA  esperado.json: " + e.Message);
    return 1;
}

var root = doc.RootElement;
var step = root.GetProperty("passo").GetDouble();
var checks = 0;
var numbers = 0;
var failed = 0;
void Close(Check c)
{
    checks++;
    numbers += c.Total;
    if (!c.Close()) failed++;
}
// A velocidade do golpe do caso: os grupos de sempre não trazem o campo (1×); nos de "com_velocidade" ele é obrigatório.
double SpeedOf(JsonElement entrada, bool comVelocidade) => comVelocidade ? D(entrada, "velocidade_do_golpe") : CompositionMath.DefaultStrikeSpeed;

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
// Uma função só para os casos de sempre (a 1×) e para os de "com_velocidade": muda só de onde vem a velocidade do golpe.
void Particles(JsonElement casos, bool comVelocidade, string alive, string where, string size)
{
    var (cAlive, cWhere, cSize) = (new Check(alive), new Check(where, Conta), new Check(size, Conta));
    var births = root.GetProperty("nascimentos");
    foreach (var caso in casos.EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var speed = SpeedOf(e, comVelocidade);
        var name = Name(e, comVelocidade);
        var born = BirthsOf(births[e.GetProperty("nascimentos").GetInt32()].GetProperty("entrada"));
        var got = CompositionMath.Particles(V(e.GetProperty("ponto")), D(e, "disparo_s"), D(e, "t"), D(e, "vida"), D(e, "gravidade"), D(e, "tamanho_fim"), born, speed);
        var want = caso.GetProperty("saida");
        if (!cAlive.Count(want.GetArrayLength(), got.Length, name)) continue;
        for (var i = 0; i < got.Length; i++)
        {
            cWhere.Point(want[i].GetProperty("p"), got[i].P, $"{name}, partícula {i}");
            cSize.Number(D(want[i], "tam"), got[i].Size, $"{name}, partícula {i}");
        }
    }
    Close(cAlive);
    Close(cWhere);
    Close(cSize);
}
Particles(root.GetProperty("particulas"), false, "partículas: quantas vivas (antes do disparo, na vida, no fim exato, depois)",
    "partículas: posição no instante (velocidade e gravidade)", "partículas: tamanho no instante");

// ---- grade de instantes e fita (rastro.js instantes e fita) ----------------------------------------------------------------
void Grid(JsonElement casos, bool comVelocidade, string title)
{
    var grid = new Check(title);
    foreach (var caso in casos.EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var name = Name(e, comVelocidade);
        var got = CompositionMath.Instants(D(e, "t"), D(e, "inicio"), D(e, "fim"), D(e, "persistencia"), D(e, "duracao"), step, SpeedOf(e, comVelocidade));
        var want = caso.GetProperty("saida");
        if (!grid.Count(want.GetArrayLength(), got.Count, name)) continue;
        for (var i = 0; i < got.Count; i++) grid.Number(want[i].GetDouble(), got[i], $"{name}, instante {i}");
    }
    Close(grid);
}
void Ribbon(JsonElement casos, bool comVelocidade, string title)
{
    var ribbon = new Check(title);
    foreach (var caso in casos.EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var speed = SpeedOf(e, comVelocidade);
        var name = Name(e, comVelocidade);
        var resolves = e.GetProperty("ate").GetString() == "b";
        var instants = CompositionMath.Instants(D(e, "t"), D(e, "inicio"), D(e, "fim"), D(e, "persistencia"), D(e, "duracao"), step, speed);
        var got = CompositionMath.Ribbon(instants, D(e, "t"), D(e, "persistencia"), _ => resolves ? (new Vec3(0.5, 1, 0), new Vec3(1.5, 1.2, 0.3)) : null, speed);
        var want = caso.GetProperty("saida");
        if (want.ValueKind == JsonValueKind.Null || got is null)
        {
            ribbon.Count(want.ValueKind == JsonValueKind.Null ? -1 : want.GetArrayLength(), got?.Count ?? -1, $"{name} (−1 = a fita não resolve)");
            continue;
        }
        if (!ribbon.Count(want.GetArrayLength(), got.Count, name)) continue;
        for (var i = 0; i < got.Count; i++)
        {
            ribbon.Number(D(want[i], "s"), got[i].S, $"{name}, amostra {i}, s");
            ribbon.Number(D(want[i], "vida"), got[i].Life, $"{name}, amostra {i}, vida");
            ribbon.Number(D(want[i], "alfa"), got[i].Alpha, $"{name}, amostra {i}, opacidade");
        }
    }
    Close(ribbon);
}
Grid(root.GetProperty("instantes"), false, "rastro: grade de instantes (quantos e quais)");
Ribbon(root.GetProperty("fita"), false, "rastro: vida e opacidade (vida²) de cada amostra da fita");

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

// ---- com a velocidade do golpe (tempo.js; o grupo "com_velocidade") --------------------------------------------------------
var at1x = (checks, numbers);
{
    var fast = root.GetProperty("com_velocidade");

    // as conversões que o arquivo traz prontas: uma multiplicação ou uma divisão, o mesmo double dos dois lados
    var time = new Check("com velocidade do golpe: tempo real × tempo do clipe (idade, fim da vida e persistência no clipe)");
    foreach (var caso in fast.GetProperty("particulas").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var (speed, name) = (SpeedOf(e, true), Name(e, true));
        time.Number(D(caso, "idade_real_s"), CompositionMath.Age(D(e, "t"), D(e, "disparo_s"), speed), name + ", idade em s de tempo real");
        time.Number(D(caso, "morre_no_clipe_s"), CompositionMath.BurstEnd(D(e, "disparo_s"), D(e, "vida"), speed), name + ", s do clipe em que a vida acaba");
        // "vivas" é o que o rajada.js devolveu; aqui confere-se a pergunta "está viva?" do C# (Alive), que as outras conferências não chamam
        time.Count(caso.GetProperty("vivas").GetInt32() > 0 ? 1 : 0, CompositionMath.Alive(D(e, "t"), D(e, "disparo_s"), D(e, "vida"), speed) ? 1 : 0, name + ", viva ou não (Alive) contra as partículas que a bancada devolveu");
    }
    foreach (var grupo in new[] { "instantes", "fita" })
        foreach (var caso in fast.GetProperty(grupo).EnumerateArray())
        {
            var e = caso.GetProperty("entrada");
            time.Number(D(caso, "persistencia_no_clipe_s"), CompositionMath.ToClip(D(e, "persistencia"), SpeedOf(e, true)), $"{grupo}, {Name(e, true)}, persistência em s do clipe");
        }
    Close(time);

    Particles(fast.GetProperty("particulas"), true, "com velocidade do golpe, partículas: quantas vivas (a vida é tempo real: no clipe dura vida × v)",
        "com velocidade do golpe, partículas: posição no instante (idade = (t − disparo) ÷ v)", "com velocidade do golpe, partículas: tamanho no instante");
    Grid(fast.GetProperty("instantes"), true, "com velocidade do golpe, rastro: grade de instantes (a persistência cobre persistência × v do clipe)");
    Ribbon(fast.GetProperty("fita"), true, "com velocidade do golpe, rastro: vida e opacidade (vida = 1 − (t − s) ÷ (persistência × v))");
}

// ---- velocidade que não serve (não vem do arquivo: é a regra do conferirVelocidade do tempo.js) ----------------------------
{
    var refused = new Check("velocidade do golpe que não serve (0, negativa, NaN, infinita): recusada em cada conta que a recebe");
    var born = BirthsOf(root.GetProperty("nascimentos")[0].GetProperty("entrada"));
    var calls = new (string Name, Action<double> Call)[]
    {
        ("CheckSpeed", v => CompositionMath.CheckSpeed(v)),
        ("ToClip", v => CompositionMath.ToClip(0.14, v)),
        ("ToReal", v => CompositionMath.ToReal(0.14, v)),
        ("Instants", v => CompositionMath.Instants(0.3, 0.2, 0.6, 0.14, 0.8, step, v)),
        ("Ribbon", v => CompositionMath.Ribbon([0.2, 0.3], 0.3, 0.14, _ => (Vec3.Zero, Vec3.Up), v)),
        ("Age", v => CompositionMath.Age(0.3, 0.25, v)),
        ("Alive", v => CompositionMath.Alive(0.3, 0.25, 0.5, v)),
        ("LifeFraction", v => CompositionMath.LifeFraction(0.3, 0.25, 0.5, v)),
        ("BurstEnd", v => CompositionMath.BurstEnd(0.25, 0.5, v)),
        ("Particles", v => CompositionMath.Particles(Vec3.Zero, 0.25, 0.3, 0.5, 6, 0.4, born, v)),
    };
    foreach (var (name, call) in calls)
    {
        foreach (var bad in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            var threw = 0;
            try { call(bad); }
            catch (ArgumentOutOfRangeException) { threw = 1; }
            refused.Count(1, threw, $"{name} com a velocidade {Text(bad)} (1 = recusou)");
        }
        // e a que serve passa: as pontas da faixa do jogo, que o arquivo traz
        foreach (var good in root.GetProperty("com_velocidade").GetProperty("velocidades").EnumerateArray())
        {
            var threw = 0;
            try { call(good.GetDouble()); }
            catch (ArgumentOutOfRangeException) { threw = 1; }
            refused.Count(0, threw, $"{name} com a velocidade {Text(good.GetDouble())} (0 = aceitou)");
        }
    }
    Close(refused);
}

var withSpeed = (checks: checks - at1x.checks, numbers: numbers - at1x.numbers);

// ---- a curva de chaves (curvas.js; o grupo "curvas") -----------------------------------------------------------------------
{
    var curve = new Check("curva: o valor em u (antes da primeira chave, em cima das chaves, trecho linear, trecho sai_cubica, depois da última)");
    foreach (var caso in root.GetProperty("curvas").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        curve.Number(D(caso.GetProperty("saida"), "v"), CompositionMath.Curve(Keys(e.GetProperty("chaves"), "curvas"), D(e, "u")), Name(e, false));
    }
    Close(curve);

    // não vem do arquivo: o curvas.js recusa a lista vazia (throw), e o C# tem de recusar também
    var empty = new Check("curva sem nenhuma chave: recusada");
    var threw = 0;
    try { CompositionMath.Curve([], 0.1); }
    catch (ArgumentException) { threw = 1; }
    empty.Count(1, threw, "Curve com a lista vazia (1 = recusou)");
    Close(empty);
}

// ---- o clarão (clarao.js; o grupo "clarao") --------------------------------------------------------------------------------
{
    var shotAt = new Check("clarão: instante do disparo (acerto × duração + atraso_s, ou em × duração)");
    var age = new Check("clarão: idade em s de tempo real ((t − disparo) ÷ v)");
    var lit = new Check("clarão: aceso ou não (0 ≤ idade ≤ t da última chave)");
    var energy = new Check("clarão: energia da luz (a curva na idade real; 0 quando apagado)");
    var end = new Check("clarão: s do clipe em que acaba (disparo + t da última chave × v)");
    foreach (var caso in root.GetProperty("clarao").EnumerateArray())
    {
        var (e, want) = (caso.GetProperty("entrada"), caso.GetProperty("saida"));
        var (speed, name, t) = (SpeedOf(e, true), Name(e, true), D(e, "t"));
        var keys = Keys(e.GetProperty("chaves"), "clarao");
        // "em" presente e com número: disparo solto; senão, preso ao acerto com o atraso (o instanteDoDisparo do clarao.js)
        var shot = e.TryGetProperty("em", out var em) && em.ValueKind == JsonValueKind.Number
            ? CompositionMath.ShotTime(em.GetDouble(), D(e, "duracao"))
            : CompositionMath.ShotTime(D(e, "acerto"), D(e, "duracao"), D(e, "atraso_s"));
        shotAt.Number(D(want, "disparo_s"), shot, name);
        age.Number(D(want, "idade_s"), CompositionMath.Age(t, shot, speed), name);
        lit.Count(want.GetProperty("aceso").GetBoolean() ? 1 : 0, CompositionMath.FlashLit(keys, shot, t, speed) ? 1 : 0, name + " (1 = aceso)");
        energy.Number(D(want, "energia"), CompositionMath.FlashEnergy(keys, shot, t, speed), name);
        end.Number(D(want, "fim_s"), CompositionMath.FlashEnd(keys, shot, speed), name);
    }
    Close(shotAt);
    Close(age);
    Close(lit);
    Close(energy);
    Close(end);

    // não vem do arquivo: a regra do conferirVelocidade do tempo.js, que o clarao.js chama em cada conta
    var refused = new Check("clarão: velocidade do golpe que não serve (0, negativa, NaN, infinita) recusada em cada conta que a recebe");
    List<CurveKey> some = [new(0, 1.6), new(0.2, 0)];
    var calls = new (string Name, Action<double> Call)[]
    {
        ("FlashLit", v => CompositionMath.FlashLit(some, 0.25, 0.3, v)),
        ("FlashEnergy", v => CompositionMath.FlashEnergy(some, 0.25, 0.3, v)),
        ("FlashEnd", v => CompositionMath.FlashEnd(some, 0.25, v)),
    };
    foreach (var (name, call) in calls)
    {
        foreach (var bad in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            var threw = 0;
            try { call(bad); }
            catch (ArgumentOutOfRangeException) { threw = 1; }
            refused.Count(1, threw, $"{name} com a velocidade {Text(bad)} (1 = recusou)");
        }
        foreach (var good in root.GetProperty("com_velocidade").GetProperty("velocidades").EnumerateArray())
        {
            var threw = 0;
            try { call(good.GetDouble()); }
            catch (ArgumentOutOfRangeException) { threw = 1; }
            refused.Count(0, threw, $"{name} com a velocidade {Text(good.GetDouble())} (0 = aceitou)");
        }
    }
    Close(refused);
}

var flashes = (checks: checks - at1x.checks - withSpeed.checks, numbers: numbers - at1x.numbers - withSpeed.numbers);

// ---- a peça (peca.js e curvas.js; os grupos da F2-E3) ----------------------------------------------------------------------
{
    // o relógio e a vida: "peca_tempo"
    var shotAt = new Check("peça: instante do disparo (acerto × duração do clipe + atraso_s, ou em × duração do clipe)");
    var clock = new Check("peça: tempo no relógio dela (real_s: (t − disparo) ÷ v; fracao_clipe: (t − disparo) ÷ duração do clipe)");
    var alive = new Check("peça: viva ou não (0 ≤ u ≤ duração da peça)");
    var end = new Check("peça: s do clipe em que acaba (disparo + duração × v, ou disparo + duração × duração do clipe)");
    foreach (var caso in root.GetProperty("peca_tempo").EnumerateArray())
    {
        var (e, want) = (caso.GetProperty("entrada"), caso.GetProperty("saida"));
        var (speed, clip, life) = (D(e, "velocidade_do_golpe"), D(e, "duracao_clipe"), D(e, "duracao_peca"));
        var which = CompositionMath.ClockOf(Text0(e, "relogio"))!.Value;
        var name = $"{Name(e, true)}, relógio {Text0(e, "relogio")}";
        var shot = e.TryGetProperty("em", out var em) && em.ValueKind == JsonValueKind.Number
            ? CompositionMath.ShotTime(em.GetDouble(), clip)
            : CompositionMath.ShotTime(D(e, "acerto"), clip, D(e, "atraso_s"));
        var u = CompositionMath.PieceTime(D(e, "t"), shot, which, clip, speed);
        shotAt.Number(D(want, "disparo_s"), shot, name);
        clock.Number(D(want, "u"), u, name);
        alive.Count(want.GetProperty("viva").GetBoolean() ? 1 : 0, CompositionMath.PieceAlive(u, life) ? 1 : 0, name + " (1 = viva)");
        end.Number(D(want, "fim_s"), CompositionMath.PieceEnd(shot, life, which, clip, speed), name);
    }
    Close(shotAt);
    Close(clock);
    Close(alive);
    Close(end);

    // o laço: "curvas_repetir"
    var loop = new Check("curva com laço (repetir): o valor em u (antes da primeira chave, dentro, e voltas depois da última)");
    foreach (var caso in root.GetProperty("curvas_repetir").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        loop.Number(D(caso.GetProperty("saida"), "v"), CompositionMath.Curve(Keys(e.GetProperty("chaves"), "curvas_repetir"), D(e, "u"), true), Name(e, false));
    }
    Close(loop);

    // o gradiente: "gradiente"
    var gradient = new Check("gradiente de cor: r, g, b em u (#rrggbb lido como byte ÷ 255; a curva em cada canal, com o laço)");
    foreach (var caso in root.GetProperty("gradiente").EnumerateArray())
    {
        var e = caso.GetProperty("entrada");
        var (red, green, blue) = GradientKeys(e.GetProperty("chaves"));
        gradient.Point(caso.GetProperty("saida").GetProperty("rgb"), CompositionMath.Gradient(red, green, blue, D(e, "u"), e.GetProperty("repetir").ValueKind == JsonValueKind.True), Name(e, false));
    }
    Close(gradient);

    // a transformação: "peca_transformacao"
    var origin = new Check("peça: origem da transformação (âncora + órbita; na arma, descontado o pivô)", Conta);
    var columns = new Check("peça: as três colunas da transformação (órbita · base YXZ · giro · escala; na arma, · k · Pc)", Conta);
    foreach (var caso in root.GetProperty("peca_transformacao").EnumerateArray())
    {
        var (e, want) = (caso.GetProperty("entrada"), caso.GetProperty("saida"));
        var name = Name(e, false);
        WeaponFit? weapon = null;
        if (e.TryGetProperty("arma", out var a) && a.ValueKind == JsonValueKind.Object)
            weapon = new WeaponFit(D(a, "k"), CompositionMath.BladeCanon(CompositionMath.AxisOf(Text0(a, "eixo_da_lamina")) ?? -1, (int)D(a, "sentido")), V(a.GetProperty("pivo")));
        var (at, basis) = CompositionMath.PieceTransform(V(e.GetProperty("ancora")), D(e, "raio"), D(e, "altura"), D(e, "angulo"), V(e.GetProperty("base")),
            CompositionMath.AxisOf(Text0(e, "eixo_do_giro")) ?? -1, D(e, "giro"), D(e, "escala"), weapon);
        origin.Point(want.GetProperty("origem"), at, name);
        var wantColumns = want.GetProperty("colunas");
        columns.Point(wantColumns[0], basis.X, name + ", coluna 0");
        columns.Point(wantColumns[1], basis.Y, name + ", coluna 1");
        columns.Point(wantColumns[2], basis.Z, name + ", coluna 2");
    }
    Close(origin);
    Close(columns);

    // o quadro canônico da arma: "arma_quadro"
    var frame = new Check("arma: quadro canônico (eixo da lâmina, sentido e as três linhas de Pc) e pivô");
    foreach (var caso in root.GetProperty("arma_quadro").EnumerateArray())
    {
        var (e, want) = (caso.GetProperty("entrada"), caso.GetProperty("saida"));
        var name = Name(e, false);
        var got = CompositionMath.BladeFrame(V(e.GetProperty("base")), V(e.GetProperty("ponta")), D(e, "pivo"));
        frame.Count(CompositionMath.AxisOf(Text0(want, "eixo_da_lamina")) ?? -1, got.Axis, name + ", eixo (0 = x, 1 = y, 2 = z)");
        frame.Count((int)D(want, "sentido"), got.Sense, name + ", sentido");
        var rows = want.GetProperty("pc");
        for (var i = 0; i < 3; i++) frame.Point(rows[i], got.Pc.Row(i), $"{name}, linha {i} de Pc");
        frame.Point(want.GetProperty("pivo"), got.Pivot, name + ", pivô");
    }
    Close(frame);

    // não vem do arquivo: o que as contas da peça recusam e os nomes que não conhecem
    var refused = new Check("peça: laço sem período e velocidade que não serve recusados; relógio, eixo e cor de nome desconhecido dão nulo; um laço feito à mão");
    int Threw<T>(Action call) where T : Exception
    {
        try { call(); }
        catch (T) { return 1; }
        return 0;
    }
    List<CurveKey> one = [new(0.1, 1)], two = [new(0, 0), new(0.5, 90)];
    // o laço conta as voltas desde a PRIMEIRA chave: P = 0,5; (1,125 − 0,25) ÷ 0,5 = 1,75, uma volta; u' = 0,625; v = 10 + 0,75 × 20
    List<CurveKey> late = [new(0.25, 10), new(0.75, 30)];
    refused.Number(0.625, CompositionMath.LoopTime(late, 1.125), "LoopTime de [[0,25, 10], [0,75, 30]] em u = 1,125 (voltas contadas desde a primeira chave)");
    refused.Number(25, CompositionMath.Curve(late, 1.125, true), "a curva [[0,25, 10], [0,75, 30]] com laço em u = 1,125");
    refused.Count(1, Threw<ArgumentException>(() => CompositionMath.LoopTime(one, 0.3)), "LoopTime com uma chave só e u depois dela (1 = recusou)");
    refused.Count(0, Threw<ArgumentException>(() => CompositionMath.LoopTime(one, 0.05)), "LoopTime com uma chave só e u antes dela (0 = aceitou: não há laço para trás)");
    refused.Count(1, Threw<ArgumentException>(() => CompositionMath.LoopTime([], 0.3)), "LoopTime sem chave (1 = recusou)");
    foreach (var which in new[] { PieceClock.RealSeconds, PieceClock.ClipFraction })
    {
        foreach (var bad in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
        {
            refused.Count(1, Threw<ArgumentOutOfRangeException>(() => CompositionMath.PieceTime(0.3, 0.25, which, 0.8, bad)), $"PieceTime ({which}) com a velocidade {Text(bad)} (1 = recusou)");
            refused.Count(1, Threw<ArgumentOutOfRangeException>(() => CompositionMath.PieceEnd(0.25, 0.5, which, 0.8, bad)), $"PieceEnd ({which}) com a velocidade {Text(bad)} (1 = recusou)");
        }
        foreach (var good in root.GetProperty("com_velocidade").GetProperty("velocidades").EnumerateArray())
        {
            refused.Count(0, Threw<ArgumentOutOfRangeException>(() => CompositionMath.PieceTime(0.3, 0.25, which, 0.8, good.GetDouble())), $"PieceTime ({which}) com a velocidade {Text(good.GetDouble())} (0 = aceitou)");
            refused.Count(0, Threw<ArgumentOutOfRangeException>(() => CompositionMath.PieceEnd(0.25, 0.5, which, 0.8, good.GetDouble())), $"PieceEnd ({which}) com a velocidade {Text(good.GetDouble())} (0 = aceitou)");
        }
    }
    refused.Count(1, CompositionMath.ClockOf("quadros") is null ? 1 : 0, "ClockOf de um nome desconhecido (1 = nulo)");
    refused.Count(1, CompositionMath.AxisOf("w") is null ? 1 : 0, "AxisOf de um nome desconhecido (1 = nulo)");
    foreach (var hex in new[] { "ffffff", "#fff", "#gg0000", "#ff00000", "" })
        refused.Count(1, CompositionMath.HexColor(hex) is null ? 1 : 0, $"HexColor de \"{hex}\" (1 = nulo)");
    refused.Count(1, Threw<ArgumentOutOfRangeException>(() => CompositionMath.BladeCanon(3, 1)), "BladeCanon com o eixo 3 (1 = recusou)");
    refused.Count(1, Threw<ArgumentOutOfRangeException>(() => CompositionMath.Rot(-1, 90)), "Rot com o eixo −1 (1 = recusou)");
    Close(refused);
}

var pieces = (checks: checks - at1x.checks - withSpeed.checks - flashes.checks, numbers: numbers - at1x.numbers - withSpeed.numbers - flashes.numbers);
Console.WriteLine($"{at1x.checks} conferências de sempre, a 1× ({at1x.numbers} números) + {withSpeed.checks} da velocidade do golpe ({withSpeed.numbers} números)"
    + $" + {flashes.checks} da curva e do clarão ({flashes.numbers} números) + {pieces.checks} da peça ({pieces.numbers} números)");
Console.WriteLine(failed == 0
    ? $"{checks} conferências, todas iguais à bancada"
    : $"{checks} conferências, {failed} com FALHA: o C# e o JavaScript da bancada não dão o mesmo número");
return failed == 0 ? 0 : 1;

static double D(JsonElement e, string key) => e.GetProperty(key).GetDouble();
static string Text(double x) => x.ToString("R", CultureInfo.InvariantCulture);
// O nome do caso nas mensagens; nos casos com velocidade, com ela (o mesmo nome aparece a 1,8× e a 0,85×).
static string Name(JsonElement entrada, bool comVelocidade) => comVelocidade
    ? $"\"{entrada.GetProperty("nome").GetString()}\" a {Text(D(entrada, "velocidade_do_golpe"))}×"
    : $"\"{entrada.GetProperty("nome").GetString()}\"";
static Vec3 V(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble());
// O texto de um campo, ou "" se ele não existe ou não é texto.
static string Text0(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
// As chaves de um gradiente do arquivo, [[t, "#rrggbb", forma?], …], em três curvas (uma por canal) com os mesmos instantes e formas.
static (List<CurveKey> Red, List<CurveKey> Green, List<CurveKey> Blue) GradientKeys(JsonElement chaves)
{
    if (chaves.ValueKind != JsonValueKind.Array || chaves.GetArrayLength() == 0)
        throw new InvalidDataException("\"gradiente\" tem um caso em que entrada.chaves não é uma lista com pelo menos uma chave");
    List<CurveKey> red = new(), green = new(), blue = new();
    foreach (var k in chaves.EnumerateArray())
    {
        if (k.ValueKind != JsonValueKind.Array || k.GetArrayLength() is not (2 or 3) || k[0].ValueKind != JsonValueKind.Number || k[1].ValueKind != JsonValueKind.String
            || CompositionMath.HexColor(k[1].GetString()) is not { } rgb)
            throw new InvalidDataException("\"gradiente\" tem uma chave que não é [t, \"#rrggbb\"] nem [t, \"#rrggbb\", forma]");
        var shape = (k.GetArrayLength() == 3 ? k[2].GetString() : "linear") switch
        {
            "linear" => CurveShape.Linear,
            "sai_cubica" => CurveShape.EaseOutCubic,
            var other => throw new InvalidDataException($"\"gradiente\" tem um trecho de forma \"{other}\": este teste confere \"linear\" e \"sai_cubica\""),
        };
        red.Add(new CurveKey(k[0].GetDouble(), rgb.X, shape));
        green.Add(new CurveKey(k[0].GetDouble(), rgb.Y, shape));
        blue.Add(new CurveKey(k[0].GetDouble(), rgb.Z, shape));
    }
    return (red, green, blue);
}
// As chaves de uma curva do arquivo: [[t, v], [t, v, "linear"], [t, v, "sai_cubica"], …]. Outra forma de trecho: o arquivo
// traz algo que este teste não sabe conferir, e ele para dizendo isso em vez de contar como linear.
static List<CurveKey> Keys(JsonElement chaves, string grupo)
{
    if (chaves.ValueKind != JsonValueKind.Array || chaves.GetArrayLength() == 0)
        throw new InvalidDataException($"\"{grupo}\" tem um caso em que entrada.chaves não é uma lista com pelo menos uma chave");
    var keys = new List<CurveKey>(chaves.GetArrayLength());
    foreach (var k in chaves.EnumerateArray())
    {
        if (k.ValueKind != JsonValueKind.Array || k.GetArrayLength() is not (2 or 3) || k[0].ValueKind != JsonValueKind.Number || k[1].ValueKind != JsonValueKind.Number)
            throw new InvalidDataException($"\"{grupo}\" tem uma chave que não é [t, v] nem [t, v, forma]");
        var shape = (k.GetArrayLength() == 3 ? k[2].GetString() : "linear") switch
        {
            "linear" => CurveShape.Linear,
            "sai_cubica" => CurveShape.EaseOutCubic,
            var other => throw new InvalidDataException($"\"{grupo}\" tem um trecho de forma \"{other}\": este teste confere \"linear\" e \"sai_cubica\""),
        };
        keys.Add(new CurveKey(k[0].GetDouble(), k[1].GetDouble(), shape));
    }
    return keys;
}

/// <summary>Uma conferência: junta as comparações, guarda a maior diferença e a primeira que falhou, e escreve uma linha.</summary>
internal sealed class Check(string name, double tolerance = 0)
{
    private int _total, _bad;
    private double _largest;
    private string? _first;

    /// <summary>Quantas comparações esta conferência juntou.</summary>
    public int Total => _total;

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
