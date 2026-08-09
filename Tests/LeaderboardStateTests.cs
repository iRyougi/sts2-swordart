using sts2swordart.Net;
using Xunit;

namespace sts2swordart.Tests;

public sealed class LeaderboardStateTests
{
    [Fact]
    public void NewSnapshotForSamePlayerReplacesPreviousScore()
    {
        var state = new LeaderboardState();
        state.Upsert(Entry(10, "Alice", 120, 30));

        state.Upsert(Entry(10, "Alice", 340, 80));

        var only = Assert.Single(state.Snapshot());
        Assert.Equal(340, only.Total);
        Assert.Equal(80, only.BestHit);
    }

    [Fact]
    public void SnapshotSortsByTotalThenBestHitDescending()
    {
        var state = new LeaderboardState();
        state.Upsert(Entry(1, "Low", 100, 90));
        state.Upsert(Entry(2, "TieLowHit", 200, 20));
        state.Upsert(Entry(3, "TieHighHit", 200, 70));

        var ranking = state.Snapshot();

        Assert.Collection(
            ranking,
            entry => Assert.Equal(3UL, entry.NetId),
            entry => Assert.Equal(2UL, entry.NetId),
            entry => Assert.Equal(1UL, entry.NetId));
    }

    [Fact]
    public void ClearRemovesSnapshotsFromPreviousRun()
    {
        var state = new LeaderboardState();
        state.Upsert(Entry(1, "Alice", 100, 50));

        state.Clear();

        Assert.Empty(state.Snapshot());
    }

    private static ScoreEntry Entry(ulong id, string name, int total, int bestHit) =>
        new(id, name, total, BestForge: 0, bestHit, CombatCount: 1, IsLocal: false);
}
