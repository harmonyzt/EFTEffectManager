using System;
using Diz.Binding;
using EFT.HealthSystem;
using EFT.UI;
using HarmonyLib;

namespace EFTEffectManager.Patches
{
    /// <summary>
    /// In-raid HUD patches for our animations
    /// </summary>
    internal static class SeverityHudPatch
    {
        [HarmonyPatch(typeof(StackedEffectIcon), nameof(StackedEffectIcon.Show),
            new Type[] { typeof(Counted<EffectDescription>), typeof(Func<EffectDescription, bool>), typeof(bool) })]
        public static class StackedEffectIconShowPatch
        {
            private static void Postfix(StackedEffectIcon __instance, Counted<EffectDescription> variation)
            {
                EffectDescription description = variation.Value;
                if (description?.Type == null)
                {
                    return;
                }

                EffectSeverityHud.RegisterIcon(description.Type, __instance);

                if (EffectSeverityHud.TryPlayLoop(description.Type, __instance))
                {
                    return;
                }

                // An explicit request wins
                if (EffectSeverityHud.TryTakePending(description.Type, out EffectSeverity pendingSeverity, out bool pendingSlide))
                {
                    EffectSeverityPulse.Play(__instance, pendingSeverity, pendingSlide);
                    return;
                }

                EffectOptions options = EffectsManager.FindOptions(description.Type);
                if (options == null || options.Severity == EffectSeverity.None)
                {
                    return;
                }

                if (!EffectSeverityHud.ShouldAnnounce(description.Type))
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

        [HarmonyPatch(typeof(CharacterHealthPanel), nameof(CharacterHealthPanel.HealthEffectStartedHandler))]
        public static class CharacterHealthPanelStartedPatch
        {
            private static void Postfix(CharacterHealthPanel __instance, IHealthEffect effect)
            {
                EffectSeverityHud.RememberPanel(__instance);

                EffectOptions options = EffectsManager.FindOptions(effect?.Type);
                if (options == null || options.Severity == EffectSeverity.None)
                {
                    return;
                }

                EffectSeverityHud.ShowPanel(__instance, options.Severity);
            }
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
