using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using MUClassicEvolution.Client.Effects;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// SÓ DE TESTE (VFX, 2026-12-08). Não faz parte do jogo: fica em Tools/Efeitos/ e é copiado para Client/Scripts só na
/// cópia de teste (C:\tmp\mu178), para o roteiro filmar_efeitos.gd usar uma habilidade pelo caminho normal do jogo
/// (o mesmo CastAreaAsync da barra de atalhos: clipe, rastro, espera do golpe, efeito, dano offline) e medir o custo.
/// </summary>
public partial class AjudanteEfeitos : Node
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static object? Get(Node game, string name) => typeof(Game).GetField(name, Any)!.GetValue(game);

    private static IDictionary Monsters(Node game) => (IDictionary)Get(game, "_monsters")!;

    private static MonsterState State(object monster) => (MonsterState)monster.GetType().GetProperty("State")!.GetValue(monster)!;

    /// <summary>Usa a habilidade em volta (Golpe Giratório 906, Golpe Furioso 907) pela função do jogo.</summary>
    public void CastArea(Node game, int skillId)
    {
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastAreaAsync", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId] });
    }

    /// <summary>Golpe normal com rastro: o mesmo PlayAction do ataque e o StartWeaponTrail do VFX.</summary>
    public void AttackWithTrail(Node game, string clip)
    {
        typeof(Game).GetMethod("PlayAction", Any)!.Invoke(game, new object[] { clip, 0.8, true });
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(game, new object?[] { new Color(0.8f, 0.9f, 1f, 0.85f), null });
    }

    /// <summary>Vira o herói para o ângulo (rad, em Y), como o FaceTowards do jogo.</summary>
    public void Face(Node game, float yaw) => ((Node3D)Get(game, "_model")!).Rotation = new Vector3(0, yaw, 0);

    public float AreaRadiusMeters() => (float)typeof(Game).GetField("AreaRadiusMeters", Any)!.GetValue(null)!;

    public float WorldScale() => (float)typeof(Game).GetField("WorldScale", Any)!.GetValue(null)!;

    /// <summary>Monstro forte o bastante para não morrer na filmagem (HP no estado lógico, como o servidor mandaria).</summary>
    public void Tough(Node game, int id)
    {
        var all = Monsters(game);
        if (!all.Contains(id)) return;
        var s = State(all[id]!);
        (s.Hp, s.Alive) = (999999, true);
    }

    /// <summary>O mesmo que o jogo faria no instante do golpe, sem herói: dez cópias para medir o custo.</summary>
    public void PlayTwisting(Node game, Vector3 center, float radius, Godot.Collections.Array<Vector3> targets) =>
        TwistingSlashVfx.Play(game, center, radius, targets);

    /// <summary>Troca a qualidade de gráficos (0 Baixo, 1 Médio, 2 Alto, 3 Ultra) e aplica na cena, como o menu de opções.</summary>
    public void SetQuality(Node game, int level)
    {
        GraphicsSettings.Quality = (GraphicsQuality)level;
        GraphicsSettings.Apply(game);
    }

    /// <summary>Manda o herói andar até o ponto (o mesmo destino de um clique no chão).</summary>
    public void WalkTo(Node game, Vector3 to) => typeof(Game).GetField("_moveTarget", Any)!.SetValue(game, (Vector3?)to);

    /// <summary>O ataque automático do jogo (TryAttack) contra o monstro, como o _Process faz quando o alvo está ao alcance.</summary>
    /// <param name="ready">zera o intervalo do ataque antes (só no lançamento: o ataque fica pronto durante o golpe;
    /// depois disso o intervalo corre como no jogo).</param>
    public bool TryAutoAttack(Node game, int id, bool ready)
    {
        var all = Monsters(game);
        if (!all.Contains(id)) return false;
        if (ready) typeof(Game).GetField("_attackCooldown", Any)!.SetValue(game, 0.0);
        typeof(Game).GetMethod("TryAttack", Any)!.Invoke(game, new[] { all[id] });
        return true;
    }

    public void PlayRageful(Node game, Vector3 caster, Vector3 strike, float radius, Godot.Collections.Array<Vector3> targets) =>
        RagefulBlowVfx.Play(game, caster, strike, radius, targets, 11);

    public void StartTrail(Node game, Color color) =>
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(game, new object?[] { color, null });

    /// <summary>Cria <paramref name="copies"/> cópias (heróis em roda) e devolve quanto tempo de processador a criação levou (ms).</summary>
    public double SpawnMany(Node game, int skill, Vector3 spot, float radius, int copies)
    {
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var i = 0; i < copies; i++)
        {
            var a = Mathf.Tau * i / 10f;
            var c = copies == 1 ? spot : spot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 5f;
            var targets = new[] { c + new Vector3(2, 0, 0), c + new Vector3(-1.5f, 0, 3), c + new Vector3(0, 0, -5) };
            if (skill == 906) TwistingSlashVfx.Play(game, c, radius, targets);
            else RagefulBlowVfx.Play(game, c, c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 1.3f, radius, targets, 11 + i);
        }
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    /// <summary>Distância no chão entre a raiz do Golpe Giratório vivo e o herói (prova de que o anel anda com ele); -1 = nenhum.</summary>
    public float RootOffset(Node game, Node3D hero)
    {
        foreach (var root in game.GetChildren().OfType<VfxNode>())
            if (root.Visible && root.Follow is not null)
                return new Vector2(root.GlobalPosition.X - hero.GlobalPosition.X, root.GlobalPosition.Z - hero.GlobalPosition.Z).Length();
        return -1f;
    }

    /// <summary>Onde a arma bate no chão agora (a mesma conta do jogo).</summary>
    public Vector3 StrikePoint(Node game) => (Vector3)typeof(Game).GetMethod("WeaponStrikePoint", Any)!.Invoke(game, null)!;

    /// <summary>
    /// O que está vivo de efeito na cena: raízes, rastros, nós, partículas, luzes. Os efeitos são filhos diretos do Game
    /// (o Godot renomeia os repetidos, então a conta é pelo tipo, não pelo nome).
    /// </summary>
    public Godot.Collections.Dictionary Count(Node game)
    {
        int roots = 0, trails = 0, nodes = 0, particles = 0, emitting = 0, lights = 0, draws = 0;
        void Walk(Node n)
        {
            nodes++;
            if (n is CpuParticles3D p) { particles += p.Amount; if (p.Emitting) emitting += p.Amount; }
            if (n is OmniLight3D) lights++;
            if (n is GeometryInstance3D) draws++;
            foreach (var c in n.GetChildren()) Walk(c);
        }
        foreach (var c in game.GetChildren())
        {
            if (c is VfxNode) roots++;
            else if (c is WeaponTrail) trails++;
            else continue;
            Walk(c);
        }
        return new Godot.Collections.Dictionary
        {
            ["roots"] = roots, ["live"] = VfxNode.Live, ["trails"] = trails, ["nodes"] = nodes, ["particles"] = particles,
            ["emitting"] = emitting, ["lights"] = lights, ["draws"] = draws,
        };
    }

    /// <summary>As pontas das lâminas do Giratório (maior distância ao centro), para medir o raio no quadro.</summary>
    public float BladeReach(Node game)
    {
        var best = 0f;
        foreach (var root in game.GetChildren().OfType<VfxNode>())
        foreach (var mm in root.GetChildren().OfType<MultiMeshInstance3D>().Where(m => m.Name.ToString().StartsWith("Blades")))
        {
            var m = mm.Multimesh;
            for (var i = 0; i < m.InstanceCount; i++)
            {
                var t = m.GetInstanceTransform(i);
                var tip = t * new Vector3(1, 0, 0);
                best = Math.Max(best, new Vector2(tip.X, tip.Z).Length());
            }
        }
        return best;
    }

    /// <summary>Quanto as fendas do Furioso alcançam (maior distância ao herói de um vértice da malha da fenda).</summary>
    public float CrackReach(Node game)
    {
        var best = 0f;
        foreach (var root in game.GetChildren().OfType<VfxNode>())
        foreach (var mi in root.FindChildren("Fissure", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            if (mi.Mesh is not ArrayMesh am || am.GetSurfaceCount() == 0) continue;
            var verts = (Vector3[])am.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
            // as pontas das fendas: a borda de fora da fita, contada pelo centro da área (a raiz)
            foreach (var v in verts) best = Math.Max(best, new Vector2(v.X, v.Z).Length());
        }
        return best;
    }
}
