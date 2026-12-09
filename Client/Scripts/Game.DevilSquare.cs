using System;
using Godot;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Devil Square no cliente (decisão #101, Era 14b): a janela da Charon em Noria (próximo horário, entrar, abrir na hora em teste),
/// a arena (praça feita por código) e os pontos/colocação no HUD.
/// </summary>
public partial class Game
{
    private DevilSquareWindow _dsWindow = null!;
    private BloodCastleView? _dsView;
    private double _dsPollTimer;

    private void BuildDevilSquare()
    {
        _dsWindow = new DevilSquareWindow(new Vector2(340, 90));
        _dsWindow.EnterRequested += () => _ = DevilSquareAsync(1);
        _dsWindow.DebugOpenRequested += () => _ = DevilSquareAsync(3);
        _hud.AddWindow(_dsWindow);
    }

    private void TalkCharon()
    {
        if (!Online) { _hud.Log("Modo offline: o Devil Square é só online.", UiStyle.TextDim); return; }
        _ = DevilSquareAsync(0, openWindow: true);
    }

    private void TickDevilSquare(double delta)
    {
        if (!Online || (_dsPollTimer -= delta) > 0) return;
        if (!DevilSquareRules.IsDevilSquare(GameSession.MapId) && !_dsWindow.Visible) return;
        _dsPollTimer = 1.5;
        _ = DevilSquareAsync(0, quiet: true);
    }

    private string DevilSquareStatus => _dsView is { } v && DevilSquareRules.IsDevilSquare(GameSession.MapId)
        ? $"Devil Square {v.Tier}: {(v.Phase == 1 ? "começa em" : v.Phase == 3 ? "saída em" : v.Status + " ·")} {v.Seconds / 60}:{v.Seconds % 60:00}"
        : "";

    private async System.Threading.Tasks.Task DevilSquareAsync(byte action, bool openWindow = false, bool quiet = false)
    {
        if (action == 1 && MapChangeBlocked()) return; // saindo pra seleção de personagem: não entra em evento
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendDevilSquareAsync(action);
            _dsView = view;
            if (message != "" && !quiet) _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
            _dsWindow.Set(view);
            if (openWindow) _dsWindow.Open();
            if (action == 1 && success)
            {
                _dsWindow.Close();
                var (x, y) = DevilSquareRules.Entrance;
                var map = DevilSquareRules.MapId(view.Tier);
                ChangeMap(map, MapCatalog.Names.TryGetValue(map, out var name) ? name : "Devil Square", x, y, message);
            }
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no Devil Square: {e.Message}", UiStyle.TextDim);
        }
    }

    /// <summary>Praça do Devil Square (unidades lógicas x 280–720, y 220–820): piso de pedra escura, muros e as colunas do original.</summary>
    private static Node3D BuildDevilSquareArena()
    {
        var root = new Node3D { Name = "DevilSquare" };
        var floor = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.16f, 0.14f), Roughness = 0.9f };
        var wall = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.08f, 0.06f), Roughness = 0.8f };
        void Box(Vector3 center, Vector3 size, Material material)
        {
            var body = new StaticBody3D { Position = center };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            root.AddChild(body);
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Position = center });
        }
        Vector3 At(int x, int y, float h = 0) => LogicalToWorld(x, y) with { Y = h };
        var (x0, x1, y0, y1) = (280, 720, 220, 820);
        var (w, l) = ((x1 - x0) * WorldScale, (y1 - y0) * WorldScale);
        Box(At((x0 + x1) / 2, (y0 + y1) / 2, -0.25f), new Vector3(w, 0.5f, l), floor);
        Box(At(x0, (y0 + y1) / 2, 1.5f), new Vector3(0.8f, 3f, l), wall);
        Box(At(x1, (y0 + y1) / 2, 1.5f), new Vector3(0.8f, 3f, l), wall);
        Box(At((x0 + x1) / 2, y0, 1.5f), new Vector3(w, 3f, 0.8f), wall);
        Box(At((x0 + x1) / 2, y1, 1.5f), new Vector3(w, 3f, 0.8f), wall);
        foreach (var (cx, cy) in new[] { (380, 330), (620, 330), (380, 700), (620, 700) })
            Box(At(cx, cy, 2f), new Vector3(1.6f, 4f, 1.6f), wall);
        root.AddChild(new OmniLight3D { Position = At(500, 520, 8f), LightColor = new Color(1f, 0.45f, 0.3f), OmniRange = 45f, LightEnergy = 1.3f });
        return root;
    }
}
