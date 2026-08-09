using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Net;
using sts2swordart.Tracking;
using sts2swordart.Ui;

namespace sts2swordart.Patches;

/// <summary>
/// 在结算界面自带的分数行之后追加锻刀大赛的成绩。
///
/// 做法是把原方法返回的 Task 包一层：先 await 游戏自己的行播完，再播我们的，
/// 这样顺序和动画节奏都跟原生一致。
/// </summary>
[HarmonyPatch(typeof(NGameOverScreen), "AnimateScoreLines")]
public static class GameOverScreenPatch
{
    private const string ScoreLineContainerPath = "%ScoreLineContainer";

    // 结算界面自己持有 run state 和本地玩家，比全局查找可靠。RunManager 没有公开的 RunState。
    private static readonly FieldInfo? _runStateField =
        AccessTools.Field(typeof(NGameOverScreen), "_runState");

    private static readonly FieldInfo? _localPlayerField =
        AccessTools.Field(typeof(NGameOverScreen), "_localPlayer");

    [HarmonyPostfix]
    public static void Postfix(NGameOverScreen __instance, ref Task __result)
    {
        var original = __result;
        __result = AppendAsync(__instance, original);
    }

    private static async Task AppendAsync(NGameOverScreen screen, Task original)
    {
        await original;

        try
        {
            await Append(screen);
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 结算界面渲染失败（已忽略）: {e}");
        }
        finally
        {
            // 这局到此为止：清掉内存状态和 sidecar 文件。
            TrackerRegistry.Clear();
            ScoreExchange.StopListening();
        }
    }

    private static async Task Append(NGameOverScreen screen)
    {
        if (_runStateField?.GetValue(screen) is not RunState runState)
        {
            Log.Warn("[swordart] 取不到结算界面的 run state，跳过");
            return;
        }

        var container = screen.GetNodeOrNull<GridContainer>(ScoreLineContainerPath);
        if (container == null)
        {
            Log.Warn("[swordart] 找不到结算界面的分数行容器，跳过");
            return;
        }

        var mine = BuildLocalEntry(runState, _localPlayerField?.GetValue(screen) as Player);

        if (!ScoreExchange.IsMultiplayer(runState))
        {
            // 单人：本地玩家不是储君就完全不介入。
            if (mine != null)
            {
                await ScoreLineWriter.WriteSolo(container, mine);
            }

            return;
        }

        if (mine != null)
        {
            ScoreExchange.Broadcast(mine);
        }

        var contestants = runState.Players.Count(p => p.Character is Regent);
        var ranking = await ScoreExchange.CollectAsync(mine, contestants);

        if (ranking.Count > 0)
        {
            await ScoreLineWriter.WriteLeaderboard(container, ranking);
        }
    }

    /// <summary>本地玩家的成绩。不是储君则为 null。</summary>
    private static ScoreEntry? BuildLocalEntry(IRunState runState, Player? localPlayer)
    {
        var tracker = TrackerRegistry.Current;
        if (tracker == null)
        {
            return null;
        }

        // run 因为死亡结束时，最后一场战斗可能还没走到 AfterCombatEnd，这里兜底收尾。
        if (tracker.InCombat)
        {
            tracker.EndCombat(runState.TotalFloor);
        }

        var me = localPlayer ?? TrackerRegistry.GetLocalPlayer(runState);
        if (me == null)
        {
            return null;
        }

        var score = tracker.Score;
        return new ScoreEntry(
            me.NetId,
            me.Creature.Name,
            ScoreLineWriter.ToDisplay(score.Total),
            ScoreLineWriter.ToDisplay(score.BestForge),
            ScoreLineWriter.ToDisplay(score.BestSingleHit),
            score.CombatCount,
            IsLocal: true);
    }
}
