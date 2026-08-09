using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Net;
using sts2swordart.Tracking;

namespace sts2swordart.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
public static class BeforeCombatStartPatch
{
    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ICombatState? combatState)
    {
        PatchGuard.Run("combat start", () =>
        {
            if (ScoreExchange.IsMultiplayer(runState))
            {
                ScoreExchange.EnsureListening(runState);
            }

            TrackerRegistry.Bind(runState)?.BeginCombat();
        });
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
public static class AfterCombatEndPatch
{
    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ICombatState? combatState, CombatRoom room)
    {
        PatchGuard.Run("combat end", () =>
        {
            var tracker = TrackerRegistry.Current;
            if (tracker == null)
            {
                return;
            }

            tracker.EndCombat(runState.TotalFloor);
            TrackerRegistry.Persist();

            if (!ScoreExchange.IsMultiplayer(runState))
            {
                return;
            }

            var mine = ScoreEntryFactory.Build(runState);
            if (mine != null)
            {
                ScoreExchange.Broadcast(mine);
            }
        });
    }
}