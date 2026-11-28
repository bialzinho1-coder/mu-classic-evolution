using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="ICombatService"/> usando as fórmulas aprovadas
/// (CombatFormulas, decisões #23/#24/#25). Servidor é autoritativo: todo o cálculo de dano,
/// XP e level-up acontece aqui, nunca no cliente (ver Documentation/ARCHITECTURE.md).
/// </summary>
public sealed class CombatService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterSpawnRegistry spawnRegistry) : ICombatService
{
    private readonly Random _random = new();

    public async Task<AttackResult> AttackMonsterAsync(Guid characterId, int spawnId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return new AttackResult(false, "Personagem não encontrado.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        if (!MonsterCatalog.SpawnsByMap.TryGetValue(character.MapId, out var spawns))
        {
            return new AttackResult(false, "Este mapa ainda não tem monstros definidos.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        var template = spawns.Find(s => s.SpawnId == spawnId);
        if (template.Name is null)
        {
            return new AttackResult(false, "Monstro não encontrado neste mapa.", 0, false, false, false, 0, 0, 0, 0, false, 0);
        }

        var maxHp = CombatFormulas.MonsterHp(template.Level);
        var currentHp = spawnRegistry.GetCurrentHp(character.MapId, spawnId, maxHp);
        if (currentHp <= 0)
        {
            currentHp = maxHp; // "respawn" simplificado — ver pendência em MonsterSpawnRegistry
        }

        var attack = CombatFormulas.PhysicalAttack(character.Strength);
        var defense = CombatFormulas.MonsterDefense(template.Level);
        var (damage, wasCritical, wasExcellent) = CombatFormulas.ComputeDamage(attack, defense, character.Agility, _random);

        currentHp -= damage;
        var killed = currentHp <= 0;

        long xpGained = 0;
        long zenGained = 0;
        var leveledUp = false;

        if (killed)
        {
            xpGained = CombatFormulas.MonsterXpReward(template.Level);
            zenGained = CombatFormulas.ZenDrop(template.Level, _random);

            character.Experience += xpGained;
            character.Zen += zenGained;

            while (character.Level < 400 && character.Experience >= CombatFormulas.ExpNeeded(character.Level))
            {
                character.Experience -= CombatFormulas.ExpNeeded(character.Level);
                character.Level++;
                leveledUp = true;
            }

            await db.SaveChangesAsync(cancellationToken);

            spawnRegistry.SetCurrentHp(character.MapId, spawnId, maxHp); // respawn instantâneo
        }
        else
        {
            spawnRegistry.SetCurrentHp(character.MapId, spawnId, currentHp);
        }

        var message = killed
            ? $"{template.Name} derrotado! +{xpGained} XP, +{zenGained} Zen."
            : $"Acertou {template.Name} por {damage} de dano.";

        return new AttackResult(
            true, message, damage, wasCritical, wasExcellent, killed,
            Math.Max(0, currentHp), maxHp, xpGained, zenGained, leveledUp, character.Level);
    }
}
