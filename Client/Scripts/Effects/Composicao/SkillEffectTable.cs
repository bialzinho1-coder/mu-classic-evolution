using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client.Effects.Composicao;

/// <summary>
/// Habilidade composta (F2-E5, plano #204): o efeito de um golpe de habilidade desenhado a partir de uma composição da
/// Bancada de Animação, NO LUGAR do efeito feito à mão, ATRÁS DE UMA CHAVE QUE NASCE DESLIGADA. É a prova do caminho
/// bancada → jogo, não é arte nova: o que o jogador vê continua sendo o efeito feito à mão aprovado (#185, #186).
/// Deixar a chave ligada para o jogador, ou trocar de verdade um efeito aprovado, é decisão do Diretor (categoria A).
/// <para>
/// A CHAVE: <c>MU_HABILIDADE_COMPOSTA=1</c> no ambiente, ou <c>-- --habilidade-composta</c> na linha de comando. Ligar
/// pede <c>=1</c>; qualquer outro valor, ou a variável ausente, deixa desligada (o inverso da MU_RASTRO_ATAQUE). Lida
/// UMA VEZ: na primeira chamada de <see cref="TryPlay"/> da sessão o inicializador estático desta classe lê o ambiente
/// e a linha de comando (não lê disco) e guarda o booleano. COM A CHAVE DESLIGADA, dali em diante <see cref="TryPlay"/>
/// só lê esse booleano e devolve falso: nenhuma pasta é lida, nenhum nó nasce, nada é guardado (os outros campos desta
/// classe ficam nulos).
/// </para>
/// <para>
/// DE ONDE VEM: <c>res://Assets/Efeitos/Habilidades/&lt;id&gt;.json</c>, um arquivo por habilidade (o número é o nome do
/// arquivo), produzido pela exportação da bancada. Não é a pasta <c>Composicoes</c> (essa é do rastro do ataque normal,
/// indexada por clipe). A pasta é lida uma vez, na primeira consulta COM a chave ligada. Não escolhe por arma.
/// </para>
/// <para>
/// NUNCA UM GOLPE SEM EFEITO, NUNCA UMA EXCEÇÃO: <see cref="TryPlay"/> devolve falso, e quem chama toca o efeito feito à
/// mão de sempre, quando a chave está desligada; não há arquivo para a habilidade; o arquivo não lê ou a composição não
/// serve (um aviso por arquivo); falta algo do HERÓI naquele instante (o modelo fora da cena, sem o nó do herói, sem
/// AnimationPlayer, sem o clipe: falha passageira, um aviso por habilidade e por motivo, e a habilidade NÃO fica
/// marcada: o golpe seguinte tenta de novo); ou a COMPOSIÇÃO não monta ou falha no meio do efeito (um aviso por
/// habilidade, os nós já criados saem antes, e a habilidade fica marcada como quebrada até o fim da sessão: dali em
/// diante sai o feito à mão). Uma falha no meio do efeito corta o resto do efeito daquele golpe (ver
/// <see cref="ComposedSkillEffect"/>).
/// </para>
/// <para>
/// O QUE FICA DE FORA DE PROPÓSITO: as trilhas de <c>rastro</c> (o rastro da habilidade continua o do jogo,
/// StartSkillTrail, que liga no lançamento, antes do acerto) e a <c>distancia</c> e a <c>lateral</c> do alvo (trocadas
/// pelo alvo real do golpe). Fica anotado em <see cref="LeftOut"/>.
/// </para>
/// </summary>
internal static class SkillEffectTable
{
    public const string Folder = "res://Assets/Efeitos/Habilidades";
    public const string EnvironmentKey = "MU_HABILIDADE_COMPOSTA";
    public const string CommandLineKey = "--habilidade-composta";

    /// <summary>
    /// O nó do modelo do herói (o .glb) dentro do nó que o jogo gira (<c>Player/Model</c>): é dele que saem os eixos da
    /// composição (+X frente, +Y alto, +Z direita; origem nos pés). O nó que o jogo passa é o de fora, que olha para +Z.
    /// </summary>
    public const string HeroNode = "Hero";

