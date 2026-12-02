using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IWorldService"/>. Validação de movimento é deliberadamente
/// simples (distância máxima por requisição, sem controle de tempo/velocidade real ainda) —
/// ver pendências registradas na decisão correspondente em Documentation/DECISIONS.md.
/// </summary>
public sealed class WorldService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld monsterWorld, PersonalStoreService stores,
    VaultLockRegistry? vaultLocks = null) : IWorldService
{
    private const double MaxMoveDistancePerRequest = 50;

    public async Task<(bool Success, string Message, Guid? CharacterId, int MapId, string MapName, int PositionX, int PositionY)> EnterWorldAsync(
        Guid accountId, string characterName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(
            c => c.AccountId == accountId && c.Name == characterName, cancellationToken);

        if (character is null)
        {
            return (false, "Personagem não encontrado nesta conta.", null, 0, "", 0, 0);
        }

        var mapName = MapCatalog.Names.GetValueOrDefault(character.MapId, "Desconhecido");
        monsterWorld.UpdatePresence(character.Id, character.MapId, character.PositionX, character.PositionY);
        stores.Close(character.Id); // decisão #96: voltou ao jogo — a loja de antes não fica aberta
        vaultLocks?.Lock(accountId); // decisão #110: com senha, o baú começa trancado
        monsterWorld.SetBlocked(character.Id, character.BlockedNames); // decisão #111
        // Decisão #111: avisa quem tem esse personagem na lista de amigos e está conectado.
        var online = monsterWorld.OnlineIds();
        var friends = await db.Friendships.Where(f => f.FriendId == character.Id).Select(f => f.CharacterId).ToListAsync(cancellationToken);
        monsterWorld.EnqueueChat(friends.Where(online.Contains), new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"Seu amigo {character.Name} entrou no jogo."));
        return (true, "Entrou no mundo.", character.Id, character.MapId, mapName, character.PositionX, character.PositionY);
    }

    public async Task<(bool Success, string Message, int ActualX, int ActualY)> MoveAsync(
        Guid characterId, int targetX, int targetY, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.", 0, 0);
        }

        // Decisão #65/#68: acabou de morrer ou de usar o Pergaminho de Retorno — o servidor já o
        // levou pra cidade. Um movimento que ainda vinha do lugar antigo é recusado (o cliente se
        // ajusta à resposta); um que sai do lugar novo é aceito, a partir de lá.
        if (monsterWorld.RecentRelocation(characterId) is { } moved)
        {
            if (MonsterWorld.IsStaleMove(moved.X, moved.Y, targetX, targetY, MaxMoveDistancePerRequest))
            {
                return (false, "Você foi levado pra cidade.", moved.X, moved.Y);
            }
            (character.MapId, character.PositionX, character.PositionY) = moved;
        }

        var (clampedX, clampedY) = MapCatalog.Clamp(character.MapId, targetX, targetY);

        var deltaX = clampedX - character.PositionX;
        var deltaY = clampedY - character.PositionY;
        var distance = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);

        if (distance > MaxMoveDistancePerRequest)
        {
            return (false, "Movimento inválido: distância excede o permitido por requisição.", character.PositionX, character.PositionY);
        }

        if (distance > 2 && stores.IsOpen(characterId)) stores.Close(characterId); // decisão #96: andou, a loja fecha
        character.PositionX = clampedX;
        character.PositionY = clampedY;
        await db.SaveChangesAsync(cancellationToken);
        monsterWorld.UpdatePresence(character.Id, character.MapId, character.PositionX, character.PositionY);

        return (true, "Movimento aplicado.", character.PositionX, character.PositionY);
    }

    /// <summary>Folga do portão (unidades lógicas): a posição que o servidor conhece chega em passos.</summary>
    public const int GateTolerance = 30;

    public async Task<(bool Success, string Message, int MapId, string MapName, int X, int Y)> TravelAsync(
        Guid characterId, byte kind, int targetMapId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null) return (false, "Personagem não encontrado.", 0, "", 0, 0);

        var plan = PlanTravel(character.MapId, character.PositionX, character.PositionY, character.Level, character.Zen,
            (TravelKind)kind, targetMapId, monsterWorld.RecentDeath(characterId) is not null, character.Class);
        if (plan.Error is null && plan.Cost > 0 && PkRules.IsOutlaw(character.PkLevel)) plan = plan with { Error = "Assassinos não usam o teletransporte." }; // decisão #94
        if (plan.Error is { } error)
            return (false, error, character.MapId, MapCatalog.Names.GetValueOrDefault(character.MapId, ""), character.PositionX, character.PositionY);

        character.Zen -= plan.Cost;
        (character.MapId, character.PositionX, character.PositionY) = (plan.MapId, plan.X, plan.Y);
        await db.SaveChangesAsync(cancellationToken);
        monsterWorld.Relocate(character.Id, plan.MapId, plan.X, plan.Y);
        var name = MapCatalog.Names[plan.MapId];
        var message = plan.Cost > 0 ? $"Teleportado pra {name} ({plan.Cost:N0} Zen)." : $"Você chegou em {name}.";
        return (true, message, plan.MapId, name, plan.X, plan.Y);
    }

    /// <summary>Plano da viagem (sem banco — testável): destino, custo ou o motivo de não poder.</summary>
    public static (string? Error, int MapId, int X, int Y, long Cost) PlanTravel(
        int mapId, int x, int y, int level, long zen, TravelKind kind, int targetMapId, bool dead,
        CharacterClass characterClass = CharacterClass.DarkKnight)
    {
        if (dead) return ("Você está caído.", 0, 0, 0, 0);
        if (!MapCatalog.Names.ContainsKey(mapId)) return ("Não dá pra viajar daqui.", 0, 0, 0, 0); // mapas de evento
        if (kind == TravelKind.Gate)
        {
            if (MapTravelRules.GateAt(mapId, x, y, GateTolerance) is not { } gate) return ("Não há saída aqui.", 0, 0, 0, 0);
            if (MapTravelRules.Problem(level, gate.ToMap, characterClass: characterClass) is { } gateError) return (gateError, 0, 0, 0, 0);
            return (null, gate.ToMap, gate.ToX, gate.ToY, 0);
        }
        if (kind != TravelKind.Move) return ("Viagem inválida.", 0, 0, 0, 0);
        var target = MapTravelRules.MoveTargets.Cast<MoveTarget?>().FirstOrDefault(t => t!.Value.MapId == targetMapId);
        if (target is not { } t) return ($"Destinos: {MapTravelRules.MoveList}.", 0, 0, 0, 0);
        if (!MapCatalog.HasScenery(t.MapId) && t.X < 0) return ("Esse mapa ainda não existe.", 0, 0, 0, 0);
        if (MapTravelRules.Problem(level, t.MapId, zen, t.Zen, characterClass) is { } moveError) return (moveError, 0, 0, 0, 0);
        if (t.X >= 0) return (null, t.MapId, t.X, t.Y, t.Zen); // decisão #118: chegada própria (o Vale de Loren)
        var (toMap, toX, toY) = MapCatalog.RespawnPoint(t.MapId);
        return (null, toMap, toX, toY, t.Zen);
    }
}
