using MuClassicEvolution.Server.Host;
using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #97 (Era 13a): guilda no jogo — emblema, mensagens e o nome em cima do personagem.</summary>
public class GuildWorldTests
{
    [Fact]
    public void Emblem_Is8x8_With16Colors()
    {
        Assert.False(GuildEmblemRules.IsValid(GuildEmblemRules.Empty)); // nada pintado
        Assert.False(GuildEmblemRules.IsValid("abc"));
        var emblem = GuildEmblemRules.WithColor(GuildEmblemRules.Empty, 3, 2, 5);
        Assert.True(GuildEmblemRules.IsValid(emblem));
        Assert.Equal(5, GuildEmblemRules.ColorAt(emblem, 3, 2));
        Assert.Equal(0, GuildEmblemRules.ColorAt(emblem, 2, 3));
        Assert.Equal(15, GuildEmblemRules.ColorAt(GuildEmblemRules.WithColor(emblem, 7, 7, 99), 7, 7)); // cor fora da paleta vira a última
        Assert.Equal(16, GuildEmblemRules.Palette.Length);
    }

    [Fact]
    public void GuildMaster_IsInDevias()
    {
        var npc = ShopCatalog.Npcs[GuildWorldService.GuildMasterNpcId];
        Assert.Equal((3, NpcKind.GuildMaster), (npc.MapId, npc.Kind));
    }

    [Fact]
    public void Messages_CarryTheGuild()
    {
        var emblem = GuildEmblemRules.WithColor(GuildEmblemRules.Empty, 0, 0, 7);
        var view = new GuildView(true, "Lobos", "Caça às 21h", emblem, true,
            [new GuildMemberView("Chefe", 380, 1, true, true), new GuildMemberView("Recruta", 50, 2, false, false)]);
        var (ok, message, read) = GuildResponseMessage.Read(GuildResponseMessage.Write(true, "oi", view));
        Assert.True(ok);
        Assert.Equal(("Lobos", "Caça às 21h", emblem, true), (read.Name, read.Notice, read.Emblem, read.IsMaster));
        Assert.Equal(new GuildMemberView("Recruta", 50, 2, false, false), read.Members[1]);

        var (action, text, text2, id) = GuildRequestMessage.Read(GuildRequestMessage.Write(GuildAction.Create, "Lobos", emblem, Guid.Empty));
        Assert.Equal((GuildAction.Create, "Lobos", emblem), (action, text, text2));

        var world = new MonsterWorld(new MonsterAttackResolver(new PlayerHealthRegistry(), new ManaRegistry(), new AbilityGaugeRegistry()), random: new FixedRandom(0.5));
        Guid member = Guid.NewGuid(), viewer = Guid.NewGuid();
        world.UpdatePresence(member, 1, 500, 575);
        world.UpdateIdentity(member, "Chefe", 1);
        world.UpdatePresence(viewer, 1, 520, 575);
        world.UpdateIdentity(viewer, "Outro", 1);
        world.UpdateGuild(member, "Lobos", emblem);
        var snapshot = new MonstersSnapshot([], [], null, Players: world.PlayersNear(viewer), GuildInvite: new PartyInviteView(member, "Chefe (Lobos)"));
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal(("Lobos", emblem), (back.Players!.Single().GuildName, back.Players!.Single().GuildEmblem));
        Assert.Equal("Chefe (Lobos)", back.GuildInvite!.Value.InviterName);
    }
}
