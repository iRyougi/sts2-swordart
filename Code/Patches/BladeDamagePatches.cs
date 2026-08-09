using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using sts2swordart.Tracking;

namespace sts2swordart.Patches;

/// <summary>
/// 累加君王之刃造成的伤害。多段攻击和 AOE 会分多次进来，
/// 先攒进 pending，等这张牌打完（AfterCardPlayed）再合成"一刀"。
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDamageGiven))]
public static class BladeDamageGivenPatch
{
    [HarmonyPrefix]
    public static void Prefix(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Creature? dealer,
        DamageResult results,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        PatchGuard.Run("君王之刃伤害", () =>
        {
            if (cardSource is not SovereignBlade || !LocalContext.IsMe(dealer))
            {
                return;
            }

            // TotalDamage = 被格挡的 + 未格挡的。用它而不是 UnblockedDamage，
            // 这样"这一刀多狠"不会因为敌人有护甲就缩水。
            TrackerRegistry.Current?.AddBladeDamage(results.TotalDamage);
        });
    }
}

/// <summary>
/// 一张君王之刃打完，结算这一刀：计入本场总伤害并刷新单刀纪录。
/// Replay 之类的重复打出会各自产生独立的 CardPlay，因此各算一刀。
/// </summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
public static class BladeCardPlayedPatch
{
    [HarmonyPrefix]
    public static void Prefix(ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        PatchGuard.Run("君王之刃结算", () =>
        {
            if (cardPlay.Card is not SovereignBlade || !LocalContext.IsMe(cardPlay.Player))
            {
                return;
            }

            TrackerRegistry.Current?.FlushBladeHit();
        });
    }
}

/// <summary>本地玩家 HP 归零：本场积分要打三折。多人下被队友救起来也照样算。</summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCurrentHpChanged))]
public static class PlayerDownedPatch
{
    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ICombatState? combatState, Creature creature, decimal delta)
    {
        PatchGuard.Run("倒地判定", () =>
        {
            if (creature.CurrentHp > 0 || !LocalContext.IsMe(creature))
            {
                return;
            }

            TrackerRegistry.Current?.MarkDied();
        });
    }
}
