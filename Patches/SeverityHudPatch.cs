using System;
using EFT.HealthSystem;
using EFT.UI;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace EFTEffectManager.Patches
{
    /// <summary>
    /// In-raid HUD patches for our animations
    /// </summary>
    internal static class SeverityHudPatch
    {
        [HarmonyPatch(typeof(StackedEffectIcon), nameof(StackedEffectIcon.Show),
            new Type[] { typeof(EffectDescription), typeof(int), typeof(Il2CppSystem.Func<EffectDescription, bool>), typeof(bool) })]
        public static class StackedEffectIconShowPatch
        {
            private static void Postfix(StackedEffectIcon __instance, EffectDescription variation)
            {
                if (variation?.Type == null)
                {
                    return;
                }

                Type effectType = Il2CppTypeBridge.ToManaged(variation.Type);
                if (effectType == null)
                {
                    return;
                }

                EffectSeverityHud.RegisterIcon(effectType, __instance);

                if (EffectSeverityHud.TryPlayLoop(effectType, __instance))
                {
                    return;
                }

                // An explicit request wins
                if (EffectSeverityHud.TryTakePending(effectType, out EffectSeverity pendingSeverity, out bool pendingSlide))
                {
                    EffectSeverityPulse.Play(__instance, pendingSeverity, pendingSlide);
                    return;
                }

                EffectOptions options = EffectsManager.FindOptions(effectType);
                if (options == null || options.Severity == EffectSeverity.None)
                {
                    return;
                }

                if (!EffectSeverityHud.ShouldAnnounce(effectType))
                {
                    return;
                }

                EffectSeverityPulse.Play(__instance, options.Severity, options.SeveritySlide);
            }
        }

        [HarmonyPatch(typeof(EffectIcon), nameof(EffectIcon.OnDestroy))]
        public static class EffectIconDestroyPatch
        {
            private static void Postfix(EffectIcon __instance)
            {
                EffectSeverityHud.UnregisterIcon(__instance);
            }
        }

        // Remember the in-raid HUD panel
        [HarmonyPatch(typeof(CharacterHealthPanel), nameof(CharacterHealthPanel.Show), new Type[] { typeof(IHealthController) })]
        public static class CharacterHealthPanelShowPatch
        {
            private static void Postfix(CharacterHealthPanel __instance)
            {
                EffectSeverityHud.RememberPanel(__instance);
            }
        }

        private static void Postfix(CharacterHealthPanel __instance, object effect)
        {
            EffectSeverityHud.RememberPanel(__instance);

            if (effect == null) return;

            Type managedType = null;

            if (effect is Il2CppObjectBase il2cppObj && il2cppObj.Pointer != IntPtr.Zero)
            {
                try
                {
                    IntPtr klass = IL2CPP.il2cpp_object_get_class(il2cppObj.Pointer);
                    if (klass == IntPtr.Zero) return;
                    
                    IntPtr typePtr = IL2CPP.il2cpp_class_get_type(klass);
                    if (typePtr == IntPtr.Zero) return;
                    
                    var il2cppType = Il2CppSystem.Type.internal_from_handle(typePtr);
                    if (il2cppType != null)
                    {
                        managedType = Il2CppTypeBridge.ToManaged(il2cppType);
                    }
                }
                catch
                {
                    // Skip if resolution fails
                    return;
                }
            }
            else
            {
                return;
            }

            // 4. Proceed with your original logic
            EffectOptions options = EffectsManager.FindOptions(managedType);
            if (options == null || options.Severity == EffectSeverity.None)
            {
                return;
            }

            EffectSeverityHud.ShowPanel(__instance, options.Severity);
        }

        [HarmonyPatch(typeof(CharacterHealthPanel), nameof(CharacterHealthPanel.AnyCriticalEffects), MethodType.Getter)]
        public static class CharacterHealthPanelCriticalPatch
        {
            private static void Postfix(ref bool __result)
            {
                if (!__result)
                {
                    __result = EffectSeverityHud.HasActiveCritical();
                }
            }
        }
    }
}
