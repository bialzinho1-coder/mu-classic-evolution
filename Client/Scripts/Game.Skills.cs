using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MUClassicEvolution.Client.Effects;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// Barra de habilidades (decisão #66, Era 4b): as 6 habilidades da classe nos atalhos 1–6, com
/// os mesmos custos, requisitos e recarga do servidor (o catálogo é o mesmo arquivo), efeito
/// visual por tipo e, offline, o mesmo cálculo de dano. Golpe numa habilidade de alvo único
/// precisa de um monstro (o que você está atacando, o que está sob o mouse ou o mais perto);
/// se ele estiver longe, o herói anda até ficar ao alcance e usa.
/// </summary>
public partial class Game
{
    private const float SkillReach = 7.0f;      // m (o servidor aceita até 8,4)
    private const float AreaReach = 6.8f;       // m (o servidor atinge até 7,2)
    private const float AutoTargetRange = 10f;  // m — sem alvo escolhido, pega o monstro vivo mais perto

    private readonly List<SkillTemplate> _skills = new();
    private readonly Dictionary<int, (double ReadyAt, double Total)> _skillCooldowns = new();
    private int _pendingSkill = -1;
    private bool _skillInFlight;
    private double _buffUntil;
    private string _buffName = "";
    private double _buffDamagePercent;

    /// <summary>Offline: multiplicador de dano do buff ativo (Grito de Guerra +20%), como o ActiveBuffRegistry do servidor.</summary>
    private double OfflineDamageBuff => _clock < _buffUntil ? 1 + _buffDamagePercent : 1;

    private void SetupSkillBar()
    {
        var characterClass = (CharacterClass)GameSession.ActiveCharacterClass; // offline também segue a classe escolhida (decisão #78)
        _skills.Clear();
        _skills.AddRange(SkillCatalog.Templates.Values.Where(s => s.Class == characterClass).OrderBy(s => s.SkillId).Take(Hud.HotbarSlots));
        for (var i = 0; i < _skills.Count; i++)
        {
            var s = _skills[i];
            _hud.SetHotbarSlot(i, SkillIcon(s), Abbreviation(s.Name), TypeColor(s.Type), SkillTooltip(s));
        }
        _hud.HotbarPressed += UseSkillSlot;
    }

    // --- custos e estado (mesmas contas de SkillService.ValidateAndConsumeAsync) ------------------

    private int ManaCost(SkillTemplate s) => (int)(_stats.MaxMp * s.ManaCostFraction);
    private int AgCost(SkillTemplate s) => (int)(_stats.MaxAg * s.AgCostFraction);
    private double CooldownSeconds(SkillTemplate s) => s.CooldownBaseMs * Math.Max(0.5, 1 - _stats.Agility / 100.0) / 1000.0; // CombatFormulas.SkillCooldownMs

    private int AttributeValue(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => _stats.Strength, AttributeType.Agility => _stats.Agility,
        AttributeType.Vitality => _stats.Vitality, AttributeType.Energy => _stats.Energy, _ => int.MaxValue,
    };

    private string? LockReason(SkillTemplate s) =>
        !SkillLearningRules.Knows((CharacterClass)GameSession.ActiveCharacterClass, _stats.LearnedSkills, s.SkillId)
            ? $"{s.Name} ainda não foi aprendida. {SkillLearningRules.WhereToLearn(s.SkillId)}" : // decisão #79
        s.SkillId == DarkLordSkills.Earthquake && !HasHorse ? "O Terremoto só sai montado no Cavalo Sombrio." : // decisão #82
        _stats.Level < s.UnlockLevel ? $"{s.Name} libera no nível {s.UnlockLevel}." :
        AttributeValue(s.RequiredAttribute) < s.RequiredAttributeAmount ? $"{s.Name} pede {s.RequiredAttributeAmount} de {AttributeName(s.RequiredAttribute)}." : null;

    private double CooldownLeft(SkillTemplate s) => _skillCooldowns.TryGetValue(s.SkillId, out var c) ? Math.Max(0, c.ReadyAt - _clock) : 0;

