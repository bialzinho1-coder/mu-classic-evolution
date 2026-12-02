using MuClassicEvolution.Server.Network;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Decisão #111: o que sobrou do primeiro esboço dos eventos (as "arenas" com HP/SD próprios, decisões #33-#49). Os eventos
/// de verdade são o Blood Castle, o Devil Square, o Chaos Castle e o Castle Siege (decisões #100-#104), pelos NPCs; o ataque
/// em jogador é o PvP do mundo (decisões #94/#106). Os pedidos antigos de entrar/sair de evento só respondem que mudou.
/// </summary>
public sealed class EventService(WorldPvpService worldPvp) : IEventService
{
    public const string UseTheNpcs = "Os eventos agora são pelos NPCs: Arcanjo (Blood Castle), Charon (Devil Square), Guarda do Chaos Castle e Guarda do Cerco.";

    public Task<(bool Success, string Message, int MapId)> EnterEventAsync(Guid characterId, EventType eventType, CancellationToken cancellationToken) =>
        Task.FromResult((false, UseTheNpcs, 0));

    public Task<(bool Success, string Message)> ExitEventAsync(Guid characterId, CancellationToken cancellationToken) =>
        Task.FromResult((false, "Você não está num evento antigo."));

    public Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackPlayerAsync(
        Guid attackerCharacterId, string targetCharacterName, CancellationToken cancellationToken) =>
        worldPvp.AttackAsync(attackerCharacterId, targetCharacterName, cancellationToken);
}
