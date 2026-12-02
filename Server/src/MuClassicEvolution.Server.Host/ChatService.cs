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
public sealed class ChatService(IDbContextFactory<MuDbContext> dbContextFactory, MonsterWorld world, PartyRegistry parties, Func<DateTimeOffset>? clock = null,
    InvasionService? invasions = null) : IChatService
{
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> _recent = new();
    private readonly Lock _lock = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    public async Task<(bool Success, string Message)> SendAsync(Guid characterId, string text, CancellationToken cancellationToken)
    {
        if (ChatRules.ParseBlock(text) is { } block) return await BlockAsync(characterId, block.Action, block.Name, cancellationToken); // decisão #111
        if (invasions is not null && text.Trim().StartsWith("/invasao", StringComparison.OrdinalIgnoreCase)) // decisão #115: teste
            return invasions.StartNow(text.Contains("dragao", StringComparison.OrdinalIgnoreCase) ? InvasionKind.RedDragon : InvasionKind.Golden);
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
        // Decisão #111: quem bloqueou o autor não recebe a fala nem o sussurro.
        if (cmd.Kind == ChatKind.Whisper && recipients.Count > 1 && world.Blocks(recipients[1], sender.Name))
            return (false, $"{line.To} não está recebendo seus sussurros.");
        if (cmd.Kind == ChatKind.Normal) recipients.RemoveAll(r => r != characterId && world.Blocks(r, sender.Name));
        world.EnqueueChat(recipients, line);
        return (true, "OK");
    }

    /// <summary>Decisão #111: bloquear, desbloquear e listar.</summary>
    private async Task<(bool, string)> BlockAsync(Guid characterId, byte action, string name, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var me = await db.Characters.FirstOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (me is null) return (false, "Personagem não encontrado.");
        string result;
        switch (action)
        {
            case ChatRules.ListBlocked:
                result = me.BlockedNames.Count == 0 ? "Você não bloqueou ninguém." : $"Bloqueados: {string.Join(", ", me.BlockedNames)}.";
                break;
            case ChatRules.Block:
                if (name.Length == 0) return (false, "Bloquear: /bloquear Nome");
                if (name.Equals(me.Name, StringComparison.OrdinalIgnoreCase)) return (false, "Bloquear você mesmo?");
                var target = await db.Characters.Where(c => c.Name == name).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);
                if (target is null) return (false, $"{name} não existe.");
                if (me.BlockedNames.Contains(target, StringComparer.OrdinalIgnoreCase)) return (false, $"{target} já está bloqueado.");
                if (me.BlockedNames.Count >= ChatRules.MaxBlocked) return (false, $"A lista já tem {ChatRules.MaxBlocked} bloqueados.");
                me.BlockedNames = [.. me.BlockedNames, target];
                result = $"{target} bloqueado: a fala, os sussurros e os convites dele não chegam mais. (/desbloquear {target})";
                break;
            default:
                var found = me.BlockedNames.FirstOrDefault(n => n.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (found is null) return (false, $"{name} não está bloqueado.");
                me.BlockedNames = me.BlockedNames.Where(n => n != found).ToList();
                result = $"{found} desbloqueado.";
                break;
        }
        await db.SaveChangesAsync(cancellationToken);
        world.SetBlocked(characterId, me.BlockedNames);
        world.EnqueueChat([characterId], new ChatLine((byte)ChatKind.System, Guid.Empty, "", "", result));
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
