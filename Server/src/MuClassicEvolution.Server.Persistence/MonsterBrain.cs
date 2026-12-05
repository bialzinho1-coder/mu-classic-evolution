using System;
using System.Collections.Generic;

namespace MuClassicEvolution.Server.Persistence;

/// <summary>Estado vivo de um monstro no mapa (decisão #65). Posição em unidades lógicas (0-999, 1 = 0,12 m).</summary>
public sealed class MonsterState
{
    public required int SpawnId { get; init; }
    public required string Name { get; init; }
    public required int Level { get; init; }
    public required float HomeX { get; set; } // #102: o Chaos Castle muda a casa quando a área encolhe
    public required float HomeY { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public int MaxHp { get; init; }
    public int Hp { get; set; }
    public bool Alive { get; set; } = true;
    public double RespawnIn { get; set; }
    public Guid? Target { get; set; }
    public bool Returning { get; set; }
    public bool Moving { get; set; }
    public float WanderX { get; set; }
    public float WanderY { get; set; }
    public double WanderIn { get; set; }
    public double AttackIn { get; set; }

    /// <summary>Decisão #109: segundos sem conseguir andar (parede no caminho) — desiste e volta pra casa.</summary>
    public double StuckFor { get; set; }

    /// <summary>Decisão #109: de quem desistiu (não dá pra chegar) e por quantos segundos ignora.</summary>
    public Guid? GaveUpOn { get; set; }
    public double GaveUpFor { get; set; }

    /// <summary>Decisão #84: gelo do mago (lento) ou Flecha de Gelo da elfa (parado) — segundos que faltam.</summary>
    public double SlowFor { get; set; }
    public double FrozenFor { get; set; }

    /// <summary>Decisão #113: envenenado — segundos que faltam, próximo tique e quem envenenou (fica com a XP se ele morrer).</summary>
    public double PoisonFor { get; set; }
    public double PoisonTickIn { get; set; }
    public Guid PoisonedBy { get; set; }

    /// <summary>Decisão #100: não anda nem ataca (portão, estátua); não renasce; adormecido (fora do evento, nem aparece).</summary>
    public bool Passive { get; init; }
    public bool NoRespawn { get; init; }
    /// <summary>Decisão #108: guarda da cidade.</summary>
    public bool Guard { get; init; }
    public bool Dormant { get; set; }

    /// <summary>Decisão #112: a ficha do original (HP, dano, defesa, taxas, alcances, ritmo, renascer). Vazia = fórmulas por nível.</summary>
    public MonsterStats Stats { get; init; }

    /// <summary>A ficha que vale (a do original ou, sem ela, a das fórmulas por nível).</summary>
    public MonsterStats Sheet => Stats.Level > 0 ? Stats : MonsterStatsCatalog.FromLevel(Level);

    /// <summary>Decisão #100: parou de renascer (a fase acabou) — ao morrer, adormece.</summary>
    public bool StopRespawning { get; set; }

    public static MonsterState FromTemplate(MonsterTemplate t)
    {
        var stats = MonsterStatsCatalog.For(t.Name, t.Level); // decisão #112
        return FromTemplate(t, stats, t.Hp > 0 ? t.Hp : stats.Hp);
    }

    private static MonsterState FromTemplate(MonsterTemplate t, MonsterStats stats, int hp) => new()
    {
        SpawnId = t.SpawnId, Name = t.Name, Level = t.Level, HomeX = t.HomeX, HomeY = t.HomeY,
        X = t.HomeX, Y = t.HomeY, WanderX = t.HomeX, WanderY = t.HomeY, Stats = stats,
        MaxHp = hp, Hp = hp,
        Passive = t.Passive, NoRespawn = t.NoRespawn, Dormant = t.StartsDormant, Alive = !t.StartsDormant, Guard = t.Guard,
    };

    /// <summary>Decisão #100: acorda (vivo, HP cheio, em casa) ou adormece.</summary>
    public void SetDormant(bool dormant)
    {
        Dormant = dormant;
        (Alive, Hp, X, Y, Target, Returning, Moving) = (!dormant, MaxHp, HomeX, HomeY, null, false, false);
        (WanderX, WanderY, RespawnIn, SlowFor, FrozenFor, StopRespawning) = (HomeX, HomeY, 0, 0, 0, false);
    }
}

/// <summary>Personagem que o monstro pode enxergar/atacar.</summary>
public readonly record struct BrainTarget(Guid Id, float X, float Y, bool CanBeAttacked = true, bool Outlaw = false); // #108: PK fora da zona segura

/// <summary>O monstro decidiu bater nesse personagem neste passo (quem chama resolve o dano).</summary>
public readonly record struct MonsterAttackIntent(int SpawnId, int Level, Guid TargetId, MonsterStats Stats = default) // #112: a ficha de quem bateu
{
    public MonsterStats Sheet => Stats.Level > 0 ? Stats : MonsterStatsCatalog.FromLevel(Level);
}

/// <summary>
/// Comportamento dos monstros (decisão #65, Era 4a) — lógica pura, um passo de cada vez, usada
/// pelo servidor (mundo real) e pelo cliente no modo offline (o arquivo é compartilhado). Regras:
/// passeia em volta de casa; enxerga quem chega a <see cref="AggroRadius"/>; persegue até ficar a
/// <see cref="AttackRange"/> e ataca a cada <see cref="AttackCooldownSeconds"/>;
/// se o alvo o puxar pra longe de casa (<see cref="LeashRadius"/>) ele desiste, volta e recupera
/// o HP; morto, renasce em casa depois de <see cref="RespawnSeconds"/>. Decisão #109: com o mapa de
/// obstáculos (<c>blocked</c>), não atravessa paredes — escorrega ao longo delas e, preso por
/// <see cref="StuckGiveUpSeconds"/>, desiste do alvo e volta pra casa (preso voltando, reaparece em casa).
/// </summary>
public static class MonsterBrain
{
    public const float AggroRadius = 50f;      // 6 m
    public const float LeashRadius = 110f;     // 13,2 m da casa
    public const float AttackRange = 14f;      // 1,7 m
    public const float ChaseSpeed = 25f;       // 3 m/s (o herói anda a 4,5 m/s — dá pra fugir)
    public const float StandOff = 8f;          // 0,96 m: mais perto que isso do alvo, recua (decisão #132)
    public const float WanderSpeed = 9f;
    public const float WanderRadius = 25f;
    public const double RespawnSeconds = 5;

