using System.Collections.Generic;
using System.Reflection;
using EFT.HealthSystem;
using HarmonyLib;

namespace EFTEffectManager.Patches
{
    [HarmonyPatch]
    internal static class PauseEffectsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            // PlayerHealthController / Fika ClientHealthController / BotHealthController
            MethodBase pause = AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.PauseAllEffects), System.Type.EmptyTypes);
            
            if (pause != null)
            {
                yield return pause;
            }
        }

        private static void Prefix(object __instance)
        {
            if (__instance is ActiveHealthController active)
            {
                EffectsManager.RemoveCustomEffectsOnPause(active);
            }
        }
    }
}
