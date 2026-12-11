using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

namespace MUClassicEvolution.Client.Items;

/// <summary>
/// Aparência de uma arma equipada: modelo, família, pegada (pegadas.json), postura (clipes) e, se a linha da arma der, o
/// encaixe próprio dela nas costas ("costas"; vazio = o da família, ver <see cref="WeaponLooks.BackFit"/>).
/// </summary>
internal readonly record struct WeaponLook(string Model, string Family, string Grip, string Posture, string Back = "");

/// <summary>
/// Instante próprio de um clipe de postura (rodada 3): fração do clipe em que a arma acerta e trecho do rastro. Nulo =
/// o do clipe de base (AnimationRules.ImpactFractionOf / Game.TrailWindow pelo nome sem o sufixo da postura).
/// </summary>
internal readonly record struct ClipTiming(double? Impact, (float From, float To)? Trail);

/// <summary>
/// Que modelo cada arma e cada escudo mostra no Dark Knight (2026-12-08). A tabela é dado, num lugar só
/// (<c>Assets/Models/Armas/aparencia.json</c>, PROVISÓRIA até a lista final das armas); a regra de mãos continua em
/// <c>ItemCatalog.IsTwoHanded</c> e no servidor. Os encaixes vêm do <c>hero_knight.pegadas.json</c> do gerador do herói.
/// </summary>
internal static class WeaponLooks
{
    private const string TablePath = "res://Assets/Models/Armas/aparencia.json";
    private const string GripsPath = "res://Assets/Models/hero_knight.pegadas.json";

    private static Dictionary<int, WeaponLook>? _weapons;
    private static readonly Dictionary<int, string> Shields = new();
    // nome de sempre -> clipes candidatos, na ordem: toca o primeiro que o modelo tem (rodada 3: "Hit": ["Hit2H", "Idle2H"])
    private static readonly Dictionary<string, Dictionary<string, string[]>> Postures = new();
    private static readonly Dictionary<string, ClipTiming> Timings = new();
    private static readonly Dictionary<int, float> ShieldTilts = new();
    private static Dictionary<string, Transform3D>? _grips;
    private static readonly Dictionary<string, string> GripBones = new(); // pegada -> osso em cujo espaço ela está ("osso")
    private static readonly Dictionary<string, Mesh?> Meshes = new();
    private static readonly Dictionary<string, Task<Mesh?>> Loading = new(); // leituras em segundo plano (Preload)
    private static readonly object Gate = new();

    public static WeaponLook? For(int templateId) => Table().TryGetValue(templateId, out var look) ? look : null;

    // Duas armas (Diretor, 2026-12-09): a pegada da arma na mão esquerda e a postura com arma nas duas mãos
    // (seção "duas_armas" da tabela; sem ela, os valores abaixo)
    private static string _leftGrip = "uma_mao_esquerda", _dualPosture = "Dual";

    /// <summary>Pegada (pegadas.json) da arma de uma mão posta na mão esquerda.</summary>
    public static string LeftGrip
    {
        get { Table(); return _leftGrip; }
    }

    /// <summary>Postura (chave de "posturas") com uma arma em cada mão.</summary>
    public static string DualPosture
    {
        get { Table(); return _dualPosture; }
    }

    public static string? ShieldModelFor(int templateId)
    {
        Table();
        return Shields.TryGetValue(templateId, out var path) ? path : null;
    }

    /// <summary>Inclinação do escudo no próprio plano, em graus ("inclinacao" na linha do escudo); nulo = a do código.</summary>
    public static float? ShieldTiltFor(int templateId)
    {
        Table();
        return ShieldTilts.TryGetValue(templateId, out var tilt) ? tilt : null;
    }

