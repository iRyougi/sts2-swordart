using System;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using sts2swordart.Tracking;

namespace sts2swordart.Net;

public static class ScoreEntryFactory
{
    public static ScoreEntry? Build(
        IRunState runState,
        Player? localPlayer = null,
        bool finalizeActiveCombat = false)
    {
        var tracker = TrackerRegistry.Current;
        if (tracker == null)
        {
            return null;
        }

        if (finalizeActiveCombat && tracker.InCombat)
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
            ToDisplay(score.Total),
            ToDisplay(score.BestForge),
            ToDisplay(score.BestSingleHit),
            score.CombatCount,
            IsLocal: true);
    }

    private static int ToDisplay(decimal value) =>
        (int)Math.Round(value, MidpointRounding.AwayFromZero);
}