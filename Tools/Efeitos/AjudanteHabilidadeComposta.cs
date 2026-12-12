using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Effects.Composicao;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (F2-E5a: a composição de habilidade ligada no jogo atrás da chave MU_HABILIDADE_COMPOSTA, que nasce
/// desligada). Não faz parte do jogo: fica em Tools/Efeitos/ e é copiado para Client/Scripts só na cópia de teste, para
/// o roteiro habilidade_composta_jogo.gd conferir, DENTRO do jogo desconectado, o que o golpe de habilidade põe em cena
/// com a chave ligada (o efeito composto) e desligada (o efeito feito à mão de sempre).
/// O golpe sai pelo caminho do jogo (CastSingleAsync → PlaySkill → StartSkillTrail → ReachImpactAsync →
/// ShowSkillEffect); aqui só se põe o estado que o servidor ou o jogador poriam (a arma na mão, onde está o monstro, o
/// uso da habilidade) e se lê o que ficou em cena, SEMPRE DO NÓ (transformação, material, relógio), nunca da conta.
/// A ÁRVORE DE REFERÊNCIA do efeito feito à mão é a que o WeaponStrikeVfx.Play (arquivo que a F2-E5 não toca) monta
/// chamado direto, com os mesmos argumentos que o jogo passa; a árvore que o jogo pôs em cena é comparada com ela nó a nó.
/// Não depende dos outros ajudantes de teste (cada um é de um trabalho e muda no ritmo dele).
/// </summary>
public partial class AjudanteHabilidadeComposta : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>O nome que o Vfx.Spawn dá à raiz do golpe de arma feito à mão ("Vfx_Strike" + estilo).</summary>
    private const string HandRootMark = "Strike";

    /// <summary>
    /// Os filhos da raiz da Estocada feita à mão (ramo Thrust do WeaponStrikeVfx.Play), pela ordem de AddChild: 0 lança,
    /// 1 pulso, 2 sulco escuro, 3 sulco de luz, 4 marca, 5 halo (depois a luz, só no Alto e no Ultra, e as partículas).
    /// </summary>
    private const int HandLance = 0, HandPulse = 1, HandMark = 4, HandMeshes = 6;

    /// <summary>Tolerância da comparação de árvore (transformação local, cor, energia): float32 contra float32 da mesma conta.</summary>
    private const double TreeTolerance = 1e-5;

    private static FieldInfo F(string name) => typeof(Game).GetField(name, Any) ?? throw new MissingFieldException("Game", name);

    private static object? Get(Node game, string name) => F(name).GetValue(game);

    private static T? Read<T>(object from, string field) => (T?)from.GetType().GetField(field, Any)?.GetValue(from);

    private static Godot.Collections.Dictionary Guard(Func<Godot.Collections.Dictionary> body)
    {
        try { return body(); }
        catch (Exception e)
        {
            var inner = e is TargetInvocationException { InnerException: { } cause } ? cause : e;
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = inner.GetType().Name + ": " + inner.Message };
        }
    }

    private static Godot.Collections.Array Xyz(Vec3 v) => new() { v.X, v.Y, v.Z };

    private static Godot.Collections.Array Texts(IEnumerable<string> lines)
    {
        var list = new Godot.Collections.Array();
        foreach (var line in lines) list.Add(line);
        return list;
    }

    /// <summary>Antes de abrir a cena do jogo: Lorencia e o cavaleiro.</summary>
    public void Setup()
    {
        GameSession.MapId = 1;
        GameSession.ActiveCharacterClass = (byte)CharacterClass.DarkKnight;
    }

    // ---- a chave e a tabela -------------------------------------------------------------------------------------------------

    /// <summary>A chave como o jogo a leu (só MU_HABILIDADE_COMPOSTA=1 ou --habilidade-composta ligam).</summary>
    public bool Enabled() => SkillEffectTable.Enabled;

    public string Quality() => GraphicsSettings.Level.Name;

    /// <summary>
    /// O que a tabela tem agora, SEM provocar leitura: quantas vezes a pasta foi lida, quantos efeitos compostos foram
    /// montados, as habilidades aceitas, os avisos (cada um foi um aviso no log), as quebradas e o que ficou de fora.
    /// </summary>
    public Godot.Collections.Dictionary Table()
    {
        var skills = new Godot.Collections.Dictionary();
        foreach (var (id, file) in SkillEffectTable.Skills) skills[id] = file;
        var broken = new Godot.Collections.Array();
        foreach (var id in SkillEffectTable.Broken) broken.Add(id);
        return new Godot.Collections.Dictionary
        {
            ["ligada"] = SkillEffectTable.Enabled, ["pasta_do_jogo"] = SkillEffectTable.Folder, ["leituras"] = SkillEffectTable.LoadCount,
            ["montados"] = SkillEffectTable.PlayCount, ["habilidades"] = skills, ["avisos"] = Texts(SkillEffectTable.LastNotes),
            ["quebradas"] = broken, ["de_fora"] = Texts(SkillEffectTable.LeftOut),
            ["versao_menor_do_leitor"] = EffectComposition.MinorVersion,
        };
    }

    /// <summary>Faz o jogo ler as composições de habilidade desta pasta (vazio = a pasta do jogo), na próxima consulta com a chave ligada.</summary>
    public void UseFolder(string folder) => SkillEffectTable.Reload(folder.Length == 0 ? null : folder);

    /// <summary>
    /// AS PASTAS DE TESTE, derivadas de uma composição de habilidade (<paramref name="source"/>: caminho de um
    /// &lt;id&gt;.json; vazio = o do jogo, res://Assets/Efeitos/Habilidades/&lt;skillId&gt;.json), dentro de
    /// <paramref name="outDir"/>: <c>habilidades</c> (o arquivo como veio), <c>habilidades_corrompido</c> (o texto
    /// cortado ao meio: JSON inválido), <c>habilidades_sem_arquivo</c> (pasta vazia) e <c>habilidades_ancora</c> (a
    /// âncora da primeira peça ligada passa a ser um osso que o herói não tem: o leitor aceita o arquivo, e na montagem a
    /// âncora não resolve e o efeito não monta).
    /// Não são dados do jogo: ficam na pasta de saída do teste (use uma pasta de saída nova: nada é apagado aqui, e a
    /// pasta "sem arquivo" só vale vazia; se tiver um .json, o teste recusa). Devolve { ok, erro, pastas, ancora_quebrada, origem, sha256 }.
    /// </summary>
    public Godot.Collections.Dictionary Derive(string source, int skillId, string outDir) => Guard(() =>
    {
        var from = source.Length > 0 ? source : $"{SkillEffectTable.Folder}/{skillId}.json";
        var text = Godot.FileAccess.GetFileAsString(from);
        if (text.Length == 0) throw new FileNotFoundException($"não li a composição de teste ({from}): o arquivo não existe ou está vazio");
        var file = skillId + ".json";
        string Sub(string name)
        {
            var dir = Path.Combine(outDir, name).Replace('\\', '/');
            Directory.CreateDirectory(dir);
            return dir;
        }
        var utf8 = new System.Text.UTF8Encoding(false);
        var (good, cut, none, anchor) = (Sub("habilidades"), Sub("habilidades_corrompido"), Sub("habilidades_sem_arquivo"), Sub("habilidades_ancora"));
        if (Directory.GetFiles(none, "*.json").Length > 0) throw new InvalidOperationException($"a pasta de teste \"sem arquivo\" não está vazia ({none}): use uma pasta de saída nova");
        File.WriteAllText(Path.Combine(good, file), text, utf8);
        File.WriteAllText(Path.Combine(cut, file), text[..(text.Length / 2)], utf8);

        var c = JsonNode.Parse(text)!.AsObject();
        var piece = c["trilhas"]!.AsArray().FirstOrDefault(t => (string?)t!["bloco"] == "peca" && t["ligado"]?.GetValueKind() == System.Text.Json.JsonValueKind.True)
            ?? throw new InvalidOperationException("a composição de teste não tem peça ligada");
        var anchorId = (string?)piece["onde"]?["ancora"] ?? throw new InvalidOperationException("a primeira peça ligada não tem onde.ancora");
        var broken = c["ancoras"]!.AsArray().FirstOrDefault(a => (string?)a!["id"] == anchorId)?.AsObject()
            ?? throw new InvalidOperationException($"a composição de teste não tem a âncora {anchorId}");
        // um osso que o esqueleto do herói não tem: o arquivo é válido para o leitor, e só na montagem, com o herói, a âncora não resolve
        broken["tipo"] = "osso";
        broken["osso"] = MissingBone;
        File.WriteAllText(Path.Combine(anchor, file), c.ToJsonString(), utf8);

        var sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(utf8.GetBytes(text))).ToLowerInvariant();
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["origem"] = from, ["sha256"] = sha, ["ancora_quebrada"] = anchorId,
            ["pastas"] = new Godot.Collections.Dictionary { ["boa"] = good, ["corrompido"] = cut, ["sem_arquivo"] = none, ["ancora"] = anchor },
        };
    });

    // ---- monstros, mãos e o golpe -----------------------------------------------------------------------------------------

    private static IDictionary MonstersOf(Node game) => (IDictionary)Get(game, "_monsters")!;

    private static MonsterState StateOf(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    private static Vector3 PositionOf(object monster) => (Vector3)monster.GetType().GetProperty("Position")!.GetValue(monster)!;

    public Godot.Collections.Array Monsters(Node game)
    {
        var list = new Godot.Collections.Array();
        foreach (DictionaryEntry entry in MonstersOf(game))
        {
            var s = StateOf(entry.Value!);
            list.Add(new Godot.Collections.Dictionary { ["id"] = s.SpawnId, ["alive"] = s.Alive, ["dormant"] = s.Dormant, ["at"] = PositionOf(entry.Value!) });
        }
        return list;
    }

    /// <summary>O osso da âncora quebrada da pasta de teste <c>habilidades_ancora</c>: nenhum esqueleto do jogo o tem.</summary>
    private const string MissingBone = "osso_que_nao_existe";

    /// <summary>A vida que o <see cref="Place"/> dá ao monstro de prova, para ele não morrer no teste.</summary>
    public const int ProofHp = 999999;

    /// <summary>
    /// Põe o monstro neste ponto do mundo (casa e posição, como o servidor mandaria), quieto, sem atacar e com a vida
    /// cheia de prova (<see cref="ProofHp"/>). Uma vez, antes do golpe.
    /// </summary>
    public void Place(Node game, int id, Vector3 world)
    {
        Hold(game, id, world);
        var all = MonstersOf(game);
        if (all.Contains(id)) (StateOf(all[id]!).Hp, StateOf(all[id]!).Alive) = (ProofHp, true);
    }

    /// <summary>
    /// Segura o monstro no ponto, sem mexer na vida dele (o roteiro lê a vida para saber se o dano do golpe saiu). O
    /// roteiro chama a cada quadro do caso, para o alvo não sair do lugar entre o lançamento e o acerto.
    /// CONGELADO (FrozenFor, o estado do próprio jogo: "congelado não anda nem ataca", MonsterBrain.Step): sem isso o
    /// cérebro do monstro, que roda no quadro DEPOIS desta chamada, acha o herói de novo (o alvo zerado aqui é
    /// procurado outra vez) e, com ele fora do alcance de ataque (14 unidades = 1,68 m), dá um passo de perseguição por
    /// quadro: 25 unidades/s × 1/60 s × 0,12 m = 5 cm, que o desenho do monstro acompanha. O alvo ficava 5 cm mais
    /// perto do que o pedido a 2,0 e a 3,0 m (e certo a 1,6 m, dentro do alcance). O cliente não desenha o congelado.
    /// </summary>
    public void Hold(Node game, int id, Vector3 world)
    {
        var all = MonstersOf(game);
        if (!all.Contains(id)) return;
        var at = (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { world })!;
        var s = StateOf(all[id]!);
        (s.HomeX, s.HomeY, s.X, s.Y, s.WanderX, s.WanderY) = (at.X, at.Y, at.X, at.Y, at.X, at.Y);
        (s.Target, s.Returning, s.Moving, s.StuckFor) = (null, false, false, 0);
        (s.WanderIn, s.AttackIn, s.FrozenFor) = (1e6, 1e6, 1e6);
    }

    /// <summary>Onde o jogo desenha o monstro agora (os pés; é o ponto que o golpe usa como alvo) e a vida dele.</summary>
    public Godot.Collections.Dictionary Monster(Node game, int id)
    {
        var all = MonstersOf(game);
        if (!all.Contains(id)) return new Godot.Collections.Dictionary { ["ok"] = false };
        return new Godot.Collections.Dictionary { ["ok"] = true, ["at"] = PositionOf(all[id]!), ["hp"] = StateOf(all[id]!).Hp };
    }

    /// <summary>Adormece um monstro, para ele não entrar na conta.</summary>
    public void Sleep(Node game, int id)
    {
        var all = MonstersOf(game);
        if (all.Contains(id)) StateOf(all[id]!).SetDormant(true);
    }

    public void Stop(Node game)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, null);
    }

    public void Heal(Node game)
    {
        var stats = Get(game, "_stats")!;
        var max = (int)stats.GetType().GetProperty("MaxHp")!.GetValue(stats)!;
        stats.GetType().GetMethod("SetHp")!.Invoke(stats, new object[] { max, max });
    }

    public bool InTown(Node game) => (bool)typeof(Game).GetProperty("InTown", Any)!.GetValue(game)!;

    /// <summary>
    /// Põe nas mãos do herói os itens dados (0 = mão vazia), direto no inventário offline, e reaplica o inventário pelo
    /// caminho do jogo (o mesmo do AjudanteRastroAtaque). Devolve { ok, erro, direita_visivel, cavaleiro }.
    /// </summary>
    public Godot.Collections.Dictionary Hands(Node game, int right, int left) => Guard(() =>
    {
        if (Get(game, "_offlineInventory") is not OfflineInventory inv)
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o jogo não está no modo desconectado" };
        var items = Read<List<InventoryItemData>>(inv, "_items")!;
        items.RemoveAll(i => i.EquippedSlot == Slots.Weapon || i.EquippedSlot == Slots.Shield);
        var make = typeof(OfflineInventory).GetMethod("Make", Any)!;
        if (right > 0) items.Add((InventoryItemData)make.Invoke(null, new object[] { right, Slots.Weapon, -1, -1, 1 })!);
        if (left > 0) items.Add((InventoryItemData)make.Invoke(null, new object[] { left, Slots.Shield, -1, -1, 1 })!);
        Func<System.Threading.Tasks.Task<(bool Success, string Message, InventoryData Inventory)>> refresh = () => inv.GetAsync();
        var task = (System.Threading.Tasks.Task<bool>)typeof(Game).GetMethod("RunInventoryActionAsync", Any)!.Invoke(game, new object[] { refresh, false })!;
        var sword = Get(game, "_sword") as Node3D;
        var ok = task.IsCompleted && task.Result;
        var result = new Godot.Collections.Dictionary
        {
            ["ok"] = ok, ["direita_visivel"] = sword is not null && sword.IsVisibleInTree(), ["cavaleiro"] = Get(game, "_gear") is HeroGearView,
        };
        if (!ok) result["erro"] = "o jogo não reaplicou o inventário na hora";
        return result;
    });

    /// <summary>
    /// O clipe que o jogo toca para a habilidade neste herói: o que ela pede (AnimationRules.SkillClip) ou, se o herói
    /// não o tem, o substituto que o PlayAction acha (AnimationRules.Fallback). Vazio se o jogo não tem a habilidade.
    /// </summary>
    public string SkillClip(Node game, int skillId)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var s)) return "";
        string? name = AnimationRules.SkillClip(s);
        if (Get(game, "_anim") is not AnimationPlayer anim) return name;
        while (name is not null && !anim.HasAnimation(name)) name = AnimationRules.Fallback(name);
        return name ?? "";
    }

    /// <summary>
    /// Usa o golpe de alvo único no monstro pela função do jogo (CastSingleAsync: clipe, rastro, espera do acerto, efeito,
    /// dano desconectado), sem a conferência de distância, de recarga e de MP (essas são do botão, não do golpe).
    /// </summary>
    public Godot.Collections.Dictionary Cast(Node game, int skillId, int monsterId) => Guard(() =>
    {
        var all = MonstersOf(game);
        if (!all.Contains(monsterId)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o monstro de prova sumiu" };
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"o jogo não tem a habilidade {skillId}" };
        F("_skillInFlight").SetValue(game, false);
        typeof(Game).GetMethod("CastSingleAsync", Any)!.Invoke(game, new object[] { skill, all[monsterId]! });
        return new Godot.Collections.Dictionary { ["ok"] = true };
    });

    /// <summary>O golpe neste quadro: clipe tocado, ponto, duração, velocidade, se a habilidade ainda está em voo e se o herói morreu.</summary>
    public Godot.Collections.Dictionary State(Node game)
    {
        var anim = Get(game, "_anim") as AnimationPlayer;
        var playing = anim is not null && anim.IsPlaying();
        return new Godot.Collections.Dictionary
        {
            ["tocando"] = playing, ["clipe"] = playing ? (string)anim!.CurrentAnimation : "",
            ["ponto_s"] = playing ? anim!.CurrentAnimationPosition : 0.0, ["duracao_s"] = playing ? anim!.CurrentAnimationLength : 0.0,
            ["velocidade"] = anim?.SpeedScale ?? 0f, ["em_voo"] = (bool)Get(game, "_skillInFlight")!, ["morto"] = (bool)Get(game, "_dead")!,
        };
    }

    // ---- o que ficou em cena ----------------------------------------------------------------------------------------------

    private static bool Live(Node n) => IsInstanceValid(n) && !n.IsQueuedForDeletion();

    private static void Walk(Node from, Action<Node> visit)
    {
        if (!Live(from)) return;
        visit(from);
        foreach (var child in from.GetChildren()) Walk(child, visit);
    }

    private static VfxNode? HandRoot(Node game) =>
        game.GetChildren().OfType<VfxNode>().FirstOrDefault(r => Live(r) && r.Name.ToString().Contains(HandRootMark, StringComparison.Ordinal));

    private ComposedSkillEffect? Conductor()
    {
        ComposedSkillEffect? found = null;
        Walk(GetTree().Root, n => found ??= n as ComposedSkillEffect);
        return found;
    }

    /// <summary>
    /// O censo do quadro, lido da cena (nós que não estão marcados para sair): as raízes do golpe feito à mão, os nós
    /// compostos (condutores, peças, rajadas, clarões e fitas compostas, na árvore inteira), os rastros de arma do jogo
    /// (um id por nó, para contar quantos nasceram no golpe), os contadores de vazamento e, se houver, o relógio do
    /// condutor e o da raiz feita à mão.
    /// </summary>
    public Godot.Collections.Dictionary Scene(Node game)
    {
        int conductors = 0, pieces = 0, bursts = 0, flashes = 0, ribbons = 0;
        Walk(GetTree().Root, n =>
        {
            switch (n)
            {
                case ComposedSkillEffect: conductors++; break;
                case ComposedPieceView: pieces++; break;
                case ComposedBurstView: bursts++; break;
                case ComposedFlashView: flashes++; break;
                case ComposedTrailMesh: ribbons++; break;
            }
        });
        var roots = new Godot.Collections.Array();
        foreach (var r in game.GetChildren().OfType<VfxNode>().Where(r => Live(r) && r.Name.ToString().Contains(HandRootMark, StringComparison.Ordinal))) roots.Add(r.Name.ToString());
        var trails = new Godot.Collections.Array();
        foreach (var t in game.GetChildren().OfType<WeaponTrail>().Where(Live)) trails.Add(t.GetInstanceId().ToString());
        var result = new Godot.Collections.Dictionary
        {
            ["raizes_a_mao"] = roots, ["rastros"] = trails,
            ["compostos"] = new Godot.Collections.Dictionary
            {
                ["condutores"] = conductors, ["pecas"] = pieces, ["rajadas"] = bursts, ["claroes"] = flashes, ["fitas_compostas"] = ribbons,
                ["total"] = conductors + pieces + bursts + flashes + ribbons,
            },
            ["vfx_vivos"] = VfxNode.Live, ["condutores_vivos"] = ComposedSkillEffect.Live,
        };
        if (Conductor() is { } c)
            result["condutor"] = new Godot.Collections.Dictionary
            {
                ["habilidade"] = c.SkillId, ["tempo_real_s"] = c.Elapsed, ["t_clipe_s"] = c.ClipTime, ["velocidade"] = c.StrikeSpeed, ["duracao_do_clipe_s"] = c.ClipDuration,
                ["fim_s"] = c.End, ["alvo"] = new Godot.Collections.Array { c.Target.Distance, c.Target.Lateral },
                ["montado"] = new Godot.Collections.Dictionary { ["pecas"] = c.Mounted.Pieces, ["rajadas"] = c.Mounted.Bursts, ["claroes"] = c.Mounted.Flashes },
                ["filhos"] = c.GetChildCount(),
            };
        if (HandRoot(game) is { } hand)
            result["raiz_a_mao"] = new Godot.Collections.Dictionary { ["nome"] = hand.Name.ToString(), ["idade_s"] = hand.Age, ["vida_s"] = hand.Life, ["filhos"] = hand.GetChildCount() };
        return result;
    }

    private static Node3D HeroOf(Node game) => game.GetNode<Node3D>("Player/Model/" + SkillEffectTable.HeroNode);

    /// <summary>
    /// A cauda e a ponta de uma lança no mundo, pelo NÓ: os dois extremos da caixa da malha no eixo mais comprido dela
    /// (no centro dos outros dois), levados pelo GlobalTransform. A mesma conta dos dois lados (a malha é a mesma fábrica).
    /// </summary>
    private static (Vector3 Tail, Vector3 Tip)? LanceEnds(MeshInstance3D node)
    {
        if (node.Mesh is not { } mesh) return null;
        var box = mesh.GetAabb();
        var axis = box.Size.X >= box.Size.Y && box.Size.X >= box.Size.Z ? 0 : box.Size.Y >= box.Size.Z ? 1 : 2;
        var (tail, tip) = (box.GetCenter(), box.GetCenter());
        tail[axis] = box.Position[axis];
        tip[axis] = box.End[axis];
        var g = node.GlobalTransform;
        return (g * tail, g * tip);
    }

    /// <summary>
    /// Os quatro pontos da comparação ligada × desligada, lidos dos NÓS do efeito que está em cena e levados aos eixos do
    /// herói (+X frente, +Y alto, +Z direita; origem nos pés): a cauda e a ponta da lança, o centro da marca e o centro do
    /// pulso, com o visível de cada peça e a idade do efeito (o tempo real do condutor, ou a idade da raiz feita à mão).
    /// Mais a cauda e a ponta do RAIO-X da lança (lacuna L2: medida sem referência), quando ele existe.
    /// <c>lado</c>: "composto", "a_mao" ou "" (nenhum efeito em cena). Só vale para a Estocada (ids lanca, marca, pulso).
    /// </summary>
    public Godot.Collections.Dictionary Points(Node game, int monsterId) => Guard(() =>
    {
        var space = new CompositionSpace(HeroOf(game));
        MeshInstance3D? lance, mark, pulse, ghost;
        string side;
        double age;
        if (Conductor() is { } conductor)
        {
            var views = conductor.GetChildren().OfType<ComposedPieceView>().Where(Live).ToList();
            (side, age) = ("composto", conductor.Elapsed);
            (lance, mark, pulse) = (views.FirstOrDefault(v => v.PieceId == "lanca"), views.FirstOrDefault(v => v.PieceId == "marca"), views.FirstOrDefault(v => v.PieceId == "pulso"));
            ghost = views.FirstOrDefault(v => v.PieceId == "lanca_xray"); // na composição o raio-x da lança é uma peça à parte
        }
        else if (HandRoot(game) is { } hand)
        {
            MeshInstance3D? At(int i) => i < hand.GetChildCount() ? hand.GetChild(i) as MeshInstance3D : null;
            (side, age) = ("a_mao", hand.Age);
            (lance, mark, pulse) = (At(HandLance), At(HandMark), At(HandPulse));
            // no feito à mão o raio-x é a filha "Xray" da lança (Vfx.XrayPiece); curta demais, a lança não tem raio-x
            ghost = lance?.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(n => n.Name == "Xray");
        }
        else return new Godot.Collections.Dictionary { ["ok"] = true, ["lado"] = "" };

        var result = new Godot.Collections.Dictionary { ["ok"] = true, ["lado"] = side, ["idade_s"] = age };
        var visible = new Godot.Collections.Dictionary();
        if (lance is not null && LanceEnds(lance) is { } ends)
        {
            result["lanca_cauda"] = Xyz(space.FromWorld(ends.Tail));
            result["lanca_ponta"] = Xyz(space.FromWorld(ends.Tip));
            visible["lanca"] = lance.IsVisibleInTree();
        }
        result["lanca_xray_existe"] = ghost is not null;
        if (ghost is not null && LanceEnds(ghost) is { } faint)
        {
            result["lanca_xray_cauda"] = Xyz(space.FromWorld(faint.Tail));
            result["lanca_xray_ponta"] = Xyz(space.FromWorld(faint.Tip));
            visible["lanca_xray"] = ghost.IsVisibleInTree();
        }
        if (mark is not null) { result["marca_centro"] = Xyz(space.FromWorld(mark.GlobalPosition)); visible["marca"] = mark.IsVisibleInTree(); }
        if (pulse is not null) { result["pulso_centro"] = Xyz(space.FromWorld(pulse.GlobalPosition)); visible["pulso"] = pulse.IsVisibleInTree(); }
        result["visivel"] = visible;
        var all = MonstersOf(game);
        if (all.Contains(monsterId))
        {
            var target = space.FromWorld(PositionOf(all[monsterId]!));
            result["alvo"] = Xyz(target);
            result["distancia_do_alvo_m"] = Math.Sqrt(target.X * target.X + target.Z * target.Z);
        }
        return result;
    });

    /// <summary>
    /// A FALHA PASSAGEIRA, pela entrada do jogo chamada direto: <paramref name="times"/> chamadas de
    /// SkillEffectTable.TryPlay com o modelo do herói e SEM AnimationPlayer (falta algo do herói: não é defeito da
    /// composição). Com a chave ligada tem de devolver falso sempre, dar UM aviso (por habilidade e por motivo, não por
    /// chamada), NÃO marcar a habilidade como quebrada e não deixar nó em cena; com ela desligada, devolver falso sem ler
    /// nada. Não toca efeito nenhum (quem tocaria o feito à mão é o jogo, que aqui não é quem chama).
    /// Devolve { ok, erro, devolveu, algum_verdadeiro, aceita, avisos, textos, quebrada, condutores_vivos, leituras }.
    /// </summary>
    public Godot.Collections.Dictionary TransientProbe(Node game, int skillId, int monsterId, int times) => Guard(() =>
    {
        var all = MonstersOf(game);
        if (!all.Contains(monsterId)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o monstro de prova sumiu" };
        var model = (Node3D)Get(game, "_model")!;
        var target = PositionOf(all[monsterId]!);
        var returned = new Godot.Collections.Array();
        var any = false;
        for (var i = 0; i < times; i++)
        {
            var mounted = SkillEffectTable.TryPlay(game, skillId, model, null, target);
            returned.Add(mounted);
            any |= mounted;
        }
        return new Godot.Collections.Dictionary
        {
            ["ok"] = true, ["devolveu"] = returned, ["algum_verdadeiro"] = any, ["aceita"] = SkillEffectTable.Skills.ContainsKey(skillId),
            ["avisos"] = SkillEffectTable.LastNotes.Count, ["textos"] = Texts(SkillEffectTable.LastNotes), ["quebrada"] = SkillEffectTable.Broken.Contains(skillId),
            ["condutores_vivos"] = ComposedSkillEffect.Live, ["leituras"] = SkillEffectTable.LoadCount,
        };
    });

    // ---- a árvore do efeito feito à mão contra a de referência ------------------------------------------------------------------

    private static string MaterialText(Material? m)
    {
        if (m is null) return "nenhum";
        if (m is not ShaderMaterial { Shader: { } shader } s) return m.GetClass();
        string P(string name) => s.GetShaderParameter(name) is { VariantType: not Variant.Type.Nil } v ? v.ToString() : "-";
        return $"{Path.GetFileNameWithoutExtension(shader.ResourcePath)}(edge_soft {P("edge_soft")}, core_white {P("core_white")}, tip_boost {P("tip_boost")}, color {P("color")})";
    }

    private static string MeshText(Mesh? m) => m is null ? "nenhuma" : $"{m.GetClass()} caixa {m.GetAabb().Position} + {m.GetAabb().Size}";

    private static bool SameMesh(Mesh? a, Mesh? b) =>
        ReferenceEquals(a, b) || (a is not null && b is not null && (a.GetInstanceId() == b.GetInstanceId()
            || (a.GetClass() == b.GetClass() && a.GetAabb().Position.DistanceTo(b.GetAabb().Position) <= TreeTolerance && a.GetAabb().Size.DistanceTo(b.GetAabb().Size) <= TreeTolerance)));

    private static bool SameMaterial(Material? a, Material? b) =>
        ReferenceEquals(a, b) || (a is not null && b is not null && (a.GetInstanceId() == b.GetInstanceId() || MaterialText(a) == MaterialText(b)));

    private static double Gap(Transform3D a, Transform3D b) =>
        new[] { a.Origin.DistanceTo(b.Origin), a.Basis.X.DistanceTo(b.Basis.X), a.Basis.Y.DistanceTo(b.Basis.Y), a.Basis.Z.DistanceTo(b.Basis.Z) }.Max();

    /// <summary>Nome que o motor gerou sozinho (o nó entrou na cena sem nome): começa com "@".</summary>
    private static bool EngineNamed(string name) => name.StartsWith('@');

    /// <summary>A conta da comparação de árvore: parâmetros por instância sem comparar, nomes comparados e nomes gerados pelo motor.</summary>
    private sealed class Tally
    {
        public int Skipped, NamesCompared, NamesGenerated;
    }

    /// <summary>
    /// Compara dois nós e os filhos, na ordem: classe, nome (só o nome DADO PELO CÓDIGO: o que o motor gera sozinho
    /// começa com "@" e traz um contador, "@MeshInstance3D@3528", e nunca bate entre duas instâncias; desse vale a
    /// classe, que já foi comparada. Um nome gerado de um lado e dado do outro é diferença. O da raiz é conferido à
    /// parte, contra o nome que o Vfx.Spawn dá), visível, transformação (a da raiz no mundo, as dos filhos no pai), malha e material (o mesmo recurso, ou
    /// iguais em classe, caixa, shader e parâmetros), os parâmetros por instância tint, fade e reveal (quando os dois nós
    /// os têm definidos: o motor devolve nulo para o que o nó nunca definiu até ligá-lo ao material), a luz (cor, alcance
    /// e energia) e a configuração das partículas (não a posição delas em voo, que é sorteio). Devolve quantos nós comparou.
    /// </summary>
    private static int Compare(Node a, Node b, string path, bool root, List<string> diffs, Tally tally)
    {
        void Diff(string what, object? x, object? y) => diffs.Add($"{path}: {what}: no jogo {x}, na referência {y}");
        if (a.GetClass() != b.GetClass()) { Diff("classe", a.GetClass(), b.GetClass()); return 1; }
        if (!root)
        {
            var (mine, theirs) = (a.Name.ToString(), b.Name.ToString());
            if (EngineNamed(mine) && EngineNamed(theirs)) tally.NamesGenerated++; // os dois gerados pelo motor: vale a classe, conferida acima
            else
            {
                tally.NamesCompared++;
                if (mine != theirs) Diff("nome", mine, theirs);
            }
        }
        if (a is Node3D x && b is Node3D y)
        {
            if (x.Visible != y.Visible) Diff("visível", x.Visible, y.Visible);
            var gap = root ? Gap(x.GlobalTransform, y.GlobalTransform) : Gap(x.Transform, y.Transform);
            if (gap > TreeTolerance) Diff(root ? "transformação no mundo" : "transformação no pai", root ? x.GlobalTransform : x.Transform, root ? y.GlobalTransform : y.Transform);
        }
        if (a is GeometryInstance3D ga && b is GeometryInstance3D gb)
        {
            if (!SameMaterial(ga.MaterialOverride, gb.MaterialOverride)) Diff("material", MaterialText(ga.MaterialOverride), MaterialText(gb.MaterialOverride));
            foreach (var name in new[] { "tint", "fade", "reveal" })
            {
                var (p, q) = (ga.GetInstanceShaderParameter(name), gb.GetInstanceShaderParameter(name));
                if (p.VariantType == Variant.Type.Nil || q.VariantType == Variant.Type.Nil) { tally.Skipped++; continue; }
                var same = p.VariantType == Variant.Type.Color && q.VariantType == Variant.Type.Color
                    ? new[] { Math.Abs(p.AsColor().R - q.AsColor().R), Math.Abs(p.AsColor().G - q.AsColor().G), Math.Abs(p.AsColor().B - q.AsColor().B), Math.Abs(p.AsColor().A - q.AsColor().A) }.Max() <= TreeTolerance
                    : Math.Abs(p.AsDouble() - q.AsDouble()) <= TreeTolerance;
                if (!same) Diff(name + " da instância", p, q);
            }
        }
        if (a is MeshInstance3D ma && b is MeshInstance3D mb && !SameMesh(ma.Mesh, mb.Mesh)) Diff("malha", MeshText(ma.Mesh), MeshText(mb.Mesh));
        if (a is OmniLight3D la && b is OmniLight3D lb)
        {
            if (Math.Abs(la.OmniRange - lb.OmniRange) > TreeTolerance) Diff("alcance da luz", la.OmniRange, lb.OmniRange);
            if (Math.Abs(la.LightEnergy - lb.LightEnergy) > TreeTolerance) Diff("energia da luz", la.LightEnergy, lb.LightEnergy);
            if (!la.LightColor.IsEqualApprox(lb.LightColor)) Diff("cor da luz", la.LightColor, lb.LightColor);
        }
        if (a is CpuParticles3D pa && b is CpuParticles3D pb)
        {
            if (pa.Amount != pb.Amount) Diff("partículas: quantidade", pa.Amount, pb.Amount);
            if (Math.Abs(pa.Lifetime - pb.Lifetime) > TreeTolerance) Diff("partículas: vida", pa.Lifetime, pb.Lifetime);
            if (pa.OneShot != pb.OneShot) Diff("partículas: de uma vez", pa.OneShot, pb.OneShot);
            if (Math.Abs(pa.Explosiveness - pb.Explosiveness) > TreeTolerance) Diff("partículas: explosão", pa.Explosiveness, pb.Explosiveness);
            if (pa.Direction.DistanceTo(pb.Direction) > TreeTolerance) Diff("partículas: direção", pa.Direction, pb.Direction);
            if (Math.Abs(pa.Spread - pb.Spread) > TreeTolerance) Diff("partículas: abertura", pa.Spread, pb.Spread);
            if (Math.Abs(pa.InitialVelocityMin - pb.InitialVelocityMin) > TreeTolerance || Math.Abs(pa.InitialVelocityMax - pb.InitialVelocityMax) > TreeTolerance)
                Diff("partículas: velocidade", $"{pa.InitialVelocityMin} a {pa.InitialVelocityMax}", $"{pb.InitialVelocityMin} a {pb.InitialVelocityMax}");
            if (pa.Gravity.DistanceTo(pb.Gravity) > TreeTolerance) Diff("partículas: gravidade", pa.Gravity, pb.Gravity);
            if (!SameMesh(pa.Mesh, pb.Mesh)) Diff("partículas: malha", MeshText(pa.Mesh), MeshText(pb.Mesh));
        }
        var count = 1;
        var (ca, cb) = (a.GetChildren(), b.GetChildren());
        if (ca.Count != cb.Count) Diff("número de filhos", ca.Count, cb.Count);
        for (var i = 0; i < Math.Min(ca.Count, cb.Count); i++) count += Compare(ca[i], cb[i], $"{path}/{i}", false, diffs, tally);
        return count;
    }

    private static void Outline(Node n, string path, Godot.Collections.Array into)
    {
        var line = $"{path} {n.GetClass()} \"{n.Name}\"";
        if (n is MeshInstance3D m) line += $" malha {MeshText(m.Mesh)}; material {MaterialText(m.MaterialOverride)}";
        if (n is OmniLight3D l) line += $" luz alcance {l.OmniRange}";
        if (n is CpuParticles3D p) line += $" partículas {p.Amount} x {p.Lifetime} s; material {MaterialText(p.MaterialOverride)}";
        into.Add(line);
        var i = 0;
        foreach (var child in n.GetChildren()) Outline(child, $"{path}/{i++}", into);
    }

    /// <summary>
    /// A ÁRVORE do efeito feito à mão que o jogo pôs em cena contra a de REFERÊNCIA: o que o WeaponStrikeVfx.Play (que a
    /// F2-E5 não toca) monta chamado direto, agora, com os mesmos argumentos da chamada do jogo (os pés do herói, para
    /// onde ele olha, os pés do alvo, o estilo do golpe e para onde a câmera olha), levado à mesma idade pelo Tick da
    /// raiz. A referência nasce escondida do quadro (sai da cena na mesma chamada). Chamar com o herói e o alvo parados
    /// desde o acerto. Devolve { ok, erro, igual, nos, diferencas, sem_comparar_por_instancia, nomes_comparados,
    /// nomes_gerados_pelo_motor, idade_s, arvore }.
    /// </summary>
    public Godot.Collections.Dictionary Tree(Node game, int skillId, int monsterId) => Guard(() =>
    {
        if (HandRoot(game) is not { } mine) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "não há raiz do efeito feito à mão em cena" };
        var all = MonstersOf(game);
        if (!all.Contains(monsterId)) return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o monstro de prova sumiu" };
        if (typeof(Game).GetMethod("StrikeStyleOf", Any)!.Invoke(null, new object[] { skillId }) is not StrikeStyle style)
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = $"a habilidade {skillId} não tem golpe de arma feito à mão (StrikeStyleOf)" };
        var player = (Node3D)Get(game, "_player")!;
        var camera = (Camera3D)Get(game, "_camera")!;
        var forward = (Vector3)typeof(Game).GetProperty("HeroForward", Any)!.GetValue(game)!;
        var reference = WeaponStrikeVfx.Play(game, player.GlobalPosition, forward, PositionOf(all[monsterId]!), style, -camera.GlobalTransform.Basis.Z);
        try
        {
            var age = mine.Age;
            reference.Tick?.Invoke(reference, age);
            var diffs = new List<string>();
            var tally = new Tally();
            // o nome da raiz: o que o Vfx.Spawn dá (a segunda raiz com o mesmo nome o motor renomeia: não se compara com a da referência)
            var rootName = Vfx.Prefix + HandRootMark + style.Name;
            tally.NamesCompared++;
            if (mine.Name.ToString() != rootName) diffs.Add($"raiz: nome: no jogo {mine.Name}, esperado {rootName}");
            var nodes = Compare(mine, reference, "raiz", true, diffs, tally);
            var outline = new Godot.Collections.Array();
            Outline(mine, "raiz", outline);
            return new Godot.Collections.Dictionary
            {
                ["ok"] = true, ["igual"] = diffs.Count == 0, ["nos"] = nodes, ["diferencas"] = Texts(diffs), ["sem_comparar_por_instancia"] = tally.Skipped,
                ["nomes_comparados"] = tally.NamesCompared, ["nomes_gerados_pelo_motor"] = tally.NamesGenerated,
                ["idade_s"] = age, ["tolerancia"] = TreeTolerance, ["arvore"] = outline, ["filhos_de_malha_esperados"] = HandMeshes,
            };
        }
        finally
        {
            reference.Finish();
        }
    });
}
