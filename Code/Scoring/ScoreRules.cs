namespace sts2swordart.Scoring;

/// <summary>
/// 锻刀大赛的计分常量。改数值只需要动这里。
/// </summary>
public static class ScoreRules
{
    /// <summary>这场战斗里 HP 归零过，本场积分乘以这个系数。</summary>
    public const decimal DeathMultiplier = 0.3m;

    /// <summary>奖励积分 =（全局最大锻造层数 + 单刀最高伤害）× 这个倍率。</summary>
    public const decimal BonusMultiplier = 10m;
}