    /// <summary>A chave, lida uma vez. Só "1" (ou o argumento) liga.</summary>
    public static readonly bool Enabled = OS.GetEnvironment(EnvironmentKey) == "1" || OS.GetCmdlineUserArgs().Contains(CommandLineKey);

    private sealed record Entry(string File, EffectComposition Composition);

    // Tudo nulo até a primeira consulta com a chave ligada: desligada, esta classe não guarda nada.
    private static Dictionary<int, Entry>? _bySkill;
    private static List<string>? _notes, _unused;
    private static HashSet<int>? _broken;
    private static HashSet<(int Skill, string Why)>? _heroNotes; // falha passageira já avisada: um aviso por habilidade e por motivo
    private static string? _folder;

    /// <summary>Quantas vezes a pasta foi lida (0 com a chave desligada; 1 no jogo; os testes leem mais de uma).</summary>
    public static int LoadCount { get; private set; }

    /// <summary>Quantas vezes um efeito composto foi montado no lugar do feito à mão (para os testes).</summary>
    public static int PlayCount { get; private set; }

    /// <summary>
    /// Toca o efeito composto da habilidade no lugar do feito à mão. Verdadeiro = montado e em cena (quem chama não toca
    /// mais nada); falso = quem chama toca o efeito feito à mão. Nunca lança.
    /// <paramref name="parent"/>: quem guarda o efeito (o Game). <paramref name="model"/>: o nó do modelo que o jogo gira
    /// (<c>Player/Model</c>); os eixos saem do filho <see cref="HeroNode"/>. <paramref name="anim"/>: o AnimationPlayer do
    /// herói (a duração do clipe e a velocidade do golpe). <paramref name="target"/>: os pés do alvo, no mundo.
    /// Chamado no instante do acerto, na mesma chamada em que o efeito feito à mão nasceria.
    /// </summary>
    public static bool TryPlay(Node parent, int skillId, Node3D model, AnimationPlayer? anim, Vector3 target)
    {
        // Desligada: o jogo de sempre, nada abaixo desta linha roda. (Na primeira chamada da sessão, ler este campo roda o
        // inicializador estático, que lê o ambiente e a linha de comando uma vez; não lê disco.)
        if (!Enabled) return false;
        try
        {
            _bySkill ??= LoadSafely(_folder ?? Folder);
            if (!_bySkill.TryGetValue(skillId, out var entry)) return false; // sem arquivo para a habilidade: sem aviso
            if (_broken is not null && _broken.Contains(skillId)) return false; // já avisou; o feito à mão até o fim da sessão
            if (ComposedSkillEffect.Start(parent, skillId, entry.Composition, model, anim, target, out var why, out var failure) is null)
            {
                // do herói (passageira): não é defeito da composição, a habilidade não fica quebrada; da composição: quebrada
                if (failure == StartFailure.Hero) NoteHero(skillId, why ?? "o herói não está pronto");
                else MarkBroken(skillId, $"não deu para montar o efeito de {entry.File} ({why})");
                return false;
            }
            PlayCount++;
            return true;
        }
        catch (Exception e)
        {
            // o condutor já tirou da cena o que tinha criado (ComposedSkillEffect.Start); aqui só não se deixa a exceção sair
            try { MarkBroken(skillId, $"{e.GetType().Name}: {e.Message}"); }
            catch { /* nem o aviso pode derrubar o golpe */ }
            return false;
        }
    }

    /// <summary>
    /// Falha passageira (do herói, não da composição): neste golpe sai o efeito feito à mão e a habilidade NÃO fica
    /// marcada. Um aviso por habilidade e por motivo, não um por golpe.
    /// </summary>
    private static void NoteHero(int skillId, string why)
    {
        if (!(_heroNotes ??= new HashSet<(int, string)>()).Add((skillId, why))) return;
        Note($"habilidade {skillId}: {why}; neste golpe sai o efeito feito à mão (não é defeito da composição: o golpe seguinte tenta de novo)");
    }

