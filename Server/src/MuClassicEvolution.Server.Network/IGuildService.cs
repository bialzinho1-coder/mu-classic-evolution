namespace MuClassicEvolution.Server.Network;

public interface IGuildService
{
    Task<(bool Success, string Message)> CreateGuildAsync(Guid characterId, string guildName, CancellationToken cancellationToken);

    Task<(bool Success, string Message, bool InGuild, string GuildName, string Notice, IReadOnlyList<GuildMemberInfo> Members)> GetGuildInfoAsync(
        Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> InviteToGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> KickFromGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> LeaveGuildAsync(Guid characterId, CancellationToken cancellationToken);
}
