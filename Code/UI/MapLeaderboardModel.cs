using System.Collections.Generic;
using System.Globalization;
using sts2swordart.Net;

namespace sts2swordart.Ui;

public static class MapLeaderboardModel
{
    public static bool ShouldShow(int playerCount) => playerCount > 0;

    public static string CreateSoloRow(ScoreEntry? entry, string label)
    {
        var total = entry?.Total ?? 0;
        return $"{label}    {total.ToString(CultureInfo.InvariantCulture)}";
    }

    public static IReadOnlyList<string> CreateRows(
        IReadOnlyList<ScoreEntry> ranking,
        string localPlayerSuffix)
    {
        var rows = new List<string>(ranking.Count);
        for (var i = 0; i < ranking.Count; i++)
        {
            var entry = ranking[i];
            var suffix = entry.IsLocal ? localPlayerSuffix : string.Empty;
            rows.Add(
                $"{i + 1}. {entry.PlayerName}{suffix}    " +
                entry.Total.ToString(CultureInfo.InvariantCulture));
        }

        return rows;
    }
}