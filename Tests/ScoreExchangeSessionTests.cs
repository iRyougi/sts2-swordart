using sts2swordart.Net;
using Xunit;

namespace sts2swordart.Tests;

public sealed class ScoreExchangeSessionTests
{
    [Fact]
    public void PublishWhileDisconnectedCachesScoreWithoutSending()
    {
        var session = new ScoreExchangeSession();
        var sent = false;
        var mine = Entry(1, 240, isLocal: true);

        session.Publish(mine, canSend: false, _ => sent = true);

        Assert.False(sent);
        Assert.Equal(mine, Assert.Single(session.Snapshot()));
    }

    [Fact]
    public void PublishWhileConnectedCachesScoreAndSendsIt()
    {
        var session = new ScoreExchangeSession();
        ScoreEntry? sent = null;
        var mine = Entry(1, 240, isLocal: true);

        session.Publish(mine, canSend: true, entry => sent = entry);

        Assert.Equal(mine, sent);
        Assert.Equal(mine, Assert.Single(session.Snapshot()));
    }

    private static ScoreEntry Entry(ulong id, int total, bool isLocal) =>
        new(id, "Player", total, BestForge: 10, BestHit: 30, CombatCount: 2, isLocal);
}
