namespace MuClassicEvolution.Server.Network;

/// <summary>
/// Etapa 4e (decisão #45) — só habilidades de dano single-target (Básico/Avançado/Assinatura)
/// contra monstro (PvE). AoE, Mobilidade/Controle, Buff e uso contra jogador (Chaos
/// Castle/Castle Siege) ainda não implementados (pendência).
/// </summary>
public interface ISkillService
{
    Task<AttackResult> UseSkillOnMonsterAsync(Guid characterId, int skillId, int spawnId, CancellationToken cancellationToken);
}