    // Iguais a CombatFormulas.MonsterAttackCooldownMs / MonsterHp (este arquivo também compila no
    // cliente, que não tem CombatFormulas) — um teste garante que não se separam.
    public const double AttackCooldownSeconds = 1.6;
    public static int MonsterHp(int level) => 50 + level * 15;

    public const double StuckGiveUpSeconds = 3, GiveUpIgnoreSeconds = 10;

    public static void Step(MonsterState m, double dt, IReadOnlyList<BrainTarget> players, Random random, List<MonsterAttackIntent> attacks,
        Func<float, float, bool>? blocked = null)
    {
        m.Moving = false;
        if (m.Dormant) return; // decisão #100: fora do evento
        if (!m.Alive)
        {
            if (m.NoRespawn || m.StopRespawning) { m.Dormant = true; return; } // portão/estátua quebrados; fase que acabou
            m.RespawnIn -= dt;
            if (m.RespawnIn <= 0) Respawn(m);
            return;
        }

        m.AttackIn -= dt;
        if (m.Passive) return; // decisão #100: portão e estátua não andam nem atacam

        // Decisão #84: congelado não anda nem ataca; lento anda pela metade.
        if (m.FrozenFor > 0)
        {
            m.FrozenFor -= dt;
            return;
        }
        var speed = 1f;
        if (m.SlowFor > 0)
        {
            m.SlowFor -= dt;
            speed = ClassicSkillsSlowFactor;
        }

        // Alvo atual ainda vale? (sumiu, morreu ou puxou o monstro longe demais de casa)
        BrainTarget? target = null;
        if (m.Target is { } id)
        {
            foreach (var p in players)
                if (p.Id == id && p.CanBeAttacked && (!m.Guard || p.Outlaw)) target = p;
            if (target is null) m.Target = null;
            else if (Distance(m.HomeX, m.HomeY, target.Value.X, target.Value.Y) > LeashRadius || Distance(m.HomeX, m.HomeY, m.X, m.Y) > LeashRadius)
            {
                m.Target = null;
                target = null;
                m.Returning = true;
            }
        }

        if (m.GaveUpFor > 0 && (m.GaveUpFor -= dt) <= 0) m.GaveUpOn = null;

        // Procura alguém por perto (não enquanto volta pra casa).
        if (target is null && !m.Returning)
        {
            var best = float.MaxValue;
            foreach (var p in players)
            {
                if (!p.CanBeAttacked || (m.Guard && !p.Outlaw) || p.Id == m.GaveUpOn) continue; // #108: o guarda só vai atrás de PK; #109: desistiu
                var d = Distance(m.X, m.Y, p.X, p.Y);
                if (d <= m.Sheet.ViewRange && d < best && Distance(m.HomeX, m.HomeY, p.X, p.Y) <= LeashRadius) // #112: a visão de cada monstro
                {
                    best = d;
                    target = p;
                }
            }
            if (target is { } found) m.Target = found.Id;
        }

        if (target is { } t)
        {
            var d = Distance(m.X, m.Y, t.X, t.Y);
            var reach = m.Sheet.AttackRange; // decisão #112: corpo a corpo ou à distância, como no original
            if (d > reach)
            {
                if (!MoveToward(m, t.X, t.Y, (float)(ChaseSpeed * speed * dt), stopAt: reach * 0.8f, blocked) && Stuck(m, dt))
                {
                    (m.GaveUpOn, m.GaveUpFor) = (t.Id, GiveUpIgnoreSeconds); // decisão #109: a parede não deixa chegar — desiste
                    m.Target = null;
                    m.Returning = true;
                }
            }
            else
            {
                // Decisão #132: colado demais no alvo (renasceu em cima dele, ou ele veio pra cima) — dá um passo pra trás.
                // No cliente o monstro deixou de ser um obstáculo que empurrava o herói; sem isso ficaria um dentro do outro.
                if (d < StandOff) StepBack(m, t.X, t.Y, d, (float)(ChaseSpeed * 0.5f * speed * dt), blocked);
                if (m.AttackIn <= 0)
                {
                    attacks.Add(new MonsterAttackIntent(m.SpawnId, m.Level, t.Id, m.Sheet));
                    m.AttackIn = m.Sheet.AttackDelayMs / 1000.0; // decisão #112: o ritmo de cada monstro
                }
            }
            return;
        }

        if (m.Returning)
        {
            if (!MoveToward(m, m.HomeX, m.HomeY, (float)(ChaseSpeed * speed * dt), stopAt: 0, blocked) && Stuck(m, dt))
                (m.X, m.Y) = (m.HomeX, m.HomeY); // decisão #109: preso no caminho de casa — reaparece lá
            if (Distance(m.X, m.Y, m.HomeX, m.HomeY) < 1f)
            {
                m.Returning = false;
                m.Hp = m.MaxHp;
            }
            return;
        }

        m.WanderIn -= dt;
        if (m.WanderIn <= 0)
        {
            var angle = random.NextDouble() * Math.PI * 2;
            var radius = random.NextDouble() * WanderRadius;
            m.WanderX = m.HomeX + (float)(Math.Cos(angle) * radius);
            m.WanderY = m.HomeY + (float)(Math.Sin(angle) * radius);
            if (blocked?.Invoke(m.WanderX, m.WanderY) == true) (m.WanderX, m.WanderY) = (m.HomeX, m.HomeY); // #109: não passeia pra dentro da parede
            m.WanderIn = 2 + random.NextDouble() * 3;
        }
        if (!MoveToward(m, m.WanderX, m.WanderY, (float)(WanderSpeed * speed * dt), stopAt: 0, blocked)) m.WanderIn = 0; // #109: bateu na parede — sorteia outro passeio
    }

