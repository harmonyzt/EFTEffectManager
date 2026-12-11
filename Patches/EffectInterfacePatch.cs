using EFT.HealthSystem;
using HarmonyLib;

namespace EFTEffectManager.Patches
{
    // Give the game our injected effect class type instead
    [HarmonyPatch(typeof(HealthHelper), nameof(HealthHelper.ExtractEffectInterface))]
    internal static class EffectInterfacePatch
    {
        private static bool Prefix(IHealthEffect effect, ref Il2CppSystem.Type __result)
        {
            if (effect != null
                && EffectsManager.TryGetRegistration(effect, out EffectRegistration registration)
                && registration.NativeType != null)
            {
                __result = registration.NativeType;
                
                return false;
            }

            return true;
        }
    }
}
