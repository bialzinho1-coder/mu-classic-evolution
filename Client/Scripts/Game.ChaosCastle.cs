using System;
using Godot;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Chaos Castle no cliente (decisão #102, Era 14c): a janela do Guarda do Caos em Lorencia, a arena (feita por código) com a
/// borda vermelha que fecha a cada estágio, e estágio/vivos/monstros/pontos no HUD. O PvP lá dentro é o Ctrl+clique de sempre.
/// </summary>
public partial class Game
{
    private ChaosCastleWindow _ccWindow = null!;
    private BloodCastleView? _ccView;
    private double _ccPollTimer;
    private static Node3D? _ccDanger;
    private int _ccShownStage = -1;

    private void BuildChaosCastle()
    {
        _ccWindow = new ChaosCastleWindow(new Vector2(340, 90));
        _ccWindow.EnterRequested += () => _ = ChaosCastleAsync(1);
        _ccWindow.DebugOpenRequested += () => _ = ChaosCastleAsync(3);
        _hud.AddWindow(_ccWindow);
    }

    private void TalkChaosGuard()
    {
        if (!Online) { _hud.Log("Modo offline: o Chaos Castle é só online.", UiStyle.TextDim); return; }
        _ = ChaosCastleAsync(0, openWindow: true);
    }

    private void TickChaosCastle(double delta)
    {
        if (!Online || (_ccPollTimer -= delta) > 0) return;
        if (!ChaosCastleRules.IsChaosCastle(GameSession.MapId) && !_ccWindow.Visible) return;
        _ccPollTimer = 1;
        _ = ChaosCastleAsync(0, quiet: true);
    }

    private string ChaosCastleStatus => _ccView is { } v && ChaosCastleRules.IsChaosCastle(GameSession.MapId)
        ? $"Chaos Castle {v.Tier}: {(v.Phase == 1 ? "começa em" : v.Phase == 3 ? "saída em" : v.Status + " ·")} {v.Seconds / 60}:{v.Seconds % 60:00}"
        : "";

    private async System.Threading.Tasks.Task ChaosCastleAsync(byte action, bool openWindow = false, bool quiet = false)
    {
        if (action == 1 && MapChangeBlocked()) return; // saindo pra seleção de personagem: não entra em evento
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendChaosCastleAsync(action);
            _ccView = view;
            if (message != "" && !quiet) _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
            _ccWindow.Set(view);
            if (openWindow) _ccWindow.Open();
            ShowChaosStage(view.Status);
            if (action == 1 && success) _ccWindow.Close(); // a ida pro castelo chega como teleporte (cada um num canto sorteado)
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no Chaos Castle: {e.Message}", UiStyle.TextDim);
        }
    }

    /// <summary>Borda vermelha (o que já desmoronou) conforme o estágio que o servidor diz.</summary>
    private void ShowChaosStage(string status)
    {
        if (_ccDanger is null || !GodotObject.IsInstanceValid(_ccDanger)) return;
        var stage = 0;
        var i = status.IndexOf("estágio ", StringComparison.Ordinal);
        if (i >= 0 && i + 8 < status.Length) stage = status[i + 8] - '0';
        if (stage == _ccShownStage) return;
        _ccShownStage = stage;
        foreach (var child in _ccDanger.GetChildren()) child.QueueFree();
        if (stage <= 0) return;
        var (x0, y0, x1, y1) = ChaosCastleRules.SafeArea(stage);
        var (o0, o1) = (280, 720);
        var red = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.1f, 0.05f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        void Strip(int ax, int ay, int bx, int by)
        {
            var center = LogicalToWorld((ax + bx) / 2, (ay + by) / 2) with { Y = 0.06f };
            _ccDanger!.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3((bx - ax) * WorldScale, 0.05f, (by - ay) * WorldScale) }, MaterialOverride = red, Position = center });
        }
        Strip(o0, o0, o1, y0); Strip(o0, y1, o1, o1); Strip(o0, y0, x0, y1); Strip(x1, y0, o1, y1);
    }

    /// <summary>Castelo do Caos (unidades lógicas x/y 280–720): piso, muros e a camada que mostra o que desmoronou.</summary>
    private static Node3D BuildChaosCastleArena()
    {
        var root = new Node3D { Name = "ChaosCastle" };
        var floor = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.2f, 0.24f), Roughness = 0.9f };
        var wall = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.22f, 0.3f), Roughness = 0.8f };
        void Box(Vector3 center, Vector3 size, Material material)
        {
            var body = new StaticBody3D { Position = center };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            root.AddChild(body);
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Position = center });
        }
        Vector3 At(int x, int y, float h = 0) => LogicalToWorld(x, y) with { Y = h };
        var (a, b) = (280, 720);
        var side = (b - a) * WorldScale;
        Box(At(500, 500, -0.25f), new Vector3(side, 0.5f, side), floor);
        Box(At(a, 500, 1.5f), new Vector3(0.8f, 3f, side), wall);
        Box(At(b, 500, 1.5f), new Vector3(0.8f, 3f, side), wall);
        Box(At(500, a, 1.5f), new Vector3(side, 3f, 0.8f), wall);
        Box(At(500, b, 1.5f), new Vector3(side, 3f, 0.8f), wall);
        _ccDanger = new Node3D { Name = "Danger" };
        root.AddChild(_ccDanger);
        root.AddChild(new OmniLight3D { Position = At(500, 500, 9f), LightColor = new Color(0.7f, 0.6f, 1f), OmniRange = 40f, LightEnergy = 1.2f });
        return root;
    }
}
