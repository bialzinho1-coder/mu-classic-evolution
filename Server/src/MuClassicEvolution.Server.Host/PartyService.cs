using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Party (decisão #74, Era 6c): convidar pelo nome, aceitar/recusar, sair e expulsar. Os avisos
/// ("Fulano entrou na party") vão como linha de sistema do chat; a lista da party e o convite em
/// aberto chegam na consulta do mundo (<see cref="MonsterService"/>).
/// </summary>
public sealed class PartyService(PartyRegistry parties, MonsterWorld world) : IPartyService
{
    public Task<(bool Success, string Message)> ActAsync(Guid characterId, PartyAction action, string name, Guid otherId, CancellationToken cancellationToken) =>
        Task.FromResult(Act(characterId, action, name, otherId));

    public (bool Success, string Message) Act(Guid characterId, PartyAction action, string name, Guid otherId)
    {
        var me = world.Info(characterId)?.Name ?? "Alguém";
        switch (action)
        {
            case PartyAction.Invite:
            {
                if (world.FindOnline(name.Trim()) is not { } target) return (false, $"{name.Trim()} não está conectado.");
                if (world.Blocks(target.CharacterId, me)) return (false, $"{target.Name} não está aceitando convites seus."); // decisão #111
                // Decisão #111: como no original, só convida quem está à vista (mesmo mapa, perto).
                if (world.Info(characterId) is not { } mine || world.Info(target.CharacterId) is not { } theirs || mine.MapId != theirs.MapId
                    || MonsterBrain.Distance(mine.X, mine.Y, theirs.X, theirs.Y) > MonsterWorld.PlayerViewRange)
                    return (false, $"Chegue perto de {target.Name} pra convidar.");
                if (parties.Invite(characterId, target.CharacterId) is { } error) return (false, error);
                Notify([characterId], $"Convite de party enviado pra {target.Name}.");
                return (true, "OK");
            }
            case PartyAction.Accept:
            {
                var (members, error) = parties.Accept(characterId, otherId);
                if (error is not null) return (false, error);
                Notify(members, $"{me} entrou na party.");
                return (true, "OK");
            }
            case PartyAction.Decline:
                parties.Decline(characterId);
                Notify([otherId], $"{me} recusou o convite de party.");
                return (true, "OK");
            case PartyAction.Leave:
            {
                if (parties.MembersOf(characterId).Count == 0) return (false, "Você não está numa party.");
                var left = parties.Leave(characterId);
                Notify([characterId], "Você saiu da party.");
                NotifyRemaining(left, $"{me} saiu da party.");
                return (true, "OK");
            }
            case PartyAction.Kick:
            {
                var members = parties.MembersOf(characterId);
                var target = members.FirstOrDefault(id => world.Info(id)?.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase) == true);
                if (target == Guid.Empty) return (false, "Essa pessoa não está na sua party.");
                if (parties.Kick(characterId, target) is { } error) return (false, error);
                Notify([target], "Você foi tirado da party.");
                NotifyRemaining(parties.MembersOf(characterId).Count > 0 ? parties.MembersOf(characterId) : [characterId], $"{name.Trim()} foi tirado da party.");
                return (true, "OK");
            }
            default:
                return (false, "Ação de party inválida.");
        }
    }

    /// <summary>Quem sobrou depois de uma saída: se ficou um só, a party acabou.</summary>
    private void NotifyRemaining(IReadOnlyList<Guid> remaining, string text)
    {
        if (remaining.Count == 1)
        {
            Notify(remaining, text + " A party acabou.");
            return;
        }
        Notify(remaining, text);
    }

    /// <summary>Aviso do jogo pelo chat (linha de sistema da party).</summary>
    private void Notify(IEnumerable<Guid> recipients, string text) =>
        world.EnqueueChat(recipients, new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", text));

    /// <summary>Quem saiu do jogo deixa a party (chamado a cada consulta do mundo).</summary>
    public static void DropOffline(PartyRegistry parties, MonsterWorld world, Guid viewer)
    {
        foreach (var member in parties.MembersOf(viewer))
        {
            if (world.IsOnline(member)) continue;
            var left = parties.Leave(member);
            world.EnqueueChat(left, new ChatLine((byte)ChatKind.System, Guid.Empty, "", "",
                left.Count == 1 ? "Um membro saiu do jogo. A party acabou." : "Um membro saiu do jogo e deixou a party."));
        }
    }
}

/// <summary>
/// XP de uma morte com party (decisão #74): quem matou e os membros aptos (vivos, no mesmo mapa,
/// a até 36 m) dividem pelo nível, com +5% por membro a mais. Sem party, tudo vai pra quem matou.
/// Grava a parte dos outros membros no mesmo contexto do banco (quem chama salva).
/// </summary>
public sealed class PartyExperience(PartyRegistry parties, MonsterWorld world)
{
    public async Task<(long KillerXp, bool KillerLeveledUp)> AwardAsync(MuDbContext db, Character killer, long xp, CancellationToken cancellationToken)
    {
        // Decisão #94: matar monstro encurta o tempo de PK.
        if (killer.PkLevel > PkRules.Normal)
            (killer.PkLevel, killer.PkSecondsLeft, killer.PkKills) = PkRules.Elapse(killer.PkLevel, killer.PkSecondsLeft, killer.PkKills, PkRules.MonsterKillSeconds);
        var members = parties.MembersOf(killer.Id);
        if (members.Count == 0)
        {
            await FeedPetsAsync(db, killer, xp, cancellationToken);
            return (xp, LevelProgression.ApplyExperience(killer, xp) > 0);
        }

        var eligible = world.PartyEligible(killer.Id, members);
        var shares = PartyRegistry.Shares(xp, eligible, eligible.Select(e => world.ClassOf(e.Id)).Distinct().Count()); // #108: set party
        var killerXp = shares.GetValueOrDefault(killer.Id, xp);
        await FeedPetsAsync(db, killer, killerXp, cancellationToken);
        var leveled = LevelProgression.ApplyExperience(killer, killerXp) > 0;
        var others = shares.Keys.Where(id => id != killer.Id).ToList();
        if (others.Count > 0)
        {
            var characters = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .ToListAsync(db.Characters.Where(c => others.Contains(c.Id)), cancellationToken);
            foreach (var member in characters) LevelProgression.ApplyExperience(member, shares[member.Id]);
        }
        return (killerXp, leveled);
    }

    /// <summary>Decisão #82: os pets equipados do Dark Lord ganham a mesma parte da experiência dele.</summary>
    private static async Task FeedPetsAsync(MuDbContext db, Character killer, long xp, CancellationToken cancellationToken)
    {
        if (killer.Class != CharacterClass.DarkLord || xp <= 0) return;
        var pets = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            db.Items.Where(i => i.CharacterId == killer.Id && i.EquippedSlot != null && (i.TemplateId == PetRules.Raven || i.TemplateId == PetRules.Horse)),
            cancellationToken);
        foreach (var pet in pets.Where(p => p.PetLife > 0))
            (pet.PetLevel, pet.PetExperience, _) = PetRules.GainExperience(pet.TemplateId, Math.Max(1, pet.PetLevel), pet.PetExperience, xp, killer.Command);
    }
}
