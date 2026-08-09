using System.Collections.Generic;
using sts2swordart.Net;
using sts2swordart.Ui;
using Xunit;

namespace sts2swordart.Tests;

public sealed class MapLeaderboardModelTests
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    public void VisibilityRequiresMultiplePlayers(int playerCount, bool expected)
    {
        Assert.Equal(expected, MapLeaderboardModel.ShouldShow(playerCount));
    }

    [Fact]
    public void RowsIncludeRankScoreAndProvidedLocalMarker()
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
}
