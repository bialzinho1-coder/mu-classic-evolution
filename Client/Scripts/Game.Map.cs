using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Minimapa e mapa grande (decisão #75, Era 6d). A imagem de cada mapa é uma foto de cima do
/// próprio cenário, tirada no Godot (Assets/Maps/) — nada do original. Os pontos vêm do que o jogo
/// já sabe: monstros, NPCs, outros jogadores e a party (que agora manda onde cada membro está).
/// </summary>
public partial class Game
{
    private static readonly Dictionary<int, string> MapImages = new()
    {
        [1] = "res://Assets/Maps/lorencia_map.png", // decisão #119: a foto de cima da Lorencia nova (Tools/Blender/lorencia_scene.py)
        [2] = "res://Assets/Maps/noria_map.png",
        [3] = "res://Assets/Maps/devias_map.png",
    };

    /// <summary>Cenário de cada mapa (decisão #76). Lorencia já vem na cena Game.tscn.</summary>
    private static readonly Dictionary<int, string> Sceneries = new()
    {
        [2] = "res://Assets/Environment/noria.glb",
        [3] = "res://Assets/Environment/devias.glb", // decisão #77
    };

    // Decisão #121: textura de cada material do cenário de Lorencia (Tools/Textures/make_textures.py,
    // arte própria) e quantos metros ela cobre antes de repetir. Projeção triplanar no mundo: o cenário
    // é feito por código no Blender, sem UV.
    private static readonly Dictionary<string, (string Texture, float Meters)> LorenciaTextures = new()
    {
        ["LorGrass"] = ("grass", 3f), ["LorGrassFar"] = ("grass", 4f), ["LorMeadow"] = ("grass", 3f),
        ["LorDirt"] = ("dirt", 3f), ["LorGraveSoil"] = ("dirt", 3f),
        ["LorPaving"] = ("cobble", 2.4f),
        ["LorStone"] = ("blocks", 2f), ["LorStoneDark"] = ("blocks", 2f), ["LorStoneTop"] = ("blocks", 2f), ["LorStoneDarkTop"] = ("blocks", 2f),
        ["LorRock"] = ("rock", 5f), ["LorMountain"] = ("rock", 12f),
        ["LorRoofTile"] = ("roof", 1.6f), ["LorRoofSlate"] = ("roof", 1.6f),
        ["LorWood"] = ("wood", 1.6f), ["LorWoodTrim"] = ("wood", 1.6f), ["LorBark"] = ("wood", 2f),
        ["LorPlaster"] = ("plaster", 3f),
    };

    // Decisão #121: cores mais escuras que as do Blender pra pedra e calçamento (a praça ficava clara
    // demais com o sol do jogo) e a água menos saturada; em sRGB, como no Godot.
    private static readonly Dictionary<string, Color> LorenciaColors = new()
    {
        ["LorPaving"] = new Color(0.36f, 0.34f, 0.31f),
        ["LorStone"] = new Color(0.47f, 0.45f, 0.41f), ["LorStoneTop"] = new Color(0.47f, 0.45f, 0.41f),
        ["LorPlaster"] = new Color(0.80f, 0.74f, 0.63f),
        ["LorWater"] = new Color(0.15f, 0.31f, 0.42f),
    };

    private static void ApplyLorenciaTextures(Node node)
    {
        if (node is MeshInstance3D mesh && mesh.Mesh is not null)
            for (var i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D c && LorenciaColors.TryGetValue(c.ResourceName, out var color))
                    c.AlbedoColor = color;
                if (mesh.Mesh.SurfaceGetMaterial(i) is StandardMaterial3D m && m.AlbedoTexture is null
                    && LorenciaTextures.TryGetValue(m.ResourceName, out var tex)
                    && GD.Load<Texture2D>($"res://Assets/Textures/Lorencia/{tex.Texture}.png") is { } image)
                {
                    m.AlbedoTexture = image;
                    m.Uv1Triplanar = true;
                    m.Uv1WorldTriplanar = true;
                    m.Uv1TriplanarSharpness = 4f;
                    m.Uv1Scale = Vector3.One / tex.Meters;
                    m.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
                }
            }
        foreach (var child in node.GetChildren()) ApplyLorenciaTextures(child);
    }

    /// <summary>Troca o cenário de Lorencia pelo do mapa, se ele tiver um próprio.</summary>
    private static void LoadScenery(NavigationRegion3D navRegion, int mapId)
    {
        // Decisão #119: Lorencia (o cenário da cena Game.tscn) ganha as marcas das saídas.
        if (mapId == 1)
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } town) ApplyLorenciaTextures(town);
            navRegion.AddChild(BuildGateMarkers(mapId));
            return;
        }
        // Decisão #118: mapa no tamanho do original cujo cenário 3D ainda não foi feito — chão provisório.
        if (MapCatalog.IsFaithful(mapId) && !Sceneries.ContainsKey(mapId))
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } old) { navRegion.RemoveChild(old); old.QueueFree(); }
            navRegion.AddChild(BuildProvisionalGround(mapId));
            return;
        }
        if (BloodCastleRules.IsBloodCastle(mapId)) // decisão #100: arena feita por código
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } town) { navRegion.RemoveChild(town); town.QueueFree(); }
            navRegion.AddChild(BuildBloodCastleArena());
            return;
        }
        if (mapId == CastleSiegeRules.MapId) // decisão #103: o Vale de Loren, com o castelo do cerco
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } town) { navRegion.RemoveChild(town); town.QueueFree(); }
            navRegion.AddChild(BuildCastleSiegeArena());
            return;
        }
        if (ChaosCastleRules.IsChaosCastle(mapId)) // decisão #102
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } town) { navRegion.RemoveChild(town); town.QueueFree(); }
            navRegion.AddChild(BuildChaosCastleArena());
            return;
        }
        if (DevilSquareRules.IsDevilSquare(mapId)) // decisão #101
        {
            if (navRegion.GetNodeOrNull("Lorencia") is { } town) { navRegion.RemoveChild(town); town.QueueFree(); }
            navRegion.AddChild(BuildDevilSquareArena());
            return;
        }
        if (!Sceneries.TryGetValue(mapId, out var path) || !ResourceLoader.Exists(path)) return;
        var lorencia = navRegion.GetNodeOrNull("Lorencia");
        if (lorencia is not null)
        {
            navRegion.RemoveChild(lorencia);
            lorencia.QueueFree();
        }
        var scenery = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        scenery.Name = CurrentMapName;
        navRegion.AddChild(scenery);
    }

    /// <summary>
    /// Decisão #118: chão provisório de um mapa fiel ao original enquanto o cenário 3D não chega — o mapa inteiro em grama,
    /// a cidade calçada e as saídas marcadas (com o nome do destino), tudo no lugar do original.
    /// </summary>
    private static Node3D BuildProvisionalGround(int mapId)
    {
        var root = new Node3D { Name = "ProvisionalGround" };
        StandardMaterial3D Material(Color c, bool glow = false) => new()
        {
            AlbedoColor = c, Roughness = 1f, EmissionEnabled = glow, Emission = glow ? c * 0.6f : Colors.Black,
        };
        var size = MapCatalog.SizeOf(mapId) * WorldScale;
        var ground = new StaticBody3D { Name = "Ground", Position = new Vector3(0, -0.25f, 0) };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(size, 0.5f, size) } });
        ground.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(size, 0.5f, size) }, MaterialOverride = Material(new Color(0.27f, 0.36f, 0.2f)) });
        root.AddChild(ground);

        void Flat(float x0, float y0, float x1, float y1, float height, Material material)
        {
            var (a, b) = (LogicalToWorldF(x0, y0), LogicalToWorldF(x1, y1));
            root.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(Mathf.Abs(b.X - a.X), 0.02f, Mathf.Abs(b.Z - a.Z)) },
                MaterialOverride = material, Position = ((a + b) / 2) with { Y = height },
            });
        }
        if (MapCatalog.TownArea(mapId) is { } town)
            Flat(town.MinX, town.MinY, town.MaxX + 1, town.MaxY + 1, 0.01f, Material(new Color(0.5f, 0.47f, 0.42f)));
        root.AddChild(BuildGateMarkers(mapId));
        return root;
    }

    /// <summary>Decisões #118/#119: as saídas do mapa marcadas no chão (azul; vermelho se o mapa ainda não abriu) e o nome do destino.</summary>
    private static Node3D BuildGateMarkers(int mapId)
    {
        var root = new Node3D { Name = "GateMarkers" };
        foreach (var gate in MapTravelRules.Gates.Where(g => g.FromMap == mapId))
        {
            var closed = MapTravelRules.IsClosed(gate.ToMap);
            var color = closed ? new Color(0.45f, 0.2f, 0.18f) : new Color(0.3f, 0.55f, 1f);
            var (a, b) = (LogicalToWorldF(gate.MinX, gate.MinY), LogicalToWorldF(gate.MaxX + 1, gate.MaxY + 1));
            root.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(Mathf.Abs(b.X - a.X), 0.02f, Mathf.Abs(b.Z - a.Z)) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = color, EmissionEnabled = !closed, Emission = color * 0.6f },
                Position = ((a + b) / 2) with { Y = 0.04f },
            });
            var name = MapCatalog.Names.GetValueOrDefault(gate.ToMap, "?");
            root.AddChild(new Label3D
            {
                Text = closed ? $"{name} (fechado)" : $"Saída: {name}", FontSize = 72, OutlineSize = 14, Modulate = UiStyle.Gold,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Position = LogicalToWorldF((gate.MinX + gate.MaxX) / 2f, (gate.MinY + gate.MaxY) / 2f) with { Y = 2.4f },
            });
        }
        return root;
    }

    /// <summary>Offline o herói começa na cidade do mapa.</summary>
    private static Vector3 OfflineStart()
    {
        if (_offlineArrival is { } arrival) // chegou por um portão ou /move (decisão #77)
        {
            _offlineArrival = null;
            return LogicalToWorld(arrival.X, arrival.Y) with { Y = 0 };
        }
        var (_, x, y) = MapCatalog.RespawnPoint(GameSession.MapId);
        return LogicalToWorld(x, y) with { Y = 0 };
    }

    private static string TownHint(int mapId) => mapId switch
    {
        2 => "Elf Lala (poções e armaduras), Eo (armas de elfa), o Chaos Goblin e o Guardião do Baú ficam em volta da grande árvore.",
        3 => "Caren, a garçonete (poções e pergaminho), fica na taverna perto da fonte congelada. Estrada sul: Lorencia.",
        _ => "Hanzo (ferreiro), Lumen (poções), Pasi (maga) e os dois Guardiões do Baú ficam na cidade — clique neles. Tab mostra o mapa e as saídas.",
    };

    /// <summary>Nome do mapa atual (cabeçalho do minimapa).</summary>
    public static string CurrentMapName => MapCatalog.Names.TryGetValue(GameSession.MapId, out var name) ? name : "?";

    private Minimap _minimap = null!;
    private WorldMapOverlay _worldMap = null!;
    private List<PartyMemberData> _lastParty = new();

    private void BuildMap()
    {
        var path = MapImages.GetValueOrDefault(GameSession.MapId); // decisão #118: mapa sem foto (Lorencia nova, até a #119) fica liso
        // Decisão #103: as arenas dos eventos e o Vale de Loren têm cenário próprio — minimapa liso em vez da foto de Lorencia.
        var id = GameSession.MapId;
        var ownArena = id == CastleSiegeRules.MapId || BloodCastleRules.IsBloodCastle(id) || DevilSquareRules.IsDevilSquare(id) || ChaosCastleRules.IsChaosCastle(id);
        var texture = !ownArena && path is not null && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        _minimap = new Minimap(texture, MapMarkers) { HideWhen = () => _inventoryWindow.Visible };
        _hud.Overlay.AddChild(_minimap);
        _hud.Overlay.AddChild(_minimap.Caption);
        _worldMap = new WorldMapOverlay(texture, MapMarkers);
        _hud.Overlay.AddChild(_worldMap);
    }

    private void ToggleWorldMap() => _worldMap.Visible = !_worldMap.Visible;

    private List<MapMarker> MapMarkers()
    {
        var list = new List<MapMarker>();
        var hero = WorldToLogicalF(_player.GlobalPosition);
        list.Add(new MapMarker(hero.X, hero.Y, MarkerKind.Hero, "", HeroFacingOnMap()));
        foreach (var npc in _npcs.Values)
        {
            var p = WorldToLogicalF(npc.Position);
            list.Add(new MapMarker(p.X, p.Y, MarkerKind.Npc, npc.Template.Name));
        }
        foreach (var m in _monsters.Values.Where(m => m.Alive))
        {
            var p = WorldToLogicalF(m.Position);
            list.Add(new MapMarker(p.X, p.Y, MarkerKind.Monster, m.Name));
        }
        var partyNames = _lastParty.Select(p => p.Name).ToHashSet();
        foreach (var other in _others.Values)
        {
            var p = WorldToLogicalF(other.Position);
            list.Add(new MapMarker(p.X, p.Y, partyNames.Contains(other.Name) ? MarkerKind.Party : MarkerKind.Player, other.Name));
        }
        // Membros da party longe (fora da vista), mas no mesmo mapa: posição que o servidor mandou.
        var seen = _others.Values.Select(o => o.Name).ToHashSet();
        foreach (var member in _lastParty.Where(p => p.MapId == GameSession.MapId && p.Name != GameSession.ActiveCharacterName && !seen.Contains(p.Name)))
            list.Add(new MapMarker(member.X, member.Y, MarkerKind.Party, member.Name));
        return list;
    }

    private static Vector2 WorldToLogicalF(Vector3 p) => new(p.X / WorldScale + MapCenter, p.Z * MapYSign / WorldScale + MapCenter);

    /// <summary>Pra onde o herói olha, como ângulo no plano lógico do mapa (x, y) — o minimapa gira isso pra tela.</summary>
    private float HeroFacingOnMap()
    {
        var r = _model.Rotation.Y; // mundo: (sen r, cos r) em (X, Z)
        return Mathf.Atan2(Mathf.Sin(r), MapYSign * Mathf.Cos(r));
    }
}
