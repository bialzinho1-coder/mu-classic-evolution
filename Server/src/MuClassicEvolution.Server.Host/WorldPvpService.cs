using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>Legítima defesa (decisão #94): quem apanhou pode revidar no agressor sem virar PK por um tempo.</summary>
public sealed class SelfDefenseRegistry(Func<DateTimeOffset>? clock = null)
{
    private readonly ConcurrentDictionary<(Guid Defender, Guid Attacker), DateTimeOffset> _until = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    /// <summary>O agressor bateu: o defensor ganha (ou renova) a legítima defesa contra ele.</summary>
    public void Grant(Guid defender, Guid attacker) => _until[(defender, attacker)] = _clock().AddSeconds(PkRules.SelfDefenseSeconds);

    public bool Has(Guid defender, Guid attacker) => _until.TryGetValue((defender, attacker), out var until) && until > _clock();
}

/// <summary>
/// PvP no mundo aberto (decisão #94): ataque normal e habilidade de alvo único em outro jogador, fora da cidade. O dano
/// usa as mesmas fórmulas do PvP dos eventos (esquiva, defesa e o teto por golpe) no HP de verdade. Quem cai renasce na
/// cidade com a penalidade de morte; quem matou um jogador comum sem legítima defesa sobe um degrau de PK.
/// </summary>
public sealed class WorldPvpService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, PlayerHealthRegistry health,
    ManaRegistry mana, ActiveBuffRegistry buffs, ActiveControlRegistry controls, AttackCooldownRegistry attackCooldown,
    SelfDefenseRegistry selfDefense, GroundItemRegistry groundItems, PartyRegistry parties, ILogger<WorldPvpService> logger,
    PersonalStoreService stores, GuildWarService wars, ChaosCastleService chaosCastle, CastleSiegeService siege, ShieldRegistry shield)
{
    private readonly Random _random = new();

    /// <summary>Por que esse ataque não pode acontecer (nulo = pode).</summary>
    public string? Problem(Character attacker, Character target, float reach)
    {
        if (target.Id == attacker.Id) return "Você não pode atacar a si mesmo.";
        if (world.Info(attacker.Id) is not { } a || world.Info(target.Id) is not { } t) return $"{target.Name} não está conectado.";
        if (t.Dead || a.Dead) return $"{target.Name} já caiu.";
        if (a.MapId != t.MapId) return $"{target.Name} não está neste mapa.";
        if (PkRules.IsSafe(a.MapId, a.X, a.Y) || PkRules.IsSafe(t.MapId, t.X, t.Y)) return "Não dá pra lutar dentro da cidade.";
        // Decisão #102: no Chaos Castle é todos contra todos (sem party), mas só depois de começar.
        var castle = ChaosCastleRules.IsChaosCastle(a.MapId);
        if (castle && !(chaosCastle.Fighting(attacker.Id) && chaosCastle.Fighting(target.Id))) return "Espere o Chaos Castle começar.";
        if (!castle && parties.MembersOf(attacker.Id).Contains(target.Id)) return $"{target.Name} é da sua party.";
        if (!castle && (BloodCastleRules.IsBloodCastle(a.MapId) || DevilSquareRules.IsDevilSquare(a.MapId))) return "Não há PvP neste evento.";
        if (siege.Enemies(attacker.Id, target.Id) == false) return $"{target.Name} é da sua aliança."; // decisão #103
        if ((a.X - t.X) * (a.X - t.X) + (a.Y - t.Y) * (a.Y - t.Y) > reach * reach) return $"Chegue mais perto de {target.Name}.";
        return null;
    }

    /// <summary>Ataque normal (Ctrl+clique) num jogador fora de evento.</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> AttackAsync(
        Guid attackerId, string targetName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var attacker = await db.Characters.FirstOrDefaultAsync(c => c.Id == attackerId, cancellationToken);
        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetName, cancellationToken);
        if (attacker is null || target is null) return (false, "Personagem não encontrado.", 0, false);
        if (controls.IsStunned(attackerId)) return (false, "Você está atordoado/confuso e não pode agir agora.", 0, false);

        var items = await db.Items.Where(i => i.CharacterId == attackerId && i.EquippedSlot != null).ToListAsync(cancellationToken);
        var weapon = items.Find(i => i.EquippedSlot == EquipmentSlot.WeaponRight);
        var isBow = weapon is not null && ArcheryRules.IsBow(weapon.TemplateId);
        if (Problem(attacker, target, isBow ? ArcheryRules.BowReach : PlayerReach.Melee) is { } problem) return (false, problem, 0, false);

        var gear = await PlayerGear.LoadAsync(db, attacker, cancellationToken);
        var cooldown = Math.Max(300, CombatFormulas.AttackCooldownMs(attacker.Class, attacker.TotalAgility) - gear.SpeedMs);
        if (controls.GetMagnitude(attackerId, ControlType.Slow) is { } slow) cooldown = CombatFormulas.ApplyPercentBonus(cooldown, slow); // #106: Gelo
        if (!attackCooldown.TryConsumeAttack(attackerId, cooldown)) return (false, "Aguarde o cooldown de ataque.", 0, false);

        var weaponDamage = weapon is not null && ItemCatalog.Templates.TryGetValue(weapon.TemplateId, out var wt)
            ? DurabilityRules.WeaponDamage(wt, weapon, _random) : CombatFormulas.PlaceholderWeaponDamage;
        var attack = CombatFormulas.PhysicalAttack(attacker.Class, attacker.TotalStrength, attacker.TotalAgility, attacker.TotalEnergy, weaponDamage, isBow);
        attack = CombatFormulas.ApplyPercentBonus(attack, buffs.GetMagnitude(attackerId, BuffEffectType.DamagePercent));
        attack += (int)buffs.GetMagnitude(attackerId, BuffEffectType.DamageFlat);
        attack = ItemOptions.ApplyDamage(attack, gear, attacker.Level);
        DurabilityRules.WearWeapon(items, _random); // decisão #106: a arma também gasta no PvP (salva no HitAsync)
        return await HitAsync(db, attacker, target, attack, gear, "", cancellationToken);
    }

    /// <summary>Aplica um golpe (ataque normal ou habilidade, já com o ataque calculado) em outro jogador.</summary>
    public async Task<(bool Success, string Message, int DamageDealt, bool TargetEliminated)> HitAsync(
        MuDbContext db, Character attacker, Character target, int attack, GearBonuses gear, string skillName, CancellationToken cancellationToken)
    {
        var targetItems = await db.Items.Where(i => i.CharacterId == target.Id && i.EquippedSlot != null).ToListAsync(cancellationToken);
        var targetGear = target.Gear = PlayerGear.Of(targetItems);
        var armor = InventoryRules.EquippedArmorDefense(targetItems);
        var defense = CombatFormulas.CharacterPhysicalDefense(target.Class, target.TotalAgility, armor + ItemOptions.ExtraDefense(armor, targetGear));
        defense = CombatFormulas.ApplyPercentBonus(defense, buffs.GetMagnitude(target.Id, BuffEffectType.PhysicalDefensePercent));
        defense += (int)buffs.GetMagnitude(target.Id, BuffEffectType.DefenseFlat);

        selfDefense.Grant(target.Id, attacker.Id); // quem apanhou pode revidar sem virar PK
        world.SetSummonPlayerTarget(attacker.Id, target.Id); // decisão #106: a invocação ataca quem a dona ataca
        var inSiege = siege.Enemies(attacker.Id, target.Id) == true; // decisão #103: no cerco, lados inimigos lutam sem PK
        var label = skillName == "" ? "" : $"{skillName}: ";
        // Decisão #109: taxa de ataque PvP × taxa de defesa PvP (Esquiva Excelente #91 na defesa, "taxa de ataque +N" do Ancient #107 no ataque);
        // depois, o bloqueio do escudo (#92).
        if (CombatFormulas.RollsMiss(attacker.Class, attacker.Level, attacker.TotalAgility, target.Class, target.Level, target.TotalAgility,
                buffs.GetMagnitude(target.Id, BuffEffectType.EvasionPercent) + targetGear.EvasionBonus,
                buffs.GetMagnitude(attacker.Id, BuffEffectType.AccuracyPercent), _random, gear.AttackRate))
            return (true, $"{label}{target.Name} esquivou.", 0, false);
        if (targetGear.ShieldBlock > 0 && _random.NextDouble() < targetGear.ShieldBlock)
            return (true, $"{label}{target.Name} bloqueou com o escudo.", 0, false);

        var (damage, critical, excellent) = CombatFormulas.ComputeDamage(attack, ItemOptions.TargetDefense(defense, gear, _random),
            attacker.TotalAgility, _random, gear.CriticalBonus, gear.ExcellentChance);
        damage = ItemOptions.AfterHit(damage, critical, excellent, gear, _random);
        if (targetGear.WingAbsorb > 0) damage = Math.Max(1, (int)(damage * (1 - Math.Min(0.9, targetGear.WingAbsorb)))); // asas do alvo
        // Decisão #106: cavalo do Dark Lord (#82), "dano recebido −4%" (#91) e a Barreira de Alma do mago (#84), como contra monstro.
        if (targetItems.Any(i => i.EquippedSlot == EquipmentSlot.Pet && i.TemplateId == PetRules.Horse && i.PetLife > 0))
            damage = Math.Max(1, (int)(damage * (1 - PetRules.HorseAbsorb)));
        if (targetGear.DamageReduction > 0) damage = Math.Max(1, (int)(damage * (1 - targetGear.DamageReduction)));
        if (buffs.GetMagnitude(target.Id, BuffEffectType.DamageTakenReduction) is var guard and > 0) damage = Math.Max(1, (int)(damage * (1 - guard))); // #107: Defesa
        if (buffs.GetMagnitude(target.Id, BuffEffectType.SoulBarrier) is var barrier and > 0)
        {
            var targetMaxMp = PlayerGear.MaxMp(target, targetGear);
            var (held, manaSpent) = ClassicSkills.ApplySoulBarrier(damage, barrier, mana.GetCurrentMana(target.Id, targetMaxMp), targetMaxMp);
            if (manaSpent > 0 && mana.TryConsume(target.Id, targetMaxMp, manaSpent)) damage = held;
        }
        var reflected = targetGear.Reflect > 0 ? Math.Max(1, (int)(damage * targetGear.Reflect)) : 0; // "reflete 5%" (#91)
        if (_random.NextDouble() < 1.0 / DurabilityRules.HitsPerArmorPoint) DurabilityRules.WearRandomArmor(targetItems, _random); // #106: armadura gasta
        var maxHp = PlayerGear.MaxHp(target, targetGear, buffs);
        // Decisão #105: o SD segura 90% do golpe; o teto por golpe vale pra parte que chega no HP.
        var maxSd = PlayerGear.MaxSd(target, targetGear, armor);
        var (toSd, toHp, sd) = shield.Absorb(target.Id, maxSd, damage);
        toHp = CombatFormulas.ApplyPvpDamageCap(toHp, maxHp);
        damage = toSd + toHp;
        var (hp, died) = toHp > 0 ? health.ApplyDamage(target.Id, maxHp, toHp) : (health.GetCurrentHp(target.Id, maxHp), false);
        var hit = toSd > 0 ? $"−{toSd} SD ({sd}/{maxSd}), −{toHp} HP ({hp}/{maxHp})" : $"−{toHp} HP ({hp}/{maxHp})";
        world.EnqueueChat([target.Id], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "",
            $"{attacker.Name} te atacou{(skillName == "" ? "" : $" com {skillName}")}: {hit}."));
        var reflectNote = "";
        if (reflected > 0) // decisão #106: o reflexo volta pra quem bateu (aqui não derruba — fica com pelo menos 1 de HP, próprio)
        {
            var attackerMaxHp = PlayerGear.MaxHp(attacker, gear, buffs);
            var back = Math.Min(reflected, health.GetCurrentHp(attacker.Id, attackerMaxHp) - 1);
            if (back > 0) { health.ApplyDamage(attacker.Id, attackerMaxHp, back); reflectNote = $" {target.Name} refletiu {back} de dano."; }
        }
        if (!died)
        {
            await db.SaveChangesAsync(cancellationToken); // desgaste da arma/armadura
            return (true, $"{label}acertou {target.Name}: {hit}.{reflectNote}", damage, false);
        }

        // Morreu: renasce na cidade com a penalidade; quem matou pode subir de PK.
        mana.Refill(target.Id);
        shield.Refill(target.Id); // renasce com o SD cheio
        var (deathMap, dx, dy) = world.Info(target.Id) is { } t ? (t.MapId, t.X, t.Y) : (target.MapId, target.PositionX, target.PositionY);
        var (rMap, rx, ry) = world.KillPlayer(target.Id);
        stores.Close(target.Id); // decisão #96
        (target.MapId, target.PositionX, target.PositionY) = (rMap, rx, ry);
        // Decisão #98: guerra de guildas — sem PK e sem penalidade de morte; o abate vai pro placar. #102: o Chaos Castle também.
        var inCastle = ChaosCastleRules.IsChaosCastle(deathMap);
        if (inCastle) chaosCastle.OnPlayerKilled(attacker.Id, target.Id);
        var atWar = inCastle || inSiege || wars.AtWar(attacker.GuildId, target.GuildId);
        var penalty = atWar ? "" : DeathPenalty.Apply(target, targetItems, deathMap, (int)dx, (int)dy, groundItems, db, _random);
        if (!inCastle && !inSiege && atWar && wars.RecordKill(attacker.GuildId!.Value, target.GuildId!.Value) is { } war)
            await wars.AnnounceAsync([war.A, war.B], $"Guerra: {attacker.Name} derrubou {target.Name}. Placar {war.AName} {war.KillsA} × {war.KillsB} {war.BName}.", cancellationToken);

        var hostile = !atWar && await wars.HostileAsync(db, attacker.GuildId, target.GuildId, cancellationToken); // decisão #111: hostilidade = sem PK
        var counts = !atWar && !hostile && PkRules.KillCounts(target.PkLevel, selfDefense.Has(attacker.Id, target.Id));
        var pkNote = "";
        if (counts)
        {
            (attacker.PkLevel, attacker.PkSecondsLeft, attacker.PkKills) = PkRules.AfterKill(attacker.PkLevel, attacker.PkSecondsLeft, attacker.PkKills);
            world.UpdatePk(attacker.Id, attacker.PkLevel);
            pkNote = $" Você agora é {PkRules.Label(attacker.PkLevel)}.";
        }
        await db.SaveChangesAsync(cancellationToken);
        world.EnqueueChat([target.Id], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", $"Você foi derrotado por {attacker.Name}.{penalty}"));
        logger.LogInformation("{Attacker} derrotou {Target} em PvP (conta PK: {Counts}).", attacker.Name, target.Name, counts);
        return (true, $"{label}{target.Name} foi derrotado! ({damage} de dano){pkNote}", damage, true);
    }
}

