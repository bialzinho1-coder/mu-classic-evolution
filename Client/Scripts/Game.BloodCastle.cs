using System;
using Godot;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Blood Castle no cliente (decisão #100, Era 14a): a arena (cenário simples feito por código — o visual fica pra etapa de
/// arte), a janela do Mensageiro do Arcanjo em Devias (próximo horário, entrar, abrir na hora em teste), entregar a arma ao
/// Arcanjo e o andamento no HUD.
/// </summary>
public partial class Game
{
    private const byte BcInfo = 0, BcEnter = 1, BcDeliver = 2, BcDebugOpen = 3;

    private BloodCastleWindow _bcWindow = null!;
    private BloodCastleView? _bcView;
    private double _bcPollTimer;

    private void BuildBloodCastle()
    {
        _bcWindow = new BloodCastleWindow(new Vector2(340, 90));
        _bcWindow.EnterRequested += () => _ = BloodCastleAsync(BcEnter);
        _bcWindow.DebugOpenRequested += () => _ = BloodCastleAsync(BcDebugOpen);
        _hud.AddWindow(_bcWindow);
    }

    /// <summary>NPC do Blood Castle: o Mensageiro abre a janela; o Arcanjo recebe a arma.</summary>
    private void TalkBloodCastleNpc(NpcKind kind)
    {
        if (!Online) { _hud.Log("Modo offline: o Blood Castle é só online.", UiStyle.TextDim); return; }
        _ = BloodCastleAsync(kind == NpcKind.Archangel ? BcDeliver : BcInfo, openWindow: kind == NpcKind.BloodCastle);
    }

    private void TickBloodCastle(double delta)
    {
        if (!Online || (_bcPollTimer -= delta) > 0) return;
        var inside = BloodCastleRules.IsBloodCastle(GameSession.MapId);
        if (!inside && !_bcWindow.Visible) return;
        _bcPollTimer = 1.5;
        _ = BloodCastleAsync(BcInfo, quiet: true);
    }

    /// <summary>Linha do HUD dentro do castelo.</summary>
    private string BloodCastleStatus => _bcView is { } v && BloodCastleRules.IsBloodCastle(GameSession.MapId)
        ? $"Blood Castle {v.Tier}: {(v.Phase == 1 ? "começa em" : v.Phase == 3 ? "saída em" : v.Status + " ·")} {v.Seconds / 60}:{v.Seconds % 60:00}"
        : "";

    private async System.Threading.Tasks.Task BloodCastleAsync(byte action, bool openWindow = false, bool quiet = false)
    {
        if (action == BcEnter && MapChangeBlocked()) return; // saindo pra seleção de personagem: não entra em evento
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendBloodCastleAsync(action);
            _bcView = view;
            if (message != "" && !quiet) _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
            _bcWindow.Set(view, _stats.Level);
            if (openWindow) _bcWindow.Open();
            if (action == BcEnter && success)
            {
                _bcWindow.Close();
                var (x, y) = BloodCastleRules.Entrance;
                var map = BloodCastleRules.MapId(view.Tier);
                ChangeMap(map, MapCatalog.Names.TryGetValue(map, out var bcName) ? bcName : "Blood Castle", x, y, message);
            }
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no Blood Castle: {e.Message}", UiStyle.TextDim);
        }
    }

    /// <summary>
    /// Arena do Blood Castle (unidades lógicas): corredor de x 380 a 640, da entrada no sul (y 960) ao salão no norte (y 120),
    /// com paredes dos lados, o vão do portão no meio e o altar da estátua. Piso com colisão pra malha de navegação.
    /// </summary>
    private static Node3D BuildBloodCastleArena()
    {
        var root = new Node3D { Name = "BloodCastle" };
        var stone = new StandardMaterial3D { AlbedoColor = new Color(0.28f, 0.24f, 0.26f), Roughness = 0.9f };
        var wall = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.12f, 0.12f), Roughness = 0.8f };
        var gold = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.6f, 0.25f), Metallic = 0.6f, Roughness = 0.4f };
        void Box(Vector3 center, Vector3 size, Material material, bool collide = true)
        {
            var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Position = center };
            if (collide)
            {
                var body = new StaticBody3D { Position = center };
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
                root.AddChild(body);
            }
            root.AddChild(mesh);
        }
        Vector3 At(int x, int y, float h = 0) => LogicalToWorld(x, y) with { Y = h };
        var (x0, x1, y0, y1) = (380, 640, 120, 960);
        var width = (x1 - x0) * WorldScale;
        var length = (y1 - y0) * WorldScale;
        Box(At((x0 + x1) / 2, (y0 + y1) / 2, -0.25f), new Vector3(width, 0.5f, length), stone);
        Box(At(x0, (y0 + y1) / 2, 1.5f), new Vector3(0.8f, 3f, length), wall);
        Box(At(x1, (y0 + y1) / 2, 1.5f), new Vector3(0.8f, 3f, length), wall);
        Box(At((x0 + x1) / 2, y0, 1.5f), new Vector3(width, 3f, 0.8f), wall);
        Box(At((x0 + x1) / 2, y1, 1.5f), new Vector3(width, 3f, 0.8f), wall);
        // Muralha do portão (vão no meio, onde fica o Portão do Castelo).
        var (gx, gy) = BloodCastleRules.Gate;
        Box(At((x0 + gx - 40) / 2, gy, 1.5f), new Vector3((gx - 40 - x0) * WorldScale, 3f, 1.2f), wall);
        Box(At((gx + 40 + x1) / 2, gy, 1.5f), new Vector3((x1 - gx - 40) * WorldScale, 3f, 1.2f), wall);
        // Altar da estátua e um tapete até ele.
        var (sx, sy) = BloodCastleRules.Statue;
        Box(At(sx, sy, 0.1f), new Vector3(4f, 0.2f, 4f), gold, collide: false);
        Box(At(sx, (sy + gy) / 2, 0.02f), new Vector3(2.5f, 0.04f, (gy - sy) * WorldScale), new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.08f, 0.1f) }, collide: false);
        root.AddChild(new OmniLight3D { Position = At(sx, sy, 6f), LightColor = new Color(1f, 0.85f, 0.6f), OmniRange = 30f, LightEnergy = 1.5f });
        return root;
    }
}
