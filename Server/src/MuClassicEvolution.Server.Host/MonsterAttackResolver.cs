using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Ficha de combate de um personagem do ponto de vista de quem o ataca.</summary>
public readonly record struct DefenderStats(int Level, int Agility, int Vitality, int EquippedArmorDefense, int BonusDefense = 0, double Absorb = 0,
    CharacterClass Class = CharacterClass.DarkKnight, double SoulBarrier = 0, int Energy = 0, double HpBonus = 0,
    double MpBonus = 0, double DamageReduction = 0, double Reflect = 0, double EvasionBonus = 0, // decisão #91: opções Excelentes de defesa
    double WingAbsorb = 0, double ShieldBlock = 0, // decisão #92: asas absorvem, escudo bloqueia
    int HpFlat = 0, int MpFlat = 0, // decisão #93: HP/MP dos sets Ancient
    int IceResist = 0, int PoisonResist = 0) // decisão #114: anéis de gelo e de veneno
{
    /// <summary>MP máximo (a Barreira de Alma cobra 2% dele por golpe segurado).</summary>
    public int MaxMp => (int)(CombatFormulas.MP(Class, Level, Energy) * (1 + MpBonus)) + MpFlat;

    /// <summary>HP máximo, com a Fortaleza Maior do DK (decisão #85).</summary>
    public int MaxHp => ClassicSkills.WithHpBonus(CombatFormulas.CharacterMaxHp(Class, Level, Vitality), HpBonus) + HpFlat;
    public int Defense => CombatFormulas.CharacterPhysicalDefense(Class, Agility, EquippedArmorDefense) + BonusDefense;
}

/// <summary>Resultado de um ataque de monstro num personagem.</summary>
public readonly record struct MonsterHitResult(int Damage, bool Missed, int Hp, int MaxHp, bool Died, bool MountWorn = false, bool ArmorWorn = false,
    int Reflected = 0); // decisão #91: dano devolvido ao monstro

/// <summary>
/// Ataque de monstro em personagem (decisão #64, reaproveitado pela #65): esquiva pela Agilidade
/// (mesma fórmula do PvP, decisão #51), dano = ataque do monstro − defesa (mínimo 1), +1 de AG
/// por golpe levado, HP no <see cref="PlayerHealthRegistry"/>. Se morreu, o HP/MP já voltam
/// cheios no registro — quem chama leva o personagem pra cidade.
/// </summary>
public sealed class MonsterAttackResolver(PlayerHealthRegistry health, ManaRegistry mana, AbilityGaugeRegistry abilityGauge, Random? random = null)
{
    private readonly Random _random = random ?? new Random();

    /// <summary>Decisão #113: o veneno do mundo tira HP do jogador pelo mesmo registro.</summary>
    public PlayerHealthRegistry Health => health;

    public MonsterHitResult Resolve(Guid characterId, DefenderStats defender, int monsterLevel) =>
        Resolve(characterId, defender, MonsterStatsCatalog.FromLevel(monsterLevel));

    /// <summary>Decisão #112: o golpe com a ficha do monstro (taxa de ataque e dano mínimo-máximo do original).</summary>
    public MonsterHitResult Resolve(Guid characterId, DefenderStats defender, MonsterStats monster)
    {
        var maxHp = defender.MaxHp;
        // Decisão #109: taxa de ataque do monstro × taxa de defesa do personagem (a Esquiva +10% Excelente aumenta a de defesa);
        // depois, o bloqueio do escudo (#92).
        var (landed, factor) = CombatFormulas.RollMonsterHitByRate(monster.AttackRate, defender.Class, defender.Agility, defender.EvasionBonus, _random);
        if (!landed || (defender.ShieldBlock > 0 && _random.NextDouble() < defender.ShieldBlock))
            return new MonsterHitResult(0, true, health.GetCurrentHp(characterId, maxHp), maxHp, false);

        var damage = Math.Max(1, (int)(CombatFormulas.MonsterDamage(monster, defender.Defense, _random) * factor));
        // Decisão #82: montado no Cavalo Sombrio, parte do dano é absorvida — e o cavalo pode se desgastar.
        var worn = false;
        if (defender.Absorb > 0)
        {
            damage = Math.Max(1, (int)(damage * (1 - defender.Absorb)));
            worn = _random.NextDouble() < PetRules.WearChance;
        }
        if (defender.DamageReduction > 0) damage = Math.Max(1, (int)(damage * (1 - defender.DamageReduction))); // decisão #91: dano recebido −4%
        if (defender.WingAbsorb > 0) damage = Math.Max(1, (int)(damage * (1 - Math.Min(0.9, defender.WingAbsorb)))); // decisão #92: as asas absorvem
        var reflected = defender.Reflect > 0 ? Math.Max(1, (int)(damage * defender.Reflect)) : 0; // decisão #91: reflete 5% (mínimo 1)

        // Decisão #84: a Barreira de Alma do mago segura parte do dano, pagando MP.
        if (defender.SoulBarrier > 0)
        {
            var maxMp = defender.MaxMp;
            var (held, manaSpent) = ClassicSkills.ApplySoulBarrier(damage, defender.SoulBarrier, mana.GetCurrentMana(characterId, maxMp), maxMp);
            if (manaSpent > 0 && mana.TryConsume(characterId, maxMp, manaSpent)) damage = held;
        }
        var (hp, died) = health.ApplyDamage(characterId, maxHp, damage);
        if (died) mana.Refill(characterId);
        return new MonsterHitResult(damage, false, hp, maxHp, died, worn, ArmorWorn: _random.NextDouble() < 1.0 / DurabilityRules.HitsPerArmorPoint, // decisão #89
            Reflected: reflected);
    }
}
