namespace MuClassicEvolution.Server.Network;

public interface ICombatService
{
    Task<AttackResult> AttackMonsterAsync(Guid characterId, int spawnId, CancellationToken cancellationToken);
}
