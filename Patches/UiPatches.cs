using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT.HealthSystem;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace EFTEffectManager.Patches
{
    /// <summary>
    /// UI integration.
    /// Resolving health UI icons through EFTHardSettings...EffectIcons.EffectIcons[interfaceType].
    /// The table is saved and flushed.. if configured correctly
    /// </summary>
    internal static class UiPatches
    {
        [HarmonyPatch]
        public static class EffectIconsFlushPatch
        {
            private static MethodBase TargetMethod()
            {
                Type effectSprites = typeof(EFT.UI.StaticIcons).GetNestedType("EffectSprites", BindingFlags.Public | BindingFlags.NonPublic);
                if (effectSprites == null)
                {
                    throw new InvalidOperationException("[EFTEffectManager] StaticIcons.EffectSprites type not found.");
                }

                MethodBase method = effectSprites.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(m => m.Name.EndsWith("OnAfterDeserialize", StringComparison.Ordinal));
                if (method == null)
                {
                    throw new InvalidOperationException("[EFTEffectManager] EffectSprites.OnAfterDeserialize not found.");
                }

                return method;
            }

            private static void Postfix(EFT.UI.StaticIcons.EffectSprites __instance)
            {
                // Only remember the table because we cant dereference a PPtr while loading.
                IconStore.RememberTable(__instance.EffectIcons);
            }
        }

        /// <summary>
        /// Add the description line to every custom effect tooltip
        /// </summary>
        [HarmonyPatch(typeof(EffectDescription), MethodType.Constructor,
            new Type[] { typeof(IHealthEffect), typeof(bool), typeof(Il2CppSystem.Collections.Generic.List<SimpleBuffDescription>) })]
        public static class EffectDescriptionTipPatch
        {
            private static void Postfix(EffectDescription __instance, IHealthEffect effect)
            {
                EffectsManager.AppendDescription(effect, __instance);
            }
        }

        [HarmonyPatch(typeof(EffectDescription), nameof(EffectDescription.Replace), new Type[] { typeof(Il2CppSystem.Collections.Generic.List<SimpleBuffDescription>) })]
        public static class ReplaceBuffsPatch
        {
            private static void Prefix(EffectDescription __instance, ref Il2CppSystem.Collections.Generic.List<SimpleBuffDescription> __0)
            {
                EffectTip tip = __instance.Buffs?.OfType<EffectTip>().FirstOrDefault();
                if (tip == null || __0 == null)
                {
                    return;
                }

                // Replace clears the old list before notifying the icon.
                var replacement = new Il2CppSystem.Collections.Generic.List<SimpleBuffDescription>();
                foreach (SimpleBuffDescription buff in __0)
                {
                    if (!(buff is EffectTip))
                    {
                        replacement.Add(buff);
                    }
                }

                replacement.Add(tip);

                __0 = replacement;
            }
        }

        [HarmonyPatch(typeof(BuffDescription), nameof(BuffDescription.NameDisplay), MethodType.Getter)]
        public static class BuffNamePatch
        {
            private static void Postfix(BuffDescription __instance, ref string __result)
            {
                // Check the actual native type before reading fields through BuffDescription
                if (__instance == null)
                {
                    return;
                }

                nint actualClass = IL2CPP.il2cpp_object_get_class(__instance.Pointer);
                nint buffClass = Il2CppClassPointerStore.GetNativeClassPointer(typeof(BuffDescription));
                if (actualClass == 0 || buffClass == 0 || !IL2CPP.il2cpp_class_is_assignable_from(buffClass, actualClass))
                {
                    return;
                }

                string key = __instance.Text;
                if (key == null || !EffectsManager.TooltipOptions.TryGetValue(key, out EffectOptions options))
                {
                    return;
                }

                if (!string.IsNullOrEmpty(options.DisplayName))
                {
                    __result = options.DisplayName;
                }

                if (options.NameColor.HasValue)
                {
                    __result = EffectsManager.Colorize(__result, options.NameColor.Value);
                }
            }
        }
    }
}
