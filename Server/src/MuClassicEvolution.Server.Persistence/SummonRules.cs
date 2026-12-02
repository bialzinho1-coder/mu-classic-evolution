using System;
using System.Collections.Generic;
using System.Linq;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Uma invocação da elfa: orbe que ensina, Energia e MP pedidos e o nível do monstro invocado.</summary>
public readonly record struct SummonKind(int Index, int SkillId, int OrbItem, string Name, int Energy, int Mana, int Level);

/// <summary>A invocação viva: segue a dona, ataca os monstros perto dela e pode morrer (decisão #86).</summary>
public sealed class SummonState
{
    public required Guid Id { get; init; }
    public required Guid Owner { get; init; }
    public required SummonKind Kind { get; init; }
    public float X { get; set; }
    public float Y { get; set; }
    public int MaxHp { get; init; }
    public int Hp { get; set; }
    public double AttackIn { get; set; }
    public int? Target { get; set; }
    public bool Moving { get; set; }
    /// <summary>Decisão #106: o jogador que a dona atacou (a invocação vai atrás dele).</summary>
    public Guid? PlayerTarget { get; set; }
}

/// <summary>
/// Invocações da elfa (decisão #86, Era 8d), como no original: seis orbes (Goblin, Golem de Pedra, Assassino,
/// Yeti de Elite, Cavaleiro Negro e Bali), uma invocação por vez, que segue a elfa e luta com os monstros perto dela;
/// os monstros revidam nela e ela pode morrer. Energia e MP de cada uma são os do original (referência de leitura:
/// a versão 0.95d do OpenMU, licença MIT). Na barra há um atalho só, "Invocar", que chama a mais forte que a elfa
/// aprendeu e tem Energia pra usar (escolha do usuário). Arquivo compartilhado com o cliente (o offline roda o mesmo).
/// </summary>
public static class SummonRules
{
    /// <summary>O atalho "Invocar" na barra da elfa.</summary>
    public const int SummonSkill = 1107;

    /// <summary>As seis do original. Os níveis dos monstros: Goblin, Golem, Assassino, Yeti de Elite e Bali como no original; Cavaleiro Negro, próprio.</summary>
    public static readonly SummonKind[] Kinds =
    [
        new(0, 1111, 67, "Goblin", Energy: 90, Mana: 40, Level: 3),
        new(1, 1112, 68, "Golem de Pedra", Energy: 170, Mana: 70, Level: 18),
        new(2, 1113, 69, "Assassino", Energy: 190, Mana: 110, Level: 26),
        new(3, 1114, 79, "Yeti de Elite", Energy: 230, Mana: 160, Level: 36),
        new(4, 1115, 80, "Cavaleiro Negro", Energy: 250, Mana: 200, Level: 48),
        new(5, 1116, 85, "Bali", Energy: 260, Mana: 250, Level: 52),
    ];

    public static SummonKind? KindBySkill(int skillId) => Kinds.Cast<SummonKind?>().FirstOrDefault(k => k!.Value.SkillId == skillId);

    public static SummonKind? KindByOrb(int templateId) => Kinds.Cast<SummonKind?>().FirstOrDefault(k => k!.Value.OrbItem == templateId);

    /// <summary>A mais forte que ela aprendeu e tem Energia pra chamar (nulo = nenhuma).</summary>
    public static SummonKind? Best(IEnumerable<int> learned, int energy)
    {
        var known = learned.ToHashSet();
        return Kinds.Reverse().Cast<SummonKind?>().FirstOrDefault(k => known.Contains(k!.Value.SkillId) && energy >= k.Value.Energy);
    }

    /// <summary>Por que não dá pra aprender o orbe (nulo = pode).</summary>
    public static string? LearnProblem(CharacterClass characterClass, int energy, IEnumerable<int> learned, SummonKind kind)
    {
        if (characterClass != CharacterClass.FairyElf) return $"Só a Fairy Elf invoca {kind.Name}.";
        if (learned.Contains(kind.SkillId)) return $"Você já sabe invocar {kind.Name}.";
        if (energy < kind.Energy) return $"Invocar {kind.Name} exige {kind.Energy} de Energia.";
        return null;
    }

    // --- força (valores próprios na escala dos monstros do jogo) -------------------------------

    /// <summary>HP: o dobro de um monstro do mesmo nível (próprio — os monstros do jogo têm menos HP que os do original).</summary>
    public static int MaxHp(int level) => 2 * (50 + level * 15);

