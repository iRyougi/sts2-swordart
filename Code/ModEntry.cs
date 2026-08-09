using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace sts2swordart;

[ModInitializer("Init")]
public static class ModEntry
{
    private static Harmony? _harmony;

    public static void Init()
    {
        Log.Warn("[sts2-swordart] Initializing...");

        _harmony = new Harmony("com.iryougi.sts2swordart");
        _harmony.PatchAll();

        Log.Warn("[sts2-swordart] Loaded successfully!");
    }
}
