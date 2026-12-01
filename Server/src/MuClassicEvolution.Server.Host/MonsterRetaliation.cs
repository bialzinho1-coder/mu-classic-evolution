using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Revide de monstro (decisão #64, Era 3): o monstro que sobrevive ao golpe devolve um ataque
/// (no máximo 1 a cada <see cref="CombatFormulas.MonsterAttackCooldownMs"/>). A Agilidade do
/// personagem dá chance de esquiva (mesma fórmula do PvP, decisão #51) e a defesa vem de AGI +
/// peças equipadas. Se o HP zera, o personagem morre e já é levado pro ponto de renascimento
/// com HP/MP cheios — quem chama salva a nova posição. Nos mapas de evento não há revide
/// (lá as regras de dano são as do PvP, com SD).
/// </summary>
public sealed class MonsterRetaliation(
    PlayerHealthRegistry health, ManaRegistry mana, AbilityGaugeRegistry abilityGauge, Random? random = null)
{
    private readonly Random _random = random ?? new Random();

    public static bool IsEventMap(int mapId) =>
        mapId is EventMapIds.BloodCastle or EventMapIds.DevilSquare or EventMapIds.ChaosCastle or EventMapIds.CastleSiege;

    public MonsterCounter? Retaliate(Character character, int monsterLevel, int spawnId, int equippedArmorDefense)
    {
        if (IsEventMap(character.MapId)) return null;
        if (!health.TryMonsterAttack(character.Id, character.MapId, spawnId)) return null;

        var maxHp = CombatFormulas.CharacterMaxHp(character.Level, character.Vitality);
        if (_random.NextDouble() < CombatFormulas.BaseEvasionChance(character.Agility))
            return new MonsterCounter(0, true, health.GetCurrentHp(character.Id, maxHp), maxHp, false, character.MapId, character.PositionX, character.PositionY);

        var defense = CombatFormulas.CharacterPhysicalDefense(character.Agility, equippedArmorDefense);
        var damage = CombatFormulas.MonsterDamage(monsterLevel, defense);
        abilityGauge.GainOnAttackTaken(character.Id, CombatFormulas.AbilityGaugeMax(character.Level));
        var (hp, died) = health.ApplyDamage(character.Id, maxHp, damage);
        if (!died)
            return new MonsterCounter(damage, false, hp, maxHp, false, character.MapId, character.PositionX, character.PositionY);

        var (mapId, x, y) = MapCatalog.RespawnPoint(character.MapId);
        (character.MapId, character.PositionX, character.PositionY) = (mapId, x, y);
        mana.Refill(character.Id);
        return new MonsterCounter(damage, false, 0, maxHp, true, mapId, x, y);
    }
}
