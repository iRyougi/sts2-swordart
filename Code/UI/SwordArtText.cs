using System;
using Godot;

namespace sts2swordart.Ui;

/// <summary>
/// 面板文案。只有几行字，不值得走游戏的本地化表，按当前语言直接给。
/// </summary>
public static class SwordArtText
{
    private static bool IsChinese
    {
        get
        {
            try
            {
                return TranslationServer.GetLocale().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public static string TotalScore => IsChinese ? "锻刀大赛 总积分" : "Sword Contest Score";

    public static string BestForge => IsChinese ? "最大锻造层数" : "Peak Forge";

    public static string BestHit => IsChinese ? "单刀最高伤害" : "Best Blade Hit";

    public static string CombatCount => IsChinese ? "战斗场次" : "Combats";

    public static string LeaderboardTitle => IsChinese ? "锻刀大赛 排行榜" : "Sword Contest Ranking";

    /// <summary>排行榜某一行的名字，例如 "1. Ryougi"。本地玩家加个标记。</summary>
    public static string RankLabel(int rank, string playerName, bool isLocal)
    {
        var suffix = isLocal ? (IsChinese ? "（你）" : " (you)") : string.Empty;
        return $"{rank}. {playerName}{suffix}";
    }
}
