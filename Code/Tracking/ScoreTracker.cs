using sts2swordart.Scoring;

namespace sts2swordart.Tracking;

/// <summary>
/// 本局的统计状态机。只统计本地玩家。
///
/// 生命周期：BeginCombat → (RecordForge / AddBladeDamage / FlushBladeHit / MarkDied)* → EndCombat
/// 完成的战斗沉淀进不可变的 <see cref="Score"/>。
/// </summary>
public sealed class ScoreTracker
{
    private decimal _peakForge;
    private decimal _bladeDamage;
    private decimal _pendingHit;
    private decimal _bestSingleHit;
    private bool _died;
    private bool _inCombat;

    public ScoreTracker(RunScore initial)
    {
        Score = initial;
        _bestSingleHit = initial.BestSingleHit;
    }

    /// <summary>已完成战斗的累计成绩。</summary>
    public RunScore Score { get; private set; }

    /// <summary>本场战斗是否已经有过统计动作（决定要不要落一条记录）。</summary>
    public bool InCombat => _inCombat;

    public void BeginCombat()
    {
        _peakForge = 0m;
        _bladeDamage = 0m;
        _pendingHit = 0m;
        _died = false;
        _inCombat = true;
    }

    /// <summary>记录一次锻造后君王之刃的当前伤害值，取峰值。</summary>
    public void RecordForge(decimal bladeDamageValue)
    {
        if (!_inCombat)
        {
            BeginCombat();
        }

        if (bladeDamageValue > _peakForge)
        {
            _peakForge = bladeDamageValue;
        }
    }

    /// <summary>累加君王之刃的一次伤害结算（同一刀的多段/多目标会多次调用）。</summary>
    public void AddBladeDamage(decimal amount)
    {
        if (amount <= 0m)
        {
            return;
        }

        if (!_inCombat)
        {
            BeginCombat();
        }

        _pendingHit += amount;
    }

    /// <summary>
    /// 一张君王之刃打完，结算"这一刀"：计入本场总伤害，并刷新单刀纪录。
    /// 多段和 AOE 在此之前已经累加进 pending，合起来算一刀。
    /// </summary>
    /// <returns>这一刀的总伤害。</returns>
    public decimal FlushBladeHit()
    {
        var hit = _pendingHit;
        _pendingHit = 0m;

        if (hit <= 0m)
        {
            return 0m;
        }

        _bladeDamage += hit;

        if (hit > _bestSingleHit)
        {
            _bestSingleHit = hit;
        }

        return hit;
    }

    /// <summary>
    /// 本场战斗 HP 归零过。
    ///
    /// 战斗外掉血归零（事件、遗物、控制台 die）不算任何一场战斗，直接忽略——
    /// 否则会凭空多记一场 0 分战斗，把"战斗场次"顶高。
    /// </summary>
    public void MarkDied()
    {
        if (!_inCombat)
        {
            return;
        }

        _died = true;
    }

    /// <summary>
    /// 战斗结束，把本场沉淀成一条记录。没进过战斗则什么都不做。
    /// </summary>
    /// <param name="floor">当前层数，仅用于记录。</param>
    public void EndCombat(int floor)
    {
        if (!_inCombat)
        {
            return;
        }

        // 正常流程下 AfterCardPlayed 已经 flush 过；这里兜底，防止战斗被强行中断时漏掉最后一刀。
        FlushBladeHit();

        var record = new CombatRecord(floor, _peakForge, _bladeDamage, _died);
        Score = Score.WithCombat(record, _bestSingleHit);

        _inCombat = false;
    }
}
