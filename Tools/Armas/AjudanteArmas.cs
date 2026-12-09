using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (armas equipadas, 2026-12-08). Não faz parte do jogo: fica em Tools/Armas/ e é copiado para Client/Scripts
/// só na cópia de teste (C:\tmp\mu178), para o roteiro armas_equipadas.gd equipar itens pelo caminho normal do jogo
/// (inventário offline → RunInventoryActionAsync → ApplyInventory → ApplyEquipmentVisuals) e medir o que o jogo mostra.
/// </summary>
public partial class AjudanteArmas : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Guid OtherId = new("00000000-0000-0000-0000-0000000a0904");

    private static object? Get(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o);
    private static object? GetG(Node game, string name) => typeof(Game).GetField(name, Any)!.GetValue(game);

    private readonly List<Guid> _given = new();

    /// <summary>Nível e força para poder equipar tudo (offline o herói começa no nível 1).</summary>
    public void Strong(Node game, int level, int strength)
    {
        var stats = GetG(game, "_stats")!;
        stats.GetType().GetProperty("Level")!.SetValue(stats, level);
        stats.GetType().GetProperty("Strength")!.SetValue(stats, strength);
    }

    private static OfflineInventory Offline(Node game) => (OfflineInventory)GetG(game, "_offlineInventory")!;

    private static List<InventoryItemData> Items(OfflineInventory inv) => (List<InventoryItemData>)Get(inv, "_items")!;

    private static (bool Ok, string Message, double Ms) Run(Node game, Func<System.Threading.Tasks.Task<(bool, string, InventoryData)>> action)
    {
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var task = (System.Threading.Tasks.Task<bool>)typeof(Game).GetMethod("RunInventoryActionAsync", Any)!.Invoke(game, new object[] { action, true })!;
        var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        return (task.IsCompleted && task.Result, task.IsCompleted ? "" : "não terminou na hora", ms);
    }

    /// <summary>
    /// Põe o item na mochila (tirando antes o que este ajudante deu e não está equipado) e equipa pelo caminho do jogo.
    /// Devolve {ok, ms (a chamada inteira, ApplyInventory incluído), msg}.
    /// </summary>
    public Godot.Collections.Dictionary Equip(Node game, int templateId, int slot)
    {
        var inv = Offline(game);
        var items = Items(inv);
        // o que já está na mochila (dado antes por Give) é usado; o resto que este ajudante deu sai
        var item = items.FirstOrDefault(i => _given.Contains(i.ItemId) && !i.IsEquipped && i.TemplateId == templateId);
        items.RemoveAll(i => _given.Contains(i.ItemId) && !i.IsEquipped && i.ItemId != item.ItemId);
        if (item.ItemId == Guid.Empty && Add(items, templateId) is { } added) item = added;
        if (item.ItemId == Guid.Empty) return Result(false, 0, "sem lugar na mochila");
        var (ok, _, ms) = Run(game, () => inv.EquipAsync(item.ItemId, slot));
        var now = Items(inv).FirstOrDefault(i => i.ItemId == item.ItemId);
        return Result(ok && now.EquippedSlot == slot, ms, ok ? "" : "o inventário recusou");
    }

    private InventoryItemData? Add(List<InventoryItemData> items, int templateId)
    {
        var t = ItemCatalog.Templates[templateId];
        var (w, h) = ItemCatalog.SizeOf(t);
        var bag = items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height)).ToList();
        if (InventoryGrid.FindFreeSpot(bag, w, h) is not { } spot) return null;
        var item = (InventoryItemData)typeof(OfflineInventory).GetMethod("Make", Any)!.Invoke(null, new object[] { templateId, 0, spot.X, spot.Y, 1 })!;
        items.Add(item);
        _given.Add(item.ItemId);
        return item;
    }

    /// <summary>Põe os itens na mochila (sem equipar) e reaplica o inventário pelo caminho do jogo (como pegar um item do chão).</summary>
    public double Give(Node game, int[] templateIds)
    {
        var items = Items(Offline(game));
        items.RemoveAll(i => _given.Contains(i.ItemId) && !i.IsEquipped);
        foreach (var id in templateIds) Add(items, id);
        return Refresh(game);
    }

    /// <summary>Desequipa o que está no espaço (vai para a mochila), pelo caminho do jogo.</summary>
    public Godot.Collections.Dictionary Unequip(Node game, int slot)
    {
        var inv = Offline(game);
        var items = Items(inv);
        var worn = items.FirstOrDefault(i => i.EquippedSlot == slot);
        if (!worn.IsEquipped) return Result(true, 0, "nada equipado");
        var bag = items.Where(i => !i.IsEquipped).Select(i => new GridItem(i.ItemId, i.GridX, i.GridY, i.Width, i.Height)).ToList();
        if (InventoryGrid.FindFreeSpot(bag, worn.Width, worn.Height) is not { } spot) return Result(false, 0, "sem lugar na mochila");
        var (ok, _, ms) = Run(game, () => inv.MoveToGridAsync(worn.ItemId, spot.X, spot.Y));
        return Result(ok, ms, "");
    }

    /// <summary>Uma atualização de inventário sem mudança (o que o jogo faz a cada pegada de item, compra...).</summary>
    public double Refresh(Node game) => Run(game, () => Offline(game).GetAsync()).Ms;

    private static Godot.Collections.Dictionary Result(bool ok, double ms, string msg) => new() { ["ok"] = ok, ["ms"] = ms, ["msg"] = msg };

    private static object? GearOf(Node game) => GetG(game, "_gear");

    /// <summary>O que o herói mostra: malha da mão (nome do recurso), encaixe, escudo, postura e o clipe por trás de cada nome.</summary>
    public Godot.Collections.Dictionary Gear(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        var sword = GetG(game, "_sword") as MeshInstance3D;
        var gear = GearOf(game);
        d["has_gear"] = gear is not null;
        d["sword_visible"] = sword?.IsVisibleInTree() ?? false;
        d["sword_mesh"] = sword?.Mesh is { } m ? MeshName(m) : "";
        if (gear is null) return d;
        var fileMesh = Get(gear, "_fileMesh") as Mesh;
        d["sword_is_file"] = sword?.Mesh == fileMesh;
        d["grip_origin"] = sword?.Transform.Origin ?? Vector3.Zero;
        d["posture"] = (string)Get(gear, "_posture")!;
        var shield = Get(gear, "_shield") as MeshInstance3D;
        d["shield_visible"] = shield?.IsVisibleInTree() ?? false;
        d["shield_mesh"] = shield?.Mesh is { } sm ? MeshName(sm) : "";
        d["clips"] = Behind(game);
        return d;
    }

    private static readonly Dictionary<ulong, string> MeshNames = new();

    /// <summary>Nome legível da malha: o modelo da tabela que a produziu (pela cache do WeaponLooks) ou "arquivo".</summary>
    private static string MeshName(Mesh m)
    {
        var cache = (IDictionary)typeof(WeaponLooks).GetField("Meshes", Any)!.GetValue(null)!;
        foreach (DictionaryEntry e in cache)
            if (e.Value == m) return System.IO.Path.GetFileNameWithoutExtension((string)e.Key);
        return "arquivo";
    }

    /// <summary>Nome de sempre → nome (na biblioteca compartilhada) do recurso que está por trás dele no herói.</summary>
    public Godot.Collections.Dictionary Behind(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        var anim = GetG(game, "_anim") as AnimationPlayer;
        var gear = GearOf(game);
        if (anim is null || gear is null) return d;
        var shared = (AnimationLibrary)Get(gear, "_shared")!;
        foreach (var name in new[] { "Idle", "Walk", "Run", "Attack", "Attack2", "SkillSlash", "SkillImpale", "Hit", "Death", "Buff", "SkillDefense", "SkillDown", "SkillRage" })
        {
            if (!anim.HasAnimation(name)) continue;
            var res = anim.GetAnimation(name);
            d[name] = shared.GetAnimation(name) == res ? name
                : shared.GetAnimationList().Select(n => n.ToString()).FirstOrDefault(n => shared.GetAnimation(n) == res) ?? "?";
        }
        return d;
    }

    /// <summary>
    /// (a) A biblioteca "" do modelo é a mesma entre instâncias? Abre o modelo do cavaleiro de novo (como o OtherPlayer
    /// faz) e compara com a biblioteca original guardada pelo HeroGearView e com a que o herói usa agora.
    /// </summary>
    public Godot.Collections.Dictionary LibraryCheck(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        var anim = (AnimationPlayer)GetG(game, "_anim")!;
        var gear = GearOf(game)!;
        var shared = (AnimationLibrary)Get(gear, "_shared")!;
        var fresh = Game.LoadModelScene("res://Assets/Models/hero_knight.glb")!;
        var freshAnim = (AnimationPlayer)fresh.FindChild("AnimationPlayer", true, false);
        d["fresh_lib_is_original"] = freshAnim.GetAnimationLibrary("") == shared;
        d["fresh_idle_is_original_idle"] = freshAnim.GetAnimation("Idle") == shared.GetAnimation("Idle");
        d["hero_lib_is_original"] = anim.GetAnimationLibrary("") == shared;
        d["fresh_lib_id"] = freshAnim.GetAnimationLibrary("").GetInstanceId();
        d["original_lib_id"] = shared.GetInstanceId();
        d["hero_lib_id"] = anim.GetAnimationLibrary("").GetInstanceId();
        fresh.Free();
        return d;
    }

    /// <summary>
    /// (b) Troca crua do clipe que está tocando (como se não houvesse o "tocar de novo" do HeroGearView): tira o nome da
    /// biblioteca do herói e põe outro recurso no lugar. Devolve o estado do AnimationPlayer logo depois.
    /// </summary>
    public Godot.Collections.Dictionary RawSwap(Node game, string name, string from)
    {
        var anim = (AnimationPlayer)GetG(game, "_anim")!;
        var gear = GearOf(game)!;
        var shared = (AnimationLibrary)Get(gear, "_shared")!;
        var own = anim.GetAnimationLibrary("");
        var before = State(anim);
        own.RemoveAnimation(name);
        own.AddAnimation(name, shared.GetAnimation(from));
        var after = State(anim);
        return new Godot.Collections.Dictionary { ["before"] = before, ["after"] = after };
    }

    public Godot.Collections.Dictionary Anim(Node game) => State((AnimationPlayer)GetG(game, "_anim")!);

    private static Godot.Collections.Dictionary State(AnimationPlayer a) => new()
    {
        ["clip"] = a.CurrentAnimation, ["playing"] = a.IsPlaying(), ["pos"] = a.IsPlaying() ? a.CurrentAnimationPosition : -1.0,
        ["len"] = a.IsPlaying() ? a.CurrentAnimationLength : -1.0, ["assigned"] = a.AssignedAnimation, ["scale"] = a.SpeedScale,
    };

    /// <summary>
    /// Qual recurso move o esqueleto agora: o giro do osso comparado com o que cada clipe candidato dá na posição
    /// atual (graus de diferença; perto de zero = é esse).
    /// </summary>
    public Godot.Collections.Dictionary PoseSource(Node game, string bonePart, string[] candidates)
    {
        var d = new Godot.Collections.Dictionary();
        var anim = (AnimationPlayer)GetG(game, "_anim")!;
        var gear = GearOf(game)!;
        var shared = (AnimationLibrary)Get(gear, "_shared")!;
        var skel = Skeleton(game);
        var bone = Bone(skel, bonePart);
        if (!anim.IsPlaying() || bone < 0) return d;
        var pos = anim.CurrentAnimationPosition;
        var actual = skel.GetBonePoseRotation(bone);
        foreach (var c in candidates)
        {
            if (!shared.HasAnimation(c)) continue;
            var a = shared.GetAnimation(c);
            for (var t = 0; t < a.GetTrackCount(); t++)
                if (a.TrackGetType(t) == Animation.TrackType.Rotation3D && a.TrackGetPath(t).GetConcatenatedSubNames() == skel.GetBoneName(bone))
                {
                    var q = a.RotationTrackInterpolate(t, Math.Min(pos, a.Length));
                    d[c] = Mathf.RadToDeg(actual.AngleTo(q));
                }
        }
        return d;
    }

    private static Skeleton3D Skeleton(Node game)
    {
        for (var n = GetG(game, "_sword") as Node; n is not null; n = n.GetParent())
            if (n is Skeleton3D s) return s;
        return (Skeleton3D)((Node)GetG(game, "_model")!).FindChild("Skeleton3D", true, false);
    }

    private static int Bone(Skeleton3D skel, string part)
    {
        for (var i = 0; i < skel.GetBoneCount(); i++)
            if (skel.GetBoneName(i).EndsWith(part, StringComparison.Ordinal)) return i;
        return -1;
    }

    /// <summary>Giros de todos os ossos agora (para medir saltos de pose entre quadros).</summary>
    public Godot.Collections.Array<Quaternion> Pose(Node game)
    {
        var skel = Skeleton(game);
        var a = new Godot.Collections.Array<Quaternion>();
        for (var i = 0; i < skel.GetBoneCount(); i++) a.Add(skel.GetBonePoseRotation(i));
        return a;
    }

    /// <summary>
    /// Lâmina e mãos no mundo, pela mesma conta do jogo (WeaponTrail.BladeAxis): altura da ponta e do pé da arma sobre
    /// os pés do herói, e distância de cada punho ao eixo da arma (t = onde cai no eixo: 0 cabo, 1 ponta).
    /// </summary>
    public Godot.Collections.Dictionary Blade(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        if (GetG(game, "_sword") is not Node3D sword) return d;
        var feet = ((Node3D)GetG(game, "_player")!).GlobalPosition;
        var (grip, tip) = WeaponTrail.BladeAxis(sword);
        var g = sword.GlobalTransform * grip;
        var p = sword.GlobalTransform * tip;
        var skel = Skeleton(game);
        Vector3 W(string part) => skel.GlobalTransform * skel.GetBoneGlobalPose(Bone(skel, part)).Origin;
        (float Dist, float T) ToAxis(Vector3 x)
        {
            var ax = p - g;
            var t = Mathf.Clamp((x - g).Dot(ax) / ax.LengthSquared(), -1f, 2f);
            return ((g + ax * Mathf.Clamp(t, 0f, 1f)).DistanceTo(x), t);
        }
        var (dl, tl) = ToAxis(W("LeftHand"));
        var (dr, tr) = ToAxis(W("RightHand"));
        d["tip_y"] = p.Y - feet.Y;
        d["butt_y"] = g.Y - feet.Y;
        d["left_dist"] = dl;
        d["left_t"] = tl;
        d["right_dist"] = dr;
        d["right_t"] = tr;
        d["length"] = p.DistanceTo(g);
        d["tip"] = p;
        return d;
    }

    /// <summary>Onde o jogo põe o impacto (WeaponStrikePoint) e a distância dele aos pés no chão.</summary>
    public Godot.Collections.Dictionary Strike(Node game)
    {
        var at = (Vector3)typeof(Game).GetMethod("WeaponStrikePoint", Any)!.Invoke(game, null)!;
        var feet = ((Node3D)GetG(game, "_player")!).GlobalPosition;
        var flat = new Vector2(at.X - feet.X, at.Z - feet.Z).Length();
        var d = Blade(game);
        var tip = d.ContainsKey("tip") ? (Vector3)d["tip"] : feet;
        return new Godot.Collections.Dictionary
        {
            ["flat"] = flat, ["tip_flat"] = new Vector2(tip.X - feet.X, tip.Z - feet.Z).Length(),
            ["from_tip"] = Math.Abs(new Vector2(at.X - tip.X, at.Z - tip.Z).Length()),
        };
    }

    /// <summary>Os rastros vivos: onde a ponta deles está no espaço da arma, contra a ponta da malha que está na mão.</summary>
    public Godot.Collections.Array<float> TrailTips(Node game)
    {
        var a = new Godot.Collections.Array<float>();
        if (GetG(game, "_sword") is not Node3D sword) return a;
        var tip = WeaponTrail.BladeAxis(sword).Tip;
        foreach (var c in game.GetChildren().OfType<WeaponTrail>())
            a.Add(((Vector3)Get(c, "_tipLocal")!).DistanceTo(tip));
        return a;
    }

    /// <summary>Golpe normal com rastro (o mesmo PlayAction do ataque e o StartWeaponTrail do jogo).</summary>
    public void AttackWithTrail(Node game, string clip, double window)
    {
        typeof(Game).GetMethod("PlayAction", Any)!.Invoke(game, new object[] { clip, window, true });
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(game, new object?[] { new Color(0.8f, 0.9f, 1f, 0.85f), null, false });
    }

    /// <summary>Habilidade em volta (Golpe Furioso 907, Giratório 906) pela função do jogo: clipe, rastro, efeito, dano.</summary>
    public void CastArea(Node game, int skillId)
    {
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastAreaAsync", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId] });
    }

    /// <summary>Um "outro jogador" de mentira (cavaleiro) entra pela mesma função da lista do servidor.</summary>
    public void Other(Node game, Vector3 at)
    {
        var l = (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { at })!;
        typeof(Game).GetMethod("ApplyOtherPlayers", Any)!.Invoke(game, new object[]
        {
            new List<PlayerViewData> { new(OtherId, "Outro", (byte)CharacterClass.DarkKnight, 1, MathF.Round(l.X), MathF.Round(l.Y), false) },
        });
    }

    /// <summary>(c) O outro jogador: clipe, recurso por trás de Idle/Walk/Run, arma (malha do arquivo?) e biblioteca.</summary>
    public Godot.Collections.Dictionary OtherInfo(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        var others = (IDictionary)GetG(game, "_others")!;
        var gear = GearOf(game);
        var shared = gear is null ? null : (AnimationLibrary)Get(gear, "_shared")!;
        foreach (DictionaryEntry e in others)
        {
            var o = e.Value!;
            var anim = Get(o, "_anim") as AnimationPlayer;
            var root = (Node3D)Get(o, "_root")!;
            d["clip"] = anim?.CurrentAnimation ?? "";
            d["at"] = root.GlobalPosition;
            if (anim is not null && shared is not null)
            {
                d["lib_is_original"] = anim.GetAnimationLibrary("") == shared;
                foreach (var n in new[] { "Idle", "Walk", "Run", "Attack" })
                    d["behind_" + n] = anim.GetAnimation(n) == shared.GetAnimation(n) ? n : "OUTRO";
            }
            var weapon = root.FindChild("Weapon_*", true, false) as MeshInstance3D;
            d["weapon_visible"] = weapon?.IsVisibleInTree() ?? false;
            d["weapon_mesh"] = weapon?.Mesh is { } m ? MeshName(m) : "";
            d["has_shield_node"] = root.FindChild("Gear_Shield", true, false) is not null;
        }
        return d;
    }

    /// <summary>Monstro forte o bastante para não morrer na filmagem.</summary>
    public void Tough(Node game, int id)
    {
        var all = (IDictionary)GetG(game, "_monsters")!;
        if (!all.Contains(id)) return;
        var s = (MonsterState)all[id]!.GetType().GetProperty("State")!.GetValue(all[id])!;
        (s.Hp, s.Alive) = (999999, true);
    }

    /// <summary>Troca a linha da tabela (só nesta execução) para testar alternativas sem regravar o aparencia.json.</summary>
    public void SetLook(int id, string model, string family, string grip, string posture)
    {
        WeaponLooks.For(id); // garante a tabela lida
        var table = (IDictionary)typeof(WeaponLooks).GetField("_weapons", Any)!.GetValue(null)!;
        table[id] = new WeaponLook(model, family, grip, posture);
    }

    private static double Ms(long t0) => (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

    /// <summary>
    /// O que pesa na primeira leitura de um modelo (o mesmo caminho do LoadModelScene quando o .glb não foi importado):
    /// ler o .glb com as texturas, ler sem as texturas, gerar a cena, empacotar e instanciar, e só decodificar o JPEG.
    /// </summary>
    public Godot.Collections.Dictionary ProfileLoad(string path)
    {
        var d = new Godot.Collections.Dictionary();
        var abs = ProjectSettings.GlobalizePath(path);
        var t = System.Diagnostics.Stopwatch.GetTimestamp();
        var doc = new GltfDocument();
        var st = new GltfState();
        doc.AppendFromFile(abs, st);
        d["ler_com_texturas"] = Ms(t);
        t = System.Diagnostics.Stopwatch.GetTimestamp();
        var root = doc.GenerateScene(st);
        d["gerar_cena"] = Ms(t);
        t = System.Diagnostics.Stopwatch.GetTimestamp();
        var scene = new PackedScene();
        scene.Pack(root);
        var inst = scene.Instantiate();
        d["empacotar_instanciar"] = Ms(t);
        inst.Free();
        root.Free();
        t = System.Diagnostics.Stopwatch.GetTimestamp();
        var doc2 = new GltfDocument();
        var st2 = new GltfState { HandleBinaryImage = 0 }; // 0 = descarta as texturas
        doc2.AppendFromFile(abs, st2);
        d["ler_sem_texturas"] = Ms(t);
        // o JPEG sozinho: os bytes da imagem embutida, decodificados como o leitor faz
        var bytes = System.IO.File.ReadAllBytes(abs);
        var start = -1;
        for (var i = 0; i < bytes.Length - 3; i++)
            if (bytes[i] == 0xFF && bytes[i + 1] == 0xD8 && bytes[i + 2] == 0xFF) { start = i; break; }
        if (start >= 0)
        {
            var jpg = new byte[bytes.Length - start];
            Array.Copy(bytes, start, jpg, 0, jpg.Length);
            t = System.Diagnostics.Stopwatch.GetTimestamp();
            var img = new Image();
            img.LoadJpgFromBuffer(jpg);
            d["decodificar_jpeg"] = Ms(t);
            d["jpeg_tamanho"] = $"{img.GetWidth()}x{img.GetHeight()}";
            t = System.Diagnostics.Stopwatch.GetTimestamp();
            img.GenerateMipmaps();
            d["mipmaps"] = Ms(t);
            t = System.Diagnostics.Stopwatch.GetTimestamp();
            ImageTexture.CreateFromImage(img);
            d["textura_gpu"] = Ms(t);
        }
        return d;
    }

    /// <summary>Esquece as malhas já lidas (para medir de novo a primeira troca).</summary>
    public void ForgetMeshes()
    {
        ((IDictionary)typeof(WeaponLooks).GetField("Meshes", Any)!.GetValue(null)!).Clear();
        ((IDictionary)typeof(Game).GetField("ModelsReadFromFile", Any)!.GetValue(null)!).Clear();
    }

    /// <summary>Os nós do modelo do herói que este trabalho cria ou muda (para conferir mago e elfa).</summary>
    public Godot.Collections.Dictionary ClassCheck(Node game)
    {
        var model = (Node)GetG(game, "_model")!;
        var anim = GetG(game, "_anim") as AnimationPlayer;
        var sword = GetG(game, "_sword") as MeshInstance3D;
        return new Godot.Collections.Dictionary
        {
            ["class"] = GameSession.ActiveCharacterClass, ["gear"] = GearOf(game) is not null,
            ["shield_node"] = model.FindChild("Gear_Shield", true, false) is not null,
            ["sword"] = sword?.Name ?? "", ["sword_visible"] = sword?.IsVisibleInTree() ?? false,
            ["clips"] = anim?.GetAnimationList().Length ?? 0,
        };
    }

    // ------------------------------------------------------------------ rodada 2 (2026-12-09)

    /// <summary>Troca os clipes de uma postura (só nesta execução) e faz o herói reaplicá-la.</summary>
    public void SetPosture(Node game, string posture, string[] pairs)
    {
        WeaponLooks.For(0);
        var all = (Dictionary<string, Dictionary<string, string[]>>)typeof(WeaponLooks).GetField("Postures", Any)!.GetValue(null)!;
        var d = new Dictionary<string, string[]>();
        for (var i = 0; i + 1 < pairs.Length; i += 2) d[pairs[i]] = pairs[i + 1].Split('|');
        all[posture] = d;
        Repose(game);
    }

    /// <summary>O herói reaplica a postura da arma que tem na mão (depois de SetPosture).</summary>
    public void Repose(Node game)
    {
        if (GearOf(game) is not { } gear) return;
        gear.GetType().GetField("_posture", Any)!.SetValue(gear, "");
        gear.GetType().GetField("_shown", Any)!.SetValue(gear, false);
        typeof(Game).GetMethod("ApplyWeaponVisuals", Any)!.Invoke(game, null);
    }

    public string TimingClip(Node game, string played) => (string)typeof(Game).GetMethod("TimingClip", Any)!.Invoke(game, new object[] { played })!;

    // ------------------------------------------------------------------ rodada 3 (2026-12-09)

    /// <summary>
    /// Põe na biblioteca compartilhada do herói (só nesta execução, só na memória) os clipes de outro .glb que ela ainda
    /// não tem (os clipes 2H novos de C:/tmp/heroi_hab/hero_knight_2h.glb); o glb do projeto não é tocado. Devolve quantos entraram.
    /// </summary>
    public int AddClipsFrom(Node game, string path, string[] clips)
    {
        if (GearOf(game) is not { } gear || Get(gear, "_shared") is not AnimationLibrary shared) return -1;
        var doc = new GltfDocument();
        var state = new GltfState();
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return -2;
        var other = scene.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        var n = 0;
        foreach (var c in clips)
            if (other is not null && other.HasAnimation(c) && !shared.HasAnimation(c))
            {
                shared.AddAnimation(c, (Animation)other.GetAnimation(c).Duplicate());
                n++;
            }
        scene.Free();
        Repose(game);
        return n;
    }

    /// <summary>Troca (só nesta execução) o instante próprio de um clipe de postura; impacto negativo = tira a linha.</summary>
    public void SetTiming(string clip, double impact, float trailFrom, float trailTo)
    {
        WeaponLooks.For(0);
        var all = (IDictionary)typeof(WeaponLooks).GetField("Timings", Any)!.GetValue(null)!;
        if (impact < 0) all.Remove(clip);
        else all[clip] = new ClipTiming(impact, trailFrom < 0 ? null : (trailFrom, trailTo));
    }

    /// <summary>Troca (só nesta execução) a inclinação de um escudo e faz o herói reaplicar; negativo grande = tira a linha.</summary>
    public void SetShieldTilt(Node game, int shieldId, float degrees)
    {
        WeaponLooks.For(0);
        var all = (Dictionary<int, float>)typeof(WeaponLooks).GetField("ShieldTilts", Any)!.GetValue(null)!;
        if (degrees < -900) all.Remove(shieldId);
        else all[shieldId] = degrees;
        Repose(game);
    }

    /// <summary>A fração do impacto que o jogo usa agora para o clipe que toca com este nome.</summary>
    public double ImpactFractionNow(Node game, string played) => (double)typeof(Game).GetMethod("ImpactFraction", Any)!.Invoke(game, new object[] { played })!;

    /// <summary>O recurso do clipe na biblioteca compartilhada (a dos outros jogadores) está em laço?</summary>
    public Godot.Collections.Dictionary SharedLoops(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        if (GearOf(game) is not { } gear || Get(gear, "_shared") is not AnimationLibrary shared) return d;
        foreach (var n in shared.GetAnimationList()) d[n] = (int)shared.GetAnimation(n).LoopMode;
        return d;
    }

    private static object? MonsterOf(Node game, int id)
    {
        var all = (IDictionary)GetG(game, "_monsters")!;
        return all.Contains(id) ? all[id] : null;
    }

    public double MonsterHp(Node game, int id) => MonsterOf(game, id) is { } m ? ((MonsterState)m.GetType().GetProperty("State")!.GetValue(m)!).Hp : -1;

    public Vector3 MonsterAt(Node game, int id) => MonsterOf(game, id) is { } m ? (Vector3)m.GetType().GetProperty("Position")!.GetValue(m)! : Vector3.Zero;

    /// <summary>Menor distância da lâmina (pé à ponta, 24 pontos) ao eixo em pé do alvo (do chão a 1,6 m): onde a lâmina "cruza" o alvo.</summary>
    public float BladeTo(Node game, Vector3 at)
    {
        if (GetG(game, "_sword") is not Node3D sword) return 99f;
        var (grip, tip) = WeaponTrail.BladeAxis(sword);
        var g = sword.GlobalTransform * grip;
        var p = sword.GlobalTransform * tip;
        var feet = ((Node3D)GetG(game, "_player")!).GlobalPosition.Y;
        var best = 99f;
        for (var i = 0; i <= 24; i++)
        {
            var x = g.Lerp(p, i / 24f);
            var y = Mathf.Clamp(x.Y, feet, feet + 1.6f);
            best = Mathf.Min(best, x.DistanceTo(new Vector3(at.X, y, at.Z)));
        }
        return best;
    }

    /// <summary>Habilidade num alvo (Golpe Mortal 908) pela função do jogo, sem a conferência de distância.</summary>
    public void CastSingle(Node game, int skillId, int monsterId)
    {
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastSingleAsync", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId], MonsterOf(game, monsterId)! });
    }

    /// <summary>Buff do cavaleiro (Fortaleza 909) pela função do jogo: gesto e efeito.</summary>
    public void CastBuff(Node game, int skillId)
    {
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastBuffAsync", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId] });
    }

    private static MeshInstance3D? ShieldNode(Node game) => GearOf(game) is { } g ? (MeshInstance3D?)Get(g, "_shield") : null;
    private static readonly Dictionary<ulong, Transform3D> ShieldBase = new();

    /// <summary>
    /// Escudo no mundo: normal da face (eixo Z do encaixe) na vertical (|n.y|: 1 = deitado como tábua), para a frente do
    /// herói e para o lado de fora (esquerda), e a altura do centro sobre os pés.
    /// </summary>
    public Godot.Collections.Dictionary ShieldInfo(Node game)
    {
        var d = new Godot.Collections.Dictionary();
        if (ShieldNode(game) is not { } sh || !sh.IsVisibleInTree()) return d;
        var b = sh.GlobalTransform.Basis;
        var n = b.Z.Normalized();
        var fwd = (Vector3)typeof(Game).GetProperty("HeroForward", Any)!.GetValue(game)!;
        fwd = new Vector3(fwd.X, 0, fwd.Z).Normalized();
        var left = Vector3.Up.Cross(fwd).Normalized();
        var feet = ((Node3D)GetG(game, "_player")!).GlobalPosition;
        var c = sh.GlobalPosition - feet;
        d["ny"] = Mathf.Abs(n.Y);
        d["uy"] = Mathf.Abs(b.Y.Normalized().Y); // o alto do escudo na vertical: 1 = em pé, 0 = deitado ao comprido
        d["nf"] = n.Dot(fwd);
        d["nl"] = n.Dot(left);
        d["h"] = c.Y;
        d["fwd"] = c.Dot(fwd);
        d["side"] = c.Dot(left);
        return d;
    }

    /// <summary>
    /// Experimenta outro encaixe do escudo (só nesta execução): gira a face em volta do eixo do antebraço (graus) e anda
    /// ao longo dele (metros, + para o cotovelo), a partir do encaixe do jogo.
    /// </summary>
    public void ShieldTry(Node game, float rollDeg, float towardElbow) => ShieldTry2(game, rollDeg, towardElbow, 0f);

    /// <summary>O mesmo, e mais um giro do escudo no próprio plano (em volta da normal da face, pelo centro), em graus.</summary>
    public void ShieldTry2(Node game, float rollDeg, float towardElbow, float tiltDeg)
    {
        if (ShieldNode(game) is not { } sh) return;
        if (!ShieldBase.TryGetValue(sh.GetInstanceId(), out var b)) ShieldBase[sh.GetInstanceId()] = b = sh.Transform;
        var gap = 0.055f;
        var local = new Transform3D(Basis.Identity, new Vector3(0, towardElbow, 0))
            * new Transform3D(Basis.Identity, new Vector3(0, 0, -gap))
            * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(rollDeg)), Vector3.Zero)
            * new Transform3D(Basis.Identity, new Vector3(0, 0, gap))
            * new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(tiltDeg)), Vector3.Zero);
        sh.Transform = b * local;
    }

    // ------------------------------------------------------------------ rodada 3, do arquivo (2026-12-09)

    /// <summary>
    /// SÓ NO TESTE, antes de abrir o Game.tscn: faz o jogo ler o herói e a tabela de outro arquivo, pelo caminho normal.
    /// MU_TESTE_HEROI_GLB: o .glb é lido pelo mesmo leitor do jogo (Game.ReadModelFile) e posto no cache do Game.LoadModelScene
    /// sob o nome res://Assets/Models/hero_knight.glb; daí em diante o SwapHeroModel abre o herói como sempre.
    /// A tabela (MU_TESTE_APARENCIA) entra depois, em LoadTestTable. Nenhum arquivo do projeto é tocado.
    /// </summary>
    public string UseTestFiles()
    {
        var said = new List<string>();
        var glb = System.Environment.GetEnvironmentVariable("MU_TESTE_HEROI_GLB");
        if (!string.IsNullOrEmpty(glb))
        {
            const string heroScene = "res://Assets/Models/hero_knight.glb";
            var read = (PackedScene?)typeof(Game).GetMethod("ReadModelFile", Any)!.Invoke(null, new object[] { glb });
            var cache = (Dictionary<string, PackedScene?>)typeof(Game).GetField("ModelsReadFromFile", Any)!.GetValue(null)!;
            cache[heroScene] = read;
            var stale = Game.ImportedSceneIsStale(heroScene);
            said.Add($"heroi: {glb} lido={(read is not null)} no lugar de {heroScene} (o jogo troca o modelo da cena: {stale})");
        }
        return said.Count == 0 ? "sem variaveis de teste" : string.Join(" | ", said);
    }

    /// <summary>
    /// SÓ NO TESTE, com o jogo já aberto: MU_TESTE_APARENCIA. Um pacote .pck só desta execução cobre
    /// res://Assets/Models/Armas/aparencia.json com o arquivo dado; a tabela que o WeaponLooks já tinha lido é esquecida e
    /// ele lê de novo pelo caminho de sempre (o mesmo Table()), e o herói reaplica a arma e o escudo. Vem depois de abrir
    /// o jogo porque, com um pacote carregado, a conta "a importação está velha?" muda e o jogo voltaria ao herói importado.
    /// </summary>
    public string LoadTestTable(Node game)
    {
        var said = new List<string>();
        var table = System.Environment.GetEnvironmentVariable("MU_TESTE_APARENCIA");
        if (!string.IsNullOrEmpty(table))
        {
            const string tablePath = "res://Assets/Models/Armas/aparencia.json";
            var pck = System.IO.Path.ChangeExtension(table, ".pck").Replace('\\', '/');
            var packer = new PckPacker();
            var ok = packer.PckStart(pck) == Error.Ok && packer.AddFile(tablePath, table) == Error.Ok && packer.Flush() == Error.Ok;
            var loaded = ok && ProjectSettings.LoadResourcePack(pck, true);
            var text = Godot.FileAccess.GetFileAsString(tablePath);
            said.Add($"tabela: {table} -> {pck} pacote={ok} carregado={loaded}; {tablePath} agora tem 'inclinacao': {text.Contains("\"inclinacao\"")}");
        }
        if (said.Count == 0) return "sem MU_TESTE_APARENCIA";
        typeof(WeaponLooks).GetField("_weapons", Any)!.SetValue(null, null);
        foreach (var f in new[] { "Shields", "Postures", "Timings", "ShieldTilts" })
            ((IDictionary)typeof(WeaponLooks).GetField(f, Any)!.GetValue(null)!).Clear();
        WeaponLooks.For(0);
        Repose(game);
        return string.Join(" | ", said);
    }

    /// <summary>A inclinação que o jogo leu da tabela para este escudo (-1 = sem campo, vale a padrão).</summary>
    public float ShieldTiltRead(int shieldId) => WeaponLooks.ShieldTiltFor(shieldId) ?? -1f;

    /// <summary>O herói da cena tem este clipe no próprio AnimationPlayer (veio do arquivo, não posto depois)?</summary>
    public bool ModelHasClip(Node game, string clip) => GetG(game, "_anim") is AnimationPlayer a && a.HasAnimation(clip);

    /// <summary>
    /// Game.cs passou a chamar a regra (Game.ImpactDelay -> AnimationRules.ImpactDelay) no lugar da conta em linha:
    /// compara as duas, para os nomes dados, nas velocidades dadas, com a postura que está posta agora.
    /// </summary>
    public string ImpactDelayCheck(Node game, string[] names, float[] speeds)
    {
        var anim = (AnimationPlayer)GetG(game, "_anim")!;
        var frac = typeof(Game).GetMethod("ImpactFraction", Any)!;
        var rule = typeof(Game).GetMethod("ImpactDelay", Any)!;
        double worst = 0;
        var parts = new List<string>();
        foreach (var n in names)
        {
            if (!anim.HasAnimation(n)) continue;
            var length = (double)anim.GetAnimation(n).Length;
            foreach (var sp in speeds)
            {
                var old = sp <= 0 ? 0 : length * (double)frac.Invoke(game, new object[] { n })! / sp;
                var now = (double)rule.Invoke(game, new object[] { n, length, sp })!;
                worst = Math.Max(worst, Math.Abs(old - now));
                if (sp == 1f) parts.Add($"{n} {now * 1000:0.000} ms");
            }
        }
        return $"maior diferenca {worst:E2} s; em ms (vel 1): {string.Join(", ", parts)}";
    }
}
