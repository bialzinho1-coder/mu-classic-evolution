using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Network;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Dark Lord (decisão #82): o Corvo Sombrio ataca sozinho (modo junto com o DL, automático ou parado —
/// tecla R), o Cavalo Sombrio deixa o DL mais rápido e libera o Terremoto, e "Convocar" traz a party.
/// As regras são as mesmas do servidor (PetRules, arquivo compartilhado); o visual do corvo é provisório.
/// </summary>
public partial class Game
{
    private enum RavenMode { Together, Auto, Stay }

    private RavenMode _ravenMode = RavenMode.Together;
    private double _ravenTimer;
    private bool _ravenInFlight;
    private int _ravenAttacks;
    private string _lastRavenProblem = "";
    private Node3D? _ravenVisual;
    private double _ravenClock;

    /// <summary>Alcance do corvo em metros (o servidor aceita até 8,4 m).</summary>
    private const float RavenRangeMeters = 8.0f;

    private InventoryItemData? EquippedRaven =>
        _inventoryWindow.EquippedIn(Items.Slots.Shield) is { TemplateId: PetRules.Raven } raven ? raven : null;

    private bool HasHorse => _inventoryWindow.EquippedIn(Items.Slots.Pet) is { TemplateId: PetRules.Horse, PetLife: > 0 };

    /// <summary>Montado no Cavalo Sombrio, o Dark Lord anda 25% mais rápido.</summary>
    private float CurrentWalkSpeed => WalkSpeed * (HasHorse ? (float)(1 + PetRules.HorseSpeedBonus) : 1f)
        * (PlayerControl switch { 2 => 0f, 1 => 0.5f, _ => 1f }); // decisão #106: congelado não anda, lento anda na metade

    /// <summary>Decisão #106: controle que o servidor diz (1 lento, 2 congelado).</summary>
    private byte PlayerControl => Online ? GameSession.Connection?.Control ?? 0 : (byte)0;

    private string ControlStatus => PlayerControl switch { 2 => "CONGELADO", 1 => "Lento", _ => "" };

    private static string RavenModeName(RavenMode mode) => mode switch
    {
        RavenMode.Together => "junto",
        RavenMode.Auto => "automático",
        _ => "parado",
    };

    /// <summary>Texto do corvo/cavalo na linha de buffs do HUD.</summary>
    private string PetStatus
    {
        get
        {
            var parts = new System.Collections.Generic.List<string>();
            if (EquippedRaven is { } r) parts.Add($"Corvo ({RavenModeName(_ravenMode)}, R) nv {r.PetLevel} · vida {r.PetLife}");
            if (_inventoryWindow.EquippedIn(Items.Slots.Pet) is { TemplateId: PetRules.Horse } h) parts.Add($"Cavalo nv {h.PetLevel} · vida {h.PetLife}");
            return string.Join("   ", parts);
        }
    }

    private void CycleRavenMode()
    {
        if (EquippedRaven is null)
        {
            _hud.Log("Nenhum Corvo Sombrio equipado (vai na mão esquerda).", UiStyle.TextDim);
            return;
        }
        _ravenMode = _ravenMode switch { RavenMode.Together => RavenMode.Auto, RavenMode.Auto => RavenMode.Stay, _ => RavenMode.Together };
        _hud.Log(_ravenMode switch
        {
            RavenMode.Together => "Corvo: ataca junto com você.",
            RavenMode.Auto => "Corvo: ataca sozinho o monstro mais perto.",
            _ => "Corvo: parado.",
        }, UiStyle.Gold);
    }

    private void TickDarkLord(double delta)
    {
        _ravenClock += delta;
        UpdateRavenVisual();
        _ravenTimer -= delta;
        if (_dead || _ravenInFlight || _ravenTimer > 0 || _ravenMode == RavenMode.Stay || EquippedRaven is not { } raven) return;
        if (PetRules.RavenProblem((CharacterClass)GameSession.ActiveCharacterClass, _stats.Command, raven.PetLevel, raven.PetLife) is { } problem)
        {
            if (problem != _lastRavenProblem) _hud.Log(problem, UiStyle.TextDim);
            _lastRavenProblem = problem;
            _ravenTimer = 2;
            return;
        }
        _lastRavenProblem = "";

        var here = Flat(_player.GlobalPosition);
        Monster? target = _ravenMode == RavenMode.Together
            ? _attackTarget is { Alive: true } t && here.DistanceTo(Flat(t.Position)) <= RavenRangeMeters ? t : null
            : _monsters.Values.Where(m => m.Alive && here.DistanceTo(Flat(m.Position)) <= RavenRangeMeters)
                .OrderBy(m => here.DistanceTo(Flat(m.Position))).FirstOrDefault();
        if (target is null) return;

        _ravenTimer = PetRules.RavenAttackIntervalMs(_stats.Command) / 1000.0 + 0.05;
        var from = _ravenVisual?.GlobalPosition ?? _player.GlobalPosition + Vector3.Up * 2f;
        ClassSkillEffects.Orb(this, from, target.Position + Vector3.Up, new Color(0.45f, 0.2f, 0.75f), 0.09f, 0.0);
        if (Online) _ = RavenAttackOnlineAsync(target);
        else RavenAttackOffline(target, raven);
    }

    private async System.Threading.Tasks.Task RavenAttackOnlineAsync(Monster target)
    {
        _ravenInFlight = true;
        try
        {
            var r = await GameSession.Connection!.SendRavenAttackAsync(target.SpawnId);
            if (!r.Success)
            {
                if (!r.Message.StartsWith("O corvo ainda") && !r.Message.StartsWith("O corvo não alcança") && r.Message != _lastRavenProblem)
                    _hud.Log(r.Message, UiStyle.TextDim);
                _lastRavenProblem = r.Message;
                return;
            }
            if (r.Message.Contains("sem vida")) _hud.Log(r.Message, UiStyle.TextDim);
            await ApplyOnlineHitAsync(target, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
            // A vida e a experiência do corvo mudam no servidor: atualiza a mochila de vez em quando.
            if (!r.MonsterKilled && ++_ravenAttacks % 8 == 0) _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
        }
        catch (Exception e)
        {
            GD.PrintErr($"Corvo: {e.Message}");
        }
        finally
        {
            _ravenInFlight = false;
        }
    }

    /// <summary>Offline: mesmas fórmulas do servidor (dano pelo Comando e nível, excelente, dobrado, ignora defesa).</summary>
    private void RavenAttackOffline(Monster target, InventoryItemData raven)
    {
        var (min, max) = PetRules.RavenDamage(raven.PetLevel, _stats.Command);
        var defense = _random.NextDouble() < PetRules.RavenIgnoreDefenseChance(raven.PetLevel, _stats.Command) ? 0 : target.Level * 2;
        double damage = Math.Max(1, _random.Next(min, max + 1) - defense);
        var excellent = _random.NextDouble() < PetRules.RavenExcellentChance(raven.PetLevel, _stats.Command);
        if (excellent) damage *= 1.2;
        var doubled = _random.NextDouble() < PetRules.RavenDoubleChance(raven.PetLevel, _stats.Command);
        if (doubled) damage *= 2;
        target.ShowDamage((int)damage, doubled, excellent);
        if (_offlineInventory!.WearRaven(_random) is { } note) _hud.Log(note, UiStyle.TextDim);
        if (MonsterBrain.ApplyDamage(target.State, (int)damage, LocalHeroId)) OfflineMonsterKilled(target);
        else _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
    }

    /// <summary>Corvo provisório (o visual de verdade vem depois): corpo escuro com asas batendo, voando no ombro do DL.</summary>
    private void UpdateRavenVisual()
    {
        var wanted = EquippedRaven is { PetLife: > 0 };
        if (!wanted)
        {
            _ravenVisual?.QueueFree();
            _ravenVisual = null;
            return;
        }
        if (_ravenVisual is null)
        {
            var dark = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.06f, 0.12f), Roughness = 0.5f };
            _ravenVisual = new Node3D { Name = "DarkRaven" };
            _ravenVisual.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.13f, Height = 0.3f }, MaterialOverride = dark, Scale = new Vector3(0.8f, 0.8f, 1.4f) });
            _ravenVisual.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.02f, 0.18f) }, MaterialOverride = dark, Name = "Wings" });
            _ravenVisual.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = 0.03f, Height = 0.1f }, Position = new Vector3(0, 0, -0.2f), RotationDegrees = new Vector3(-90, 0, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.65f, 0.2f) },
            });
            AddChild(_ravenVisual);
        }
        var side = new Vector3(Mathf.Cos(_model.Rotation.Y), 0, -Mathf.Sin(_model.Rotation.Y));
        var goal = _player.GlobalPosition + Vector3.Up * (2.1f + 0.08f * Mathf.Sin((float)_ravenClock * 3)) + side * 0.7f;
        _ravenVisual.GlobalPosition = _ravenVisual.GlobalPosition.DistanceTo(goal) > 4 ? goal : _ravenVisual.GlobalPosition.Lerp(goal, 0.15f);
        _ravenVisual.Rotation = new Vector3(0, _model.Rotation.Y + Mathf.Pi, 0);
        if (_ravenVisual.GetNodeOrNull<Node3D>("Wings") is { } wings) wings.Scale = new Vector3(1, 1, 0.4f + 0.6f * Mathf.Abs(Mathf.Sin((float)_ravenClock * 10)));
    }

    /// <summary>Convocar (decisão #82): traz a party pra perto do Dark Lord — só online, com party.</summary>
    private async System.Threading.Tasks.Task CastSummonAsync(SkillTemplate s)
    {
        if (!Online)
        {
            _hud.Log("Convocar precisa de uma party (só online).", UiStyle.TextDim);
            return;
        }
        _skillInFlight = true;
        try
        {
            Play(SkillAnimation(s), restart: true);
            var (success, message) = await GameSession.Connection!.SendUseBuffSkillAsync(s.SkillId);
            _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
            if (!success) return;
            SpendSkill(s);
            SkillEffects.Aura(this, _player.GlobalPosition, new Color(0.6f, 0.35f, 1f));
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    /// <summary>O Dark Lord convocou: vai pra onde ele está (outro mapa = troca a cena).</summary>
    private void ApplySummon((int MapId, int X, int Y)? teleport)
    {
        if (teleport is not { } t) return;
        if (t.MapId != GameSession.MapId)
        {
            ChangeMap(t.MapId, MapCatalog.Names.GetValueOrDefault(t.MapId, "?"), t.X, t.Y,
                BloodCastleRules.IsBloodCastle(GameSession.MapId) ? "O Blood Castle terminou — de volta a Devias."
                : DevilSquareRules.IsDevilSquare(GameSession.MapId) ? "O Devil Square terminou — de volta a Noria."
                : ChaosCastleRules.IsChaosCastle(GameSession.MapId) ? "O Chaos Castle terminou — de volta a Lorencia."
                : ChaosCastleRules.IsChaosCastle(t.MapId) ? "Você está no Chaos Castle — prepare-se, todos contra todos!" : "Você foi convocado pelo Dark Lord."); // #100/#101/#102
            return;
        }
        _player.GlobalPosition = LogicalToWorld(t.X, t.Y) with { Y = _player.GlobalPosition.Y };
        (_moveTarget, _attackTarget) = (null, null);
        SkillEffects.Aura(this, _player.GlobalPosition, new Color(0.6f, 0.35f, 1f));
        _hud.Log(t.MapId == CastleSiegeRules.MapId ? "Castle Siege: você foi levado pro seu lado do castelo." : "Você foi convocado pelo Dark Lord.", UiStyle.Gold); // #103
    }
}
