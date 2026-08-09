using System;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Persistence;

namespace sts2swordart.Tracking;

/// <summary>
/// 本地玩家 tracker 的持有者。负责按 run 绑定、读档、存档。
/// 本地玩家不是储君时永远返回 null——mod 完全不介入。
/// </summary>
public static class TrackerRegistry
{
    private static ScoreTracker? _tracker;
    private static ulong _seed;
    private static ulong _netId;

    /// <summary>当前 run 的 tracker，尚未绑定或本地玩家不是储君时为 null。</summary>
    public static ScoreTracker? Current => _tracker;

    /// <summary>
    /// 确保 tracker 已绑定到当前 run。储君才会返回实例。
    /// 幂等：同一个 run 反复调用只会绑定一次。
    /// </summary>
    public static ScoreTracker? Bind(IRunState? runState)
    {
        if (runState == null)
        {
            return null;
        }

        try
        {
            var me = GetLocalPlayer(runState);
            if (me == null || me.Character is not Regent)
            {
                return null;
            }

            var seed = runState.Rng.Seed;
            if (_tracker != null && _seed == seed && _netId == me.NetId)
            {
                return _tracker;
            }

            _seed = seed;
            _netId = me.NetId;
            _tracker = new ScoreTracker(ScoreStore.Load(seed, me.NetId));

            Log.Info($"[swordart] 已绑定本局统计 (seed={seed}, 已有 {_tracker.Score.CombatCount} 场记录)");
            return _tracker;
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 绑定统计失败: {e.Message}");
            return null;
        }
    }

    /// <summary>把当前成绩落盘。战斗结束时调用。</summary>
    public static void Persist()
    {
        if (_tracker == null)
        {
            return;
        }

        ScoreStore.Save(_seed, _netId, _tracker.Score);
    }

    /// <summary>这局彻底结束，清掉内存状态和 sidecar 文件。</summary>
    public static void Clear()
    {
        if (_tracker != null)
        {
            ScoreStore.Delete(_seed, _netId);
        }

        _tracker = null;
        _seed = 0;
        _netId = 0;
    }

    /// <summary>取本地玩家。多人下拿不到时返回 null 而不是抛异常。</summary>
    public static Player? GetLocalPlayer(IRunState runState)
    {
        try
        {
            return LocalContext.GetMe(runState);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
