using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using sts2swordart.Tracking;

namespace sts2swordart.Patches;

/// <summary>
/// 每次锻造后记录君王之刃的当前伤害值，取本场峰值。
///
/// 时机说明：ForgeCmd 在调用这个 Hook 之前已经把伤害加到刃上了，
/// 所以这里读到的就是锻造完成后的值。
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterForge))]
public static class ForgePatch
{
    [HarmonyPrefix]
    public static void Prefix(ICombatState combatState, decimal amount, Player forger, AbstractModel? source)
    {
        PatchGuard.Run("锻造", () =>
        {
            if (!LocalContext.IsMe(forger))
            {
                return;
            }

            var tracker = TrackerRegistry.Current;
            if (tracker == null)
            {
                return;
            }

            tracker.RecordForge(GetHighestBladeDamage(forger));
        });
    }

    /// <summary>取该玩家场上所有君王之刃里伤害最高的那个值。</summary>
    private static decimal GetHighestBladeDamage(Player player)
    {
        var cards = player.PlayerCombatState?.AllCards;
        if (cards == null)
        {
            return 0m;
        }

        var highest = 0m;
        foreach (var blade in cards.OfType<SovereignBlade>())
        {
            if (blade.IsDupe)
            {
                continue;
            }

            var damage = blade.DynamicVars.Damage.BaseValue;
            if (damage > highest)
            {
                highest = damage;
            }
        }

        return highest;
    }
}