    /// <summary>
    /// A habilidade fica com o efeito feito à mão até o fim da sessão (ou até um <see cref="Reload"/>), com UM aviso. Só
    /// para o que é da COMPOSIÇÃO. Quem chama: <see cref="TryPlay"/> (a composição não monta, ou uma exceção) e o
    /// <see cref="ComposedSkillEffect"/> (falha no meio do efeito).
    /// </summary>
    internal static void MarkBroken(int skillId, string why)
    {
        if (!(_broken ??= new HashSet<int>()).Add(skillId)) return;
        Note($"habilidade {skillId}: {why}; ela segue com o efeito feito à mão até o fim da sessão");
    }

    /// <summary>
    /// Passa a ler desta pasta (nulo = a do jogo) e esquece o que tinha lido, os avisos e as habilidades quebradas. NÃO
    /// LÊ NADA AGORA: a leitura continua sendo na primeira consulta com a chave ligada (com ela desligada, nunca). Só os
    /// testes chamam: o jogo lê uma vez e fica com o que leu.
    /// </summary>
    internal static void Reload(string? folder = null)
    {
        _folder = folder;
        (_bySkill, _notes, _unused, _broken, _heroNotes) = (null, null, null, null, null);
    }

    /// <summary>As habilidades com composição lida e aceita, e o arquivo de cada uma (para os testes). Vazio com a chave desligada; não lê a pasta.</summary>
    internal static IReadOnlyDictionary<int, string> Skills =>
        _bySkill is null ? new Dictionary<int, string>() : _bySkill.ToDictionary(p => p.Key, p => p.Value.File);

    /// <summary>O que a última leitura recusou ou estranhou, e as habilidades que quebraram depois (cada linha foi um aviso no log).</summary>
    internal static IReadOnlyList<string> LastNotes => _notes is null ? [] : _notes;

    /// <summary>As habilidades marcadas como quebradas nesta sessão (ou desde o último <see cref="Reload"/>).</summary>
    internal static IReadOnlyCollection<int> Broken => _broken is null ? [] : _broken;

    /// <summary>
    /// O que cada arquivo aceito trazia e o jogo deixou de fora de propósito: as trilhas de rastro, a distância e a
    /// lateral do alvo (trocadas pelo alvo real) e o que o leitor pulou (bloco desconhecido, versão menor mais nova).
    /// Informação para os testes e o registro: não é aviso e não vai para o log do jogo. Não lê a pasta.
    /// </summary>
    internal static IReadOnlyList<string> LeftOut => _unused is null ? [] : _unused;

    /// <summary>
    /// A leitura que o jogo usa: chamada no meio de um golpe, nenhuma falha de leitura pode passar daqui. Se a pasta
    /// falhar inteira, o jogo fica com os efeitos feitos à mão e não tenta de novo a cada golpe.
    /// </summary>
    private static Dictionary<int, Entry> LoadSafely(string folder)
    {
        (_notes, _unused, _broken) = (new List<string>(), new List<string>(), null);
        LoadCount++;
        Dictionary<int, Entry> table;
        try { table = Load(folder); }
        catch (Exception e)
        {
            table = new Dictionary<int, Entry>();
            Note($"não deu para ler {folder} ({e.GetType().Name}: {e.Message}); as habilidades seguem com o efeito feito à mão");
        }
        // um registro (não é aviso) de que a chave está ligada: ninguém joga com ela ligada sem ver
        GD.Print($"Habilidade composta: chave LIGADA ({EnvironmentKey}=1 ou {CommandLineKey}); {table.Count} composição(ões) aceita(s) de {folder}"
            + (table.Count > 0 ? $" (habilidades {string.Join(", ", table.Keys.OrderBy(k => k))})" : ""));
        return table;
    }

