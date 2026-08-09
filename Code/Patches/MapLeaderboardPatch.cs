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
                MapLeaderboardView.SetMode(__instance, visible: false, isMultiplayer: false);
                return;
            }

            var showPanel = MapLeaderboardModel.ShouldShow(runState.Players.Count);
            var isMultiplayer = ScoreExchange.IsMultiplayer(runState);
            MapLeaderboardView.SetMode(__instance, showPanel, isMultiplayer);
            if (!showPanel)
            {
                return;
            }

            TrackerRegistry.Bind(runState);
            var mine = ScoreEntryFactory.Build(runState);
            if (!isMultiplayer)
            {
                ScoreExchange.StopListening();
                MapLeaderboardView.RenderSolo(__instance, mine);
                return;
            }

            ScoreExchange.EnsureListening(runState);
            if (mine != null)
            {
                ScoreExchange.Broadcast(mine);
            }

            MapLeaderboardView.RenderMultiplayer(__instance);
        });
    }
}