using System;
using System.Collections.Generic;
using EFT.HealthSystem;
using HarmonyLib;
using UnityEngine;

namespace EFTEffectManager.Patches
{
    // Drive the rate effects from ManualEffectUpdate
    internal static class RatePatches
    {
        [ThreadStatic] private static int _frame;
        [ThreadStatic] private static HashSet<nint> _ticked;

        private static void Update(ActiveHealthController.Effect effect, float deltaTime)
        {
            if (effect == null || !ShouldTick(effect))
            {
                return;
            }

            try
            {
                if (!EffectsManager.TryGetRegistration(effect, out EffectRegistration registration))
                {
                    return;
                }

                EffectRateHelper.Apply(effect, registration.Options);
                EffectRateHelper.Tick(effect, deltaTime);
            }
            catch (Exception e)
            {
                EffectsManager.Log.LogError($"EFTEffectManager: rate update for '{effect.GetType().Name}' failed: {e}");
            }
        }

        // This may run twice a frame, so we do this
        private static bool ShouldTick(ActiveHealthController.Effect effect)
        {
            int frame = Time.frameCount;
            if (_ticked == null || frame != _frame)
            {
                _frame = frame;
                _ticked ??= new HashSet<nint>();
                _ticked.Clear();
            }

            return _ticked.Add(effect.Pointer);
        }

        [HarmonyPatch(typeof(ActiveHealthController), nameof(ActiveHealthController.ManualEffectUpdate))]
        private static class BaseController
        {
            [HarmonyPrefix]
            private static void Prefix(ActiveHealthController.Effect effect, float deltaTime) => Update(effect, deltaTime);
        }

        [HarmonyPatch(typeof(PlayerHealthController), nameof(PlayerHealthController.ManualEffectUpdate))]
        private static class PlayerController
        {
            [HarmonyPrefix]
            private static void Prefix(ActiveHealthController.Effect effect, float deltaTime) => Update(effect, deltaTime);
        }
    }
}
