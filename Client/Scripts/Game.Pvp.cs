using System.Linq;
using MUClassicEvolution.Client.Ui;
using MuClassicEvolution.Server.Persistence;

namespace MUClassicEvolution.Client;

/// <summary>
/// PvP no mundo aberto (decisão #94, Era 11), como no original: Ctrl+clique num jogador fora da cidade ataca (o herói
/// vai até ele e bate no ritmo do ataque normal); com o alvo escolhido, as habilidades de alvo único vão nele. O
/// servidor decide tudo — cidade, party, legítima defesa, PK e a penalidade de quem cai.
/// </summary>
public partial class Game
{
    private OtherPlayer? _pvpTarget;
    private bool _pvpInFlight;

    /// <summary>Ctrl+clique: escolhe o jogador como alvo (só online).</summary>
    private bool StartPvp(string name)
    {
        if (!Online) return false;
        if (_others.Values.FirstOrDefault(o => o.Name == name) is not { Dead: false } other) return false;
        _pvpTarget = other;
        _attackTarget = null;
        _moveTarget = null;
        _pickupTarget = null;
        _hud.Log(ChaosCastleRules.IsChaosCastle(GameSession.MapId) || _siegeAttackers.Count + _siegeDefenders.Count > 0 ? $"Atacando {name} (Ctrl+clique)." : $"Atacando {name} (Ctrl+clique). Matar um jogador comum te deixa PK.", UiStyle.TextDim);
        return true;
    }

    private void TryAttackPlayer(OtherPlayer target)
    {
        if (_attackCooldown > 0 || _pvpInFlight || SkillSwingUncut) return; // não corta o golpe de uma habilidade antes do ponto de corte (VFX/M8)
        _attackCooldown = System.Math.Max(OfflineAttackCooldown, _stats.AttackCooldownMs / 1000.0 + 0.06);
        PlayAttack();
        _ = AttackPlayerOnlineAsync(target);
    }

    private async System.Threading.Tasks.Task AttackPlayerOnlineAsync(OtherPlayer target)
    {
        _pvpInFlight = true;
        try
        {
            var r = await GameSession.Connection!.SendAttackPlayerAsync(target.Name);
            await AfterPvpHitAsync(r.Success, r.Message, r.TargetEliminated);
        }
        catch (System.Exception e)
        {
            _hud.Log($"Erro no ataque: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _pvpInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task CastOnPlayerAsync(SkillTemplate s, OtherPlayer target)
    {
        _skillInFlight = true;
        try
        {
            FaceTowards(target.Position);
            PlaySkill(s);
            var r = await GameSession.Connection!.SendUseSkillOnPlayerAsync(s.SkillId, target.Name);
            if (r.Success)
            {
                SpendSkill(s);
                var combo = TakeComboClose(); // VFX lote 4: o Combo fechado num jogador
                ShowSkillEffect(s, target.Position);
                if (combo) ShowComboClose(new[] { target.Position }, area: s.SkillId != ClassicSkills.DeathStab);
            }
            await AfterPvpHitAsync(r.Success, r.Message, r.TargetEliminated);
        }
        catch (System.Exception e)
        {
            _hud.Log($"Erro na habilidade: {e.Message}", UiStyle.TextDim);
        }
        finally
        {
            _skillInFlight = false;
        }
    }

    private async System.Threading.Tasks.Task AfterPvpHitAsync(bool success, string message, bool eliminated)
    {
        if (!success)
        {
            if (message.StartsWith("Chegue mais perto")) return; // o alvo andou: o herói continua indo atrás
            if (message.StartsWith("Aguarde")) return; // #106: recarga do golpe não larga o alvo (antes o Gelo ia parar num monstro)
            _hud.Log(message, UiStyle.TextDim);
            _pvpTarget = null;
            return;
        }
        _hud.Log(message, eliminated ? UiStyle.Gold : UiStyle.Text);
        if (eliminated)
        {
            _pvpTarget = null;
            await RefreshStatsAsync(); // o PK pode ter mudado
        }
    }
}