    // Arma nas costas na cidade (Diretor, 2026-12-10): que encaixe (chave de pegadas.json) cada tipo de arma usa guardada
    // (seção "costas" da tabela; sem ela, os nomes abaixo). Os encaixes de verdade vêm do gerador do herói; enquanto uma
    // chave não existe em pegadas.json, vale o encaixe provisório do HeroGearView.
    public const string DefaultBackFit = "costas_uma_mao";
    private const string TwoHandGrip = "duas_maos_direita"; // família "espada" com esta pegada = espadão
    private static readonly Dictionary<string, string> BackFits = new();
    private static string _backShield = "costas_escudo", _backDualRight = "costas_dual_direita", _backDualLeft = "costas_dual_esquerda";
    // 2026-12-11: o escudo guardado SEM arma junto fica mais perto das costas (com arma ele vai por fora dela)
    private static string _backShieldAlone = "costas_escudo_sem_arma";

    /// <summary>Camada de clipes que cobre a postura da arma enquanto ela está guardada (Idle, Walk e Run de mãos vazias).</summary>
    public const string CityLayer = "Cidade";

    /// <summary>Postura com as duas mãos vazias (os socos; só vale sem nada em nenhuma das mãos).</summary>
    public const string FistPosture = "Punho";

    /// <summary>
    /// Postura com escudo na esquerda e a mão direita vazia (2026-12-11): parado, andar e correr de mãos vazias e só o
    /// soco de direita (o de esquerda levaria o escudo ao rosto).
    /// </summary>
    public const string ShieldPosture = "Escudo";

    /// <summary>
    /// Encaixe nas costas da arma da mão direita: o próprio da arma ("costas" na linha dela), senão o da família
    /// ("espadao" para a família "espada" com pegada de duas mãos), senão o de uma mão. Item sem linha: o de uma mão.
    /// </summary>
    public static string BackFit(int templateId)
    {
        if (For(templateId) is not { } look) return DefaultBackFit;
        if (look.Back.Length > 0) return look.Back;
        var family = look.Family == "espada" && look.Grip == TwoHandGrip ? "espadao" : look.Family;
        return BackFits.TryGetValue(family, out var fit) ? fit : DefaultBackFit;
    }

    /// <summary>
    /// Encaixe do escudo guardado nas costas. Com arma guardada junto, o de sempre (por fora da arma). Sozinho
    /// (<paramref name="alone"/>), o encaixe próprio, mais perto das costas — se a chave existe em pegadas.json; senão o
    /// de sempre.
    /// </summary>
    public static string BackShieldFit(bool alone)
    {
        Table();
        return alone && _backShieldAlone.Length > 0 && Grip(_backShieldAlone) is not null ? _backShieldAlone : _backShield;
    }

    /// <summary>Com arma na mão esquerda (duas armas, ou só a da esquerda): os encaixes da direita e da esquerda, em X.</summary>
    public static (string Right, string Left) BackDualFits
    {
        get { Table(); return (_backDualRight, _backDualLeft); }
    }

    /// <summary>
    /// Nome de sempre → clipes candidatos para tocar no lugar dele, na postura pedida (o primeiro que o modelo tiver;
    /// vazio se a postura não existe).
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> PostureClips(string posture)
    {
        Table();
        return Postures.TryGetValue(posture, out var clips) ? clips : new Dictionary<string, string[]>();
    }

    /// <summary>Instante próprio do clipe de postura (seção "tempos" da tabela); nulo se ele usa o do clipe de base.</summary>
    public static ClipTiming? TimingOf(string clip)
    {
        Table();
        return Timings.TryGetValue(clip, out var t) ? t : null;
    }

    /// <summary>Encaixe local do nó da arma no osso, pela pegada do pegadas.json (nulo se não existe).</summary>
    public static Transform3D? Grip(string name) => Grips().TryGetValue(name, out var grip) ? grip : null;

    /// <summary>O osso em cujo espaço a pegada está ("osso" em pegadas.json); vazio se a pegada não existe ou não diz.</summary>
    public static string GripBone(string name)
    {
        Grips();
        return GripBones.TryGetValue(name, out var bone) ? bone : "";
    }