/// <summary>Penalidade de morte (decisão #94): XP e Zen e, pro PK, a chance de deixar cair um item equipado.</summary>
public static class DeathPenalty
{
    /// <summary>Aplica no personagem (o chamador grava) e devolve o texto pro aviso.</summary>
    public static string Apply(Character c, List<Item> equipped, int deathMap, int x, int y, GroundItemRegistry ground, MuDbContext db, Random random)
    {
        var xp = PkRules.ExperienceLoss(c.Level, c.Experience, c.PkLevel);
        var zen = PkRules.ZenLoss(c.Level, c.Zen, c.PkLevel);
        c.Experience -= xp;
        c.Zen -= zen;
        var text = xp + zen > 0 ? $" Perdeu {xp:N0} de XP e {zen:N0} Zen." : "";

        if (random.NextDouble() < PkRules.ItemDropChance(c.PkLevel))
        {
            var candidates = equipped.Where(i => i.EquippedSlot is not null and not EquipmentSlot.Pet && !PetRules.IsPet(i.TemplateId) && i.TemplateId != ArcheryRules.Arrows).ToList();
            if (candidates.Count > 0)
            {
                var lost = candidates[random.Next(0, candidates.Count)];
                ground.Drop(deathMap, x, y, lost.TemplateId, lost.UpgradeLevel, lost.IsExcellent, options: lost.Options, durability: lost.Durability);
                db.Items.Remove(lost);
                equipped.Remove(lost);
                text += $" Como PK, deixou cair {AncientRules.Name(ItemCatalog.Templates.TryGetValue(lost.TemplateId, out var t) ? t.Name : "um item", lost.Options)}.";
            }
        }
        return text;
    }
}

/// <summary>O tempo de PK passa só jogando (decisão #94): a cada minuto, desconta de quem está conectado e é PK.</summary>
public sealed class PkTicker(MonsterWorld world, IDbContextFactory<MuDbContext> dbContextFactory, ILogger<PkTicker> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var online = world.OnlineIds();
                if (online.Count == 0) continue;
                await using var db = await dbContextFactory.CreateDbContextAsync(stoppingToken);
                var pks = await db.Characters.Where(c => online.Contains(c.Id) && c.PkLevel > PkRules.Normal).ToListAsync(stoppingToken);
                foreach (var c in pks)
                {
                    var before = c.PkLevel;
                    (c.PkLevel, c.PkSecondsLeft, c.PkKills) = PkRules.Elapse(c.PkLevel, c.PkSecondsLeft, c.PkKills, (int)Interval.TotalSeconds);
                    if (c.PkLevel == before) continue;
                    world.UpdatePk(c.Id, c.PkLevel);
                    world.EnqueueChat([c.Id], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "",
                        c.PkLevel == PkRules.Normal ? "Você não é mais PK." : $"Seu PK baixou: agora {PkRules.Label(c.PkLevel)}."));
                }
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Falha no relógio de PK.");
            }
        }
    }
}
