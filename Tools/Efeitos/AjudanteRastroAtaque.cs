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
/// SÓ DE TESTE (VFX, 2026-12-10: rastro da espada no ataque normal). Não faz parte do jogo: fica em Tools/Efeitos/ e é
/// copiado para Client/Scripts só na cópia de teste, para o roteiro rastro_ataque_jogo.gd conferir, DENTRO do jogo
/// desconectado, as fitas que o ataque normal liga. O golpe sai pelo caminho do jogo (alvo de ataque → TryAttack →
/// PlayAttack → StartAttackTrails); aqui só se põe o estado que o servidor ou o jogador poriam (o que está nas mãos,
/// onde está o monstro, o clique) e se lê o que ficou em cena.
/// Não depende dos outros ajudantes de teste (cada um é de um trabalho e muda no ritmo dele).
/// </summary>
public partial class AjudanteRastroAtaque : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static FieldInfo F(string name) => typeof(Game).GetField(name, Any) ?? throw new MissingFieldException("Game", name);

    private static object? Get(Node game, string name) => F(name).GetValue(game);

    private static T? Read<T>(object from, string field) => (T?)from.GetType().GetField(field, Any)?.GetValue(from);

    /// <summary>Antes de abrir a cena do jogo: Lorencia e o cavaleiro (o modelo que tem as posturas das armas).</summary>
    public void Setup()
    {
        GameSession.MapId = 1;
        GameSession.ActiveCharacterClass = (byte)CharacterClass.DarkKnight;
    }

    // ---- a tabela de rastros ---------------------------------------------------------------------------------------------

    /// <summary>A chave do rastro do ataque como o jogo a leu (MU_RASTRO_ATAQUE=0 ou --sem-rastro-ataque desligam).</summary>
    public bool Enabled() => AttackTrailTable.Enabled;

    /// <summary>O que o jogo leu: de onde, que clipes têm fita (e quantas) e o que ele recusou ou estranhou.</summary>
    public Godot.Collections.Dictionary Table()
    {
        var clips = new Godot.Collections.Dictionary();
        foreach (var (clip, count) in AttackTrailTable.Clips) clips[clip] = count;
        var notes = new Godot.Collections.Array();
        foreach (var note in AttackTrailTable.LastNotes) notes.Add(note);
        // F2-E0: o que os arquivos traziam além dos rastros e o jogo deixou de fora de propósito (rajadas, alvo)
        var leftOut = new Godot.Collections.Array();
        foreach (var line in AttackTrailTable.LeftOut) leftOut.Add(line);
        return new Godot.Collections.Dictionary { ["ligada"] = AttackTrailTable.Enabled, ["pasta_do_jogo"] = AttackTrailTable.Folder, ["clipes"] = clips, ["avisos"] = notes, ["de_fora"] = leftOut };
    }

    /// <summary>Faz o jogo ler as composições desta pasta (vazio = a pasta do jogo). Só nesta execução.</summary>
    public void UseFolder(string folder) => AttackTrailTable.Reload(folder.Length == 0 ? null : folder);

    /// <summary>
    /// COMPOSIÇÕES DE TESTE, para rodar antes de os dados de verdade chegarem: a partir de uma composição da bancada
    /// (a do AttackDual), grava em <paramref name="folder"/> uma para cada clipe de ataque do cavaleiro, mudando só o
    /// nome do clipe; nos clipes de uma arma a trilha da mão esquerda sai desligada, e as rajadas saem desligadas (o jogo
    /// não as usa aqui). <paramref name="end"/> &gt; 0 troca o fim da janela (para provar o corte pelo andar).
    /// Não são dados do jogo: ficam na pasta de saída do teste.
    /// </summary>
    public Godot.Collections.Dictionary DeriveCompositions(string sourceFile, string folder, double end)
    {
        try
        {
            var text = File.ReadAllText(sourceFile);
            Directory.CreateDirectory(folder);
            var files = new Godot.Collections.Array();
            foreach (var (clip, played, dual) in new[]
            {
                ("AttackDual", "Attack", true), ("AttackDual2", "Attack2", true), ("Attack", "Attack", false),
                ("Attack2", "Attack2", false), ("Attack2H", "Attack", false), ("Attack2H2", "Attack2", false),
            })
            {
                var c = JsonNode.Parse(text)!.AsObject();
                c["clipe"] = clip;
                c["nome"] = "teste_" + clip;
                c["nome_no_jogo"] = played;
                var left = c["ancoras"]!.AsArray().Where(a => (string?)a!["tipo"] == "arma" && (string?)a["arma"] == "esquerda")
                    .Select(a => (string?)a!["id"]).ToHashSet();
                foreach (var t in c["trilhas"]!.AsArray())
                {
                    if ((string?)t!["bloco"] != "rastro") { t["ligado"] = false; continue; }
                    if (!dual && left.Contains((string?)t["ate"])) t["ligado"] = false;
                    if (end > 0) t["fim"]!["valor"] = end;
                }
                File.WriteAllText(Path.Combine(folder, clip + ".json"), c.ToJsonString());
                files.Add(clip + ".json");
            }
            return new Godot.Collections.Dictionary { ["ok"] = true, ["arquivos"] = files };
        }
        catch (Exception e)
        {
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = e.GetType().Name + ": " + e.Message };
        }
    }

    // ---- monstros e ordens ---------------------------------------------------------------------------------------------

    private static IDictionary MonstersOf(Node game) => (IDictionary)Get(game, "_monsters")!;

    private static MonsterState StateOf(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    public Godot.Collections.Array Monsters(Node game)
    {
        var list = new Godot.Collections.Array();
        foreach (DictionaryEntry entry in MonstersOf(game))
        {
            var s = StateOf(entry.Value!);
            var at = (Vector3)entry.Value!.GetType().GetProperty("Position")!.GetValue(entry.Value)!;
            list.Add(new Godot.Collections.Dictionary { ["id"] = s.SpawnId, ["alive"] = s.Alive, ["dormant"] = s.Dormant, ["at"] = at });
        }
        return list;
    }

    /// <summary>Põe o monstro neste ponto do mundo (casa e posição, como o servidor mandaria), quieto e sem morrer no teste.</summary>
    public void Place(Node game, int id, Vector3 world)
    {
        var all = MonstersOf(game);
        if (!all.Contains(id)) return;
        var at = (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { world })!;
        var s = StateOf(all[id]!);
        (s.HomeX, s.HomeY, s.X, s.Y, s.WanderX, s.WanderY) = (at.X, at.Y, at.X, at.Y, at.X, at.Y);
        (s.Target, s.Returning, s.Moving, s.StuckFor) = (null, false, false, 0);
        (s.Hp, s.Alive) = (999999, true);
    }

    /// <summary>Adormece um monstro, para ele não entrar na conta.</summary>
    public void Sleep(Node game, int id)
    {
        var all = MonstersOf(game);
        if (all.Contains(id)) StateOf(all[id]!).SetDormant(true);
    }

    /// <summary>O clique no monstro: o herói vai até ele e bate, e continua batendo, como no jogo.</summary>
    public void Attack(Node game, int id)
    {
        var all = MonstersOf(game);
        if (!all.Contains(id)) return;
        F("_moveTarget").SetValue(game, null);
        F("_attackTarget").SetValue(game, all[id]);
    }

    public void Stop(Node game)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, null);
    }

    /// <summary>O clique no chão: larga o alvo e anda até o ponto.</summary>
    public void WalkTo(Node game, Vector3 point)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, (Vector3?)point);
    }

    public void Heal(Node game)
    {
        var stats = Get(game, "_stats")!;
        var max = (int)stats.GetType().GetProperty("MaxHp")!.GetValue(stats)!;
        stats.GetType().GetMethod("SetHp")!.Invoke(stats, new object[] { max, max });
    }

    /// <summary>O herói leva um golpe: a função do jogo que mostra o dano (e toca o "Hit" só se ele estiver parado).</summary>
    public void Hurt(Node game, int damage) => typeof(Game).GetMethod("ShowPlayerHit", Any)!.Invoke(game, new object[] { damage, false });

    /// <summary>O herói morre: a função do jogo (toca o "Death").</summary>
    public void Kill(Node game)
    {
        var p = (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { ((Node3D)Get(game, "_player")!).GlobalPosition })!;
        typeof(Game).GetMethod("Die", Any)!.Invoke(game, new object[] { "Teste.", new Vector2I((int)p.X, (int)p.Y) });
    }

    public bool InTown(Node game) => (bool)typeof(Game).GetProperty("InTown", Any)!.GetValue(game)!;

    // ---- o que o herói tem nas mãos ------------------------------------------------------------------------------------

    /// <summary>
    /// Põe nas mãos do herói os itens dados (0 = mão vazia), direto no inventário offline, como o estado que o servidor
    /// mandaria, e reaplica o inventário pelo caminho do jogo (ApplyInventory → arma, escudo e postura). Não passa pelas
    /// regras de equipar (nível, força, classe): o teste é do que aparece, não de quem pode usar.
    /// Devolve o que o jogo mostra depois: { ok, direita_visivel, esquerda_arma, arco, clipes: {Attack, Attack2} }.
    /// </summary>
    public Godot.Collections.Dictionary Hands(Node game, int right, int left, int leftQuantity)
    {
        if (Get(game, "_offlineInventory") is not OfflineInventory inv)
            return new Godot.Collections.Dictionary { ["ok"] = false, ["erro"] = "o jogo não está no modo desconectado" };
        var items = Read<List<InventoryItemData>>(inv, "_items")!;
        items.RemoveAll(i => i.EquippedSlot == Slots.Weapon || i.EquippedSlot == Slots.Shield);
        var make = typeof(OfflineInventory).GetMethod("Make", Any)!;
        if (right > 0) items.Add((InventoryItemData)make.Invoke(null, new object[] { right, Slots.Weapon, -1, -1, 1 })!);
        if (left > 0) items.Add((InventoryItemData)make.Invoke(null, new object[] { left, Slots.Shield, -1, -1, Math.Max(1, leftQuantity) })!);
        Func<System.Threading.Tasks.Task<(bool Success, string Message, InventoryData Inventory)>> refresh = () => inv.GetAsync();
        var task = (System.Threading.Tasks.Task<bool>)typeof(Game).GetMethod("RunInventoryActionAsync", Any)!.Invoke(game, new object[] { refresh, false })!;
        var result = HandsNow(game);
        result["ok"] = task.IsCompleted && task.Result;
        if (!(bool)result["ok"]) result["erro"] = "o jogo não reaplicou o inventário na hora";
        return result;
    }

    /// <summary>O que o jogo mostra nas mãos agora e que clipe toca por trás de cada golpe normal.</summary>
    public Godot.Collections.Dictionary HandsNow(Node game)
    {
        var gear = Get(game, "_gear") as HeroGearView;
        var sword = Get(game, "_sword") as Node3D;
        return new Godot.Collections.Dictionary
        {
            ["direita_visivel"] = sword is not null && sword.IsVisibleInTree(),
            ["esquerda_arma"] = gear?.LeftWeapon is not null,
            ["arco"] = (bool)typeof(Game).GetProperty("HasBow", Any)!.GetValue(game)!,
            ["cavaleiro"] = gear is not null,
            ["clipes"] = new Godot.Collections.Dictionary { ["Attack"] = gear?.SourceClip("Attack") ?? "Attack", ["Attack2"] = gear?.SourceClip("Attack2") ?? "Attack2" },
        };
    }

    // ---- o golpe e as fitas --------------------------------------------------------------------------------------------

    /// <summary>O golpe neste quadro: clipe tocado, clipe real por trás, ponto, duração, velocidade, e o ponto de corte do jogo.</summary>
    public Godot.Collections.Dictionary State(Node game)
    {
        var anim = Get(game, "_anim") as AnimationPlayer;
        var playing = anim is not null && anim.IsPlaying();
        var clip = playing ? (string)anim!.CurrentAnimation : "";
        return new Godot.Collections.Dictionary
        {
            ["tocando"] = playing, ["clipe"] = clip,
            ["clipe_real"] = clip.Length > 0 && Get(game, "_gear") is HeroGearView gear ? gear.SourceClip(clip) : clip,
            ["ponto_s"] = playing ? anim!.CurrentAnimationPosition : 0.0, ["duracao_s"] = playing ? anim!.CurrentAnimationLength : 0.0,
            ["velocidade"] = anim?.SpeedScale ?? 0f,
            ["corte"] = Convert.ToDouble(F("ActionCutPoint").GetRawConstantValue()),
            ["morto"] = (bool)Get(game, "_dead")!,
        };
    }

    /// <summary>
    /// As fitas vivas: todos os nós de rastro de arma em cena (os das habilidades também) e, deles, os que o ataque
    /// normal ligou no golpe que está tocando. Cada uma com a idade, a janela e a persistência com que foi criada (s),
    /// quantas amostras tem e em que arma está.
    /// </summary>
    public Godot.Collections.Dictionary Trails(Node game)
    {
        var mine = (Read<List<WeaponTrail>>(game, "_attackTrails") ?? new List<WeaponTrail>())
            .Where(t => IsInstanceValid(t) && !t.IsQueuedForDeletion()).ToList();
        var states = new Godot.Collections.Array();
        var nodes = 0;
        foreach (var t in game.GetChildren().OfType<WeaponTrail>().Where(t => !t.IsQueuedForDeletion()))
        {
            nodes++;
            var weapon = Read<Node3D>(t, "_weapon");
            states.Add(new Godot.Collections.Dictionary
            {
                ["do_ataque"] = mine.Contains(t), ["idade_s"] = Read<double>(t, "_age"), ["inicio_s"] = Read<double>(t, "_start"),
                ["fim_s"] = Read<double>(t, "_end"), ["persistencia_s"] = Read<double>(t, "_keep"),
                ["amostras"] = (t.GetType().GetField("_samples", Any)?.GetValue(t) as ICollection)?.Count ?? -1,
                ["arma"] = weapon is not null && IsInstanceValid(weapon) ? weapon.Name.ToString() : "",
            });
        }
        // F2-E0: os desenhos de composição (rajada e fita compostas) são só do ajudante de comparação com a bancada;
        // no jogo nenhum golpe pode criar um deles (as rajadas dos arquivos exportados são proposta que o Diretor não viu)
        var composed = Count(game.GetTree().Root, n => n is ComposedBurstView or ComposedTrailMesh);
        return new Godot.Collections.Dictionary { ["nos"] = nodes, ["do_ataque"] = mine.Count, ["fitas"] = states, ["compostos"] = composed };
    }

    private static int Count(Node from, Func<Node, bool> match)
    {
        var total = match(from) && !from.IsQueuedForDeletion() ? 1 : 0;
        foreach (var child in from.GetChildren()) total += Count(child, match);
        return total;
    }
}
