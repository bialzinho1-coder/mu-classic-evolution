using System;
using Godot;
using MUClassicEvolution.Client.Items;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Viagem entre mapas (decisão #77, Era 6f): chegar na saída de uma estrada leva pro mapa vizinho
/// e "/move Nome" teleporta pra cidade do mapa pagando Zen. Quem decide é o servidor; quando dá
/// certo, a cena é recarregada no mapa novo (cenário, monstros e NPCs dele).
/// </summary>
public partial class Game
{
    /// <summary>Inventário offline mantido entre as trocas de mapa (a cena é recarregada).</summary>
    private static OfflineInventory? _offlineCache;

    /// <summary>Mensagem pra mostrar quando a cena do mapa novo abrir.</summary>
    private static string? _arrivalMessage;

    private bool _traveling;
    private double _gateNoticeCooldown;

    private void TickTravel(double delta)
    {
        _gateNoticeCooldown -= delta;
        if (_traveling || _dead || !_spawnSnapped) return;
        var here = WorldToLogical(_player.GlobalPosition);
        if (MapTravelRules.GateAt(GameSession.MapId, here.X, here.Y) is not { } gate) return;

        if (MapTravelRules.Problem(_stats.Level, gate.ToMap, characterClass: (CharacterClass)GameSession.ActiveCharacterClass) is { } problem)
        {
            if (_gateNoticeCooldown <= 0) _hud.Log(problem, UiStyle.TextDim);
            _gateNoticeCooldown = 3;
            return;
        }
        if (_leaveCountdown >= 0 || _leaveInFlight)
        {
            if (_gateNoticeCooldown <= 0) MapChangeBlocked(); // saindo pra seleção: o portão espera
            _gateNoticeCooldown = 3;
            return;
        }
        _ = TravelAsync(TravelKind.Gate, gate.ToMap);
    }

    private void RequestMove(string name)
    {
        if (name.Length == 0 || MapTravelRules.FindMove(name) is not { } target)
        {
            _hud.Log($"Teleporte: /move Nome — {MapTravelRules.MoveList}.", UiStyle.TextDim);
            return;
        }
        if (target.MapId == GameSession.MapId)
        {
            _hud.Log($"Você já está em {CurrentMapName}.", UiStyle.TextDim);
            return;
        }
        _ = TravelAsync(TravelKind.Move, target.MapId);
    }

    private async System.Threading.Tasks.Task TravelAsync(TravelKind kind, int targetMapId)
    {
        if (_traveling || MapChangeBlocked()) return;
        _traveling = true;
        _moveTarget = null;
        _player.Velocity = Vector3.Zero;
        try
        {
            if (!Online)
            {
                OfflineTravel(kind, targetMapId);
                return;
            }
            await SyncPositionAsync(); // o servidor confere o portão pela posição que ele conhece
            var (success, message, mapId, mapName, x, y) = await GameSession.Connection!.SendTravelAsync((byte)kind, targetMapId);
            if (!success)
            {
                _hud.Log(message, UiStyle.TextDim);
                _gateNoticeCooldown = 3;
                _traveling = false;
                return;
            }
            ChangeMap(mapId, mapName, x, y, message);
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na viagem: {e.Message}", UiStyle.TextDim);
            _traveling = false;
        }
    }

    /// <summary>Offline: mesmas regras (nível, Zen do /move), sem servidor.</summary>
    private void OfflineTravel(TravelKind kind, int targetMapId)
    {
        var here = WorldToLogical(_player.GlobalPosition);
        int toMap, toX, toY;
        long cost = 0;
        if (kind == TravelKind.Gate && MapTravelRules.GateAt(GameSession.MapId, here.X, here.Y) is { } gate)
            (toMap, toX, toY) = (gate.ToMap, gate.ToX, gate.ToY);
        else
        {
            (toMap, toX, toY) = MapCatalog.RespawnPoint(targetMapId);
            cost = MapTravelRules.FindMove(MapCatalog.Names[targetMapId])?.Zen ?? 0;
        }
        if (MapTravelRules.Problem(_stats.Level, toMap, _offlineInventory!.Zen, cost, (CharacterClass)GameSession.ActiveCharacterClass) is { } problem)
        {
            _hud.Log(problem, UiStyle.TextDim);
            _traveling = false;
            return;
        }
        _offlineInventory.Zen -= cost;
        var name = MapCatalog.Names[toMap];
        ChangeMap(toMap, name, toX, toY, cost > 0 ? $"Teleportado pra {name} ({cost:N0} Zen)." : $"Você chegou em {name}.");
    }

    /// <summary>Troca de mapa: guarda onde chegou e recarrega a cena (o novo cenário carrega no _Ready).</summary>
    private void ChangeMap(int mapId, string mapName, int x, int y, string message)
    {
        if (LeaveAbsorbsMapChange(ref message)) return; // saindo pra seleção de personagem: a saída prevalece
        GameSession.MapId = mapId;
        GameSession.MapName = mapName;
        GameSession.PositionX = x;
        GameSession.PositionY = y;
        _arrivalMessage = message;
        _offlineArrival = Online ? null : new Vector2I(x, y);
        GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
    }

    /// <summary>Offline: onde o herói aparece depois de trocar de mapa (senão, na cidade).</summary>
    private static Vector2I? _offlineArrival;
}
