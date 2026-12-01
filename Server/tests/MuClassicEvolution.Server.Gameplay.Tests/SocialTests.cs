using MuClassicEvolution.Server.Network;
using MuClassicEvolution.Server.Persistence;
using Xunit;

namespace MuClassicEvolution.Server.Gameplay.Tests;

/// <summary>Decisão #99 (Era 13c): lista de amigos e correio.</summary>
public class SocialTests
{
    [Fact]
    public void Letters_NeedSubjectAndText_WithinLimits()
    {
        Assert.NotNull(SocialRules.LetterProblem("", "oi"));
        Assert.NotNull(SocialRules.LetterProblem("Oi", " "));
        Assert.NotNull(SocialRules.LetterProblem(new string('a', SocialRules.SubjectMaxLength + 1), "oi"));
        Assert.NotNull(SocialRules.LetterProblem("Oi", new string('a', SocialRules.BodyMaxLength + 1)));
        Assert.Null(SocialRules.LetterProblem("Caça hoje", "Bora caçar em Devias às 21h?"));
    }

    [Fact]
    public void Messages_CarryFriendsLettersAndTheOpenOne()
    {
        var letterId = Guid.NewGuid();
        var sent = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var view = new SocialView([new FriendView("Amigo", 120, 2, true, "Devias")], [new LetterView(letterId, "Fulano", "Oi", sent, false)], letterId, "Texto da carta");
        var (ok, _, read) = SocialResponseMessage.Read(SocialResponseMessage.Write(true, "", view));
        Assert.True(ok);
        Assert.Equal(new FriendView("Amigo", 120, 2, true, "Devias"), read.Friends.Single());
        Assert.Equal(new LetterView(letterId, "Fulano", "Oi", sent, false), read.Letters.Single());
        Assert.Equal((letterId, "Texto da carta"), (read.OpenLetter, read.OpenBody));

        var (action, text, text2, _) = SocialRequestMessage.Read(SocialRequestMessage.Write(SocialAction.SendLetter, "Amigo", "Oi\nTudo bem?", Guid.Empty));
        Assert.Equal((SocialAction.SendLetter, "Amigo", "Oi\nTudo bem?"), (action, text, text2));

        var snapshot = new MonstersSnapshot([], [], null, FriendInvite: new PartyInviteView(Guid.Empty, "Fulano"), UnreadLetters: 3);
        var (_, _, back, _, _) = MonstersResponseMessage.Read(MonstersResponseMessage.Write(true, "", snapshot, 1, 1));
        Assert.Equal(("Fulano", 3), (back.FriendInvite!.Value.InviterName, back.UnreadLetters));
    }
}
