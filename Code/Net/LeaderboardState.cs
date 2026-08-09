using System.Collections.Generic;
using System.Linq;

namespace sts2swordart.Net;

/// <summary>Stores the latest score snapshot for each contestant in the current run.</summary>
public sealed class LeaderboardState
{
    private readonly Dictionary<ulong, ScoreEntry> _entries = new();

    public void Upsert(ScoreEntry entry)
    {
        _entries[entry.NetId] = entry;
    }

    public IReadOnlyList<ScoreEntry> Snapshot()
    {
        return _entries.Values
            .OrderByDescending(entry => entry.Total)
            .ThenByDescending(entry => entry.BestHit)
            .ToList();
    }

    public int Count => _entries.Count;

    public void Clear()
    {
        _entries.Clear();
    }
}