    /// <summary>Ataque: o mesmo de um monstro do mesmo nível, menos a defesa do alvo.</summary>
    public static int Damage(int summonLevel, int targetLevel) => Math.Max(1, 30 + summonLevel * 6 - targetLevel * 2);

    /// <summary>Defesa contra os monstros: a de um monstro do mesmo nível.</summary>
    public static int Defense(int level) => level * 2;

    public static SummonState Create(Guid owner, SummonKind kind, float x, float y) => new()
    {
        Id = Guid.NewGuid(), Owner = owner, Kind = kind, X = x, Y = y, MaxHp = MaxHp(kind.Level), Hp = MaxHp(kind.Level),
    };

    // --- comportamento -------------------------------------------------------------------------

    public const float FollowDistance = 20f;   // fica a ~2,4 m da elfa
    public const float GuardRadius = 60f;      // defende a elfa até ~7 m dela
    public const float LeashDistance = 150f;   // longe disso, aparece do lado dela
    public const float Speed = 40f;            // 4,8 m/s — acompanha a elfa andando
    public const float AttackRange = 14f;
    public const double AttackCooldownSeconds = 1.6;

    /// <summary>
    /// Um passo: escolhe o alvo (quem está atrás da elfa ou dela, senão o monstro mais perto da elfa), anda até ele e
    /// bate a cada 1,6 s; sem alvo, segue a elfa. Os golpes vão pra <paramref name="hits"/> (quem chama aplica o dano).
    /// </summary>
    public static void Step(SummonState s, float ownerX, float ownerY, IReadOnlyList<MonsterState> monsters, double dt, List<(SummonState Summon, MonsterState Target)> hits)
    {
        s.Moving = false;
        s.AttackIn -= dt;
        if (MonsterBrain.Distance(s.X, s.Y, ownerX, ownerY) > LeashDistance)
        {
            (s.X, s.Y, s.Target) = (ownerX + 10, ownerY + 10, null);
            return;
        }

        MonsterState? target = null;
        if (s.Target is { } current)
            target = monsters.FirstOrDefault(m => m.SpawnId == current && m.Alive && MonsterBrain.Distance(m.X, m.Y, ownerX, ownerY) <= GuardRadius * 1.5f);
        target ??= monsters
            .Where(m => m.Alive && MonsterBrain.Distance(m.X, m.Y, ownerX, ownerY) <= GuardRadius)
            .OrderBy(m => m.Target == s.Owner || m.Target == s.Id ? 0 : 1)
            .ThenBy(m => MonsterBrain.Distance(m.X, m.Y, s.X, s.Y))
            .FirstOrDefault();
        s.Target = target?.SpawnId;

        if (target is not null)
        {
            var d = MonsterBrain.Distance(s.X, s.Y, target.X, target.Y);
            if (d > AttackRange) MoveToward(s, target.X, target.Y, (float)(Speed * dt), AttackRange * 0.8f);
            else if (s.AttackIn <= 0)
            {
                hits.Add((s, target));
                s.AttackIn = AttackCooldownSeconds;
            }
            return;
        }
        if (MonsterBrain.Distance(s.X, s.Y, ownerX, ownerY) > FollowDistance)
            MoveToward(s, ownerX, ownerY, (float)(Speed * dt), FollowDistance * 0.7f);
    }

    /// <summary>Decisão #106: um passo atrás de um jogador; devolve true quando golpeia.</summary>
    public static bool StepAgainstPlayer(SummonState s, float targetX, float targetY, double dt)
    {
        s.Moving = false;
        s.AttackIn -= dt;
        if (MonsterBrain.Distance(s.X, s.Y, targetX, targetY) > AttackRange)
        {
            MoveToward(s, targetX, targetY, (float)(Speed * dt), AttackRange * 0.8f);
            return false;
        }
        if (s.AttackIn > 0) return false;
        s.AttackIn = AttackCooldownSeconds;
        return true;
    }

    private static void MoveToward(SummonState s, float x, float y, float step, float stopAt)
    {
        var d = MonsterBrain.Distance(s.X, s.Y, x, y);
        if (d <= stopAt || d < 0.001f) return;
        var move = Math.Min(step, d - stopAt);
        (s.X, s.Y, s.Moving) = (s.X + (x - s.X) / d * move, s.Y + (y - s.Y) / d * move, true);
    }

    /// <summary>Preço do orbe: cresce com a Energia pedida.</summary>
    public static long Price(SummonKind kind) => Math.Max(3_000, (long)kind.Energy * kind.Energy * 3);
}
