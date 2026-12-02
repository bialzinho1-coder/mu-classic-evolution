namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Parties (decisão #74, Era 6c), em memória como no MU (acabam ao sair do jogo ou reiniciar o
/// servidor): até 5 membros, o primeiro da lista é o líder. Só o líder convida e expulsa; quem sai
/// passa a liderança pro próximo; com um membro só, a party acaba. Convite vale 15 s.
/// </summary>
public sealed class PartyRegistry(Func<DateTimeOffset>? clock = null)
{
    public const int MaxMembers = 5;
    public static readonly TimeSpan InviteLifetime = TimeSpan.FromSeconds(15);

    /// <summary>Bônus de XP por membro a mais que divide a morte (+5% com 2, +20% com 5).</summary>
    public const double BonusPerExtraMember = 0.05;

    private sealed class Party
    {
        public List<Guid> Members { get; } = new();
    }

    private readonly Dictionary<Guid, Party> _byMember = new();
    private readonly Dictionary<Guid, (Guid Inviter, DateTimeOffset At)> _invites = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly Lock _lock = new();

    /// <summary>Membros da party de alguém (líder primeiro), ou vazio.</summary>
    public IReadOnlyList<Guid> MembersOf(Guid characterId)
    {
        lock (_lock) return _byMember.TryGetValue(characterId, out var p) ? p.Members.ToList() : [];
    }

    public string? Invite(Guid inviter, Guid invitee)
    {
        lock (_lock)
        {
            if (inviter == invitee) return "Você não pode se convidar.";
            if (_byMember.ContainsKey(invitee)) return "Essa pessoa já está numa party.";
            if (_byMember.TryGetValue(inviter, out var party))
            {
                if (party.Members[0] != inviter) return "Só o líder da party pode convidar.";
                if (party.Members.Count >= MaxMembers) return $"A party já está cheia ({MaxMembers}).";
            }
            _invites[invitee] = (inviter, _clock());
            return null;
        }
    }

    /// <summary>Convite em aberto pra essa pessoa (ainda dentro dos 15 s), ou nulo.</summary>
    public Guid? PendingInvite(Guid invitee)
    {
        lock (_lock)
        {
            if (!_invites.TryGetValue(invitee, out var invite)) return null;
            if (_clock() - invite.At <= InviteLifetime) return invite.Inviter;
            _invites.Remove(invitee);
            return null;
        }
    }

    /// <summary>Aceita o convite de <paramref name="inviter"/>. Devolve os membros da party (ou o erro).</summary>
    public (IReadOnlyList<Guid> Members, string? Error) Accept(Guid invitee, Guid inviter)
    {
        lock (_lock)
        {
            if (!_invites.TryGetValue(invitee, out var invite) || invite.Inviter != inviter || _clock() - invite.At > InviteLifetime)
            {
                _invites.Remove(invitee);
                return ([], "O convite expirou.");
            }
            _invites.Remove(invitee);
            if (_byMember.ContainsKey(invitee)) return ([], "Você já está numa party.");

            if (!_byMember.TryGetValue(inviter, out var party))
            {
                party = new Party();
                party.Members.Add(inviter);
                _byMember[inviter] = party;
            }
            else if (party.Members[0] != inviter) return ([], "Quem convidou não é mais o líder.");
            if (party.Members.Count >= MaxMembers) return ([], "A party já está cheia.");

            party.Members.Add(invitee);
            _byMember[invitee] = party;
            return (party.Members.ToList(), null);
        }
    }

    public void Decline(Guid invitee)
    {
        lock (_lock) _invites.Remove(invitee);
    }

    /// <summary>Sai da party. Devolve quem ficou (vazio = a party acabou ou ele não estava em nenhuma).</summary>
    public IReadOnlyList<Guid> Leave(Guid member)
    {
        lock (_lock)
        {
            if (!_byMember.Remove(member, out var party)) return [];
            party.Members.Remove(member);
            if (party.Members.Count >= 2) return party.Members.ToList();
            foreach (var last in party.Members) _byMember.Remove(last);
            var left = party.Members.ToList();
            party.Members.Clear();
            return left; // um só: a party acabou (quem chama avisa)
        }
    }

    /// <summary>O líder tira alguém. Erro = motivo.</summary>
    public string? Kick(Guid leader, Guid target)
    {
        lock (_lock)
        {
            if (!_byMember.TryGetValue(leader, out var party) || party.Members[0] != leader) return "Só o líder da party pode expulsar.";
            if (leader == target) return "Use \"Sair\" pra deixar a party.";
            if (!party.Members.Contains(target)) return "Essa pessoa não está na sua party.";
        }
        Leave(target);
        return null;
    }

    /// <summary>
    /// Divisão da XP de uma morte entre quem está apto (vivo, perto, mesmo mapa): o total ganha
    /// +5% por membro a mais e é repartido pelo nível de cada um (no mínimo 1 pra cada).
    /// </summary>
    /// <summary>Decisão #108 (OpenMU): a XP da party é × 1,05 por membro a mais; com 3+ classes diferentes ("set party"), +10% (próprio).</summary>
    public const int SetPartySize = 3;
    public const double SetPartyBonus = 0.10;

    public static double Multiplier(int members, int distinctClasses) =>
        members < 2 ? 1 : Math.Pow(1 + BonusPerExtraMember, members - 1) + (distinctClasses >= SetPartySize ? SetPartyBonus : 0);

    public static Dictionary<Guid, long> Shares(long xp, IReadOnlyList<(Guid Id, int Level)> eligible, int distinctClasses = 0)
    {
        if (eligible.Count == 0) return new();
        if (eligible.Count == 1) return new() { [eligible[0].Id] = xp };
        var total = xp * Multiplier(eligible.Count, distinctClasses);
        var levels = eligible.Sum(e => Math.Max(1, e.Level));
        return eligible.ToDictionary(e => e.Id, e => Math.Max(1, (long)(total * Math.Max(1, e.Level) / levels)));
    }
}
