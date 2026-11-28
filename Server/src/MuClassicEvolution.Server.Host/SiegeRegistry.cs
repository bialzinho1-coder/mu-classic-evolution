using System.Collections.Concurrent;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Alianças atacantes inscritas para o Castle Siege em andamento (decisão #19/#33). Em
/// memória — esqueleto simplificado, sem a janela real de inscrição de 48h nem agendamento
/// semanal (pendências registradas em Documentation/DECISIONS.md).
/// </summary>
public sealed class SiegeRegistry
{
    public const int MaxAttackingAlliances = 4;

    private readonly ConcurrentDictionary<Guid, bool> _registeredAttackerAllianceKeys = new();

    public bool TryRegister(Guid allianceKey) =>
        _registeredAttackerAllianceKeys.Count < MaxAttackingAlliances && _registeredAttackerAllianceKeys.TryAdd(allianceKey, true);

    public bool IsRegistered(Guid allianceKey) => _registeredAttackerAllianceKeys.ContainsKey(allianceKey);

    public int Count => _registeredAttackerAllianceKeys.Count;

    public void ClearAll() => _registeredAttackerAllianceKeys.Clear();
}
