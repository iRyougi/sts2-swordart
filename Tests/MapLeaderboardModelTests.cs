using System.Collections.Generic;
using sts2swordart.Net;
using sts2swordart.Ui;
using Xunit;

namespace sts2swordart.Tests;

public sealed class MapLeaderboardModelTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void MapScorePanelShowsForAnyActiveRun(int playerCount, bool expected)
    {
        Assert.Equal(expected, MapLeaderboardModel.ShouldShow(playerCount));
    }

    [Fact]
    public void MultiplayerRowsIncludeRankScoreAndProvidedLocalMarker()
    {
        var entries = new List<ScoreEntry>
        {
            new(7, "Alice", 321, 20, 40, 2, IsLocal: true),
            new(9, "Bob", 123, 10, 30, 2, IsLocal: false),
        };

        var rows = MapLeaderboardModel.CreateRows(entries, " (you)");

        Assert.Collection(
            rows,
            row => Assert.Equal("1. Alice (you)    321", row),
            row => Assert.Equal("2. Bob    123", row));
    }

    [Fact]
    public void SoloRowShowsOnlyLabelAndCurrentTotal()
    {
        var entry = new ScoreEntry(
            7,
            "Alice",
            321,
            BestForge: 20,
            BestHit: 40,
            CombatCount: 2,
            IsLocal: true);

        var row = MapLeaderboardModel.CreateSoloRow(entry, "当前总分");

        Assert.Equal("当前总分    321", row);
        Assert.DoesNotContain("Alice", row);
        Assert.DoesNotContain("1.", row);
    }
}
