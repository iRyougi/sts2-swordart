using System;
using MegaCrit.Sts2.Core.Logging;

namespace sts2swordart.Patches;

/// <summary>
/// 所有 patch 的统一护栏：统计逻辑出任何问题都只记日志，绝不让异常冒进游戏流程。
/// </summary>
public static class PatchGuard
{
    public static void Run(string context, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            Log.Warn($"[swordart] {context} 统计出错（已忽略）: {e}");
        }
    }
}
