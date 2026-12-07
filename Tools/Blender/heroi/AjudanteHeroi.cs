using System;
using System.Collections;
using System.Reflection;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (rodada 168). Não faz parte do jogo: fica em Tools/Blender/heroi/ e é copiado para Client/Scripts só na
/// cópia de teste (C:\tmp\mu167), pra o conferidor jogo_heroi.gd conseguir, de fora, o que no jogo vem do clique do
/// jogador: mandar o herói andar até um ponto, mirar num monstro, trocar a armadura mostrada. Tudo passa pelo código
/// normal do jogo (o mesmo _moveTarget e _attackTarget do clique, o mesmo Play/PlayAttack): aqui só se dá a ordem.
/// </summary>
public partial class AjudanteHeroi : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static FieldInfo F(string name) => typeof(Game).GetField(name, Any)!;

    private static object? Get(Node game, string name) => F(name).GetValue(game);

    public void SetMap(int id) => GameSession.MapId = id;

    public void SetClass(int id) => GameSession.ActiveCharacterClass = (byte)id;

    /// <summary>O clique no chão: o herói anda (ou corre) até lá pelo caminho do jogo.</summary>
    public void WalkTo(Node game, Vector3 point)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, (Vector3?)point);
    }

    public void Stop(Node game)
    {
        F("_attackTarget").SetValue(game, null);
        F("_moveTarget").SetValue(game, null);
    }

    public bool Walking(Node game) => Get(game, "_moveTarget") is not null;

    private static IDictionary Monsters(Node game) => (IDictionary)Get(game, "_monsters")!;

    private static MonsterState State(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    public Godot.Collections.Array List(Node game)
    {
        var list = new Godot.Collections.Array();
        foreach (DictionaryEntry entry in Monsters(game))
        {
            var s = State(entry.Value!);
            var at = (Vector3)entry.Value!.GetType().GetProperty("Position")!.GetValue(entry.Value)!;
            list.Add(new Godot.Collections.Dictionary { ["id"] = s.SpawnId, ["name"] = s.Name, ["x"] = s.X, ["y"] = s.Y, ["alive"] = s.Alive, ["dormant"] = s.Dormant, ["hp"] = s.Hp, ["at"] = at });
        }
        return list;
    }

    public Vector2 ToLogical(Vector3 world) => (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { world })!;

    /// <summary>Muda a casa e a posição do monstro (unidades lógicas) e o deixa quieto.</summary>
    public void Place(Node game, int id, Vector2 at)
    {
        var all = Monsters(game);
        if (!all.Contains(id)) return;
        var s = State(all[id]!);
        (s.HomeX, s.HomeY, s.X, s.Y, s.WanderX, s.WanderY) = (at.X, at.Y, at.X, at.Y, at.X, at.Y);
        (s.Target, s.Returning, s.Moving, s.StuckFor) = (null, false, false, 0);
    }

    /// <summary>Adormece um monstro (como os de invasão fora de hora), pra ele não entrar na filmagem.</summary>
    public void Sleep(Node game, int id)
    {
        var all = Monsters(game);
        if (all.Contains(id)) State(all[id]!).SetDormant(true);
    }

    /// <summary>O clique no monstro: o herói vai até ele e bate, como no jogo.</summary>
    public void Attack(Node game, int id)
    {
        var all = Monsters(game);
        if (!all.Contains(id)) return;
        F("_moveTarget").SetValue(game, null);
        F("_attackTarget").SetValue(game, all[id]);
    }

    public bool Attacking(Node game) => Get(game, "_attackTarget") is not null;

    /// <summary>Mata um monstro na hora (como o último golpe): cai, some e renasce depois de <paramref name="respawn"/> segundos.</summary>
    public void Slay(Node game, int id, double respawn)
    {
        var all = Monsters(game);
        if (!all.Contains(id)) return;
        var s = State(all[id]!);
        (s.Hp, s.Alive, s.RespawnIn, s.Target) = (0, false, respawn, null);
    }

    public void HealHero(Node game)
    {
        var stats = Get(game, "_stats")!;
        var max = (int)stats.GetType().GetProperty("MaxHp")!.GetValue(stats)!;
        stats.GetType().GetMethod("SetHp")!.Invoke(stats, new object[] { max, max });
    }

    /// <summary>Mostra o set de armadura do degrau pedido em todas as peças (-1 = corpo sem armadura) e a arma.</summary>
    public void Wear(Node game, int tier, bool weapon)
    {
        var model = (Node3D)Get(game, "_model")!;
        Game.ShowArmorTiers(Game.CollectArmorPieces(model), _ => tier < 0 ? ArmorSetRules.NoTier : tier);
        if (Get(game, "_sword") is Node3D sword) sword.Visible = weapon;
    }

    /// <summary>O que o jogo calculou para o herói neste quadro.</summary>
    public Godot.Collections.Dictionary Info(Node game)
    {
        var anim = Get(game, "_anim") as AnimationPlayer;
        var inTown = (bool)typeof(Game).GetProperty("InTown", Any)!.GetValue(game)!;
        var speed = (float)typeof(Game).GetProperty("CurrentWalkSpeed", Any)!.GetValue(game)!;
        var player = (CharacterBody3D)Get(game, "_player")!;
        return new Godot.Collections.Dictionary
        {
            ["clip"] = anim?.CurrentAnimation ?? "", ["pos"] = anim?.CurrentAnimationPosition ?? 0.0, ["scale"] = anim?.SpeedScale ?? 0f,
            ["playing"] = anim?.IsPlaying() ?? false, ["in_town"] = inTown, ["walk_speed"] = speed,
            ["velocity"] = new Vector2(player.Velocity.X, player.Velocity.Z).Length(),
            // a velocidade que o jogo usa para ESTE modelo (Game.Players.cs, ClipSpeedsOf), nao a constante geral
            ["walk_clip_speed"] = (float)Get(game, "_walkClipSpeed")!, ["run_clip_speed"] = (float)Get(game, "_runClipSpeed")!,
            ["zoom"] = (float)Get(game, "_zoom")!, ["zoom_target"] = (float)Get(game, "_zoomTarget")!,
        };
    }

    /// <summary>O herói leva um golpe: a mesma função do jogo que mostra o dano e toca o Hit (só quando ele está parado).</summary>
    public void Hurt(Node game, int damage) => typeof(Game).GetMethod("ShowPlayerHit", Any)!.Invoke(game, new object[] { damage, false });

    /// <summary>O herói morre: a mesma função do jogo (toca o Death e marca o renascimento na cidade).</summary>
    public void Kill(Node game)
    {
        var p = ToLogical(((Node3D)Get(game, "_player")!).GlobalPosition);
        typeof(Game).GetMethod("Die", Any)!.Invoke(game, new object[] { "Teste.", new Vector2I((int)p.X, (int)p.Y) });
    }

    /// <summary>Toca um golpe pela função do jogo (PlayAction): mesmo ritmo e mesma mistura de quando a habilidade é usada.</summary>
    public void PlayAction(Node game, string clip, double window) =>
        typeof(Game).GetMethod("PlayAction", Any)!.Invoke(game, new object[] { clip, window, true });

    public string[] Clips(Node game) => (Get(game, "_anim") as AnimationPlayer)?.GetAnimationList() ?? Array.Empty<string>();

    public double ClipLength(Node game, string clip) => (Get(game, "_anim") as AnimationPlayer)?.GetAnimation(clip).Length ?? 0;

    public void Zoom(Node game, float zoom) => F("_zoomTarget").SetValue(game, zoom);

    private Mesh? _originalSword;

    /// <summary>
    /// Teste de conceito de arma (#169): troca a malha da espada do herói por um .glb solto do disco, no mesmo lugar
    /// da mão. O .glb tem que estar no quadro da espada atual (comprimento em Y, pomo em -Y, meio do punho em y = -0,40).
    /// Caminho vazio devolve a espada original.
    /// </summary>
    public bool SwapSword(Node game, string path)
    {
        if (Get(game, "_sword") is not MeshInstance3D sword) return false;
        _originalSword ??= sword.Mesh;
        foreach (var child in sword.GetChildren())
            if (child.Name.ToString().StartsWith("ArmaTeste")) { sword.RemoveChild(child); child.QueueFree(); }
        if (path == "") { sword.Mesh = _originalSword; return true; }
        var doc = new GltfDocument();
        var state = new GltfState();
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return false;
        scene.Name = "ArmaTeste";
        sword.Mesh = null;
        sword.AddChild(scene);
        return true;
    }
}
