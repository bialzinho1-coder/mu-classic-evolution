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
/// Invocações da elfa (decisão #86): online o servidor manda as invocações por perto (a da elfa e as dos outros);
/// offline a invocação da elfa roda aqui com as mesmas regras (SummonRules) e os monstros locais revidam nela.
/// O boneco é o do monstro do mesmo nome (o visual de verdade vem depois), em verde e sem clique.
/// </summary>
public partial class Game
{
    private readonly Dictionary<Guid, Monster> _summonViews = new();
    private SummonState? _offlineSummon;

    /// <summary>Online: cria, move e tira as invocações que o servidor mandou.</summary>
    private void ApplySummons(List<SummonViewData> summons)
    {
        foreach (var gone in _summonViews.Keys.Where(id => summons.All(s => s.Id != id)).ToList())
        {
            _summonViews[gone].Free();
            _summonViews.Remove(gone);
        }
        foreach (var s in summons)
        {
            if (!_summonViews.TryGetValue(s.Id, out var view))
            {
                view = new Monster(this, new MonsterTemplate(-1, s.Name, s.Level, (int)s.X, (int)s.Y), s.OwnerName, s.MaxHp);
                _summonViews[s.Id] = view;
            }
            view.ApplySummon(s.X, s.Y, s.Hp, s.Moving);
        }
    }

    private void TickSummonViews(double delta)
    {
        if (_offlineSummon is { } s && _summonViews.TryGetValue(s.Id, out var own)) own.ApplySummon(s.X, s.Y, s.Hp, s.Moving);
        foreach (var view in _summonViews.Values) view.Tick(delta);
    }

    /// <summary>"Invocar": online pede ao servidor; offline chama aqui a mais forte que ela sabe.</summary>
    private async System.Threading.Tasks.Task CastInvokeAsync(SkillTemplate s)
    {
        if (SummonRules.Best(_stats.LearnedSkills, _stats.Energy) is not { } kind)
        {
            _hud.Log("Você ainda não sabe nenhuma invocação (ou falta Energia). Compre um orbe com a Elf Lala, em Noria.", UiStyle.TextDim);
            return;
        }
        _skillInFlight = true;
        try
        {
            Play(SkillAnimation(s), restart: true);
            if (Online)
            {
                var (success, message) = await GameSession.Connection!.SendUseBuffSkillAsync(s.SkillId);
                _hud.Log(message, success ? UiStyle.Gold : UiStyle.TextDim);
                if (!success) return;
                _monsterPollTimer = 0; // a invocação aparece na próxima consulta
            }
            else
            {
                DismissOfflineSummon();
                var hero = WorldToLogical(_player.GlobalPosition);
                _offlineSummon = SummonRules.Create(LocalHeroId, kind, hero.X + 12, hero.Y + 6);
                _summonViews[_offlineSummon.Id] = new Monster(this, new MonsterTemplate(-1, kind.Name, kind.Level, hero.X + 12, hero.Y + 6),
                    GameSession.ActiveCharacterName, _offlineSummon.MaxHp);
                _hud.Log($"Você invocou {kind.Name} (nível {kind.Level}).", UiStyle.Gold);
            }
            SpendSkill(s);
            SkillEffects.Aura(this, _player.GlobalPosition + HeroForward * 1.4f, new Color(0.5f, 1f, 0.6f));
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private void DismissOfflineSummon()
    {
        if (_offlineSummon is not { } s) return;
        if (_summonViews.Remove(s.Id, out var view)) view.Free();
        _offlineSummon = null;
    }

    /// <summary>Offline: a invocação como alvo dos monstros (eles revidam nela, como no servidor).</summary>
    private BrainTarget? OfflineSummonTarget => _offlineSummon is { } s ? new BrainTarget(s.Id, s.X, s.Y) : null;

    /// <summary>Offline: um monstro bateu na invocação. Devolve true se era ela o alvo.</summary>
    private bool OfflineHitSummon(MonsterAttackIntent attack)
    {
        if (_offlineSummon is not { } s || attack.TargetId != s.Id) return false;
        s.Hp -= Math.Max(1, 30 + attack.Level * 6 - SummonRules.Defense(s.Kind.Level)); // CombatFormulas.MonsterDamage
        if (s.Hp <= 0)
        {
            _hud.Log($"Sua invocação ({s.Kind.Name}) caiu.", UiStyle.TextDim);
            foreach (var m in _monsters.Values.Where(m => m.State.Target == s.Id)) (m.State.Target, m.State.Returning) = (null, true);
            DismissOfflineSummon();
        }
        return true;
    }

    /// <summary>Offline: a invocação anda e bate; o que ela mata conta como morte da elfa (XP, Zen, drop).</summary>
    private void StepOfflineSummon(double delta)
    {
        if (_offlineSummon is not { } s) return;
        if (_dead) { DismissOfflineSummon(); return; }
        var hero = WorldToLogical(_player.GlobalPosition);
        var hits = new List<(SummonState, MonsterState)>();
        SummonRules.Step(s, hero.X, hero.Y, _monsters.Values.Select(m => m.State).ToList(), delta, hits);
        foreach (var (summon, target) in hits)
        {
            if (!_monsters.TryGetValue(target.SpawnId, out var monster)) continue;
            var damage = SummonRules.Damage(summon.Kind.Level, target.Level);
            monster.ShowDamage(damage, false, false);
            if (MonsterBrain.ApplyDamage(target, damage, summon.Id)) OfflineMonsterKilled(monster);
        }
    }
}