    private void TickSkillBar()
    {
        for (var i = 0; i < _skills.Count; i++)
        {
            var s = _skills[i];
            var left = CooldownLeft(s);
            var total = _skillCooldowns.TryGetValue(s.SkillId, out var c) ? c.Total : 1;
            var lacks = _stats.CurrentMp < ManaCost(s) || (s.AgCostFraction > 0 && _stats.CurrentAg < AgCost(s));
            _hud.SetHotbarState(i, LockReason(s) is not null, lacks, left / Math.Max(0.01, total), left);
        }

        var buff = _clock < _buffUntil ? $"{_buffName} {Math.Ceiling(_buffUntil - _clock):0}s" : "";
        _hud.SetBuffs(string.Join("   ", new[] { buff, PetStatus }.Where(t => t.Length > 0))); // decisão #82: corvo e cavalo

        // Habilidade esperando o herói chegar perto do alvo.
        if (_pendingSkill >= 0)
        {
            if (_attackTarget is not { Alive: true } target || _dead) _pendingSkill = -1;
            else if (Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position)) <= SkillReach)
            {
                var index = _pendingSkill;
                _pendingSkill = -1;
                UseSkillSlot(index);
            }
        }
    }

    // --- usar ------------------------------------------------------------------------------------

    private void UseSkillSlot(int index)
    {
        if (index < 0 || index >= _skills.Count || _dead || _skillInFlight) return;
        var s = _skills[index];
        if (LockReason(s) is { } locked) { _hud.Log(locked, UiStyle.TextDim); return; }
        if (CooldownLeft(s) > 0.05) { _hud.Log($"{s.Name} recarregando ({CooldownLeft(s):0.0}s).", UiStyle.TextDim); return; }
        if (_stats.CurrentMp < ManaCost(s)) { _hud.Log($"MP insuficiente pra {s.Name} ({_stats.CurrentMp}/{ManaCost(s)}).", UiStyle.TextDim); return; }
        if (s.AgCostFraction > 0 && _stats.CurrentAg < AgCost(s)) { _hud.Log($"AG insuficiente pra {s.Name} ({_stats.CurrentAg}/{AgCost(s)}).", UiStyle.TextDim); return; }
        if (IsArcherySkill(s) && !HasBow) { _hud.Log($"Equipe um arco pra usar {s.Name}.", UiStyle.TextDim); return; }
        if (IsArcherySkill(s) && !HasArrows) { _hud.Log(ArcheryRules.NoArrows, UiStyle.TextDim); return; }

        if (s.SkillId == DarkLordSkills.Summon) { _ = CastSummonAsync(s); return; } // decisão #82
        if (s.Type == SkillType.Buff) { _ = CastBuffAsync(s); return; }
        if (DarkLordSkills.IsArea(s.SkillId, s.Type)) { _ = CastAreaAsync(s); return; } // o Terremoto também é em área

        var target = _attackTarget is { Alive: true } t ? t : MonsterUnderMouse() ?? NearestMonster(AutoTargetRange);
        if (target is null)
        {
            _hud.Log("Nenhum monstro por perto — clique num monstro antes.", UiStyle.TextDim);
            return;
        }
        _attackTarget = target;
        if (Flat(_player.GlobalPosition).DistanceTo(Flat(target.Position)) > SkillReach)
        {
            _pendingSkill = index; // anda até ficar ao alcance (o alvo também vira o ataque normal)
            return;
        }
        _ = CastSingleAsync(s, target);
    }

    private async System.Threading.Tasks.Task CastSingleAsync(SkillTemplate s, Monster target)
    {
        _skillInFlight = true;
        try
        {
            FaceTowards(target.Position);
            Play(SkillAnimation(s), restart: true);
            if (s.Type == SkillType.Mobility) Dash(target.Position);

            if (Online)
            {
                var r = await GameSession.Connection!.SendUseSkillOnMonsterAsync(s.SkillId, target.SpawnId);
                if (!r.Success)
                {
                    if (r.Message.StartsWith("Chegue mais perto")) _pendingSkill = _skills.IndexOf(s);
                    else _hud.Log(r.Message, UiStyle.TextDim);
                    return;
                }
                SpendSkill(s);
                ConsumeSkillArrow(s);
                ShowSkillEffect(s, target.Position);
                await ApplyOnlineHitAsync(target, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                    r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
                return;
            }

            SpendSkill(s);
            ConsumeSkillArrow(s);
            ShowSkillEffect(s, target.Position);
            OfflineSkillHit(s, target);
        }
        catch (Exception e)
        {
            _hud.Log($"Erro na habilidade: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task CastAreaAsync(SkillTemplate s)
    {
        var inRange = _monsters.Values.Where(m => m.Alive && Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position)) <= AreaReach).ToList();
        if (inRange.Count == 0)
        {
            _hud.Log($"Nenhum monstro perto o bastante pra {s.Name}.", UiStyle.TextDim);
            return;
        }

        _skillInFlight = true;
        try
        {
            Play(SkillAnimation(s), restart: true);
            if (Online)
            {
                var r = await GameSession.Connection!.SendUseSkillOnMonsterAsync(s.SkillId, inRange[0].SpawnId);
                if (!r.Success)
                {
                    _hud.Log(r.Message, UiStyle.TextDim);
                    return;
                }
                SpendSkill(s);
                ConsumeSkillArrow(s);
                ShowAreaEffect(s);
                _hud.Log($"{s.Name}: {r.DamageDealt} de dano no total.", UiStyle.Text);
                await ApplyOnlineHitAsync(null, r.DamageDealt, r.WasCritical, r.WasExcellent, r.MonsterKilled, r.MonsterRemainingHp,
                    r.XpGained, r.ZenGained, r.LeveledUp, r.NewLevel, r.DroppedItemName, r.DroppedItemIsExcellent);
                _monsterPollTimer = 0; // HP/morte de cada monstro chega na próxima consulta
                return;
            }

            SpendSkill(s);
            ConsumeSkillArrow(s);
            ShowAreaEffect(s);
            foreach (var m in inRange) OfflineSkillHit(s, m);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task CastBuffAsync(SkillTemplate s)
    {
        _skillInFlight = true;
        try
        {
            if (Online)
            {
                var (success, message) = await GameSession.Connection!.SendUseBuffSkillAsync(s.SkillId);
                if (!success)
                {
                    _hud.Log(message, UiStyle.TextDim);
                    return;
                }
            }
            SpendSkill(s);
            SkillEffects.Aura(this, _player.GlobalPosition, TypeColor(s.Type));
            if (BuffEffectCatalog.Definitions.TryGetValue(s.SkillId, out var effect) && effect.DurationSeconds > 0)
            {
                var seconds = s.SkillId == DarkLordSkills.CriticalDamage ? DarkLordSkills.CriticalDamageSeconds(_stats.Command) : effect.DurationSeconds;
                effect = effect with { DurationSeconds = seconds };
                (_buffUntil, _buffName) = (_clock + effect.DurationSeconds, s.Name);
                _buffDamagePercent = effect.EffectType == BuffEffectType.DamagePercent ? effect.Magnitude : 0;
                _hud.Log($"{s.Name} ativo por {effect.DurationSeconds}s.", UiStyle.Gold);
            }
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    /// <summary>Começa a recarga e desconta MP/AG na hora (online, a ficha do servidor confirma em seguida).</summary>
    private void SpendSkill(SkillTemplate s)
    {
        var total = CooldownSeconds(s);
        _skillCooldowns[s.SkillId] = (_clock + total, total);
        _stats.SpendOffline(ManaCost(s), s.AgCostFraction > 0 ? AgCost(s) : 0);
        _hud.UpdateStats(_stats);
        _statsPollTimer = 0.5;
    }

    /// <summary>Offline: mesma conta do servidor — (ataque físico, ou mágico nas habilidades de Energia, × multiplicador × buff) − defesa do monstro, com crítico.</summary>
    private void OfflineSkillHit(SkillTemplate s, Monster target)
    {
        var roll = s.RequiredAttribute == AttributeType.Energy ? _stats.RollMagicAttack(_random) : _stats.RollPhysicalAttack(_random);
        var attack = (int)(roll * s.DamageMultiplier * OfflineDamageBuff);
        var damage = Math.Max(1, attack - target.Level * 2);
        var crit = _random.NextDouble() < _stats.CriticalChance;
        if (crit) damage *= 2;
        target.ShowDamage(damage, crit, false);
        _stats.AddAbilityGauge(PlayerStats.AbilityGaugePerHit);
        if (MonsterBrain.ApplyDamage(target.State, damage, LocalHeroId)) OfflineMonsterKilled(target);
        RefreshStatsUi();
    }

    // --- efeitos ---------------------------------------------------------------------------------

    /// <summary>Tiros da elfa que pedem arco e gastam flecha (decisão #79) — a mesma regra do servidor.</summary>
    private static bool IsArcherySkill(SkillTemplate s) =>
        s.Class == CharacterClass.FairyElf && s.Type is SkillType.Basic or SkillType.Aoe or SkillType.Advanced or SkillType.Signature;

    /// <summary>Gasta a flecha do tiro (offline) e atualiza a mochila (online o servidor já gastou).</summary>
    private void ConsumeSkillArrow(SkillTemplate s)
    {
        if (!IsArcherySkill(s)) return;
        if (!Online) _offlineInventory!.ShootArrow();
        _ = RunInventoryActionAsync(() => _inventory.GetAsync(), logSuccess: false);
    }

    /// <summary>O mago lança magia com a animação própria ("Cast"); os outros usam a do ataque.</summary>
    private string SkillAnimation(SkillTemplate s) =>
        s.Class == CharacterClass.DarkWizard && s.Type != SkillType.Mobility && _anim?.HasAnimation("Cast") == true ? "Cast" : "Attack";

    private Vector3 HeroForward => new(Mathf.Sin(_model.Rotation.Y), 0, Mathf.Cos(_model.Rotation.Y));

    /// <summary>Efeito próprio das magias do mago e dos tiros da elfa (decisão #79); falso = usa o genérico.</summary>
    private bool ShowClassSkillEffect(SkillTemplate s, Vector3 target)
    {
        var hit = target + Vector3.Up * 1.0f;
        var staff = _player.GlobalPosition + Vector3.Up * 1.55f + HeroForward * 0.5f;
        var bow = _player.GlobalPosition + Vector3.Up * 1.35f + HeroForward * 0.4f;
        const double CastDelay = 0.8, ShotDelay = 0.55;
        var gold = new Color(1f, 0.85f, 0.35f);
        switch (s.SkillId)
        {
            case 1001: // Bola de Energia
                ClassSkillEffects.Orb(this, staff, hit, new Color(0.45f, 0.6f, 1f), 0.2f, CastDelay);
                return true;
            case 1005: // Raio Sombrio
                ClassSkillEffects.Bolt(this, staff, hit, new Color(0.72f, 0.45f, 1f), CastDelay);
                return true;
            case 1006: // Explosão Arcana
                ClassSkillEffects.Orb(this, staff, hit, new Color(1f, 0.4f, 0.85f), 0.38f, CastDelay);
                GetTree().CreateTimer(CastDelay + 0.35).Timeout += () => SkillEffects.Ring(this, target, new Color(1f, 0.4f, 0.85f), 3.5f);
                return true;
            case 1101: // Disparo Élfico: três flechas
                var side = HeroForward.Cross(Vector3.Up).Normalized();
                for (var i = -1; i <= 1; i++) ClassSkillEffects.Arrow(this, bow, hit + side * (i * 0.7f), ShotDelay, i == 0 ? gold : null);
                return true;
            case 1105: // Flecha Perfurante
                ClassSkillEffects.Arrow(this, bow, hit + (hit - bow).Normalized() * 2.5f, ShotDelay, new Color(0.5f, 1f, 0.45f));
                return true;
            case 1106: // Tempestade de Flechas
                ClassSkillEffects.ArrowRain(this, target, 3.5f, 24, ShotDelay, gold);
                return true;
        }
        return false;
    }

    /// <summary>Efeito das habilidades em área: anel de gelo do mago, chuva de flechas da elfa, anel genérico pras outras.</summary>
    private void ShowAreaEffect(SkillTemplate s)
    {
        switch (s.SkillId)
        {
            case 1002: // Nova Gélida
                GetTree().CreateTimer(0.6).Timeout += () => ClassSkillEffects.IceNova(this, _player.GlobalPosition, AreaReach);
                break;
            case 1102: // Chuva de Flechas
                ClassSkillEffects.ArrowRain(this, _player.GlobalPosition, AreaReach * 0.8f, 18, 0.55, new Color(0.5f, 1f, 0.45f));
                break;
            default:
                SkillEffects.Ring(this, _player.GlobalPosition, TypeColor(s.Type), AreaReach);
                break;
        }
    }

    private void ShowSkillEffect(SkillTemplate s, Vector3 target)
    {
        if (ShowClassSkillEffect(s, target)) return;
        var color = TypeColor(s.Type);
        switch (s.Type)
        {
            case SkillType.Signature:
                SkillEffects.Burst(this, target + Vector3.Up * 1.1f, color, 70, 0.8f, 3f);
                SkillEffects.Ring(this, target, color, 3.5f);
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 2.4f);
                break;
            case SkillType.Advanced:
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 2.0f);
                SkillEffects.Burst(this, target + Vector3.Up * 1.1f, color, 45, 0.6f, 2f);
                break;
            case SkillType.Mobility:
                SkillEffects.Ring(this, target, color, 1.8f);
                SkillEffects.Slash(this, target, _player.GlobalPosition, color, 1.6f);
                break;
            default:
                SkillEffects.Slash(this, target, _player.GlobalPosition, color);
                break;
        }
    }

    /// <summary>Investida: o herói avança rápido até perto do alvo (no máximo 4 m — o servidor aceita até 6 m por passo).</summary>
    private void Dash(Vector3 target)
    {
        var from = _player.GlobalPosition;
        var to = Flat(target) - Flat(from);
        var distance = to.Length() - 1.4f;
        if (distance <= 0.2f) return;
        var step = to.Normalized() * Math.Min(4f, distance);
        var end = from + new Vector3(step.X, 0, step.Y);
        var map = _agent.GetNavigationMap();
        var onNav = NavigationServer3D.MapGetClosestPoint(map, end);
        if (onNav != Vector3.Zero) end = onNav + Vector3.Up * 0.05f;
        _moveTarget = null;
        _player.CreateTween().TweenProperty(_player, "global_position", end, 0.15).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        SkillEffects.Burst(this, from + Vector3.Up * 0.3f, new Color(0.8f, 0.7f, 0.5f), 20, 0.4f, 1f);
    }

    // --- alvo ------------------------------------------------------------------------------------

    private Monster? MonsterUnderMouse()
    {
        var mouse = GetViewport().GetMousePosition();
        var from = _camera.ProjectRayOrigin(mouse);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + _camera.ProjectRayNormal(mouse) * 300f));
        if (hit.Count == 0) return null;
        var collider = hit["collider"].As<Node>();
        return collider is not null && collider.HasMeta("monster") && _monsters.TryGetValue(collider.GetMeta("monster").AsInt32(), out var m) && m.Alive ? m : null;
    }

    private Monster? NearestMonster(float maxDistance) => _monsters.Values
        .Where(m => m.Alive)
        .Select(m => (Monster: m, Distance: Flat(_player.GlobalPosition).DistanceTo(Flat(m.Position))))
        .Where(x => x.Distance <= maxDistance)
        .OrderBy(x => x.Distance)
        .Select(x => x.Monster)
        .FirstOrDefault();

    // --- aparência -------------------------------------------------------------------------------

    private static Color TypeColor(SkillType type) => type switch
    {
        SkillType.Basic => new Color(0.75f, 0.85f, 1f),
        SkillType.Aoe => new Color(1f, 0.55f, 0.15f),
        SkillType.Mobility => new Color(0.95f, 0.85f, 0.4f),
        SkillType.Buff => new Color(1f, 0.82f, 0.25f),
        SkillType.Advanced => new Color(0.95f, 0.15f, 0.15f),
        _ => new Color(0.65f, 0.3f, 1f),
    };

    private static string TypeName(SkillType type) => type switch
    {
        SkillType.Basic => "Golpe", SkillType.Aoe => "Área", SkillType.Mobility => "Investida", SkillType.Buff => "Fortalecimento",
        SkillType.Advanced => "Avançada", _ => "Assinatura",
    };

    private static string AttributeName(AttributeType attribute) => attribute switch
    {
        AttributeType.Strength => "Força", AttributeType.Agility => "Agilidade", AttributeType.Vitality => "Vitalidade",
        AttributeType.Energy => "Energia", _ => attribute.ToString(),
    };

    private static string Abbreviation(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 2).Take(2).Select(w => char.ToUpperInvariant(w[0])));

    private static Texture2D? SkillIcon(SkillTemplate s)
    {
        var path = $"res://Assets/Icons/Skills/{s.SkillId}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private string SkillTooltip(SkillTemplate s)
    {
        var lines = new List<string>
        {
            $"{s.Name}  ({TypeName(s.Type)})",
            s.Type == SkillType.Buff && BuffEffectCatalog.Definitions.TryGetValue(s.SkillId, out var e)
                ? $"+{e.Magnitude:P0} de {(e.EffectType == BuffEffectType.DamagePercent ? "dano" : "efeito")} por {e.DurationSeconds}s"
                : $"Dano: {s.DamageMultiplier:P0} do ataque" + (s.Type == SkillType.Aoe ? " em todos por perto" : ""),
            $"MP: {s.ManaCostFraction:P0} do máximo" + (s.AgCostFraction > 0 ? $"  ·  AG: {s.AgCostFraction:P0}" : ""),
            $"Recarga: {s.CooldownBaseMs / 1000.0:0.#}s (menos com Agilidade)",
            $"Libera no nível {s.UnlockLevel}  ·  {s.RequiredAttributeAmount} de {AttributeName(s.RequiredAttribute)}",
        };
        return string.Join("\n", lines);
    }
}
