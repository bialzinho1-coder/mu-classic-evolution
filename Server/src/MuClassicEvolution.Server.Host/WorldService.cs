using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IWorldService"/>. Validação de movimento é deliberadamente
/// simples (distância máxima por requisição, sem controle de tempo/velocidade real ainda) —
/// ver pendências registradas na decisão correspondente em Documentation/DECISIONS.md.
/// </summary>
public sealed class WorldService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld monsterWorld) : IWorldService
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

        var clampedX = Math.Clamp(targetX, 0, MapCatalog.PlaceholderMapSize - 1);
        var clampedY = Math.Clamp(targetY, 0, MapCatalog.PlaceholderMapSize - 1);

        var deltaX = clampedX - character.PositionX;
        var deltaY = clampedY - character.PositionY;
        var distance = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);

        if (distance > MaxMoveDistancePerRequest)
        {
            return (false, "Movimento inválido: distância excede o permitido por requisição.", character.PositionX, character.PositionY);
        }

        character.PositionX = clampedX;
        character.PositionY = clampedY;
        await db.SaveChangesAsync(cancellationToken);
        monsterWorld.UpdatePresence(character.Id, character.MapId, character.PositionX, character.PositionY);

        return (true, "Movimento aplicado.", character.PositionX, character.PositionY);
    }
}
