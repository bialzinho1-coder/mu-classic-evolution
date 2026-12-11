using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Effects.Composicao;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (2026-12-10: arma nas costas dentro da cidade; 2026-12-11: habilidade, buff, tranco, morte, pose do
/// braço e encaixes de verdade). Não faz parte do jogo: fica em Tools/Armas/ e é copiado
/// para Client/Scripts só na cópia de teste, para o roteiro arma_nas_costas_jogo.gd conferir, DENTRO do jogo
/// desconectado, quando a arma vai para as costas e quando volta à mão. Tudo acontece pelo caminho do jogo (o herói
/// anda pelo clique, o golpe sai pelo alvo de ataque, o inventário é reaplicado pelo ApplyInventory); aqui só se põe o
/// estado que o servidor ou o jogador poriam (o que está nas mãos, onde está o monstro, o clique, a posição num
/// teleporte) e se lê o que ficou em cena.
/// Não depende dos outros ajudantes de teste (cada um é de um trabalho e muda no ritmo dele).
/// </summary>
public partial class AjudanteArmaCostas : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static FieldInfo F(string name) => typeof(Game).GetField(name, Any) ?? throw new MissingFieldException("Game", name);

    private static object? Get(Node game, string name) => F(name).GetValue(game);

    private static T? Read<T>(object from, string field) => (T?)from.GetType().GetField(field, Any)?.GetValue(from);

    /// <summary>Antes de abrir a cena do jogo: Lorencia e o cavaleiro (o modelo que tem o suporte das costas).</summary>
    public void Setup()
    {
        GameSession.MapId = 1;
        GameSession.ActiveCharacterClass = (byte)CharacterClass.DarkKnight;
    }

    /// <summary>A chave da arma nas costas como o jogo a leu (MU_ARMA_COSTAS=0 ou --sem-arma-nas-costas desligam).</summary>
    public bool Enabled() => Game.SheathInTown;

    /// <summary>O tempo que a "cidade" tem de ficar no valor novo antes de a arma trocar de lugar (s), como está no jogo.</summary>
    public double Settle() => Convert.ToDouble(F("SheathSettle").GetRawConstantValue());

    // ---- cidade ----------------------------------------------------------------------------------------------------------

    /// <summary>O sinal do jogo neste quadro (o mesmo do andar e correr).</summary>
    public bool InTown(Node game) => (bool)typeof(Game).GetProperty("InTown", Any)!.GetValue(game)!;

    /// <summary>O mesmo sinal para um ponto qualquer do mundo (a mesma conta do InTown, com o mesmo arredondamento).</summary>
    public bool TownAt(Vector3 world)
    {
        var p = (Vector2I)typeof(Game).GetMethod("WorldToLogical", Any)!.Invoke(null, new object[] { world })!;
        return MovementRules.WalksAt(GameSession.MapId, p.X, p.Y);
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

    /// <summary>O herói ainda tem uma ordem de andar (o jogo larga a ordem ao chegar ou ao travar).</summary>
    public bool Walking(Node game) => Get(game, "_moveTarget") is not null;

    public void Heal(Node game)
    {
        var stats = Get(game, "_stats")!;
        var max = (int)stats.GetType().GetProperty("MaxHp")!.GetValue(stats)!;
        stats.GetType().GetMethod("SetHp")!.Invoke(stats, new object[] { max, max });
    }

    // ---- habilidade, buff, tranco e morte (2026-12-11), sempre pela função do jogo -----------------------------------

    /// <summary>O golpe que a arma da mão direita dá (ClassicSkills.WeaponSkill); -1 = nenhum (mão vazia, arma sem golpe).</summary>
    public int WeaponSkill(Node game)
    {
        if (Get(game, "_gear") is not HeroGearView gear || Read<int?>(gear, "_weaponId") is not { } weapon) return -1;
        return ClassicSkills.WeaponSkill(weapon) ?? -1;
    }

    /// <summary>O clipe de sempre que a habilidade pede (AnimationRules.SkillClip), para o teste saber o que esperar.</summary>
    public string SkillClip(int skillId) => SkillCatalog.Templates.TryGetValue(skillId, out var s) ? AnimationRules.SkillClip(s) : "";

    /// <summary>
    /// Usa o golpe de alvo único no monstro pela função do jogo (CastSingleAsync: clipe, rastro, espera do golpe, efeito,
    /// dano desconectado), sem a conferência de distância, de recarga e de MP (essas são do botão, não do golpe).
    /// </summary>
    public bool CastSingle(Node game, int skillId, int monsterId)
    {
        var all = MonstersOf(game);
        if (!all.Contains(monsterId) || !SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return false;
        F("_skillInFlight").SetValue(game, false);
        typeof(Game).GetMethod("CastSingleAsync", Any)!.Invoke(game, new object[] { skill, all[monsterId]! });
        return true;
    }

    /// <summary>Usa o buff pela função do jogo (CastBuffAsync: gesto, espera do gesto, lançamento, sinal contínuo).</summary>
    public bool CastBuff(Node game, int skillId)
    {
        if (!SkillCatalog.Templates.TryGetValue(skillId, out var skill)) return false;
        F("_skillInFlight").SetValue(game, false);
        typeof(Game).GetMethod("CastBuffAsync", Any)!.Invoke(game, new object[] { skill });
        return true;
    }

    /// <summary>SÓ NO TESTE: acaba agora com os buffs do herói pelo relógio do cliente, para o sinal contínuo não sair nas fotos.</summary>
    public void EndBuffs(Node game)
    {
        var clock = (double)Get(game, "_clock")!;
        F("_fortitudeUntil").SetValue(game, clock);
        F("_buffUntil").SetValue(game, clock);
    }

    /// <summary>O herói leva um golpe: a função do jogo que mostra o dano (e toca o "Hit" só se ele estiver parado).</summary>
    public void Hurt(Node game, int damage) => typeof(Game).GetMethod("ShowPlayerHit", Any)!.Invoke(game, new object[] { damage, false });

    /// <summary>
    /// O herói morre pela função do jogo (Die: toca o "Death", conta o tempo e renasce), com o ponto de volta que o
    /// jogo desconectado usa (MapCatalog.RespawnPoint do mapa: a cidade).
    /// </summary>
    public void Kill(Node game)
    {
        var (_, x, y) = MapCatalog.RespawnPoint(GameSession.MapId);
        typeof(Game).GetMethod("Die", Any)!.Invoke(game, new object[] { "Teste.", new Vector2I(x, y) });
    }

    /// <summary>Quanto tempo o herói fica caído antes de renascer (s), como está no jogo.</summary>
    public double RespawnDelay() => Convert.ToDouble(F("RespawnDelay").GetRawConstantValue());

    /// <summary>O ponto de volta do mapa fica dentro da cidade? (a mesma conta do sinal do jogo)</summary>
    public bool RespawnInTown()
    {
        var (_, x, y) = MapCatalog.RespawnPoint(GameSession.MapId);
        return MovementRules.WalksAt(GameSession.MapId, x, y);
    }

    /// <summary>A que distância, no chão, este ponto fica da malha em que o herói anda (0 = em cima dela).</summary>
    public float OffNav(Node game, Vector3 point)
    {
        var agent = (NavigationAgent3D)Get(game, "_agent")!;
        var on = NavigationServer3D.MapGetClosestPoint(agent.GetNavigationMap(), point);
        return new Vector2(on.X - point.X, on.Z - point.Z).Length();
    }

    // ---- o que o herói veste e para onde olha (só para as fotos) -----------------------------------------------------

    /// <summary>Mostra o set de armadura do degrau pedido em todas as peças (-1 = corpo sem armadura). Não mexe na arma.</summary>
    public void Wear(Node game, int tier)
    {
        var model = (Node3D)Get(game, "_model")!;
        Game.ShowArmorTiers(Game.CollectArmorPieces(model), _ => tier < 0 ? ArmorSetRules.NoTier : tier);
    }

    /// <summary>O zoom da câmera do jogo (1 = o de sempre; menor = mais perto). A câmera chega lá aos poucos.</summary>
    public void Zoom(Node game, float zoom) => F("_zoomTarget").SetValue(game, zoom);

    /// <summary>Vira o herói de uma vez para este rumo do mundo (como o jogo faz ao atacar).</summary>
    public void Face(Node game, Vector3 direction)
    {
        if (new Vector2(direction.X, direction.Z).LengthSquared() < 0.0001f) return;
        ((Node3D)Get(game, "_model")!).Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Z), 0);
    }

    // ---- o que o herói tem nas mãos ------------------------------------------------------------------------------------

    /// <summary>
    /// Põe nas mãos do herói os itens dados (0 = mão vazia), direto no inventário offline, como o estado que o servidor
    /// mandaria, e reaplica o inventário pelo caminho do jogo (ApplyInventory → ApplyWeaponVisuals → HeroGearView.Show).
    /// Não passa pelas regras de equipar (nível, força, classe): o teste é do que aparece, não de quem pode usar.
    /// </summary>
    public Godot.Collections.Dictionary Hands(Node game, int right, int left)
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
        var ok = task.IsCompleted && task.Result;
        var result = new Godot.Collections.Dictionary { ["ok"] = ok, ["cavaleiro"] = Get(game, "_gear") is HeroGearView };
        if (!ok) result["erro"] = "o jogo não reaplicou o inventário na hora";
        return result;
    }

    // ---- o que está em cena --------------------------------------------------------------------------------------------

    private static MeshInstance3D? Piece(HeroGearView gear, string field) => Read<MeshInstance3D>(gear, field);

    private static bool Seen(MeshInstance3D? node) => node is not null && node.Mesh is not null && node.IsVisibleInTree();

    /// <summary>
    /// O quadro do jogo que acabou de passar: a cidade (o sinal cru e o estável), se a arma está guardada, o que aparece
    /// em cada mão e em cada lugar das costas, o clipe que toca e as fitas do rastro do ataque.
    /// </summary>
    public Godot.Collections.Dictionary State(Node game)
    {
        var gear = Get(game, "_gear") as HeroGearView;
        var anim = Get(game, "_anim") as AnimationPlayer;
        var playing = anim is not null && anim.IsPlaying();
        var clip = playing ? (string)anim!.CurrentAnimation : "";
        var hand = new Godot.Collections.Dictionary();
        var back = new Godot.Collections.Dictionary();
        if (gear is not null)
        {
            hand["direita"] = Seen(Piece(gear, "_hand"));
            hand["esquerda"] = Seen(Piece(gear, "_leftHand"));
            hand["escudo"] = Seen(Piece(gear, "_shield"));
            back["direita"] = Seen(Piece(gear, "_backRight"));
            back["esquerda"] = Seen(Piece(gear, "_backLeft"));
            back["escudo"] = Seen(Piece(gear, "_backShield"));
        }
        var mine = (Read<List<WeaponTrail>>(game, "_attackTrails") ?? new List<WeaponTrail>())
            .Count(t => IsInstanceValid(t) && !t.IsQueuedForDeletion());
        var clips = new Godot.Collections.Dictionary();
        foreach (var name in new[] { "Idle", "Walk", "Run", "Attack", "Attack2", "Hit", "Death", "Buff" }) clips[name] = gear?.SourceClip(name) ?? name;
        var player = (Node3D)Get(game, "_player")!;
        var (rightHand, leftHand) = HandsInBody(game);
        return new Godot.Collections.Dictionary
        {
            ["cavaleiro"] = gear is not null,
            ["cidade"] = InTown(game), ["cidade_estavel"] = (bool)Get(game, "_sheathTown")!,
            ["guardada"] = gear?.Sheathed ?? false,
            ["mao"] = hand, ["costas"] = back,
            ["tocando"] = playing, ["clipe"] = clip, ["acao"] = playing && AnimationRules.IsAction(clip),
            // o clipe que toca de fato por trás do nome (Attack -> Attack2H com espadão; Hit -> Hit na cidade)
            ["clipe_real"] = clip.Length > 0 ? gear?.SourceClip(clip) ?? clip : "",
            // 2026-12-11: a arma ficou na mão dentro da cidade porque a luta continua (alvo vivo, botão apertado)
            ["mantida"] = (bool)Get(game, "_sheathKept")!,
            // os punhos no espaço do corpo (m; não muda quando o herói vira): para medir salto de pose quadro a quadro
            ["mao_direita"] = rightHand, ["mao_esquerda"] = leftHand,
            ["ponto_s"] = playing ? anim!.CurrentAnimationPosition : 0.0, ["duracao_s"] = playing ? anim!.CurrentAnimationLength : 0.0,
            ["clipes"] = clips,
            ["fitas"] = mine, ["fitas_em_cena"] = game.GetChildren().OfType<WeaponTrail>().Count(t => !t.IsQueuedForDeletion()),
            ["morto"] = (bool)Get(game, "_dead")!,
            ["em"] = player.GlobalPosition,
        };
    }

    /// <summary>
    /// Onde estão os ossos das duas mãos no espaço do esqueleto, em metros do jogo: só a pose (o herói virar de uma vez
    /// para o alvo não entra na conta). Zero se o modelo não tem os ossos.
    /// </summary>
    private static (Vector3 Right, Vector3 Left) HandsInBody(Node game)
    {
        if (Get(game, "_model") is not Node3D model || model.FindChild("Skeleton3D", true, false) is not Skeleton3D skel) return default;
        var scale = skel.GlobalTransform.Basis.Scale.X;
        Vector3 At(string part)
        {
            for (var i = 0; i < skel.GetBoneCount(); i++)
                if (skel.GetBoneName(i).EndsWith(part, StringComparison.Ordinal)) return skel.GetBoneGlobalPose(i).Origin * scale;
            return Vector3.Zero;
        }
        return (At("RightHand"), At("LeftHand"));
    }

    /// <summary>A chave existe em hero_knight.pegadas.json (o encaixe de verdade)?</summary>
    public bool HasFit(string name) => WeaponLooks.Grip(name) is not null;

    /// <summary>O rastro do ataque: a chave e os clipes que têm fita (para o teste saber o que esperar de cada golpe).</summary>
    public Godot.Collections.Dictionary TrailTable()
    {
        var clips = new Godot.Collections.Dictionary();
        if (AttackTrailTable.Enabled)
            foreach (var (clip, count) in AttackTrailTable.Clips) clips[clip] = count;
        return new Godot.Collections.Dictionary { ["ligada"] = AttackTrailTable.Enabled, ["clipes"] = clips };
    }

    /// <summary>Quanto a origem do nó guardado fica para trás do osso das costas (m), pelo rumo em que o herói olha.</summary>
    private static float BehindBone(Node game, Node3D node, Node3D mount)
    {
        var model = (Node3D)Get(game, "_model")!;
        var forward = model.GlobalTransform.Basis.Z; // o herói olha para +Z do modelo (Face: Atan2(x, z))
        forward = new Vector3(forward.X, 0, forward.Z).Normalized();
        return -(node.GlobalPosition - mount.GlobalPosition).Dot(forward);
    }

    /// <summary>
    /// Medidas das peças que estão nas costas agora, no mundo: se a malha é a MESMA do nó da mão, de que altura a que
    /// altura do chão do herói ela vai (m), quanto a arma está inclinada a partir da vertical (graus), a que distância
    /// do osso das costas fica a origem do nó, e que encaixe o jogo usou nela (de pegadas.json ou o provisório do código).
    /// </summary>
    public Godot.Collections.Dictionary Back(Node game)
    {
        var result = new Godot.Collections.Dictionary();
        if (Get(game, "_gear") is not HeroGearView gear) return result;
        var feet = ((Node3D)Get(game, "_player")!).GlobalPosition.Y;
        foreach (var (key, backField, handField, fitField) in new[]
        {
            ("direita", "_backRight", "_hand", "_fitRight"),
            ("esquerda", "_backLeft", "_leftHand", "_fitLeft"),
            ("escudo", "_backShield", "_shield", "_fitShield"),
        })
        {
            var node = Piece(gear, backField);
            if (!Seen(node)) continue;
            var box = node!.Mesh.GetAabb();
            var (low, high) = (float.MaxValue, float.MinValue);
            for (var i = 0; i < 8; i++)
            {
                var y = (node.GlobalTransform * box.GetEndpoint(i)).Y - feet;
                (low, high) = (Math.Min(low, y), Math.Max(high, y));
            }
            var along = node.GlobalTransform.Basis.Y.Normalized(); // o comprimento da arma (o alto do escudo)
            var mount = node.GetParent<Node3D>();
            // o encaixe que o JOGO usou nesta peça e se ele veio de pegadas.json (HeroGearView.PlaceOnBack)
            var (fit, real) = Read<(string, bool)>(gear, fitField);
            var file = WeaponLooks.Grip(fit ?? "");
            result[key] = new Godot.Collections.Dictionary
            {
                ["mesma_malha_da_mao"] = ReferenceEquals(node.Mesh, Piece(gear, handField)?.Mesh),
                ["altura_min_m"] = low, ["altura_max_m"] = high,
                ["graus_da_vertical"] = Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(Math.Abs(along.Dot(Vector3.Up)), 0f, 1f))),
                ["origem_ao_osso_m"] = node.GlobalPosition.DistanceTo(mount.GlobalPosition),
                ["encaixe"] = fit ?? "", ["encaixe_de_verdade"] = real,
                // com encaixe de verdade, a matriz do nó tem de ser a do arquivo, sem tirar nem pôr
                ["igual_ao_arquivo"] = real && file is { } f && node.Transform.IsEqualApprox(f),
                ["osso"] = mount is BoneAttachment3D bone ? bone.BoneName : "",
                // matriz com determinante negativo = a peça aparece espelhada em relação à da mão
                ["espelhada"] = node.Transform.Basis.Determinant() < 0,
                ["tras_do_osso_m"] = BehindBone(game, node, mount),
            };
        }
        return result;
    }
}
