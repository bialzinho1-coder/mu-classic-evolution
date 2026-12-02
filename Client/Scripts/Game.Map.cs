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
        [1] = "res://Assets/Maps/lorencia_map.png",
        [2] = "res://Assets/Maps/noria_map.png",
        [3] = "res://Assets/Maps/devias_map.png",
    };

    /// <summary>Cenário de cada mapa (decisão #76). Lorencia já vem na cena Game.tscn.</summary>
    private static readonly Dictionary<int, string> Sceneries = new()
    {
        [2] = "res://Assets/Environment/noria.glb",
        [3] = "res://Assets/Environment/devias.glb", // decisão #77
    };

    /// <summary>Troca o cenário de Lorencia pelo do mapa, se ele tiver um próprio.</summary>
    private static void LoadScenery(NavigationRegion3D navRegion, int mapId)
    {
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
        _ => "Hanzo (ferreiro), Lumen (poções) e o Guardião do Baú ficam perto da fonte — clique neles.",
    };

    /// <summary>Nome do mapa atual (cabeçalho do minimapa).</summary>
    public static string CurrentMapName => MapCatalog.Names.TryGetValue(GameSession.MapId, out var name) ? name : "?";

    private Minimap _minimap = null!;
    private WorldMapOverlay _worldMap = null!;
    private List<PartyMemberData> _lastParty = new();

    private void BuildMap()
    {
        var path = MapImages.GetValueOrDefault(GameSession.MapId, MapImages[1]); // mapas sem foto ainda usam a de Lorencia
        // Decisão #103: as arenas dos eventos e o Vale de Loren têm cenário próprio — minimapa liso em vez da foto de Lorencia.
        var id = GameSession.MapId;
        var ownArena = id == CastleSiegeRules.MapId || BloodCastleRules.IsBloodCastle(id) || DevilSquareRules.IsDevilSquare(id) || ChaosCastleRules.IsChaosCastle(id);
        var texture = !ownArena && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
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