    /// <summary>Decisão #109: conta o tempo preso; devolve true quando passou do limite (e zera).</summary>
    private static bool Stuck(MonsterState m, double dt)
    {
        m.StuckFor += dt;
        if (m.StuckFor < StuckGiveUpSeconds) return false;
        m.StuckFor = 0;
        return true;
    }

    /// <summary>Igual a ClassicSkills.IceSlowFactor (este arquivo também compila sozinho em testes do cérebro).</summary>
    private const float ClassicSkillsSlowFactor = 0.5f;

    /// <summary>Decisão #84: Gelo deixa lento; Flecha de Gelo congela (o maior tempo vale).</summary>
    public static void Chill(MonsterState m, double seconds, bool freeze)
    {
        if (!m.Alive) return;
        if (freeze) m.FrozenFor = Math.Max(m.FrozenFor, seconds);
        else m.SlowFor = Math.Max(m.SlowFor, seconds);
    }

    /// <summary>Distância mínima entre dois monstros vivos (decisão #67) — 12 unidades = 1,4 m.</summary>
    public const float PersonalSpace = 12f;

    /// <summary>
    /// Afasta monstros vivos que ficaram colados (decisão #67): sem isso, quem persegue o mesmo
    /// alvo termina exatamente no mesmo lugar, um dentro do outro. Chamado depois do Step de todos.
    /// </summary>
    public static void Separate(IReadOnlyList<MonsterState> monsters, double dt, Func<float, float, bool>? blocked = null)
    {
        var strength = (float)Math.Min(1, dt * 6);
        for (var i = 0; i < monsters.Count; i++)
        for (var j = i + 1; j < monsters.Count; j++)
        {
            var a = monsters[i];
            var b = monsters[j];
            if (!a.Alive || !b.Alive) continue;
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var d = MathF.Sqrt(dx * dx + dy * dy);
            if (d >= PersonalSpace) continue;
            if (d < 0.01f)
            {
                // Exatamente no mesmo ponto: separa numa direção fixa por spawn (determinístico).
                var angle = (a.SpawnId * 2.399f) % MathF.Tau;
                (dx, dy, d) = (MathF.Cos(angle), MathF.Sin(angle), 1f);
            }
            var push = (PersonalSpace - Math.Max(d, 0.01f)) / 2 * strength;
            var (ax, ay, bx, by) = (a.X - dx / d * push, a.Y - dy / d * push, b.X + dx / d * push, b.Y + dy / d * push);
            if (blocked?.Invoke(ax, ay) != true) (a.X, a.Y) = (ax, ay); // #109: o empurrão não joga pra dentro da parede
            if (blocked?.Invoke(bx, by) != true) (b.X, b.Y) = (bx, by);
        }
    }

