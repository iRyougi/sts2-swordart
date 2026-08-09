using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Net;
using sts2swordart.Tracking;
using sts2swordart.Ui;

namespace sts2swordart.Patches;

[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen._Ready))]
public static class MapScreenReadyPatch
{
    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        PatchGuard.Run("create map leaderboard", () =>
            MapLeaderboardView.EnsureCreated(__instance));
    }
}

[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
public static class MapScreenOpenPatch
{
    private static readonly FieldInfo? _runStateField =
        AccessTools.Field(typeof(NMapScreen), "_runState");

    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        PatchGuard.Run("refresh map leaderboard", () =>
        {
            if (_runStateField?.GetValue(__instance) is not RunState runState)
            {
                MapLeaderboardView.SetVisible(__instance, false);
                return;
            }

            var isMultiplayer = MapLeaderboardModel.ShouldShow(runState.Players.Count);
            MapLeaderboardView.SetVisible(__instance, isMultiplayer);
            if (!isMultiplayer)
            {
                return;
            }

            ScoreExchange.EnsureListening(runState);
            TrackerRegistry.Bind(runState);
            var mine = ScoreEntryFactory.Build(runState);
            if (mine != null)
            {
                ScoreExchange.Broadcast(mine);
            }

            MapLeaderboardView.Render(__instance);
        });
    }
}