    private static Dictionary<int, Entry> Load(string folder)
    {
        var table = new Dictionary<int, Entry>();
        using var dir = DirAccess.Open(folder);
        if (dir is null) return table; // sem a pasta: nenhuma habilidade tem arquivo, sem aviso
        foreach (var file in dir.GetFiles().Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.Ordinal))
        {
            try
            {
                var name = file[..^".json".Length];
                if (!int.TryParse(name, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id))
                {
                    Note($"{file}: o nome do arquivo tem de ser o número da habilidade (902.json); fica de fora");
                    continue;
                }
                var c = EffectComposition.Parse(Godot.FileAccess.GetFileAsString(folder.TrimEnd('/') + "/" + file));
                if (Unfit(id, c) is { } why)
                {
                    Note($"{file}: a composição não serve ({why}); a habilidade {id} segue com o efeito feito à mão");
                    continue;
                }
                table[id] = new Entry(file, c);
                _unused!.Add($"{file}: {Rest(c)}");
            }
            catch (CompositionException e)
            {
                Note($"{file}: composição inválida ({e.Message}); a habilidade segue com o efeito feito à mão");
            }
            catch (Exception e)
            {
                Note($"{file}: não deu para ler ({e.GetType().Name}: {e.Message}); a habilidade segue com o efeito feito à mão");
            }
        }
        return table;
    }

    /// <summary>
    /// Por que esta composição não pode ficar no lugar do efeito da habilidade <paramref name="id"/>; nulo = serve.
    /// O efeito composto entra INTEIRO ou não entra: peça, rajada ou clarão ligado que o leitor deixou de fora (mal
    /// escrito ou de forma reservada) recusa a composição, para o golpe nunca sair com o efeito pela metade sem ninguém ver.
    /// </summary>
    private static string? Unfit(int id, EffectComposition c)
    {
        if (c.Skill != id) return c.Skill is { } other ? $"\"habilidade\" é {other}, o nome do arquivo diz {id}" : $"falta \"habilidade\": {id}";
        if (c.Impact is not { } impact) return "não tem evento de acerto";
        if (!(impact >= 0 && impact <= 1)) return $"o acerto ({impact}) tem de ser uma fração do clipe, de 0 a 1";
        if (!SkillCatalog.Templates.TryGetValue(id, out var skill)) return $"o jogo não tem a habilidade {id}";
        var clip = AnimationRules.SkillClip(skill);
        if (c.GameName != clip) return $"o clipe da composição ({c.GameName}) não é o da habilidade no jogo ({clip})";
        if (c.RefusedPieces.Count > 0) return "peça ligada que o leitor não desenha: " + string.Join("; ", c.RefusedPieces.Select(p => $"{p.Id} ({p.Reason})"));
        if (c.RefusedBlocks.Count > 0) return "rajada ou clarão ligado de forma reservada: " + string.Join("; ", c.RefusedBlocks.Select(b => $"{b.Id} ({b.Reason})"));
        if (c.Pieces.Count + c.Bursts.Count + c.Flashes.Count == 0) return "não tem peça, rajada nem clarão ligado: não haveria efeito no golpe";
        return null;
    }

    /// <summary>O que a composição aceita traz e o jogo não usa (ou troca); nunca vazio: o alvo é sempre trocado ou anotado como ausente.</summary>
    private static string Rest(EffectComposition c)
    {
        var parts = new List<string>();
        if (c.Trails.Count > 0)
            parts.Add($"{c.Trails.Count} rastro(s) ligado(s) ({string.Join(", ", c.Trails.Select(t => t.Id))}): de fora, o rastro da habilidade é o do jogo (StartSkillTrail)");
        parts.Add(c.Target is { } target
            ? FormattableString.Invariant($"a distancia ({target.Distance}) e a lateral ({target.Lateral}) do alvo: trocadas pelo alvo real do golpe")
            : "sem alvo na composição: nada a trocar pelo alvo real");
        parts.AddRange(c.Warnings);
        return string.Join("; ", parts);
    }

    private static void Note(string text)
    {
        (_notes ??= new List<string>()).Add(text);
        GD.PushWarning("Habilidade composta: " + text);
    }
}
