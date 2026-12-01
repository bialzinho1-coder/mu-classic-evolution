using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Implementação de <see cref="IGuildService"/> (decisão #18, Documentation/GUILDS.md).
/// Esqueleto: convite entra direto (sem fluxo de aceite do convidado — pendência), e Guild
/// Alliance/Guild War não estão implementados ainda (dependem de Castle Siege).
/// </summary>
public sealed partial class GuildService(IDbContextFactory<MuDbContext> dbContextFactory) : IGuildService
{
    private const int MinLevelToCreate = 100;
    private const long CreationCost = 1_000_000;
    private const int MaxMembers = 100;

    [GeneratedRegex("^[A-Za-z0-9]{1,8}$")]
    private static partial Regex GuildNamePattern();

    public async Task<(bool Success, string Message)> CreateGuildAsync(Guid characterId, string guildName, CancellationToken cancellationToken)
    {
        if (!GuildNamePattern().IsMatch(guildName))
        {
            return (false, "Nome de guilda inválido: use até 8 letras/números, sem espaços.");
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return (false, "Personagem não encontrado.");
        }

        if (character.GuildId is not null)
        {
            return (false, "Você já está em uma guilda.");
        }

        if (character.Level < MinLevelToCreate)
        {
            return (false, $"Requer nível {MinLevelToCreate} para fundar uma guilda.");
        }

        if (character.Zen < CreationCost)
        {
            return (false, $"Requer {CreationCost:N0} Zen para fundar uma guilda.");
        }

        var nameTaken = await db.Guilds.AnyAsync(g => g.Name == guildName, cancellationToken);
        if (nameTaken)
        {
            return (false, "Esse nome de guilda já está em uso.");
        }

        var guild = new Guild { Id = Guid.NewGuid(), Name = guildName, CreatedAt = DateTimeOffset.UtcNow };
        db.Guilds.Add(guild);

        character.Zen -= CreationCost;
        character.GuildId = guild.Id;
        character.GuildRank = Persistence.GuildRank.Master;

        await db.SaveChangesAsync(cancellationToken);

        return (true, $"Guilda {guildName} fundada!");
    }

    public async Task<(bool Success, string Message, bool InGuild, string GuildName, string Notice, IReadOnlyList<GuildMemberInfo> Members)> GetGuildInfoAsync(
        Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character?.GuildId is null)
        {
            return (true, "Você não está em nenhuma guilda.", false, "", "", Array.Empty<GuildMemberInfo>());
        }

        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == character.GuildId, cancellationToken);
        if (guild is null)
        {
            return (true, "Guilda não encontrada.", false, "", "", Array.Empty<GuildMemberInfo>());
        }

        var members = await db.Characters
            .Where(c => c.GuildId == guild.Id)
            .Select(c => new GuildMemberInfo(c.Name, c.Level, c.GuildRank == Persistence.GuildRank.Master))
            .ToListAsync(cancellationToken);

        return (true, "Informações da guilda carregadas.", true, guild.Name, guild.Notice, members);
    }

    public async Task<(bool Success, string Message)> InviteToGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var (requester, errorMessage) = await RequireMasterAsync(db, characterId, cancellationToken);
        if (requester is null)
        {
            return (false, errorMessage!);
        }

        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetCharacterName, cancellationToken);
        if (target is null)
        {
            return (false, "Personagem não encontrado.");
        }

        if (target.GuildId is not null)
        {
            return (false, "Esse personagem já está em uma guilda.");
        }

        // Decisão #82: o tamanho vem do mestre — nível/10 e, se ele for Dark Lord, + Comando/10 (como no original).
        var master = await db.Characters.FirstOrDefaultAsync(c => c.GuildId == requester.GuildId && c.GuildRank == Persistence.GuildRank.Master, cancellationToken);
        var maxMembers = master is null ? MaxMembers : GuildRules.MaxMembers(master.Level, master.Class, master.Command);
        var memberCount = await db.Characters.CountAsync(c => c.GuildId == requester.GuildId, cancellationToken);
        if (memberCount >= maxMembers)
        {
            return (false, $"A guilda já tem o máximo de {maxMembers} membros.");
        }

        target.GuildId = requester.GuildId;
        target.GuildRank = Persistence.GuildRank.Member;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"{targetCharacterName} entrou na guilda.");
    }

    public async Task<(bool Success, string Message)> KickFromGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var (requester, errorMessage) = await RequireMasterAsync(db, characterId, cancellationToken);
        if (requester is null)
        {
            return (false, errorMessage!);
        }

        var target = await db.Characters.FirstOrDefaultAsync(c => c.Name == targetCharacterName, cancellationToken);
        if (target is null || target.GuildId != requester.GuildId)
        {
            return (false, "Esse personagem não está na sua guilda.");
        }

        if (target.Id == requester.Id)
        {
            return (false, "O Guild Master não pode se expulsar — use \"sair da guilda\" para dissolver.");
        }

        target.GuildId = null;
        target.GuildRank = null;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"{targetCharacterName} foi expulso da guilda.");
    }

    public async Task<(bool Success, string Message)> LeaveGuildAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var character = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character?.GuildId is null)
        {
            return (false, "Você não está em nenhuma guilda.");
        }

        if (character.GuildRank == Persistence.GuildRank.Master)
        {
            var members = await db.Characters.Where(c => c.GuildId == character.GuildId).ToListAsync(cancellationToken);
            foreach (var member in members)
            {
                member.GuildId = null;
                member.GuildRank = null;
            }

            var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == character.GuildId, cancellationToken);
            if (guild is not null)
            {
                db.Guilds.Remove(guild);
            }

            await db.SaveChangesAsync(cancellationToken);
            return (true, "Guilda dissolvida — você era o Guild Master.");
        }

        character.GuildId = null;
        character.GuildRank = null;
        await db.SaveChangesAsync(cancellationToken);

        return (true, "Você saiu da guilda.");
    }

    private const int MaxGuildsPerAlliance = 4;

    public async Task<(bool Success, string Message)> JoinAllianceAsync(Guid characterId, string targetGuildName, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var (requester, errorMessage) = await RequireMasterAsync(db, characterId, cancellationToken);
        if (requester is null)
        {
            return (false, errorMessage!);
        }

        var ownGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == requester.GuildId, cancellationToken);
        var targetGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Name == targetGuildName, cancellationToken);
        if (ownGuild is null || targetGuild is null)
        {
            return (false, "Guilda não encontrada.");
        }

        if (ownGuild.Id == targetGuild.Id)
        {
            return (false, "Essa já é a sua guilda.");
        }

        if (ownGuild.AllianceId is not null && ownGuild.AllianceId == targetGuild.AllianceId)
        {
            return (false, "Sua guilda já está na mesma aliança.");
        }

        var allianceId = targetGuild.AllianceId ?? Guid.NewGuid();
        var memberCount = targetGuild.AllianceId is null
            ? 1
            : await db.Guilds.CountAsync(g => g.AllianceId == targetGuild.AllianceId, cancellationToken);

        if (memberCount >= MaxGuildsPerAlliance)
        {
            return (false, $"Essa aliança já tem o máximo de {MaxGuildsPerAlliance} guildas.");
        }

        targetGuild.AllianceId = allianceId;
        ownGuild.AllianceId = allianceId;
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"{ownGuild.Name} entrou na aliança de {targetGuild.Name}.");
    }

    public async Task<(bool Success, string Message)> LeaveAllianceAsync(Guid characterId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var (requester, errorMessage) = await RequireMasterAsync(db, characterId, cancellationToken);
        if (requester is null)
        {
            return (false, errorMessage!);
        }

        var ownGuild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == requester.GuildId, cancellationToken);
        if (ownGuild?.AllianceId is null)
        {
            return (false, "Sua guilda não está em nenhuma aliança.");
        }

        ownGuild.AllianceId = null;
        await db.SaveChangesAsync(cancellationToken);

        return (true, "Sua guilda saiu da aliança.");
    }

    private static async Task<(Character? Requester, string? ErrorMessage)> RequireMasterAsync(MuDbContext db, Guid characterId, CancellationToken cancellationToken)
    {
        var requester = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (requester?.GuildId is null)
        {
            return (null, "Você não está em nenhuma guilda.");
        }

        if (requester.GuildRank != Persistence.GuildRank.Master)
        {
            return (null, "Só o Guild Master pode fazer isso.");
        }

        return (requester, null);
    }
}
