using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Net;
using sts2swordart.Tracking;

namespace sts2swordart.Patches;

/// <summary>战斗开始：绑定 tracker 并起一个新的小局。</summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
public static class BeforeCombatStartPatch
{
    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ICombatState? combatState)
    {
        PatchGuard.Run("战斗开始", () =>
        {
            // 非储君玩家自己不计分，但要能看到队友的排行榜，所以照样监听。
            if (ScoreExchange.IsMultiplayer(runState))
            {
                ScoreExchange.EnsureListening();
            }

            TrackerRegistry.Bind(runState)?.BeginCombat();
        });
    }
}

/// <summary>战斗结束：沉淀本场记录并落盘。</summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
public static class AfterCombatEndPatch
{
    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ICombatState? combatState, CombatRoom room)
    {
        PatchGuard.Run("战斗结束", () =>
        {
            var tracker = TrackerRegistry.Current;
            if (tracker == null)
            {
                return;
            }

            tracker.EndCombat(runState.TotalFloor);
            TrackerRegistry.Persist();
        });
    }
}
