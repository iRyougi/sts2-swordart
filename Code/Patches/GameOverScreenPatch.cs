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

[HarmonyPatch(typeof(NGameOverScreen), "AnimateScoreLines")]
public static class GameOverScreenPatch
{
    private const string ScoreLineContainerPath = "%ScoreLineContainer";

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
            Log.Warn($"[swordart] Failed to render game-over score: {e}");
        }
        finally
        {
            TrackerRegistry.Clear();
            ScoreExchange.StopListening();
        }
    }

    private static async Task Append(NGameOverScreen screen)
    {
        if (_runStateField?.GetValue(screen) is not RunState runState)
        {
            Log.Warn("[swordart] Game-over run state was unavailable");
            return;
        }

        var container = screen.GetNodeOrNull<GridContainer>(ScoreLineContainerPath);
        if (container == null)
        {
            Log.Warn("[swordart] Game-over score container was unavailable");
            return;
        }

        var mine = ScoreEntryFactory.Build(
            runState,
            _localPlayerField?.GetValue(screen) as Player,
            finalizeActiveCombat: true);

        if (!ScoreExchange.IsMultiplayer(runState))
        {
            if (mine != null)
            {
                await ScoreLineWriter.WriteSolo(container, mine);
            }

            return;
        }

        var contestants = runState.Players.Count(player => player.Character is Regent);
        var ranking = await ScoreExchange.CollectAsync(mine, contestants);
        if (ranking.Count > 0)
        {
            await ScoreLineWriter.WriteLeaderboard(container, ranking);
        }
    }
}