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
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(game, new object?[] { new Color(0.8f, 0.9f, 1f, 0.85f), null, false });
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
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(game, new object?[] { color, null, false });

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

    // --- lote 1: golpes de arma de alvo único ------------------------------------------------------------

    /// <summary>
    /// A arma do lote 1 que dá o golpe (a mesma tabela do jogo, ClassicSkills.WeaponSkill) e se o golpe entra na barra
    /// do Dark Knight com ela. O modelo do herói tem uma arma só (a espada): a arma equipada não muda o desenho.
    /// </summary>
    public string WeaponFor(int skillId)
    {
        foreach (var w in new[] { 901, 902, 903, 904, 45, 25, 26, 27 })
            if (ClassicSkills.WeaponSkill(w) == skillId)
                return $"arma {w} -> golpe {ClassicSkills.WeaponSkill(w)}; na barra do DK com ela: {ClassicSkills.Bar(CharacterClass.DarkKnight, w).Contains(skillId)}";
        return "nenhuma arma da tabela dá este golpe";
    }

    /// <summary>Usa o golpe de alvo único no monstro pela função do jogo (CastSingleAsync: clipe, rastro, espera do golpe, efeito, dano offline).</summary>
    public bool CastSingle(Node game, int skillId, int monsterId)
    {
        var all = Monsters(game);
        if (!all.Contains(monsterId)) return false;
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastSingleAsync", Any)!.Invoke(game, new[] { SkillCatalog.Templates[skillId], all[monsterId] });
        return true;
    }

    /// <summary>
    /// O golpe de arma vivo: nome, e a caixa (no mundo) da forma do golpe (a primeira peça) e de tudo que brilha,
    /// medidas a partir dos pés do herói: comprimento à frente, altura de cima, largura.
    /// </summary>
    public Godot.Collections.Dictionary StrikeInfo(Node game, Node3D hero)
    {
        foreach (var root in game.GetChildren().OfType<VfxNode>())
        {
            if (!root.Name.ToString().StartsWith(Vfx.Prefix + "Strike") || root.GetChildCount() == 0 || root.GetChild(0) is not MeshInstance3D shape) continue;
            // pelos vértices da malha no mundo (a caixa do mundo cresce com a rotação e exagera o alcance)
            float low = float.MaxValue, top = float.MinValue, far = 0f;
            var verts = (Vector3[])shape.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
            foreach (var v in verts)
            {
                var w = shape.GlobalTransform * v - hero.GlobalPosition;
                low = Math.Min(low, w.Y);
                top = Math.Max(top, w.Y);
                far = Math.Max(far, new Vector2(w.X, w.Z).Length());
            }
            return new Godot.Collections.Dictionary { ["name"] = root.Name.ToString(), ["age"] = root.Age, ["low"] = low, ["top"] = top, ["far"] = far };
        }
        return new Godot.Collections.Dictionary { ["name"] = "" };
    }

    /// <summary>
    /// Só na filmagem: esconde o nome e a vida em cima dos monstros (o rótulo cai em cima do herói nas tomadas de
    /// frente e cobre o efeito). O jogo liga o rótulo de novo a cada quadro, então o roteiro chama isto todo quadro.
    /// </summary>
    public void HideLabels(Node game)
    {
        foreach (var m in Monsters(game).Values)
            if (m!.GetType().GetField("_label", Any)?.GetValue(m) is Label3D label) label.Visible = false;
    }

    /// <summary>Cria <paramref name="copies"/> golpes de arma do estilo (heróis em roda, alvo a 2 m) e devolve o tempo da criação (ms).</summary>
    public double SpawnStrikes(Node game, int style, Vector3 spot, int copies)
    {
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var i = 0; i < copies; i++)
        {
            var a = Mathf.Tau * i / 10f;
            var c = copies == 1 ? spot : spot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4f;
            var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            WeaponStrikeVfx.Play(game, c, f, c + f * 2f, WeaponStrikeVfx.All[style]);
        }
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    public string StyleName(int style) => WeaponStrikeVfx.All[style].Name;

    public Color StyleColor(int style) => WeaponStrikeVfx.All[style].Color;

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
    // --- lote 2: Golpe Mortal (908) ------------------------------------------------------------------------

    /// <summary>
    /// SIMULAÇÃO da D3 (a regra de hoje é alvo único e o jogo não manda vizinhos ao efeito): acrescenta ao Golpe Mortal
    /// que acabou de nascer o vento até os vizinhos dados, com o tempo que o golpe já tem. Devolve se achou o golpe.
    /// </summary>
    public bool SimulateNeighbors(Node game, Vector3 target, Godot.Collections.Array<Vector3> neighbors)
    {
        var root = game.GetChildren().OfType<VfxNode>().FirstOrDefault(r => r.Name.ToString() == Vfx.Prefix + "StrikeDeathStab");
        if (root is null) return false;
        var cam = (Camera3D)game.GetNode("Camera3D");
        DeathStabVfx.AddNeighbors(root, target, neighbors.ToList(), cam.GlobalTransform.Basis.Z, root.Age);
        return true;
    }

    /// <summary>
    /// Até onde o Golpe Mortal vivo chega em volta do alvo (no chão, m): a maior distância ao alvo de um vértice das
    /// peças do impacto e dos vizinhos (tudo menos o eixo e a espiral, que vêm do herói). E a largura da espiral agora.
    /// </summary>
    public Godot.Collections.Dictionary DeathStabSpread(Node game, Vector3 target)
    {
        float spread = 0f, helix = 0f;
        foreach (var root in game.GetChildren().OfType<VfxNode>().Where(r => r.Name.ToString() == Vfx.Prefix + "StrikeDeathStab"))
        {
            var pieces = root.GetChildren().OfType<MeshInstance3D>().ToList();
            for (var i = 0; i < pieces.Count; i++)
            {
                var mi = pieces[i];
                if (!mi.Visible || mi.Mesh is not ArrayMesh am || am.GetSurfaceCount() == 0) continue;
                var verts = (Vector3[])am.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
                if (i == 1)
                {
                    // a espiral: o maior afastamento do eixo (X local), já com a escala de abrir
                    foreach (var v in verts) helix = Math.Max(helix, 2f * (mi.Basis * new Vector3(0, v.Y, v.Z)).Length());
                    continue;
                }
                if (i == 0) continue;
                foreach (var v in verts)
                {
                    var w = mi.GlobalTransform * v - target;
                    spread = Math.Max(spread, new Vector2(w.X, w.Z).Length());
                }
            }
        }
        return new Godot.Collections.Dictionary { ["spread"] = spread, ["helix"] = helix };
    }

    /// <summary>Cria <paramref name="copies"/> Golpes Mortais (heróis em roda, alvo a 2 m, com 0 ou 2 vizinhos a 1,2 m) e devolve o tempo da criação (ms).</summary>
    public double SpawnDeathStabs(Node game, Vector3 spot, int copies, int neighbors)
    {
        var cam = (Camera3D)game.GetNode("Camera3D");
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var i = 0; i < copies; i++)
        {
            var a = Mathf.Tau * i / 10f;
            var c = copies == 1 ? spot : spot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4f;
            var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var side = f.Cross(Vector3.Up);
            var t = c + f * 2f;
            var near = neighbors == 0 ? null : new List<Vector3> { t + side * 1.2f, t - side * 1.2f }.Take(neighbors).ToList();
            DeathStabVfx.Play(game, c, f, t, near, -cam.GlobalTransform.Basis.Z);
        }
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    // --- lote 3: Defesa (911) e Fortaleza Maior (909) -------------------------------------------------------

    /// <summary>Usa o buff pela função do jogo (CastBuffAsync: gesto, espera do gesto, lançamento, sinal contínuo).</summary>
    public void CastBuff(Node game, int skillId)
    {
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        typeof(Game).GetMethod("CastBuffAsync", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId] });
    }

    /// <summary>SÓ NO TESTE: encurta a Fortaleza Maior para acabar daqui a <paramref name="seconds"/> s (para filmar o fim).</summary>
    public void ShortenFortitude(Node game, double seconds) =>
        typeof(Game).GetField("_fortitudeUntil", Any)!.SetValue(game, (double)Get(game, "_clock")! + seconds);

    /// <summary>Quanto falta de cada buff pelo relógio do cliente, e se o herói está morto.</summary>
    public Godot.Collections.Dictionary BuffLeft(Node game)
    {
        var clock = (double)Get(game, "_clock")!;
        return new Godot.Collections.Dictionary
        {
            ["fortaleza"] = (double)Get(game, "_fortitudeUntil")! - clock,
            ["defesa"] = (double)Get(game, "_buffUntil")! - clock,
            ["morto"] = (bool)Get(game, "_dead")!,
        };
    }

    /// <summary>Os nomes das raízes de efeito vivas agora.</summary>
    public string[] Roots(Node game) => game.GetChildren().OfType<VfxNode>().Select(r => r.Name.ToString()).ToArray();

    /// <summary>As auras que já existem no jogo, para comparar: Dano/Defesa Maior da elfa (Aura dourada), Barreira de Alma (Aura + anel azul) e Cura (Aura verde).</summary>
    public void OldAuras(Node game, Vector3 elf, Vector3 barrier, Vector3 heal)
    {
        SkillEffects.Aura(game, elf, new Color(1f, 0.82f, 0.25f));
        SkillEffects.Aura(game, barrier, new Color(1f, 0.82f, 0.25f));
        SkillEffects.Ring(game, barrier, new Color(0.55f, 0.75f, 1f), 1.4f);
        SkillEffects.Aura(game, heal, new Color(0.5f, 1f, 0.55f));
    }

    /// <summary>
    /// <paramref name="copies"/> heróis parados em roda (4 m), cada um com os DOIS sinais contínuos ligados por
    /// <paramref name="seconds"/> s (o pior caso: Defesa e Fortaleza juntas). Devolve o tempo da criação (ms).
    /// </summary>
    public double SpawnBuffHolds(Node game, Vector3 spot, int copies, double seconds)
    {
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var end = Time.GetTicksMsec() / 1000.0 + seconds;
        for (var i = 0; i < copies; i++)
        {
            var a = Mathf.Tau * i / Math.Max(1, copies);
            var at = copies == 1 ? spot : spot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4f;
            var anchor = Vfx.Spawn(game, "Heroi" + i, at, seconds + 1);
            var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            foreach (var buff in new[] { HeroBuff.Defense, HeroBuff.Fortitude })
                HeroBuffVfx.Hold(game, anchor, () => f, buff, () => end - Time.GetTicksMsec() / 1000.0);
        }
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    // --- integração: efeito + movimento próprio ----------------------------------------------------------------

    /// <summary>A ponta e o cabo da espada do herói no mundo agora (vazio se não houver espada visível).</summary>
    public Godot.Collections.Dictionary Blade(Node game)
    {
        if (Get(game, "_sword") is not Node3D sword || !sword.IsVisibleInTree()) return new Godot.Collections.Dictionary();
        var (grip, tip) = WeaponTrail.BladeAxis(sword);
        return new Godot.Collections.Dictionary { ["tip"] = sword.GlobalTransform * tip, ["grip"] = sword.GlobalTransform * grip };
    }

    /// <summary>
    /// A forma do golpe vivo mais perto do ponto dado: a menor distância de um vértice da primeira peça de cada raiz de
    /// efeito ao ponto, e a altura desse vértice (m, do chão do herói). Raízes "Strike*" (lotes 1 e 2) e as do Giratório e do Furioso.
    /// </summary>
    public Godot.Collections.Dictionary NearestShape(Node game, Vector3 point, Node3D hero)
    {
        float best = float.MaxValue, height = 0f;
        var name = "";
        foreach (var root in game.GetChildren().OfType<VfxNode>())
        {
            var n = root.Name.ToString();
            if (!n.StartsWith(Vfx.Prefix + "Strike") && !n.Contains("Twist") && !n.Contains("Rage")) continue;
            foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Take(3))
            {
                if (mi.Mesh is not ArrayMesh am || am.GetSurfaceCount() == 0 || !mi.IsVisibleInTree()) continue;
                var verts = (Vector3[])am.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex];
                foreach (var v in verts)
                {
                    var w = mi.GlobalTransform * v;
                    var d = w.DistanceTo(point);
                    if (d < best) (best, height, name) = (d, w.Y - hero.GlobalPosition.Y, n);
                }
            }
        }
        return new Godot.Collections.Dictionary { ["dist"] = best == float.MaxValue ? -1f : best, ["height"] = height, ["name"] = name };
    }

    /// <summary>Para onde o herói olha agora (no chão).</summary>
    public Vector3 HeroForward(Node game) => (Vector3)typeof(Game).GetProperty("HeroForward", Any)!.GetValue(game)!;
    /// <summary>Põe o golpe no atalho 0 do herói (só no teste) com o monstro como alvo do ataque; devolve o atalho.</summary>
    public int PutInSlot(Node game, int skillId, int monsterId)
    {
        var skills = (System.Collections.IList)Get(game, "_skills")!;
        skills[0] = SkillCatalog.Templates[skillId];
        typeof(Game).GetField("_attackTarget", Any)!.SetValue(game, Monsters(game)[monsterId]);
        typeof(Game).GetField("_skillInFlight", Any)!.SetValue(game, false);
        return 0;
    }

    /// <summary>Aperta o atalho (UseSkillSlot, o caminho do teclado).</summary>
    public void UseSlot(Node game, int slot) => typeof(Game).GetMethod("UseSkillSlot", Any)!.Invoke(game, new object[] { slot });

    /// <summary>O alcance do golpe pela regra do cliente (ReachOf).</summary>
    public float ReachOf(Node game, int skillId) => Convert.ToSingle(typeof(Game).GetMethod("ReachOf", Any)!.Invoke(game, new object[] { SkillCatalog.Templates[skillId] })!);
    /// <summary>A força (fade) da primeira peça do sinal contínuo vivo com esse nome; -1 = não existe.</summary>
    public float HoldAlpha(Node game, string rootName)
    {
        var root = game.GetChildren().OfType<VfxNode>().FirstOrDefault(r => r.Name == rootName);
        if (root?.GetChildren().OfType<MeshInstance3D>().FirstOrDefault() is not { } mi) return -1f;
        return Convert.ToSingle(mi.GetInstanceShaderParameter("fade").AsDouble()) * (root.Visible ? 1f : 0f);
    }

    /// <summary>O herói está morto?</summary>
    public bool Dead(Node game) => (bool)Get(game, "_dead")!;

    // --- lote 4: Combo (#87) ---------------------------------------------------------------------------------

    /// <summary>
    /// SÓ NO TESTE (o Combo só existe online, com a missão feita): registra o golpe no andamento do Combo do próprio
    /// cliente pela MESMA regra (QuestRules.RegisterCombo) e, se ele fechou, marca o fechamento como o SpendSkill online
    /// marcaria. Chamar logo antes de usar o golpe. Devolve se fechou.
    /// </summary>
    /// <paramref name="gameSeconds"/>: o relógio do jogo na tomada (a filmagem quadro a quadro anda mais devagar que o
    /// relógio de parede; a janela de 3 s da regra conta no tempo do jogo, como o jogador vê).
    public bool ComboStep(Node game, int skillId, double gameSeconds)
    {
        var state = (QuestRules.ComboState)Get(game, "_combo")!;
        var closed = QuestRules.RegisterCombo(state, skillId, ComboEpoch.AddSeconds(gameSeconds));
        if (closed) typeof(Game).GetField("_comboClosing", Any)!.SetValue(game, true);
        return closed;
    }

    private static readonly DateTimeOffset ComboEpoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Cria <paramref name="copies"/> Combos (heróis em roda; Mortal: o alvo a 2 m; área: 3 atingidos) e devolve o tempo da criação (ms).</summary>
    public double SpawnCombos(Node game, Vector3 spot, int copies, bool area)
    {
        var cam = (Camera3D)game.GetNode("Camera3D");
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        for (var i = 0; i < copies; i++)
        {
            var a = Mathf.Tau * i / 10f;
            var c = copies == 1 ? spot : spot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4f;
            var f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var side = f.Cross(Vector3.Up);
            var struck = area ? new List<Vector3> { c + f * 2f, c + side * 2.2f, c - f * 1.8f + side * 1f } : new List<Vector3> { c + f * 2f };
            ComboVfx.Play(game, c, struck, area, -cam.GlobalTransform.Basis.Z);
        }
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }

    /// <summary>SÓ NO TESTE: põe o herói no nível dado no estado local do cliente (sem banco, sem regra); devolve o nível.</summary>
    public int SetLevel(Node game, int level)
    {
        var stats = Get(game, "_stats")!;
        var p = stats.GetType().GetProperty("Level")!;
        if (Convert.ToInt32(p.GetValue(stats)) < level) p.SetValue(stats, level);
        return Convert.ToInt32(p.GetValue(stats));
    }

    /// <summary>Por que o atalho não solta o golpe (o mesmo que o UseSkillSlot confere), ou vazio.</summary>
    public string WhyNot(Node game, int skillId)
    {
        var s = SkillCatalog.Templates[skillId];
        var g = typeof(Game);
        var lockReason = (string?)g.GetMethod("LockReason", Any)!.Invoke(game, new object[] { s });
        var stats = Get(game, "_stats")!;
        var mp = Convert.ToInt32(stats.GetType().GetProperty("CurrentMp")!.GetValue(stats));
        var cost = Convert.ToInt32(g.GetMethod("ManaCost", Any)!.Invoke(game, new object[] { s }));
        var cd = Convert.ToDouble(g.GetMethod("CooldownLeft", Any)!.Invoke(game, new object[] { s }));
        return $"trava: {lockReason ?? "nenhuma"}; MP {mp}/{cost}; recarga {cd:0.0}s; em voo {Get(game, "_skillInFlight")}; pendente {Get(game, "_pendingSkill")}";
    }
}
