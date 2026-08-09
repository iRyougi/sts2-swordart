using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using sts2swordart.Scoring;

namespace sts2swordart.Persistence;

/// <summary>
/// 把成绩存在游戏存档目录下的独立 sidecar 文件里，不碰游戏自己的存档。
/// 卸载 mod 后这些文件只是无人读取的垃圾，不会让存档读不出来。
///
/// 格式（纯文本，一行一条，便于人工查看和排错）：
///   v1
///   best=235
///   3|18|31|0
///   7|26|88|1
/// </summary>
public static class ScoreStore
{
    private const string FormatVersion = "v1";
    private const string SubDirectory = "swordart";

    /// <summary>读取指定 run 的存档。文件不存在或损坏时返回空成绩。</summary>
    public static RunScore Load(ulong seed, ulong netId)
    {
        try
        {
            var path = GetPath(seed, netId);
            if (path == null || !File.Exists(path))
            {
                return RunScore.Empty;
            }

            return Parse(File.ReadAllLines(path));
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 读取成绩存档失败，从零开始统计: {e.Message}");
            return RunScore.Empty;
        }
    }

    /// <summary>写入指定 run 的存档。失败只记日志，绝不影响游戏。</summary>
    public static void Save(ulong seed, ulong netId, RunScore score)
    {
        try
        {
            var path = GetPath(seed, netId);
            if (path == null)
            {
                return;
            }

            var directory = Path.GetDirectoryName(path);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllLines(path, Serialize(score));
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 写入成绩存档失败: {e.Message}");
        }
    }

    /// <summary>这局结束了，清掉 sidecar，别让存档目录越积越多。</summary>
    public static void Delete(ulong seed, ulong netId)
    {
        try
        {
            var path = GetPath(seed, netId);
            if (path != null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] 清理成绩存档失败: {e.Message}");
        }
    }

    private static IEnumerable<string> Serialize(RunScore score)
    {
        var lines = new List<string>(score.CombatCount + 2)
        {
            FormatVersion,
            "best=" + score.BestSingleHit.ToString(CultureInfo.InvariantCulture),
        };

        foreach (var c in score.Combats)
        {
            lines.Add(string.Join("|",
                c.Floor.ToString(CultureInfo.InvariantCulture),
                c.PeakForge.ToString(CultureInfo.InvariantCulture),
                c.BladeDamage.ToString(CultureInfo.InvariantCulture),
                c.Died ? "1" : "0"));
        }

        return lines;
    }

    private static RunScore Parse(string[] lines)
    {
        if (lines.Length == 0 || lines[0] != FormatVersion)
        {
            return RunScore.Empty;
        }

        var bestSingleHit = 0m;
        var combats = new List<CombatRecord>();

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith("best=", StringComparison.Ordinal))
            {
                decimal.TryParse(line.Substring(5), NumberStyles.Any, CultureInfo.InvariantCulture, out bestSingleHit);
                continue;
            }

            var parts = line.Split('|');
            if (parts.Length != 4)
            {
                continue;
            }

            if (!int.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var floor)
                || !decimal.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var peak)
                || !decimal.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out var damage))
            {
                continue;
            }

            combats.Add(new CombatRecord(floor, peak, damage, parts[3] == "1"));
        }

        return new RunScore(combats, bestSingleHit);
    }

    private static string? GetPath(ulong seed, ulong netId)
    {
        var userDir = ProjectSettings.GlobalizePath("user://");
        if (string.IsNullOrEmpty(userDir))
        {
            return null;
        }

        return Path.Combine(userDir, SubDirectory, $"{seed}_{netId}.txt");
    }
}
