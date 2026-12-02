namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Etapa 4e (decisão #45) — só habilidades de dano single-target (Básico/Avançado/Assinatura)
/// contra monstro (PvE). AoE, Mobilidade/Controle, Buff e uso contra jogador (Chaos
/// Castle/Castle Siege) ainda não implementados (pendência).
/// </summary>
public interface ISkillService
{
    Task<AttackResult> UseSkillOnMonsterAsync(Guid characterId, int skillId, int spawnId, CancellationToken cancellationToken, bool forcePvp = false);

    /// <summary>
    /// Etapa 4f (decisão #46) — contra jogador, dentro do Chaos Castle ou do Castle Siege
    /// (detectado pela sessão de evento do personagem que usa a habilidade).
    /// </summary>
    Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> UseSkillOnPlayerAsync(
        Guid characterId, int skillId, string targetCharacterName, CancellationToken cancellationToken);

    /// <summary>Decisão #47 — habilidade de tipo Buff (sem alvo: afeta o próprio e, quando de grupo, aliados).</summary>
    Task<(bool Success, string Message)> UseBuffSkillAsync(Guid characterId, int skillId, CancellationToken cancellationToken);

    /// <summary>Decisão #84: Cura/Defesa Maior/Dano Maior da elfa num jogador (nome vazio = nela mesma).</summary>
    Task<(bool Success, string Message)> UseAllySkillAsync(Guid characterId, int skillId, string targetName, CancellationToken cancellationToken);

    /// <summary>Decisão #84: Teleporte do mago — devolve a posição final.</summary>
    Task<(bool Success, string Message, int X, int Y)> TeleportAsync(Guid characterId, int skillId, int x, int y, CancellationToken cancellationToken);
}
