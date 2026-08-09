using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace sts2swordart.Net;

/// <summary>
/// Exchanges the latest score snapshot for every contestant and keeps the cache alive
/// when the multiplayer transport disconnects before the game-over screen opens.
/// </summary>
public static class ScoreExchange
{
    private const int CollectTimeoutMs = 2000;
    private const int PollIntervalMs = 100;

    private static readonly ScoreExchangeSession _session = new();
    private static INetGameService? _listeningTo;
    private static ulong? _runSeed;

    public static event Action? RankingChanged
    {
        add => _session.Changed += value;
        remove => _session.Changed -= value;
    }

    public static IReadOnlyList<ScoreEntry> CurrentRanking => _session.Snapshot();

    public static void EnsureListening(IRunState runState)
    {
        var runSeed = runState.Rng.Seed;
        if (_runSeed != runSeed)
        {
            _session.Clear();
            _runSeed = runSeed;
        }

        var netService = GetNetService();
        if (netService == null || ReferenceEquals(netService, _listeningTo))
        {
            return;
        }

        DetachListener();
        netService.RegisterMessageHandler<SwordArtScoreMessage>(OnReceived);
        _listeningTo = netService;
        Log.Info("[swordart] Listening for teammate score snapshots");
    }

    public static void StopListening()
    {
        DetachListener();
        _runSeed = null;
        _session.Clear();
    }

    public static void Broadcast(ScoreEntry entry)
    {
        var netService = GetNetService();
        _session.Publish(entry, netService?.IsConnected == true, score => Send(netService!, score));
    }

    public static async Task<IReadOnlyList<ScoreEntry>> CollectAsync(
        ScoreEntry? mine,
        int expectedCount)
    {
        if (mine != null)
        {
            Broadcast(mine);
        }

        var netService = GetNetService();
        var waited = 0;
        while (_session.Count < expectedCount &&
               netService?.IsConnected == true &&
               waited < CollectTimeoutMs)
        {
            await Task.Delay(PollIntervalMs);
            waited += PollIntervalMs;
        }

        if (_session.Count < expectedCount)
        {
            Log.Warn(
                $"[swordart] Only received {_session.Count}/{expectedCount} scores; using cached ranking");
        }

        return _session.Snapshot();
    }

    public static bool IsMultiplayer(IRunState? runState)
    {
        return runState != null && runState.Players.Count > 1;
    }

    private static void DetachListener()
    {
        if (_listeningTo == null)
        {
            return;
        }

        try
        {
            _listeningTo.UnregisterMessageHandler<SwordArtScoreMessage>(OnReceived);
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] Failed to unregister score handler: {e.Message}");
        }

        _listeningTo = null;
    }

    private static void Send(INetGameService netService, ScoreEntry entry)
    {
        try
        {
            netService.SendMessage(new SwordArtScoreMessage
            {
                NetId = entry.NetId,
                PlayerName = entry.PlayerName,
                Total = entry.Total,
                BestForge = entry.BestForge,
                BestHit = entry.BestHit,
                CombatCount = entry.CombatCount,
            });
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] Failed to broadcast score: {e.Message}");
        }
    }

    private static void OnReceived(SwordArtScoreMessage message, ulong senderId)
    {
        try
        {
            _session.Receive(new ScoreEntry(
                message.NetId,
                message.PlayerName,
                message.Total,
                message.BestForge,
                message.BestHit,
                message.CombatCount,
                IsLocal: false));
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] Failed to process teammate score: {e.Message}");
        }
    }

    private static INetGameService? GetNetService()
    {
        try
        {
            return RunManager.Instance?.NetService;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