    private static Dictionary<string, Transform3D> Grips()
    {
        if (_grips is not null) return _grips;
        _grips = new Dictionary<string, Transform3D>();
        using var doc = Read(GripsPath);
        if (doc is null) return _grips;
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Value.ValueKind != JsonValueKind.Object || !p.Value.TryGetProperty("matriz", out var rows)) continue;
            _grips[p.Name] = Matrix(rows);
            if (p.Value.TryGetProperty("osso", out var bone) && bone.ValueKind == JsonValueKind.String) GripBones[p.Name] = bone.GetString() ?? "";
        }
        return _grips;
    }

    /// <summary>
    /// A malha do modelo (o primeiro MeshInstance3D do .glb), lida uma vez e guardada. Se já foi pedida por
    /// <see cref="Preload"/>, usa a leitura que está em segundo plano (espera ela acabar, se preciso). Nulo se o arquivo não abre.
    /// </summary>
    public static Mesh? MeshOf(string path)
    {
        Task<Mesh?>? pending;
        lock (Gate)
        {
            if (Meshes.TryGetValue(path, out var cached)) return cached;
            Loading.Remove(path, out pending);
        }
        var mesh = pending is not null ? pending.Result : ReadMesh(path);
        if (mesh is null) GD.PushWarning($"Modelo de arma sem malha: {path}");
        lock (Gate) Meshes[path] = mesh;
        return mesh;
    }

    /// <summary>
    /// Começa a ler em segundo plano os modelos dos itens (os que estão na mochila ou equipados), para a primeira troca
    /// não engasgar: a leitura de um .glb não importado leva ~60 ms, quase tudo decodificando a textura.
    /// </summary>
    public static void Preload(IEnumerable<int> templateIds)
    {
        foreach (var id in templateIds)
        {
            var path = For(id)?.Model ?? ShieldModelFor(id);
            if (string.IsNullOrEmpty(path)) continue;
            lock (Gate)
                if (!Meshes.ContainsKey(path) && !Loading.ContainsKey(path)) Loading[path] = Task.Run(() => ReadMesh(path));
        }
    }

    /// <summary>
    /// Lê a malha sem tocar em nada da cena (serve fora da linha principal): a cena importada pelo editor, ou o próprio
    /// .glb quando a importação está mais velha ou não existe (a mesma escolha do <see cref="Game.LoadModelScene"/>).
    /// </summary>
    private static Mesh? ReadMesh(string path)
    {
        Node? scene = null;
        if (!Game.ImportedSceneIsStale(path) && ResourceLoader.Exists(path))
            scene = ResourceLoader.Load<PackedScene>(path).Instantiate();
        else
        {
            var doc = new GltfDocument();
            var state = new GltfState();
            if (doc.AppendFromFile(ProjectSettings.GlobalizePath(path), state) == Error.Ok) scene = doc.GenerateScene(state);
        }
        if (scene is null) return null;
        Mesh? mesh = null;
        foreach (var n in scene.FindChildren("*", "", true, false))
        {
            mesh = n switch
            {
                MeshInstance3D mi => mi.Mesh,
                ImporterMeshInstance3D imi => imi.Mesh?.GetMesh(), // lido direto do arquivo em modo de roteiro
                _ => null,
            };
            if (mesh is not null) break;
        }
        scene.Free();
        return mesh;
    }

    /// <summary>Lê a tabela na primeira consulta (armas, escudos e posturas).</summary>
    private static Dictionary<int, WeaponLook> Table()
    {
        if (_weapons is not null) return _weapons;
        _weapons = new Dictionary<int, WeaponLook>();
        using var doc = Read(TablePath);
        if (doc is null) return _weapons;
        var root = doc.RootElement;
        if (root.TryGetProperty("armas", out var weapons))
            foreach (var w in weapons.EnumerateObject())
                if (int.TryParse(w.Name, out var id))
                    _weapons[id] = new WeaponLook(Text(w.Value, "modelo"), Text(w.Value, "familia"), Text(w.Value, "pegada"), Text(w.Value, "postura"), Text(w.Value, "costas"));
        if (root.TryGetProperty("escudos", out var shields))
            foreach (var s in shields.EnumerateObject())
                if (int.TryParse(s.Name, out var id))
                {
                    Shields[id] = Text(s.Value, "modelo");
                    if (s.Value.TryGetProperty("inclinacao", out var tilt) && tilt.ValueKind == JsonValueKind.Number) ShieldTilts[id] = tilt.GetSingle();
                }
        if (root.TryGetProperty("posturas", out var postures))
            foreach (var p in postures.EnumerateObject())
            {
                var clips = new Dictionary<string, string[]>();
                foreach (var c in p.Value.EnumerateObject())
                    clips[c.Name] = c.Value.ValueKind == JsonValueKind.Array
                        ? c.Value.EnumerateArray().Select(v => v.GetString() ?? "").Where(v => v.Length > 0).ToArray()
                        : new[] { c.Value.GetString() ?? "" };
                Postures[p.Name] = clips;
            }
        if (root.TryGetProperty("duas_armas", out var dual) && dual.ValueKind == JsonValueKind.Object)
        {
            if (Text(dual, "pegada_esquerda") is { Length: > 0 } leftGrip) _leftGrip = leftGrip;
            if (Text(dual, "postura") is { Length: > 0 } dualPosture) _dualPosture = dualPosture;
        }
        if (root.TryGetProperty("costas", out var back) && back.ValueKind == JsonValueKind.Object)
            foreach (var b in back.EnumerateObject())
            {
                if (b.Name == "dual")
                {
                    // [direita, esquerda]
                    if (b.Value.ValueKind != JsonValueKind.Array || b.Value.GetArrayLength() != 2) continue;
                    if (TextOf(b.Value[0]) is { Length: > 0 } right) _backDualRight = right;
                    if (TextOf(b.Value[1]) is { Length: > 0 } left) _backDualLeft = left;
                }
                else if (TextOf(b.Value) is { Length: > 0 } fit)
                {
                    if (b.Name == "escudo") _backShield = fit;
                    else if (b.Name == "escudo_sem_arma") _backShieldAlone = fit;
                    else BackFits[b.Name] = fit; // família -> encaixe
                }
            }
        if (root.TryGetProperty("tempos", out var timings))
            foreach (var t in timings.EnumerateObject())
            {
                if (t.Value.ValueKind != JsonValueKind.Object) continue;
                double? impact = t.Value.TryGetProperty("impacto", out var i) && i.ValueKind == JsonValueKind.Number ? i.GetDouble() : null;
                (float, float)? trail = t.Value.TryGetProperty("rastro", out var r) && r.ValueKind == JsonValueKind.Array && r.GetArrayLength() == 2
                    ? (r[0].GetSingle(), r[1].GetSingle()) : null;
                Timings[t.Name] = new ClipTiming(impact, trail);
            }
        return _weapons;
    }

    private static JsonDocument? Read(string path)
    {
        if (!Godot.FileAccess.FileExists(path))
        {
            GD.PushWarning($"Falta a tabela: {path}");
            return null;
        }
        try { return JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path)); }
        catch (JsonException e)
        {
            GD.PushWarning($"Tabela com erro ({path}): {e.Message}");
            return null;
        }
    }

    private static string Text(JsonElement e, string key) => e.TryGetProperty(key, out var v) ? TextOf(v) : "";

    private static string TextOf(JsonElement v) => v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    /// <summary>4x4 em linhas (pegadas.json, "matriz") → Transform3D.</summary>
    private static Transform3D Matrix(JsonElement rows)
    {
        var m = new float[16];
        var i = 0;
        foreach (var row in rows.EnumerateArray())
            foreach (var v in row.EnumerateArray())
                if (i < 16) m[i++] = v.GetSingle();
        return new Transform3D(new Basis(new Vector3(m[0], m[4], m[8]), new Vector3(m[1], m[5], m[9]), new Vector3(m[2], m[6], m[10])),
            new Vector3(m[3], m[7], m[11]));
    }
}
