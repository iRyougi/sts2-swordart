using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using sts2swordart.Net;

namespace sts2swordart.Ui;

/// <summary>
/// 往结算界面自带的分数行容器里追加我们的行。
/// 复用游戏的 <see cref="NScoreLine"/>，所以样式和动画跟原生完全一致。
/// </summary>
public static class ScoreLineWriter
{
    /// <summary>单人：总分 + 三项纪录。</summary>
    public static async Task WriteSolo(GridContainer container, ScoreEntry entry)
    {
        await Add(container, SwordArtText.TotalScore, Format(entry.Total));
        await Add(container, SwordArtText.BestForge, Format(entry.BestForge));
        await Add(container, SwordArtText.BestHit, Format(entry.BestHit));
        await Add(container, SwordArtText.CombatCount, Format(entry.CombatCount));
    }

    /// <summary>多人：一个标题行，然后按名次一人一行。</summary>
    public static async Task WriteLeaderboard(GridContainer container, IReadOnlyList<ScoreEntry> ranking)
    {
        await Add(container, SwordArtText.LeaderboardTitle, string.Empty);

        for (var i = 0; i < ranking.Count; i++)
        {
            var entry = ranking[i];
            await Add(container, SwordArtText.RankLabel(i + 1, entry.PlayerName, entry.IsLocal), Format(entry.Total));
        }
    }

    /// <summary>
    /// 复用游戏自带的图标。必须显式传，否则 score_line 场景里 TextureRect 的编辑器占位图
    /// 会被画成红叉。
    /// </summary>
    private const string IconPath = "res://images/ui/top_panel/character_icon_regent.png";

    private static async Task Add(GridContainer container, string label, string score)
    {
        var line = NScoreLine.Create(label, score, LoadIcon());
        container.AddChildSafely(line);
        await line.AnimateIn();
    }

    private static Texture2D? LoadIcon()
    {
        try
        {
            return PreloadManager.Cache.GetTexture2D(IconPath);
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 图标加载失败，分数行将不带图标: {e.Message}");
            return null;
        }
    }

    private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>内部用 decimal 算，展示时才四舍五入到整数。</summary>
    public static int ToDisplay(decimal value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