    /// <summary>Levou um golpe de um personagem: passa a persegui-lo (mesmo se estava voltando pra casa).</summary>
    public static void OnHit(MonsterState m, Guid attacker)
    {
        m.Target = attacker;
        m.Returning = false;
    }

    /// <summary>Aplica dano; devolve se morreu.</summary>
    public static bool ApplyDamage(MonsterState m, int damage, Guid attacker)
    {
        if (!m.Alive) return false;
        m.Hp = Math.Max(0, m.Hp - Math.Max(0, damage));
        if (m.Hp > 0)
        {
            OnHit(m, attacker);
            return false;
        }

        m.Alive = false;
        m.RespawnIn = m.Sheet.RespawnSeconds; // decisão #112: 10 s no original (a Ice Queen, 50 s)
        m.PoisonFor = 0; // decisão #113
        (m.SlowFor, m.FrozenFor) = (0, 0);
        m.Target = null;
        m.Returning = false;
        return true;
    }

    public static float Distance(float ax, float ay, float bx, float by)
    {
        var dx = ax - bx;
        var dy = ay - by;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static void Respawn(MonsterState m)
    {
        (m.Alive, m.Hp, m.X, m.Y, m.Target, m.Returning) = (true, m.MaxHp, m.HomeX, m.HomeY, null, false);
        (m.WanderX, m.WanderY, m.WanderIn, m.AttackIn, m.StuckFor) = (m.HomeX, m.HomeY, 1, 0, 0);
    }

    /// <summary>Decisão #132: afasta do alvo até <see cref="StandOff"/> (sem entrar em parede).</summary>
    private static void StepBack(MonsterState m, float x, float y, float d, float step, Func<float, float, bool>? blocked)
    {
        var (dx, dy) = (m.X - x, m.Y - y);
        if (d < 0.01f)
        {
            // Exatamente no mesmo ponto: sai numa direção fixa por spawn (determinístico), como no Separate.
            var angle = (m.SpawnId * 2.399f) % MathF.Tau;
            (dx, dy, d) = (MathF.Cos(angle), MathF.Sin(angle), 1f);
        }
        var move = Math.Min(step, StandOff - Math.Min(d, StandOff));
        if (move <= 0.001f) return;
        var (nx, ny) = (m.X + dx / d * move, m.Y + dy / d * move);
        if (blocked?.Invoke(nx, ny) == true) return;
        (m.X, m.Y, m.Moving) = (nx, ny, true);
    }

    /// <summary>Anda em direção ao ponto. Decisão #109: na parede, escorrega pelo eixo livre; devolve false se não saiu do lugar.</summary>
    private static bool MoveToward(MonsterState m, float x, float y, float step, float stopAt, Func<float, float, bool>? blocked = null)
    {
        var d = Distance(m.X, m.Y, x, y);
        if (d <= stopAt + 0.01f) return true;
        var move = Math.Min(step, d - stopAt);
        var (mx, my) = ((x - m.X) / d * move, (y - m.Y) / d * move);
        if (blocked is not null && blocked(m.X + mx, m.Y + my))
        {
            if (Math.Abs(mx) > 0.001f && !blocked(m.X + Math.Sign(mx) * move, m.Y)) (mx, my) = (Math.Sign(mx) * move, 0);
            else if (Math.Abs(my) > 0.001f && !blocked(m.X, m.Y + Math.Sign(my) * move)) (mx, my) = (0, Math.Sign(my) * move);
            else return false;
        }
        m.X += mx;
        m.Y += my;
        m.Moving = move > 0.001f;
        if (m.Moving) m.StuckFor = 0;
        return true;
    }
}
