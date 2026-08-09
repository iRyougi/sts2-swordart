using System;
using System.Collections.Generic;

namespace sts2swordart.Net;

/// <summary>Owns score snapshots independently from the current network connection.</summary>
public sealed class ScoreExchangeSession
{
    private readonly LeaderboardState _state = new();

    public event Action? Changed;

    public void Publish(ScoreEntry entry, bool canSend, Action<ScoreEntry> send)
    {
        _state.Upsert(entry);
        Changed?.Invoke();

        if (canSend)
        {
            send(entry);
        }
    }

    public void Receive(ScoreEntry entry)
    {
        _state.Upsert(entry);
        Changed?.Invoke();
    }

    public IReadOnlyList<ScoreEntry> Snapshot() => _state.Snapshot();

    public int Count => _state.Count;

    public void Clear()
    {
        _state.Clear();
        Changed?.Invoke();
    }
}
