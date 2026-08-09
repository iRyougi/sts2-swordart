using System.Collections.Generic;
using sts2swordart.Scoring;
using Xunit;

namespace sts2swordart.Tests;

public class RunScoreTests
{
    [Fact]
    public void 空成绩各项都是零()
    {
        var score = RunScore.Empty;

        Assert.Equal(0, score.CombatCount);
        Assert.Equal(0m, score.BestForge);
        Assert.Equal(0m, score.BestSingleHit);
        Assert.Equal(0m, score.BonusScore);
        Assert.Equal(0m, score.Total);
    }

    [Fact]
    public void 最大锻造层数取所有小局峰值里的最高点()
    {
        var score = new RunScore(
            new List<CombatRecord>
            {
                new(3, 18m, 31m, false),
                new(7, 38m, 88m, false),
                new(12, 26m, 120m, false),
            },
            bestSingleHit: 235m);

        Assert.Equal(38m, score.BestForge);
    }

    [Fact]
    public void 奖励积分等于最大锻造加单刀最高乘十()
    {
        var score = new RunScore(
            new List<CombatRecord> { new(7, 38m, 88m, false) },
            bestSingleHit: 235m);

        // (38 + 235) × 10
        Assert.Equal(2730m, score.BonusScore);
    }

    [Fact]
    public void 总分等于奖励分加所有小局分()
    {
        var score = new RunScore(
            new List<CombatRecord>
            {
                new(3, 18m, 31m, false),   // 49
                new(7, 38m, 88m, false),   // 126
                new(12, 26m, 120m, true),  // (26+120) × 0.3 = 43.8
            },
            bestSingleHit: 235m);

        Assert.Equal(218.8m, score.CombatScore);
        Assert.Equal(2730m, score.BonusScore);
        Assert.Equal(2948.8m, score.Total);
    }

    [Fact]
    public void 追加战斗返回新实例且不改动原实例()
    {
        var original = new RunScore(
            new List<CombatRecord> { new(3, 18m, 31m, false) },
            bestSingleHit: 31m);

        var updated = original.WithCombat(new CombatRecord(7, 38m, 88m, false), bestSingleHit: 88m);

        Assert.Equal(1, original.CombatCount);
        Assert.Equal(31m, original.BestSingleHit);
        Assert.Equal(2, updated.CombatCount);
        Assert.Equal(88m, updated.BestSingleHit);
    }

    [Fact]
    public void 追加战斗时单刀纪录只增不减()
    {
        var original = new RunScore(
            new List<CombatRecord> { new(3, 18m, 235m, false) },
            bestSingleHit: 235m);

        var updated = original.WithCombat(new CombatRecord(7, 38m, 50m, false), bestSingleHit: 50m);

        Assert.Equal(235m, updated.BestSingleHit);
    }
}
