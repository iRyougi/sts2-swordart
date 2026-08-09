using System;
using Godot;

namespace sts2swordart.Ui;

public static class SwordArtText
{
    private static bool IsChinese
    {
        get
        {
            try
            {
                return TranslationServer.GetLocale().StartsWith(
                    "zh",
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public static string TotalScore => IsChinese ? "锻刃大赛 总积分" : "Sword Contest Score";

    public static string CurrentScore => IsChinese ? "当前总分" : "Current Score";

    public static string BestForge => IsChinese ? "最大锻造层数" : "Peak Forge";

    public static string BestHit => IsChinese ? "单刀最高伤害" : "Best Blade Hit";

    public static string CombatCount => IsChinese ? "战斗场次" : "Combats";

    public static string LeaderboardTitle => IsChinese ? "锻刃大赛 排行榜" : "Sword Contest Ranking";

    public static string LocalPlayerSuffix => IsChinese ? "（你）" : " (you)";

    public static string RankLabel(int rank, string playerName, bool isLocal)
    {
        var suffix = isLocal ? LocalPlayerSuffix : string.Empty;
        return $"{rank}. {playerName}{suffix}";
    }
}