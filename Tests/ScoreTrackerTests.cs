using sts2swordart.Scoring;
using sts2swordart.Tracking;
using Xunit;

namespace sts2swordart.Tests;

public class ScoreTrackerTests
{
    private static ScoreTracker NewTracker() => new(RunScore.Empty);

    [Fact]
    public void 锻造取本场峰值_刃被打出后重新锻造不覆盖旧峰值()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        tracker.RecordForge(18m);
        tracker.RecordForge(26m);
        tracker.RecordForge(38m);
        // 刃打出去消失，重新锻造从头开始
        tracker.RecordForge(18m);

        tracker.EndCombat(floor: 3);

        Assert.Equal(38m, tracker.Score.Combats[0].PeakForge);
    }

    [Fact]
    public void 一刀等于多段与AOE之和()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        // 一张刃，2 段 × 3 个敌人
        tracker.AddBladeDamage(40m);
        tracker.AddBladeDamage(40m);
        tracker.AddBladeDamage(40m);
        tracker.AddBladeDamage(40m);
        tracker.AddBladeDamage(40m);
        tracker.AddBladeDamage(35m);

        var hit = tracker.FlushBladeHit();
        tracker.EndCombat(floor: 4);

        Assert.Equal(235m, hit);
        Assert.Equal(235m, tracker.Score.BestSingleHit);
    }

    [Fact]
    public void 小局伤害是本场所有刀之和()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        tracker.AddBladeDamage(31m);
        tracker.FlushBladeHit();
        tracker.AddBladeDamage(47m);
        tracker.FlushBladeHit();

        tracker.EndCombat(floor: 5);

        Assert.Equal(78m, tracker.Score.Combats[0].BladeDamage);
    }

    [Fact]
    public void 单刀纪录取全局最大值而非最后一刀()
    {
        var tracker = NewTracker();

        tracker.BeginCombat();
        tracker.AddBladeDamage(235m);
        tracker.FlushBladeHit();
        tracker.EndCombat(floor: 5);

        tracker.BeginCombat();
        tracker.AddBladeDamage(80m);
        tracker.FlushBladeHit();
        tracker.EndCombat(floor: 9);

        Assert.Equal(235m, tracker.Score.BestSingleHit);
    }

    [Fact]
    public void 倒地则本场积分打三折()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        tracker.RecordForge(38m);
        tracker.AddBladeDamage(78m);
        tracker.FlushBladeHit();
        tracker.MarkDied();

        tracker.EndCombat(floor: 12);

        // (38 + 78) × 0.3 = 34.8
        Assert.Equal(34.8m, tracker.Score.Combats[0].Score);
    }

    [Fact]
    public void 没倒地则不打折()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        tracker.RecordForge(38m);
        tracker.AddBladeDamage(78m);
        tracker.FlushBladeHit();

        tracker.EndCombat(floor: 12);

        Assert.Equal(116m, tracker.Score.Combats[0].Score);
    }

    [Fact]
    public void 倒地标记不会串到下一场()
    {
        var tracker = NewTracker();

        tracker.BeginCombat();
        tracker.MarkDied();
        tracker.EndCombat(floor: 3);

        tracker.BeginCombat();
        tracker.RecordForge(10m);
        tracker.EndCombat(floor: 4);

        Assert.True(tracker.Score.Combats[0].Died);
        Assert.False(tracker.Score.Combats[1].Died);
    }

    [Fact]
    public void 战斗被强行中断时未结算的一刀仍计入()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();

        tracker.AddBladeDamage(50m);
        // 没有 FlushBladeHit，直接结束（例如玩家死亡打断流程）
        tracker.EndCombat(floor: 7);

        Assert.Equal(50m, tracker.Score.Combats[0].BladeDamage);
        Assert.Equal(50m, tracker.Score.BestSingleHit);
    }

    [Fact]
    public void 战斗外掉血归零不产生记录()
    {
        var tracker = NewTracker();

        // 战斗已经结束了，此时事件/遗物/控制台让 HP 归零
        tracker.BeginCombat();
        tracker.RecordForge(20m);
        tracker.EndCombat(floor: 2);

        tracker.MarkDied();

        Assert.Equal(1, tracker.Score.CombatCount);
        Assert.False(tracker.Score.Combats[0].Died);
    }

    [Fact]
    public void 没进过战斗时结束不产生记录()
    {
        var tracker = NewTracker();

        tracker.EndCombat(floor: 1);

        Assert.Empty(tracker.Score.Combats);
    }

    [Fact]
    public void 零分战斗仍计入场次()
    {
        var tracker = NewTracker();
        tracker.BeginCombat();
        tracker.EndCombat(floor: 2);

        Assert.Equal(1, tracker.Score.CombatCount);
        Assert.Equal(0m, tracker.Score.Combats[0].Score);
    }

    [Fact]
    public void 从存档恢复后单刀纪录不会被清掉()
    {
        var loaded = new RunScore(
            new[] { new CombatRecord(3, 38m, 100m, false) },
            bestSingleHit: 235m);

        var tracker = new ScoreTracker(loaded);
        tracker.BeginCombat();
        tracker.AddBladeDamage(50m);
        tracker.FlushBladeHit();
        tracker.EndCombat(floor: 8);

        Assert.Equal(235m, tracker.Score.BestSingleHit);
        Assert.Equal(2, tracker.Score.CombatCount);
    }
}
