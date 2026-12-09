using System;
using System.Collections;
using System.Reflection;
using Godot;
using MuClassicEvolution.Server.Persistence;
using MUClassicEvolution.Client.Effects;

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

    /// <summary>Só o elmo do degrau pedido (o resto sem armadura), e a arma.</summary>
    public void WearHelm(Node game, int tier, bool weapon)
    {
        var model = (Node3D)Get(game, "_model")!;
        Game.ShowArmorTiers(Game.CollectArmorPieces(model), slot => slot == EquipmentSlot.Helm ? tier : ArmorSetRules.NoTier);
        if (Get(game, "_sword") is Node3D sword) sword.Visible = weapon;
    }

    /// <summary>Teste: filtro da sombra do sol (0 Hard, 1 SoftVeryLow, 2 SoftLow...) e TAA na tela, por cima do nível gráfico.</summary>
    public void ShadowFilter(Node game, int quality, bool taa)
    {
        if (quality >= 0) RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)quality);
        ((Node)game).GetViewport().UseTaa = taa;
    }

    /// <summary>
    /// Teste da rodada 3: um golpe de habilidade com o rastro na lâmina e o efeito no alvo, pelas mesmas funções do jogo
    /// (PlayAction, StartWeaponTrail, WeaponStrikeVfx.Play). kind = "Slash" ou "Cyclone". A arma tem de estar à mostra.
    /// </summary>
    public void SkillVfx(Node game, string kind)
    {
        var g = (Game)game;
        var clip = kind == "Cyclone" ? "SkillCyclone" : "SkillSlash";
        var style = kind == "Cyclone" ? WeaponStrikeVfx.Cyclone : WeaponStrikeVfx.Slash;
        PlayAction(game, clip, 1.0);
        typeof(Game).GetMethod("StartWeaponTrail", Any)!.Invoke(g, new object?[] { style.Color, clip, true });
        var player = (Node3D)Get(game, "_player")!;
        var model = (Node3D)Get(game, "_model")!;
        var fwd = new Vector3(Mathf.Sin(model.Rotation.Y), 0, Mathf.Cos(model.Rotation.Y));
        var feet = player.GlobalPosition;
        g.GetTree().CreateTimer(0.35).Timeout += () => WeaponStrikeVfx.Play(g, feet, fwd, feet + fwd * 2f, style);
    }

    /// <summary>Liga a medida do tempo de desenho da tela (CPU e GPU do RenderingServer).</summary>
    public void MeasureRender(Node game, bool on) =>
        RenderingServer.ViewportSetMeasureRenderTime(((Node)game).GetViewport().GetViewportRid(), on);

    /// <summary>Tempo do último quadro desenhado: x = CPU do render (ms), y = GPU (ms).</summary>
    public Vector2 RenderTimes(Node game)
    {
        var rid = ((Node)game).GetViewport().GetViewportRid();
        return new Vector2((float)RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid), (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid));
    }

    private MeshInstance3D? _shade;

    /// <summary>
    /// Sombra de parede/árvore sobre o herói, para o teste: uma placa que só joga sombra (não aparece), posta entre o sol
    /// e o herói, a <paramref name="up"/> metros de altura ao longo do raio do sol. on=false tira. Devolve a direção do sol.
    /// </summary>
    public Vector3 ShadeHero(Node game, bool on, float up)
    {
        _shade?.QueueFree();
        _shade = null;
        DirectionalLight3D? sun = null;
        foreach (var n in ((Node)game).GetTree().Root.FindChildren("*", nameof(DirectionalLight3D), true, false))
            if (n is DirectionalLight3D { ShadowEnabled: true } l) { sun = l; break; }
        if (sun is null) return Vector3.Zero;
        var toSun = sun.GlobalTransform.Basis.Z.Normalized();          // a luz vai para -Z: o sol fica em +Z
        if (!on) return toSun;
        var player = (Node3D)Get(game, "_player")!;
        _shade = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(4f, 0.2f, 4f) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
        };
        ((Node)game).AddChild(_shade);
        _shade.GlobalPosition = player.GlobalPosition + Vector3.Up * 1.0f + toSun * up;
        return toSun;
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

    // ------------------------------------------------------------------ armas por tipo (2026-12-07)

    private static Transform3D Matrix(float[] m) =>                       // 4x4 em linhas (pegadas.json, "matriz")
        new(new Basis(new Vector3(m[0], m[4], m[8]), new Vector3(m[1], m[5], m[9]), new Vector3(m[2], m[6], m[10])), new Vector3(m[3], m[7], m[11]));

    /// <summary>O esqueleto que move a espada do herói (sobe da espada até ele; o modelo pode ter mais de um esqueleto).</summary>
    private static Skeleton3D? Skeleton(Node game)
    {
        for (var n = Get(game, "_sword") as Node; n is not null; n = n.GetParent())
            if (n is Skeleton3D s) return s;
        return ((Node)Get(game, "_model")!).FindChild("Skeleton3D", true, false) as Skeleton3D;
    }

    private Node3D? _leftHolder;
    private Transform3D? _originalSwordXform;

    /// <summary>
    /// Prende uma arma pronta (.glb no quadro da espada do herói) ao osso da mão esquerda, com a matriz local de
    /// pegadas.json (uma_mao_esquerda). Fica fora do .glb do herói: o jogo é que prende, em tempo de execução.
    /// Caminho vazio tira a arma da esquerda.
    /// </summary>
    public bool HoldLeft(Node game, string path, float[] matrix)
    {
        _leftHolder?.GetParent()?.QueueFree();
        _leftHolder = null;
        if (path == "") return true;
        var skel = Skeleton(game);
        if (skel is null) return false;
        var bone = -1;
        for (var i = 0; i < skel.GetBoneCount(); i++)
            if (skel.GetBoneName(i).EndsWith("LeftHand")) { bone = i; break; }
        if (bone < 0) return false;
        var doc = new GltfDocument();
        var state = new GltfState();
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return false;
        var att = new BoneAttachment3D { Name = "ArmaEsquerdaTeste" };
        skel.AddChild(att);
        att.BoneName = skel.GetBoneName(bone);
        _leftHolder = new Node3D { Name = "Weapon_EsquerdaTeste", Transform = Matrix(matrix) };
        att.AddChild(_leftHolder);
        _leftHolder.AddChild(scene);
        return true;
    }

    /// <summary>Troca o encaixe do nó da espada na mão direita (pegadas.json; vazio = volta ao do arquivo).</summary>
    public bool SetSwordGrip(Node game, float[] matrix)
    {
        if (Get(game, "_sword") is not Node3D sword) return false;
        _originalSwordXform ??= sword.Transform;
        sword.Transform = matrix.Length == 16 ? Matrix(matrix) : _originalSwordXform.Value;
        return true;
    }

    private readonly System.Collections.Generic.Dictionary<string, Animation> _baseClips = new();

    /// <summary>
    /// Toca um conjunto de clipes por tipo de arma no lugar dos clipes de sempre, sem mudar o código do jogo:
    /// Idle/Walk/Run/Attack/Attack2 passam a ser Idle{s}/Walk{s}/Run{s}/Attack{s}/Attack{s}2 (s = "Dual" ou "2H").
    /// Vazio volta aos clipes do arquivo.
    /// </summary>
    public bool UseClipSet(Node game, string suffix)
    {
        if (Get(game, "_anim") is not AnimationPlayer anim) return false;
        var lib = anim.GetAnimationLibrary("");
        foreach (var name in new[] { "Idle", "Walk", "Run", "Attack", "Attack2" })
        {
            if (!_baseClips.ContainsKey(name)) _baseClips[name] = lib.GetAnimation(name);
            var from = suffix == "" ? null : name == "Attack2" ? $"Attack{suffix}2" : $"{name}{suffix}";
            if (from is not null && !lib.HasAnimation(from)) return false;
            var clip = from is null ? _baseClips[name] : (Animation)lib.GetAnimation(from).Duplicate();
            clip.LoopMode = name is "Idle" or "Walk" or "Run" ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
            lib.RemoveAnimation(name);
            lib.AddAnimation(name, clip);
        }
        anim.Play("Idle");
        return true;
    }

    private readonly System.Collections.Generic.Dictionary<string, Animation?> _fileClips = new();

    /// <summary>
    /// Alternativas para o Diretor ver (2026-12-07, rodada 4): troca o clipe "clip" do herói pelo clipe de mesmo nome
    /// de outro .glb do disco (gerado pelo mesmo esqueleto), sem tocar no .glb do jogo. Chamar antes de UseClipSet.
    /// Caminho vazio devolve o clipe do arquivo do jogo.
    /// </summary>
    public bool ReplaceClip(Node game, string path, string clip)
    {
        if (Get(game, "_anim") is not AnimationPlayer anim) return false;
        var lib = anim.GetAnimationLibrary("");
        // 2026-12-08: um clipe que o heroi do jogo ainda nao tem (golpe novo) entra de outro .glb; sem caminho, sai
        if (!lib.HasAnimation(clip) && path == "") return true;
        if (!_fileClips.ContainsKey(clip)) _fileClips[clip] = lib.HasAnimation(clip) ? lib.GetAnimation(clip) : null;
        Animation? from = _fileClips[clip];
        if (path != "")
        {
            var doc = new GltfDocument();
            var state = new GltfState();
            if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return false;
            var other = scene.FindChild("AnimationPlayer", true, false) as AnimationPlayer;
            from = other is not null && other.HasAnimation(clip) ? (Animation)other.GetAnimation(clip).Duplicate() : null;
            scene.Free();
            if (from is null) return false;
        }
        if (lib.HasAnimation(clip)) lib.RemoveAnimation(clip);
        if (from is not null) lib.AddAnimation(clip, from);
        return true;
    }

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

    // ------------------------------------------------------------------ rosto do herói (2026-12-08)

    /// <summary>Nível de gráfico do jogo (0 Baixo, 1 Médio, 2 Alto, 3 Ultra), pela mesma função da janela de Opções.</summary>
    public void SetQuality(Node game, int level)
    {
        GraphicsSettings.Quality = (GraphicsQuality)level;
        GraphicsSettings.Apply(game);
    }

    private readonly System.Collections.Generic.Dictionary<string, Mesh> _bodyMeshes = new();
    private Node3D? _staticRef;

    /// <summary>
    /// Troca as malhas Body_* do herói pelas de outro modelo, sem tocar no .glb do jogo. As texturas podem passar pelo
    /// mesmo tratamento da importação do editor: mode 0 = como o GltfDocument entrega (o que o jogo usa quando lê o .glb
    /// direto do arquivo); 1 = mipmaps + S3TC na cor (o que a importação do editor faz: compress/mode=2 VRAM, sem alta
    /// qualidade); 2 = sem mipmaps (para isolar o efeito deles); 3 = <paramref name="path"/> é res:// e vem da importação
    /// do próprio editor (a mesma cena e as mesmas texturas .s3tc.ctex que o jogo do Diretor usa). Caminho vazio volta.
    /// Devolve uma linha com o formato da textura de cor da cabeça.
    /// </summary>
    public string SwapBody(Node game, string path, int mode)
    {
        var model = (Node)Get(game, "_model")!;
        foreach (var n in model.FindChildren("Body_*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)n;
            if (!_bodyMeshes.ContainsKey(mi.Name)) _bodyMeshes[mi.Name] = mi.Mesh;
            if (path == "") mi.Mesh = _bodyMeshes[mi.Name];
        }
        if (path == "") return BodyTextureInfo(game);
        Node3D? scene;
        if (mode == 3)
            scene = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        else
        {
            var doc = new GltfDocument();
            var state = new GltfState();
            if (doc.AppendFromFile(path, state) != Error.Ok) return "erro ao ler " + path;
            scene = doc.GenerateScene(state) as Node3D;
        }
        if (scene is null) return "erro na cena de " + path;
        var done = new System.Collections.Generic.Dictionary<ulong, bool>();
        foreach (var n in scene.FindChildren("Body_*", "MeshInstance3D", true, false))
        {
            var src = (MeshInstance3D)n;
            if (model.FindChild(src.Name, true, false) is not MeshInstance3D dst) continue;
            var mesh = src.Mesh;
            if (mode is 1 or 2 or 4)
                for (var s = 0; s < mesh.GetSurfaceCount(); s++)
                    if (mesh.SurfaceGetMaterial(s) is StandardMaterial3D m && !done.ContainsKey(m.GetInstanceId()))
                    {
                        done[m.GetInstanceId()] = true;
                        m.AlbedoTexture = Treat(m.AlbedoTexture, mode, true);
                        m.NormalTexture = Treat(m.NormalTexture, mode, false);
                        m.RoughnessTexture = Treat(m.RoughnessTexture, mode, false);
                        m.MetallicTexture = m.MetallicTexture is null ? null : m.RoughnessTexture;
                    }
            dst.Mesh = mesh;
        }
        scene.QueueFree();
        return BodyTextureInfo(game);
    }

    private static Texture2D? Treat(Texture2D? tex, int mode, bool color)
    {
        if (tex is null) return null;
        var img = tex.GetImage();
        if (img.IsCompressed()) img.Decompress();
        if (mode == 2) img.ClearMipmaps();
        else if (mode == 4) img.GenerateMipmaps();     // só mipmaps, sem comprimir: o que a correção proposta no ReadModelFile faz
        else
        {
            img.GenerateMipmaps();
            if (color) img.Compress(Image.CompressMode.S3Tc, Image.CompressSource.Srgb);
        }
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>
    /// Sombra que a cabeça (Body_Helm e os elmos) joga: desligada, o cabelo não sombreia o rosto — a sombra suave do
    /// jogo (Médio/Alto) desenha essa sombra com um pontilhado que, de perto, parece sujeira no rosto.
    /// </summary>
    public void HeadCastsShadow(Node game, bool on)
    {
        var model = (Node)Get(game, "_model")!;
        foreach (var n in model.FindChildren("*Helm*", "MeshInstance3D", true, false))
            ((MeshInstance3D)n).CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>
    /// O material do rosto (DK2_Face_Mat) deixa de RECEBER sombra (BaseMaterial3D.DisableReceiveShadows): o pontilhado
    /// da sombra suave some do rosto, e a sombra do herói no chão continua inteira. Devolve quantos materiais mudou.
    /// </summary>
    public int FaceReceivesShadow(Node game, bool on)
    {
        var model = (Node)Get(game, "_model")!;
        var changed = 0;
        foreach (var n in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)n;
            for (var s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                if (mi.Mesh.SurfaceGetMaterial(s) is BaseMaterial3D m && m.ResourceName.StartsWith("DK2_Face_Mat"))
                {
                    m.DisableReceiveShadows = !on;
                    changed++;
                }
        }
        return changed;
    }

    /// <summary>
    /// Custo de ler o .glb direto do arquivo (como Game.ReadModelFile) e de gerar os mipmaps das texturas depois:
    /// "leitura ms; mipmaps ms; texturas". As texturas ficam com mipmaps (para medir, não muda o herói em cena).
    /// </summary>
    public string MipmapCost(string path)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var doc = new GltfDocument();
        var state = new GltfState();
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return "erro";
        var read = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        var count = 0;
        var seen = new System.Collections.Generic.HashSet<ulong>();
        foreach (var n in scene.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = ((MeshInstance3D)n).Mesh;
            for (var s = 0; s < mesh.GetSurfaceCount(); s++)
                if (mesh.SurfaceGetMaterial(s) is BaseMaterial3D m)
                    foreach (var p in new[] { BaseMaterial3D.TextureParam.Albedo, BaseMaterial3D.TextureParam.Normal, BaseMaterial3D.TextureParam.Roughness, BaseMaterial3D.TextureParam.Metallic })
                        if (m.GetTexture(p) is ImageTexture t && seen.Add(t.GetInstanceId()))
                        {
                            var img = t.GetImage();
                            if (!img.HasMipmaps()) img.GenerateMipmaps();
                            t.SetImage(img);
                            count++;
                        }
        }
        var mips = sw.Elapsed.TotalMilliseconds;
        scene.QueueFree();
        return $"leitura {read:F0} ms; mipmaps {mips:F0} ms; {count} texturas";
    }

    /// <summary>Formato, tamanho e mipmaps de cada textura de cor das malhas Body_* visíveis.</summary>
    public string BodyTextureInfo(Node game)
    {
        var model = (Node)Get(game, "_model")!;
        var seen = new System.Collections.Generic.List<string>();
        foreach (var n in model.FindChildren("Body_*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)n;
            for (var s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                if (mi.GetActiveMaterial(s) is BaseMaterial3D m && m.AlbedoTexture is { } t)
                {
                    var img = t.GetImage();
                    var line = $"{mi.Name}[{s}]: {t.GetClass()} {t.GetWidth()}x{t.GetHeight()} {img?.GetFormat()} mipmaps={img?.HasMipmaps()} filtro={m.TextureFilter}";
                    if (!seen.Contains(line)) seen.Add(line);
                }
        }
        return string.Join(" | ", seen);
    }

    /// <summary>
    /// Referência: um modelo parado (ex.: o .glb que saiu do Tripo) no lugar do herói, no mesmo quadro do modelo do jogo
    /// (frente +X, 1 unidade de altura com os pés em y = -0,5 → <paramref name="lift"/>), e o herói escondido. Vazio volta.
    /// </summary>
    public bool ShowStatic(Node game, string path, float lift, int mode)
    {
        var hero = ((Node)Get(game, "_model")!).GetNode<Node3D>("Hero");
        _staticRef?.QueueFree();
        _staticRef = null;
        hero.Visible = path == "";
        if (path == "") return true;
        var doc = new GltfDocument();
        var state = new GltfState();
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene) return false;
        if (mode is 1 or 2)
            foreach (var n in scene.FindChildren("*", "MeshInstance3D", true, false))
            {
                var mesh = ((MeshInstance3D)n).Mesh;
                for (var s = 0; s < mesh.GetSurfaceCount(); s++)
                    if (mesh.SurfaceGetMaterial(s) is StandardMaterial3D m)
                    {
                        m.AlbedoTexture = Treat(m.AlbedoTexture, mode, true);
                        m.NormalTexture = Treat(m.NormalTexture, mode, false);
                        m.RoughnessTexture = Treat(m.RoughnessTexture, mode, false);
                        m.MetallicTexture = m.MetallicTexture is null ? null : m.RoughnessTexture;
                    }
            }
        _staticRef = new Node3D { Name = "ReferenciaTeste", Transform = hero.Transform };
        hero.GetParent().AddChild(_staticRef);
        scene.Position = new Vector3(0, lift, 0);
        _staticRef.AddChild(scene);
        return true;
    }
}
