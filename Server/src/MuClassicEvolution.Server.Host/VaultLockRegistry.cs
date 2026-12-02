namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Decisão #110: contas com o baú destrancado nesta sessão. Com senha, o baú começa trancado toda vez que um personagem
/// da conta entra no jogo (como no original); destrancar vale até trancar de novo ou sair.
/// </summary>
public sealed class VaultLockRegistry
{
    private readonly HashSet<Guid> _unlocked = new();
    private readonly Lock _lock = new();

    public bool IsUnlocked(Guid accountId)
    {
        lock (_lock) return _unlocked.Contains(accountId);
    }

    public void Unlock(Guid accountId)
    {
        lock (_lock) _unlocked.Add(accountId);
    }

    public void Lock(Guid accountId)
    {
        lock (_lock) _unlocked.Remove(accountId);
    }
}
