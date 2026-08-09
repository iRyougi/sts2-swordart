using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace sts2swordart.Net;

/// <summary>
/// 多人下交换各自的成绩。每个客户端只统计自己，结算时广播一次，
/// 等一小会儿收齐队友的，拼成排行榜。
///
/// 收不齐也不阻塞：超时后有几个算几个。
/// </summary>
public static class ScoreExchange
{
    /// <summary>等待队友成绩的最长时间。超时就用已收到的渲染。</summary>
    private const int CollectTimeoutMs = 2000;

    private const int PollIntervalMs = 100;

    private static readonly Dictionary<ulong, ScoreEntry> _received = new();

    /// <summary>已经挂上接收器的那个 NetService。退回主菜单再开局会换新实例，靠它判断要不要重新注册。</summary>
    private static INetGameService? _listeningTo;

    /// <summary>注册接收器。幂等，整局都保持监听，免得队友比自己先发。</summary>
    public static void EnsureListening()
    {
        var netService = GetNetService();
        if (netService == null || ReferenceEquals(netService, _listeningTo))
        {
            return;
        }

        // 换了一局：旧的先摘掉，成绩也清空，别把上一局的数据带进来。
        StopListening();

        netService.RegisterMessageHandler<SwordArtScoreMessage>(OnReceived);
        _listeningTo = netService;
        Log.Info("[swordart] 已开始监听队友成绩");
    }

    public static void StopListening()
    {
        if (_listeningTo == null)
        {
            _received.Clear();
            return;
        }

        try
        {
            _listeningTo.UnregisterMessageHandler<SwordArtScoreMessage>(OnReceived);
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 注销消息接收器失败: {e.Message}");
        }

        _listeningTo = null;
        _received.Clear();
    }

    /// <summary>把自己的成绩广播出去。</summary>
    public static void Broadcast(ScoreEntry entry)
    {
        var netService = GetNetService();
        if (netService == null)
        {
            return;
        }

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
            Log.Warn($"[swordart] 广播成绩失败: {e.Message}");
        }
    }

    /// <summary>
    /// 等待收齐 <paramref name="expectedCount"/> 份成绩，或超时。
    /// 返回按总分从高到低排好的榜单。
    /// </summary>
    /// <param name="mine">本地玩家的成绩。本地玩家不是储君时为 null——他不参赛，但照样能看榜。</param>
    /// <param name="expectedCount">这局里储君玩家的数量。</param>
    public static async Task<IReadOnlyList<ScoreEntry>> CollectAsync(ScoreEntry? mine, int expectedCount)
    {
        if (mine != null)
        {
            _received[mine.NetId] = mine;
        }

        var waited = 0;
        while (_received.Count < expectedCount && waited < CollectTimeoutMs)
        {
            await Task.Delay(PollIntervalMs);
            waited += PollIntervalMs;
        }

        if (_received.Count < expectedCount)
        {
            Log.Warn($"[swordart] 只收到 {_received.Count}/{expectedCount} 份成绩，按已有的出榜");
        }

        return _received.Values
            .OrderByDescending(e => e.Total)
            .ThenByDescending(e => e.BestHit)
            .ToList();
    }

    /// <summary>当前 run 是不是多人局。</summary>
    public static bool IsMultiplayer(IRunState? runState)
    {
        return runState != null && runState.Players.Count > 1;
    }

    private static void OnReceived(SwordArtScoreMessage message, ulong senderId)
    {
        try
        {
            _received[message.NetId] = new ScoreEntry(
                message.NetId,
                message.PlayerName,
                message.Total,
                message.BestForge,
                message.BestHit,
                message.CombatCount,
                IsLocal: false);
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 处理队友成绩失败: {e.Message}");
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
