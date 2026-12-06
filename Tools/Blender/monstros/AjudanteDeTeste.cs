using System;
using System.Collections;
using System.Reflection;
using Godot;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE. Não faz parte do jogo: fica em Tools/Blender/monstros/ (fora do projeto do cliente) e é copiado para
/// Client/Scripts só na cópia de teste, pra o conferidor fotos_monstros.gd conseguir, de fora, o que no jogo vem do
/// servidor ou do clique do jogador: escolher o mapa, acordar um monstro de invasão, pôr um monstro perto do herói e
/// derrubá-lo. Tudo passa pelo código normal do jogo (Monster.Tick, PlayAttack, PlayDeath, Revive): aqui só muda o
/// estado lógico do monstro, do jeito que o servidor mudaria.
/// </summary>
public partial class AjudanteDeTeste : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public void SetMap(int id) => GameSession.MapId = id;

    public int Map() => GameSession.MapId;

    private static IDictionary Monsters(Node game) => (IDictionary)typeof(Game).GetField("_monsters", Any)!.GetValue(game)!;

    private static object? Monster(Node game, int id)
    {
        var all = Monsters(game);
        return all.Contains(id) ? all[id] : null;
    }

    private static MonsterState State(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    private static object? Field(object o, string name) => o.GetType().GetField(name, Any)?.GetValue(o);

    /// <summary>Todos os monstros do mapa: id, nome, posição lógica, vivo, adormecido.</summary>
    public Godot.Collections.Array List(Node game)
    {
        var list = new Godot.Collections.Array();
        foreach (DictionaryEntry entry in Monsters(game))
        {
            var s = State(entry.Value!);
            list.Add(new Godot.Collections.Dictionary { ["id"] = s.SpawnId, ["name"] = s.Name, ["x"] = s.X, ["y"] = s.Y, ["alive"] = s.Alive, ["dormant"] = s.Dormant });
        }
        return list;
    }

    /// <summary>Mundo 3D → unidade lógica do mapa atual (a mesma conta do jogo).</summary>
    public Vector2 ToLogical(Vector3 world) => (Vector2)typeof(Game).GetMethod("WorldToLogicalF", Any)!.Invoke(null, new object[] { world })!;

    public Vector3 ToWorld(Vector2 logical) => (Vector3)typeof(Game).GetMethod("LogicalToWorldF", Any)!.Invoke(null, new object[] { logical.X, logical.Y })!;

    /// <summary>Acorda um monstro de invasão (o que o servidor faz quando a invasão começa).</summary>
    public void Wake(Node game, int id)
    {
        if (Monster(game, id) is { } m) State(m).SetDormant(false);
    }

    public void Sleep(Node game, int id)
    {
        if (Monster(game, id) is { } m) State(m).SetDormant(true);
    }

    /// <summary>Muda a casa e a posição do monstro (unidades lógicas).</summary>
    public void Place(Node game, int id, Vector2 at)
    {
        if (Monster(game, id) is not { } m) return;
        var s = State(m);
        (s.HomeX, s.HomeY, s.X, s.Y, s.WanderX, s.WanderY) = (at.X, at.Y, at.X, at.Y, at.X, at.Y);
        (s.Target, s.Returning, s.Moving, s.StuckFor) = (null, false, false, 0);
    }

    /// <summary>Tira todo o HP (o que um golpe do herói faria).</summary>
    public void Kill(Node game, int id)
    {
        if (Monster(game, id) is { } m) MonsterBrain.ApplyDamage(State(m), State(m).Hp, Guid.Empty);
    }

    /// <summary>
    /// Manda o monstro bater (o que o jogo faz quando o servidor avisa do golpe) e devolve o que o jogo devolve:
    /// em quantos segundos o golpe acerta. Online, o número do dano e o tiro saem depois desse tempo.
    /// </summary>
    public double Strike(Node game, int id, Vector3 victim)
    {
        if (Monster(game, id) is not { } m) return -1;
        return (double)m.GetType().GetMethod("PlayAttack")!.Invoke(m, new object[] { victim })!;
    }

    /// <summary>Enche a vida do herói, pra ele aguentar a sessão de fotos.</summary>
    public void HealHero(Node game)
    {
        var stats = Field(game, "_stats")!;
        var max = (int)stats.GetType().GetProperty("MaxHp")!.GetValue(stats)!;
        stats.GetType().GetMethod("SetHp")!.Invoke(stats, new object[] { max, max });
    }

    /// <summary>O que o cliente calculou para o monstro: ritmo do andar, instante do golpe, estado.</summary>
    public Godot.Collections.Dictionary Info(Node game, int id)
    {
        if (Monster(game, id) is not { } m) return new Godot.Collections.Dictionary();
        var s = State(m);
        return new Godot.Collections.Dictionary
        {
            ["name"] = s.Name, ["level"] = s.Level, ["alive"] = s.Alive, ["dormant"] = s.Dormant, ["hp"] = s.Hp, ["x"] = s.X, ["y"] = s.Y, ["moving"] = s.Moving,
            ["chasing"] = s.Target is not null, ["attack_in"] = s.AttackIn,
            ["walk_clip_speed"] = (float)Field(m, "_walkClipSpeed")!, ["strike_at"] = (double)Field(m, "_strikeAt")!, ["fly_height"] = (float)Field(m, "_flyHeight")!,
            ["busy"] = (double)Field(m, "_busy")!, ["follow_speed"] = (float)Field(m, "_followSpeed")!, ["hide_in"] = (double)Field(m, "_hideIn")!,
        };
    }
}
