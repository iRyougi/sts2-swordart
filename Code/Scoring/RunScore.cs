using System.Collections.Generic;
using System.Linq;

namespace sts2swordart.Scoring;

/// <summary>
/// 一个玩家整局的锻刀大赛成绩。不可变——每次战斗结束产生一个新实例。
/// </summary>
public sealed class RunScore
{
    public static readonly RunScore Empty = new(new List<CombatRecord>(), 0m);

    private readonly IReadOnlyList<CombatRecord> _combats;

    public RunScore(IReadOnlyList<CombatRecord> combats, decimal bestSingleHit)
    {
        _combats = combats;
        BestSingleHit = bestSingleHit;
    }

    /// <summary>所有战斗记录，按发生顺序。</summary>
    public IReadOnlyList<CombatRecord> Combats => _combats;

    /// <summary>单次打出君王之刃造成的伤害之和的全局最大值（多段、AOE 计为一刀）。</summary>
    public decimal BestSingleHit { get; }

    /// <summary>发生过战斗的场次。0 分的战斗照样计入。</summary>
    public int CombatCount => _combats.Count;

    /// <summary>全局最大锻造层数：所有小局峰值里的最高点。</summary>
    public decimal BestForge => _combats.Count == 0 ? 0m : _combats.Max(c => c.PeakForge);

    /// <summary>奖励积分 =（最大锻造层数 + 单刀最高伤害）× 10。</summary>
    public decimal BonusScore => (BestForge + BestSingleHit) * ScoreRules.BonusMultiplier;

    /// <summary>所有小局积分之和（含倒地打折）。</summary>
    public decimal CombatScore => _combats.Sum(c => c.Score);

    /// <summary>总积分 = 奖励积分 + 小局积分之和。</summary>
    public decimal Total => BonusScore + CombatScore;

    /// <summary>追加一场战斗，返回新实例。</summary>
    public RunScore WithCombat(CombatRecord record, decimal bestSingleHit)
    {
        var combats = new List<CombatRecord>(_combats.Count + 1);
        combats.AddRange(_combats);
        combats.Add(record);
        return new RunScore(combats, bestSingleHit > BestSingleHit ? bestSingleHit : BestSingleHit);
    }
}
