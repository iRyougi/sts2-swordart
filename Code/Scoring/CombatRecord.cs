namespace sts2swordart.Scoring;

/// <summary>
/// 一场战斗（一个小局）的最终记录。不可变。
/// </summary>
/// <param name="Floor">这场战斗发生的层数，仅用于展示和调试。</param>
/// <param name="PeakForge">这场战斗里君王之刃伤害值到达过的峰值。没锻造过则为 0。</param>
/// <param name="BladeDamage">这场战斗里君王之刃打出造成的伤害总和。</param>
/// <param name="Died">这场战斗里玩家 HP 归零过（多人下被队友救起也算）。</param>
public sealed record CombatRecord(
    int Floor,
    decimal PeakForge,
    decimal BladeDamage,
    bool Died)
{
    /// <summary>小局积分 =（峰值锻造 + 刃伤害）×（倒地 ? 0.3 : 1）。</summary>
    public decimal Score =>
        (PeakForge + BladeDamage) * (Died ? ScoreRules.DeathMultiplier : 1m);
}
