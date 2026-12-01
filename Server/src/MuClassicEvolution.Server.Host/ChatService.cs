using Microsoft.EntityFrameworkCore;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;

namespace MuClassicEvolution.Server.Host;

/// <summary>
/// Chat (decisão #73, Era 6b). O servidor decide quem recebe: normal = quem está perto no mesmo mapa
/// (o mesmo alcance em que se vê outro jogador, decisão #72) e o próprio autor; sussurro = a pessoa
/// pelo nome, em qualquer mapa, e uma cópia pro autor; guilda = os membros conectados. As linhas
/// ficam no <see cref="MonsterWorld"/> e chegam na próxima consulta do mundo de cada um (~5×/s).
/// </summary>
public sealed class ChatService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, PartyRegistry parties, Func<DateTimeOffset>? clock = null) : IChatService
{
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _recent = new();
    private readonly Lock _lock = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    public async Task<(bool Success, string Message)> SendAsync(Guid characterId, string text, CancellationToken cancellationToken)
    {
        var (command, error) = ChatRules.Parse(text);
        if (command is not { } cmd) return (false, error ?? "Mensagem inválida.");
        if (!TakeRateSlot(characterId)) return (false, "Calma — muitas mensagens seguidas.");

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var sender = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (sender is null) return (false, "Personagem não encontrado.");

        IReadOnlyCollection<Guid> guildMembers = [];
        if (cmd.Kind == ChatKind.Guild && sender.GuildId is { } guildId)
            guildMembers = await db.Characters.Where(c => c.GuildId == guildId).Select(c => c.Id).ToListAsync(cancellationToken);

        var (recipients, line, routeError) = Route(world, characterId, sender.Name, sender.GuildId, cmd, guildMembers, parties.MembersOf(characterId));
        if (routeError is not null) return (false, routeError);
        world.EnqueueChat(recipients, line);
        return (true, "OK");
    }

    /// <summary>Quem recebe e a linha que vai (sem banco — testável). Erro = nada é enviado.</summary>
    public static (List<Guid> Recipients, ChatLine Line, string? Error) Route(
        MonsterWorld world, Guid senderId, string senderName, Guid? senderGuild, ChatCommand command, IReadOnlyCollection<Guid> guildMembers,
        IReadOnlyCollection<Guid>? partyMembers = null)
    {
        var line = new ChatLine((byte)command.Kind, senderId, senderName, "", command.Text);
        switch (command.Kind)
        {
            case ChatKind.Normal:
                return ([senderId, .. world.PlayersNear(senderId).Select(p => p.CharacterId)], line, null);

            case ChatKind.Whisper:
                if (command.Target.Equals(senderName, StringComparison.OrdinalIgnoreCase)) return ([], line, "Sussurrar pra você mesmo?");
                if (world.FindOnline(command.Target) is not { } target) return ([], line, $"{command.Target} não está conectado.");
                return ([senderId, target.CharacterId], line with { To = target.Name }, null);

            case ChatKind.Guild:
                if (senderGuild is null) return ([], line, "Você não está em nenhuma guilda.");
                var online = world.OnlineIds();
                return ([senderId, .. guildMembers.Where(online.Contains)], line, null);

            case ChatKind.Party:
                if (partyMembers is null || partyMembers.Count == 0) return ([], line, "Você não está numa party.");
                return ([senderId, .. partyMembers], line, null);

            default:
                return ([], line, "Tipo de mensagem inválido.");
        }
    }

    private bool TakeRateSlot(Guid characterId)
    {
        lock (_lock)
        {
            var now = _clock();
            if (!_recent.TryGetValue(characterId, out var queue)) _recent[characterId] = queue = new Queue<DateTimeOffset>();
            while (queue.Count > 0 && (now - queue.Peek()).TotalSeconds >= ChatRules.BurstSeconds) queue.Dequeue();
            if (!ChatRules.WithinRate(queue, now)) return false;
            queue.Enqueue(now);
            return true;
        }
    }
}
