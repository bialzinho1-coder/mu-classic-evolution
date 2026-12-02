using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Guilda no jogo (decisão #97, Era 13a), sobre o <see cref="GuildService"/> da decisão #18: fundar no Mestre da Guilda (em
/// Devias, como no original) com o emblema 8×8; convite com Aceitar/Recusar (vale 30 s); expulsar, sair (o mestre dissolve)
/// e o aviso do dia. A janela mostra quem está conectado; o nome e o emblema da guilda aparecem em cima do personagem.
/// </summary>
public sealed class GuildWorldService(IDbContextFactory<MuDbContext> dbContextFactory, GuildService guilds, MonsterWorld world,
    GuildWarService wars, Func<DateTimeOffset>? clock = null, CastleSiegeService? siege = null) : IGuildWorldService
{
    public const int GuildMasterNpcId = 20;
    public const int InviteSeconds = 30;
    public const int NoticeMaxLength = 80;

    private readonly object _lock = new();
    private readonly Dictionary<Guid, (Guid From, string Name, string Guild, DateTimeOffset At)> _invites = new();
    /// <summary>Decisão #103: pedido de aliança pendente, pela guilda que recebe (vale 60 s).</summary>
    private readonly Dictionary<Guid, (Guid FromGuild, string FromName, Guid FromMaster, DateTimeOffset At)> _alliances = new();
    public const int AllianceRequestSeconds = 60;
    /// <summary>Decisão #111: pedido de hostilidade pendente, pelo lado que recebe (vale 60 s).</summary>
    private readonly Dictionary<Guid, (Guid FromSide, string FromName, Guid FromMaster, DateTimeOffset At)> _hostilities = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    /// <summary>Convite de guilda pendente (pro aviso na tela): quem convidou e o texto.</summary>
    public PartyInviteView? InviteFor(Guid characterId)
    {
        lock (_lock)
            return _invites.TryGetValue(characterId, out var i) && _clock() - i.At < TimeSpan.FromSeconds(InviteSeconds)
                ? new PartyInviteView(i.From, $"{i.Name} ({i.Guild})") : null;
    }

    private static ChatLine System(string text) => new((byte)ChatKind.System, Guid.Empty, "", "", text);

    public async Task<(bool Success, string Message, GuildView View)> HandleAsync(
        Guid characterId, GuildAction action, string text, string text2, Guid id, CancellationToken cancellationToken)
    {
        (bool, string) result = action switch
        {
            GuildAction.Get => (true, ""),
            GuildAction.Create => await CreateAsync(characterId, text, text2, cancellationToken),
            GuildAction.Invite => await InviteAsync(characterId, text, cancellationToken),
            GuildAction.Accept => await AcceptAsync(characterId, id, cancellationToken),
            GuildAction.Decline => Decline(characterId, id),
            GuildAction.Kick => await guilds.KickFromGuildAsync(characterId, text, cancellationToken),
            GuildAction.Leave => await guilds.LeaveGuildAsync(characterId, cancellationToken),
            GuildAction.SetNotice => await SetNoticeAsync(characterId, text, cancellationToken),
            GuildAction.DeclareWar => await DeclareWarAsync(characterId, text, cancellationToken), // decisão #98
            GuildAction.AcceptWar or GuildAction.DeclineWar => await RespondWarAsync(characterId, action == GuildAction.AcceptWar, cancellationToken),
            GuildAction.RequestAlliance => await RequestAllianceAsync(characterId, text, cancellationToken), // decisão #103
            GuildAction.AcceptAlliance or GuildAction.DeclineAlliance => await RespondAllianceAsync(characterId, action == GuildAction.AcceptAlliance, cancellationToken),
            GuildAction.DeclareHostility => await DeclareHostilityAsync(characterId, text, cancellationToken), // decisão #111
            GuildAction.AcceptHostility or GuildAction.DeclineHostility => await RespondHostilityAsync(characterId, action == GuildAction.AcceptHostility, cancellationToken),
            GuildAction.EndHostility => await EndHostilityAsync(characterId, cancellationToken),
            GuildAction.LeaveAlliance => siege?.InBattle == true ? (false, "Não dá pra mudar de aliança durante o cerco.") : await guilds.LeaveAllianceAsync(characterId, cancellationToken),
            _ => (false, "Ação de guilda desconhecida."),
        };
        return (result.Item1, result.Item2, await ViewAsync(characterId, cancellationToken));
    }

    private async Task<(bool, string)> CreateAsync(Guid characterId, string name, string emblem, CancellationToken cancellationToken)
    {
        if (!GuildEmblemRules.IsValid(emblem)) return (false, "Desenhe o emblema da guilda (pelo menos um quadradinho pintado).");
        await using (var db = await dbContextFactory.CreateDbContextAsync(cancellationToken))
        {
            var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
            if (me is null) return (false, "Personagem não encontrado.");
            var npc = ShopCatalog.Npcs[GuildMasterNpcId];
            if (!ShopCatalog.IsNear(npc, me.MapId, me.PositionX, me.PositionY)) return (false, $"Funde a guilda com o {npc.Name}, em Devias.");
        }
        var (ok, message) = await guilds.CreateGuildAsync(characterId, name, cancellationToken);
        if (!ok) return (ok, message);
        await using var save = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var guild = await save.Guilds.FirstAsync(g => g.Name == name, cancellationToken);
        guild.Emblem = emblem.ToLowerInvariant();
        await save.SaveChangesAsync(cancellationToken);
        return (true, message);
    }

    private async Task<(bool, string)> InviteAsync(Guid characterId, string targetName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda convida.");
        if (world.FindOnline(targetName) is not { } target) return (false, $"{targetName} não está conectado.");
        var other = await db.Characters.FirstOrDefaultAsync(c => c.Id == target.CharacterId, cancellationToken);
        if (other?.GuildId is not null) return (false, $"{target.Name} já está numa guilda.");
        var guild = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        lock (_lock) _invites[target.CharacterId] = (me.Id, me.Name, guild.Name, _clock());
        world.EnqueueChat([target.CharacterId], System($"{me.Name} te convidou pra guilda {guild.Name}."));
        return (true, $"Convite de guilda enviado pra {target.Name}.");
    }

    private async Task<(bool, string)> AcceptAsync(Guid characterId, Guid inviterId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (!_invites.TryGetValue(characterId, out var invite) || invite.From != inviterId || _clock() - invite.At >= TimeSpan.FromSeconds(InviteSeconds))
                return (false, "O convite de guilda expirou.");
            _invites.Remove(characterId);
        }
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstAsync(c => c.Id == characterId, cancellationToken);
        var (ok, message) = await guilds.InviteToGuildAsync(inviterId, me.Name, cancellationToken); // confere mestre e vagas e põe na guilda
        if (ok) world.EnqueueChat([inviterId], System($"{me.Name} entrou na guilda."));
        return (ok, ok ? "Você entrou na guilda!" : message);
    }

    private (bool, string) Decline(Guid characterId, Guid inviterId)
    {
        lock (_lock)
            if (_invites.TryGetValue(characterId, out var invite) && invite.From == inviterId) _invites.Remove(characterId);
        world.EnqueueChat([inviterId], System("O convite de guilda foi recusado."));
        return (true, "Convite recusado.");
    }

    private async Task<(bool, string)> SetNoticeAsync(Guid characterId, string notice, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda muda o aviso.");
        var guild = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        guild.Notice = (notice ?? "").Trim() is { Length: > NoticeMaxLength } long_ ? long_[..NoticeMaxLength] : (notice ?? "").Trim();
        await db.SaveChangesAsync(cancellationToken);
        return (true, "Aviso da guilda atualizado.");
    }

    /// <summary>Decisão #98: o mestre declara guerra a outra guilda (o mestre dela precisa aceitar).</summary>
    private async Task<(bool, string)> DeclareWarAsync(Guid characterId, string targetGuild, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda declara guerra.");
        var mine = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        var target = await db.Guilds.FirstOrDefaultAsync(g => g.Name == targetGuild, cancellationToken);
        if (target is null) return (false, $"Guilda {targetGuild} não encontrada.");
        var rivalMaster = await db.Characters.FirstOrDefaultAsync(c => c.GuildId == target.Id && c.GuildRank == GuildRank.Master, cancellationToken);
        if (rivalMaster is null || !world.IsOnline(rivalMaster.Id)) return (false, $"O mestre da {target.Name} precisa estar conectado pra aceitar.");
        if (wars.Declare(mine.Id, mine.Name, target.Id) is { } problem) return (false, problem);
        world.EnqueueChat([rivalMaster.Id], System($"A guilda {mine.Name} declarou guerra à {target.Name}! Aceite na janela da guilda (G)."));
        return (true, $"Guerra declarada à {target.Name} — esperando o mestre deles aceitar.");
    }

    private async Task<(bool, string)> RespondWarAsync(Guid characterId, bool accept, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda responde a guerra.");
        var mine = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        var pending = wars.PendingFor(mine.Id);
        var (war, error) = wars.Respond(mine.Id, mine.Name, accept);
        if (error is not null) return (false, error);
        if (war is null)
        {
            if (pending is { } p) await wars.AnnounceAsync([p.From], $"A {mine.Name} recusou a guerra.", cancellationToken);
            return (true, "Guerra recusada.");
        }
        await wars.AnnounceAsync([war.A, war.B], $"Começou a guerra {war.AName} × {war.BName}! 60 minutos: os membros podem se atacar fora da cidade sem virar PK.", cancellationToken);
        return (true, "Guerra aceita!");
    }

    /// <summary>Decisão #103: o mestre pede pra entrar na aliança de outra guilda; o mestre dela aceita na janela da guilda.</summary>
    private async Task<(bool, string)> RequestAllianceAsync(Guid characterId, string targetGuild, CancellationToken cancellationToken)
    {
        if (siege?.InBattle == true) return (false, "Não dá pra mudar de aliança durante o cerco.");
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda pede aliança.");
        var mine = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        var target = await db.Guilds.FirstOrDefaultAsync(g => g.Name == (targetGuild ?? "").Trim(), cancellationToken);
        if (target is null) return (false, $"Guilda {targetGuild} não encontrada.");
        if (target.Id == mine.Id) return (false, "Essa é a sua guilda.");
        if (mine.AllianceId is not null && mine.AllianceId == target.AllianceId) return (false, $"A {target.Name} já é da sua aliança.");
        var rivalMaster = await db.Characters.FirstOrDefaultAsync(c => c.GuildId == target.Id && c.GuildRank == GuildRank.Master, cancellationToken);
        if (rivalMaster is null || !world.IsOnline(rivalMaster.Id)) return (false, $"O mestre da {target.Name} precisa estar conectado pra aceitar.");
        lock (_lock) _alliances[target.Id] = (mine.Id, mine.Name, characterId, _clock());
        world.EnqueueChat([rivalMaster.Id], System($"A guilda {mine.Name} quer entrar na aliança da {target.Name}. Aceite na janela da guilda (G)."));
        return (true, $"Pedido de aliança enviado à {target.Name} — esperando o mestre deles aceitar.");
    }

    private async Task<(bool, string)> RespondAllianceAsync(Guid characterId, bool accept, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (false, "Só o mestre da guilda responde a aliança.");
        var mine = await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken);
        (Guid FromGuild, string FromName, Guid FromMaster, DateTimeOffset At) request;
        lock (_lock)
        {
            if (!_alliances.Remove(mine.Id, out request) || _clock() - request.At >= TimeSpan.FromSeconds(AllianceRequestSeconds))
                return (false, "Não há pedido de aliança pendente.");
        }
        if (!accept)
        {
            world.EnqueueChat([request.FromMaster], System($"A {mine.Name} recusou a aliança."));
            return (true, "Aliança recusada.");
        }
        if (siege?.InBattle == true) return (false, "Não dá pra mudar de aliança durante o cerco.");
        var (ok, message) = await guilds.JoinAllianceAsync(request.FromMaster, mine.Name, cancellationToken); // confere o limite de 4 guildas
        world.EnqueueChat([request.FromMaster], System(ok ? $"A {mine.Name} aceitou: sua guilda entrou na aliança!" : message));
        return (ok, ok ? $"A {request.FromName} entrou na sua aliança." : message);
    }

    // --- Decisão #111: hostilidade (como no original: o mestre declara, o mestre do outro lado aceita; acaba quando um desfaz) ---

    private async Task<(Character? Me, Guild? Mine, string? Error)> MasterAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null || me.GuildRank != GuildRank.Master) return (null, null, "Só o mestre da guilda cuida da hostilidade.");
        return (me, await db.Guilds.FirstAsync(g => g.Id == me.GuildId, cancellationToken), null);
    }

    private async Task<(bool, string)> DeclareHostilityAsync(Guid characterId, string targetGuild, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var (me, mine, error) = await MasterAsync(db, characterId, cancellationToken);
        if (error is not null) return (false, error);
        var target = await db.Guilds.FirstOrDefaultAsync(g => g.Name == (targetGuild ?? "").Trim(), cancellationToken);
        if (target is null) return (false, $"Guilda {targetGuild} não encontrada.");
        var (mySide, theirSide) = (GuildWarService.SideOf(mine!), GuildWarService.SideOf(target));
        if (mySide == theirSide) return (false, target.Id == mine!.Id ? "Essa é a sua guilda." : $"A {target.Name} é da sua aliança.");
        if (await wars.RivalSideAsync(db, mySide, cancellationToken) is not null) return (false, "Vocês já têm uma hostilidade — desfaça antes de declarar outra.");
        if (await wars.RivalSideAsync(db, theirSide, cancellationToken) is not null) return (false, $"A {target.Name} já está em hostilidade com outra aliança.");
        var rivalMaster = await db.Characters.FirstOrDefaultAsync(c => c.GuildId == target.Id && c.GuildRank == GuildRank.Master, cancellationToken);
        if (rivalMaster is null || !world.IsOnline(rivalMaster.Id)) return (false, $"O mestre da {target.Name} precisa estar conectado pra aceitar.");
        lock (_lock) _hostilities[theirSide] = (mySide, mine!.Name, characterId, _clock());
        world.EnqueueChat([rivalMaster.Id], System($"A {mine!.Name} declarou hostilidade à sua aliança. Aceite ou recuse na janela da guilda (G)."));
        return (true, $"Hostilidade declarada à {target.Name} — esperando o mestre deles aceitar.");
    }

    private async Task<(bool, string)> RespondHostilityAsync(Guid characterId, bool accept, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var (me, mine, error) = await MasterAsync(db, characterId, cancellationToken);
        if (error is not null) return (false, error);
        var mySide = GuildWarService.SideOf(mine!);
        (Guid FromSide, string FromName, Guid FromMaster, DateTimeOffset At) request;
        lock (_lock)
        {
            if (!_hostilities.Remove(mySide, out request) || _clock() - request.At >= TimeSpan.FromSeconds(AllianceRequestSeconds))
                return (false, "Não há pedido de hostilidade pendente.");
        }
        if (!accept)
        {
            world.EnqueueChat([request.FromMaster], System($"A {mine!.Name} recusou a hostilidade."));
            return (true, "Hostilidade recusada.");
        }
        if (await wars.RivalSideAsync(db, mySide, cancellationToken) is not null || await wars.RivalSideAsync(db, request.FromSide, cancellationToken) is not null)
            return (false, "Um dos lados já está em outra hostilidade.");
        await wars.SetHostileAsync(db, request.FromSide, mySide, cancellationToken);
        var everyone = await db.Guilds.Where(g => g.Id == request.FromSide || g.AllianceId == request.FromSide || g.Id == mySide || g.AllianceId == mySide)
            .Select(g => g.Id).ToListAsync(cancellationToken);
        await wars.AnnounceAsync(everyone, $"Hostilidade: {request.FromName} × {mine!.Name}! Os membros das duas alianças podem se atacar sem virar PK.", cancellationToken);
        return (true, "Hostilidade aceita!");
    }

    private async Task<(bool, string)> EndHostilityAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var (me, mine, error) = await MasterAsync(db, characterId, cancellationToken);
        if (error is not null) return (false, error);
        var mySide = GuildWarService.SideOf(mine!);
        if (await wars.RivalSideAsync(db, mySide, cancellationToken) is not { } rival) return (false, "Vocês não estão em hostilidade.");
        await wars.EndHostileAsync(db, mySide, cancellationToken);
        var everyone = await db.Guilds.Where(g => g.Id == rival || g.AllianceId == rival || g.Id == mySide || g.AllianceId == mySide)
            .Select(g => g.Id).ToListAsync(cancellationToken);
        await wars.AnnounceAsync(everyone, $"A {mine!.Name} desfez a hostilidade.", cancellationToken);
        return (true, "Hostilidade desfeita.");
    }

    private string PendingHostilityFor(Guid side)
    {
        lock (_lock)
            return _hostilities.TryGetValue(side, out var r) && _clock() - r.At < TimeSpan.FromSeconds(AllianceRequestSeconds) ? r.FromName : "";
    }

    public async Task<GuildView> ViewAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me?.GuildId is null) return GuildView.None;
        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == me.GuildId, cancellationToken);
        if (guild is null) return GuildView.None;
        var members = await db.Characters.Where(c => c.GuildId == guild.Id)
            .Select(c => new { c.Id, c.Name, c.Level, c.Class, c.GuildRank }).ToListAsync(cancellationToken);
        var online = world.OnlineIds();
        var war = wars.WarOf(guild.Id); // decisão #98
        var mineIsA = war?.A == guild.Id;
        return new GuildView(true, guild.Name, guild.Notice, guild.Emblem, me.GuildRank == GuildRank.Master,
            members.OrderByDescending(m => m.GuildRank == GuildRank.Master).ThenByDescending(m => online.Contains(m.Id)).ThenBy(m => m.Name)
                .Select(m => new GuildMemberView(m.Name, m.Level, (byte)m.Class, m.GuildRank == GuildRank.Master, online.Contains(m.Id))).ToList(),
            war is null ? "" : mineIsA ? war.BName : war.AName,
            war is null ? 0 : mineIsA ? war.KillsA : war.KillsB,
            war is null ? 0 : mineIsA ? war.KillsB : war.KillsA,
            war is null ? 0 : (int)Math.Max(0, (war.Ends - _clock()).TotalSeconds),
            wars.PendingFor(guild.Id)?.FromName ?? "",
            guild.AllianceId is { } allianceId
                ? string.Join(", ", await db.Guilds.Where(g => g.AllianceId == allianceId && g.Id != guild.Id).Select(g => g.Name).OrderBy(n => n).ToListAsync(cancellationToken))
                : "",
            PendingAllianceFor(guild.Id),
            await wars.RivalSideAsync(db, GuildWarService.SideOf(guild), cancellationToken) is { } rivalSide // decisão #111
                ? string.Join(", ", await db.Guilds.Where(g => g.Id == rivalSide || g.AllianceId == rivalSide).Select(g => g.Name).OrderBy(n => n).ToListAsync(cancellationToken))
                : "",
            PendingHostilityFor(GuildWarService.SideOf(guild)));
    }

    private string PendingAllianceFor(Guid guildId)
    {
        lock (_lock)
            return _alliances.TryGetValue(guildId, out var r) && _clock() - r.At < TimeSpan.FromSeconds(AllianceRequestSeconds) ? r.FromName : "";
    }
}
