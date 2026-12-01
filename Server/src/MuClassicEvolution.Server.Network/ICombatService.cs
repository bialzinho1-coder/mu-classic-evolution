namespace MuClassicEvolution.Server.Network;

public interface ICombatService
{
    Task<AttackResult> AttackMonsterAsync(Guid characterId, int spawnId, CancellationToken cancellationToken);

    /// <summary>Decisão #82 — o Corvo Sombrio do Dark Lord ataca o monstro.</summary>
    Task<AttackResult> RavenAttackAsync(Guid characterId, int spawnId, CancellationToken cancellationToken);
}
