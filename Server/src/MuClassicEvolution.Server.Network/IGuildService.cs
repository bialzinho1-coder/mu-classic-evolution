namespace MuClassicEvolution.Server.Network;

public interface IGuildService
{
    Task<(bool Success, string Message)> CreateGuildAsync(Guid characterId, string guildName, CancellationToken cancellationToken);

    Task<(bool Success, string Message, bool InGuild, string GuildName, string Notice, IReadOnlyList<GuildMemberInfo> Members)> GetGuildInfoAsync(
        Guid characterId, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> InviteToGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> KickFromGuildAsync(Guid characterId, string targetCharacterName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> LeaveGuildAsync(Guid characterId, CancellationToken cancellationToken);

    /// <summary>Guild Master pede para sua guilda entrar na aliança da guilda-alvo (ou formar uma nova, se nenhuma das duas tiver). Até 4 guildas por aliança (decisão #18).</summary>
    Task<(bool Success, string Message)> JoinAllianceAsync(Guid characterId, string targetGuildName, CancellationToken cancellationToken);

    Task<(bool Success, string Message)> LeaveAllianceAsync(Guid characterId, CancellationToken cancellationToken);
}
