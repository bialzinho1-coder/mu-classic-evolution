using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Castle Siege no cliente (decisão #103, Era 14d): a janela do Guarda do Cerco (inscrição, Marcas do Lorde, ranking, o selo),
/// o Vale de Loren feito por código (muralha, 3 portões, Torre do Dragão com o escudo, pedestal e interruptores) e, durante o
/// cerco, o lado de cada um em cima do nome e o placar no HUD. Portões e estátuas são "monstros" que o servidor acorda no cerco.
/// </summary>
public partial class Game
{
    private CastleSiegeWindow _csWindow = null!;
    private CastleLordWindow _lordWindow = null!; // decisão #104
    private CastleSiegeView? _csView;
    private double _csPollTimer;
    private bool _csSealHinted;

    // Lados durante o cerco (pros nomes em cima dos personagens).
    private static readonly HashSet<string> _siegeDefenders = new(), _siegeAttackers = new();

    // Barreiras do mapa: o portão (ou o escudo) sai da cena quando cai e a navegação é refeita.
    private static Node3D? _csArena;
    private static readonly Dictionary<int, (Node3D Node, bool Present)> _csBarriers = new();
    private const int ShieldBarrier = 100;
    private static bool _csNeedsBake;

    private void BuildCastleSiege()
    {
        _csWindow = new CastleSiegeWindow(new Vector2(340, 70));
        _csWindow.ActionRequested += action => _ = CastleSiegeAsync(action);
        _hud.AddWindow(_csWindow);
        _lordWindow = new CastleLordWindow(new Vector2(340, 90));
        _lordWindow.ActionRequested += (action, value) => _ = CastleSiegeAsync(action, value: value);
        _hud.AddWindow(_lordWindow);
    }

    /// <summary>Decisão #104: o Ancião do Castelo, na Torre do Dragão.</summary>
    private void TalkCastleLord()
    {
        if (!Online) { _hud.Log("Modo offline: o castelo é só online.", UiStyle.TextDim); return; }
        _ = CastleSiegeAsync((byte)CastleSiegeAction.Get, openLord: true);
    }

    private void TalkSiegeGuard()
    {
        if (!Online) { _hud.Log("Modo offline: o Castle Siege é só online.", UiStyle.TextDim); return; }
        _ = CastleSiegeAsync((byte)CastleSiegeAction.Get, openWindow: true);
    }

    private void TickCastleSiege(double delta)
    {
        if (!Online || (_csPollTimer -= delta) > 0) return;
        if (GameSession.MapId != CastleSiegeRules.MapId && !_csWindow.Visible && !_lordWindow.Visible) return;
        _csPollTimer = 1;
        _ = CastleSiegeAsync((byte)CastleSiegeAction.Get, quiet: true);
    }

    private string CastleSiegeStatus
    {
        get
        {
            if (_csView is not { Phase: (byte)SiegePhase.Battle } v || GameSession.MapId != CastleSiegeRules.MapId) return "";
            var side = v.Side switch { 1 => "você ataca", 2 => "você defende", _ => "você está de fora" };
            var gates = Enumerable.Range(1, 3).Count(i => (v.Structures & (1 << i)) != 0);
            var statues = Enumerable.Range(4, 4).Count(i => (v.Structures & (1 << i)) != 0);
            var seal = v.SealSeconds > 0 ? $" · SELO {v.SealSeconds}/{CastleSiegeRules.SealDuration.TotalSeconds:0}s" : "";
            return $"Cerco: {side} · portões {gates}/3 · estátuas {statues}/4{seal} · {v.SecondsLeft / 3600}:{v.SecondsLeft / 60 % 60:00}:{v.SecondsLeft % 60:00}";
        }
    }

    /// <summary>Etiqueta e cor do lado no cerco pra quem é dessa guilda (nulo = nada).</summary>
    private static (string Tag, Color Color)? SiegeTag(string guildName)
    {
        if (guildName == "" || GameSession.MapId != CastleSiegeRules.MapId) return null;
        if (_siegeDefenders.Contains(guildName)) return ("[Defesa] ", new Color(0.45f, 0.7f, 1f));
        if (_siegeAttackers.Contains(guildName)) return ("[Ataque] ", new Color(1f, 0.4f, 0.35f));
        return null;
    }

    private async System.Threading.Tasks.Task CastleSiegeAsync(byte action, bool openWindow = false, bool quiet = false, long value = 0, bool openLord = false)
    {
        try
        {
            var (success, message, view) = await GameSession.Connection!.SendCastleSiegeAsync(action, value);
            _csView = view;
            if (message != "" && !quiet) _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
            _csWindow.Set(view);
            _lordWindow.Set(view);
            if (openWindow) _csWindow.Open();
            if (openLord) _lordWindow.Open();
            if (success && action is (byte)CastleSiegeAction.Withdraw or (byte)CastleSiegeAction.LordMix)
                _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false); // o Zen ou as joias na mochila
            ApplySiegeSides(view);
            ApplySiegeBarriers(view);
            HintSeal(view);
            if (action == (byte)CastleSiegeAction.DeliverMarks && success)
                _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false); // as marcas saíram da mochila
        }
        catch (Exception e)
        {
            _hud.Log($"Erro no Castle Siege: {e.Message}", UiStyle.TextDim);
        }
    }

    private static void ApplySiegeSides(CastleSiegeView view)
    {
        _siegeDefenders.Clear();
        _siegeAttackers.Clear();
        if (view.Phase != (byte)SiegePhase.Battle) return;
        foreach (var name in view.Defenders.Split(", ", StringSplitOptions.RemoveEmptyEntries)) _siegeDefenders.Add(name);
        foreach (var name in view.Attackers.Split(", ", StringSplitOptions.RemoveEmptyEntries)) _siegeAttackers.Add(name);
    }

    /// <summary>O mestre atacante chegou no pedestal com o escudo caído: abre a janela com o botão do selo.</summary>
    private void HintSeal(CastleSiegeView view)
    {
        if (view.Phase != (byte)SiegePhase.Battle || view.Side != (byte)SiegeSide.Attacker || GameSession.MapId != CastleSiegeRules.MapId) return;
        var here = WorldToLogical(_player.GlobalPosition);
        var atSeal = CastleSiegeRules.AtSeal(here.X, here.Y);
        if (atSeal && !_csSealHinted && !_csWindow.Visible)
        {
            _csWindow.Open();
            _hud.Log("Você está no pedestal do selo: com dois aliados nos interruptores, o mestre registra o selo (30 s).", UiStyle.Gold);
        }
        _csSealHinted = atSeal;
    }

    /// <summary>Portão que caiu sai da cena; o escudo da torre cai com as 4 estátuas. Fora do cerco, tudo fechado.</summary>
    private static void ApplySiegeBarriers(CastleSiegeView view)
    {
        if (_csArena is null || !GodotObject.IsInstanceValid(_csArena) || GameSession.MapId != CastleSiegeRules.MapId) return;
        var changed = false;
        void Want(int id, bool present)
        {
            if (!_csBarriers.TryGetValue(id, out var b) || b.Present == present) return;
            if (present) _csArena.AddChild(b.Node);
            else _csArena.RemoveChild(b.Node);
            _csBarriers[id] = (b.Node, present);
            changed = true;
        }
        // Decisão #104: fora do cerco, a aliança dona entra e sai do castelo (portões e escudo abertos pra ela).
        var ownerPasses = view.OwnsCastle && view.Phase != (byte)SiegePhase.Battle;
        for (var gate = 1; gate <= 3; gate++) Want(gate, !ownerPasses && (view.Structures & (1 << gate)) != 0);
        Want(ShieldBarrier, !ownerPasses && Enumerable.Range(4, 4).Any(i => (view.Structures & (1 << i)) != 0));
        if (changed) _csNeedsBake = true;
        // Uma refeita por vez: se outra ainda está rodando, tenta de novo na próxima consulta.
        if (_csNeedsBake && _csArena.GetParent() is NavigationRegion3D nav && !nav.IsBaking())
        {
            nav.BakeNavigationMesh(true);
            _csNeedsBake = false;
        }
    }

    /// <summary>Vale de Loren (unidades lógicas 0–999): campo, estrada, muralha com 3 portões, pátio, Torre do Dragão, selo.</summary>
    private static Node3D BuildCastleSiegeArena()
    {
        var root = new Node3D { Name = "CastleSiege" };
        _csArena = root;
        _csBarriers.Clear();
        _csNeedsBake = false;
        var grass = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.33f, 0.2f), Roughness = 1f };
        var dirt = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.35f, 0.25f), Roughness = 1f };
        var paving = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.4f, 0.42f), Roughness = 0.9f };
        var stone = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.53f, 0.5f), Roughness = 0.85f };
        var wood = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.26f, 0.14f), Roughness = 0.8f };
        var gold = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.65f, 0.25f), Metallic = 0.6f, Roughness = 0.35f };
        var plate = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.55f, 0.9f), EmissionEnabled = true, Emission = new Color(0.1f, 0.25f, 0.5f) };
        var shield = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.4f, 0.7f, 1f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        Vector3 At(float x, float y, float h = 0) => LogicalToWorld((int)x, (int)y) with { Y = h };

        Node3D Box(Node3D parent, Vector3 center, Vector3 size, Material material, bool collide = true)
        {
            if (collide)
            {
                var body = new StaticBody3D { Position = center };
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
                parent.AddChild(body);
            }
            var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Position = center };
            parent.AddChild(mesh);
            return mesh;
        }
        // Muro horizontal (de x0 a x1 na linha y) ou vertical (de y0 a y1 na coluna x).
        void WallX(int x0, int x1, int y, float height = 4f) => Box(root, At((x0 + x1) / 2f, y, height / 2), new Vector3((x1 - x0) * WorldScale, height, 1.2f), stone);
        void WallY(int x, int y0, int y1, float height = 4f) => Box(root, At(x, (y0 + y1) / 2f, height / 2), new Vector3(1.2f, height, (y1 - y0) * WorldScale), stone);
        void Barrier(int id, Vector3 center, Vector3 size, Material material)
        {
            var node = new Node3D { Name = id == ShieldBarrier ? "SiegeShield" : $"SiegeGate{id}" };
            Box(node, center, size, material);
            root.AddChild(node);
            _csBarriers[id] = (node, true);
        }

        Box(root, At(500, 500, -0.25f), new Vector3(1000 * WorldScale, 0.5f, 1000 * WorldScale), grass);
        Box(root, At(500, 800, 0.01f), new Vector3(60 * WorldScale, 0.02f, 400 * WorldScale), dirt, collide: false); // estrada até o portão
        Box(root, At(500, 400, 0.01f), new Vector3(500 * WorldScale, 0.02f, 400 * WorldScale), paving, collide: false); // pátio

        // Muralha: frente com os 3 vãos dos portões, laterais e fundo.
        var gates = CastleSiegeRules.Structures.Where(s => CastleSiegeRules.IsGate(s.SpawnId)).OrderBy(s => s.X).ToList();
        var left = CastleSiegeRules.WallLeft;
        foreach (var g in gates)
        {
            WallX(left, g.X - CastleSiegeRules.GateHalfWidth, CastleSiegeRules.WallFront);
            left = g.X + CastleSiegeRules.GateHalfWidth;
            // A porta fica um pouco pra dentro, pro portão (o "monstro") continuar clicável de fora.
            Barrier(g.SpawnId, At(g.X, CastleSiegeRules.WallFront - 6, 1.75f), new Vector3(2 * CastleSiegeRules.GateHalfWidth * WorldScale, 3.5f, 0.6f), wood);
        }
        WallX(left, CastleSiegeRules.WallRight, CastleSiegeRules.WallFront);
        WallY(CastleSiegeRules.WallLeft, CastleSiegeRules.WallBack, CastleSiegeRules.WallFront);
        WallY(CastleSiegeRules.WallRight, CastleSiegeRules.WallBack, CastleSiegeRules.WallFront);
        WallX(CastleSiegeRules.WallLeft, CastleSiegeRules.WallRight, CastleSiegeRules.WallBack);

        // Torre do Dragão: paredes, a porta com o escudo e, dentro, o pedestal do selo e os 2 interruptores.
        WallY(CastleSiegeRules.TowerLeft, CastleSiegeRules.WallBack, CastleSiegeRules.TowerFront, 4.5f);
        WallY(CastleSiegeRules.TowerRight, CastleSiegeRules.WallBack, CastleSiegeRules.TowerFront, 4.5f);
        WallX(CastleSiegeRules.TowerLeft, CastleSiegeRules.TowerDoorLeft, CastleSiegeRules.TowerFront, 4.5f);
        WallX(CastleSiegeRules.TowerDoorRight, CastleSiegeRules.TowerRight, CastleSiegeRules.TowerFront, 4.5f);
        Barrier(ShieldBarrier, At(500, CastleSiegeRules.TowerFront, 2.25f), new Vector3((CastleSiegeRules.TowerDoorRight - CastleSiegeRules.TowerDoorLeft) * WorldScale, 4.5f, 0.4f), shield);
        Box(root, At(CastleSiegeRules.Seal.X, CastleSiegeRules.Seal.Y, 0.15f), new Vector3(3f, 0.3f, 3f), gold, collide: false);
        foreach (var (sx, sy) in CastleSiegeRules.Switches)
            Box(root, At(sx, sy, 0.05f), new Vector3(1.6f, 0.1f, 1.6f), plate, collide: false);

        root.AddChild(new OmniLight3D { Position = At(CastleSiegeRules.Seal.X, CastleSiegeRules.Seal.Y, 7f), LightColor = new Color(1f, 0.85f, 0.6f), OmniRange = 20f, LightEnergy = 1.3f });
        root.AddChild(new OmniLight3D { Position = At(500, 600, 10f), LightColor = new Color(1f, 0.95f, 0.85f), OmniRange = 45f, LightEnergy = 1f });
        return root;
    }
}
