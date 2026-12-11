using System;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace EFTEffectManager.Patches
{
    [HarmonyPatch]
    internal static class PenaltyPatches
    {
        [HarmonyPatch(typeof(MovementContext), nameof(MovementContext.OnStrengthSkillLevelChanged))]
        [HarmonyPostfix]
        private static void StrengthChanged_Postfix(MovementContext __instance)
        {
            try
            {
                EffectsManager.MovementSpeedPenalties.RefreshLimit(__instance);
            }
            catch (Exception e)
            {
                EffectsManager.Log.LogError($"EFTEffectManager: strength limit refresh failed: {e}");
            }
        }

        // UpdateSpeedLimit is the recompute that turns _speedLimits into StateSpeedLimit/StateSprintSpeedLimit
        [HarmonyPatch(typeof(MovementContext), nameof(MovementContext.UpdateSpeedLimit))]
        [HarmonyPostfix]
        private static void UpdateSpeedLimit_Postfix(MovementContext __instance)
        {
            try
            {
                float factor = EffectsManager.MovementSpeedPenalties.FactorFor(__instance);
                if (factor < 1f)
                {
                    __instance.StateSprintSpeedLimit *= factor;
                }
            }
            catch (Exception e)
            {
                EffectsManager.Log.LogError($"EFTEffectManager: sprint limit penalty failed: {e}");
            }
        }

        // Put the custom penalty back after every rebuild
        [HarmonyPatch(typeof(Player), nameof(Player.RecalculateEquipmentParams))]
        [HarmonyPostfix]
        private static void RecalculateEquipmentParams_Postfix(Player __instance)
        {
            try
            {
                if (EffectsManager.ErgonomicsPenalties.ReapplyAfterRebuild(__instance))
                {
                    (__instance.HandsController as Player.FirearmController)?.RecalculateErgonomic();
                    __instance.ProceduralWeaponAnimation?.UpdateWeaponVariables();
                }
            }
            catch (Exception e)
            {
                EffectsManager.Log.LogError($"EFTEffectManager: ergonomics penalty failed: {e}");
            }
        }

        // Sprint reports its raw 0..1 input speed to the HUD
        [HarmonyPatch(typeof(Player), nameof(Player.RaiseChangeSpeedEvent))]
        private static class RaiseChangeSpeedEventPatch
        {
            [HarmonyPrefix]
            private static void Prefix(Player __instance, out float __state)
            {
                __state = float.NaN;

                try
                {
                    MovementContext context = __instance.MovementContext;
                    if (context == null || EffectsManager.MovementSpeedPenalties.FactorFor(context) >= 1f)
                    {
                        return;
                    }

                    float speed = context._CharacterMovementSpeed_k__BackingField;
                    float clamped = Mathf.Min(speed, context.StateSpeedLimit);
                    if (clamped >= speed)
                    {
                        return;
                    }

                    __state = speed;
                    context._CharacterMovementSpeed_k__BackingField = clamped;
                }
                catch (Exception e)
                {
                    EffectsManager.Log.LogError($"EFTEffectManager: sprint HUD clamp failed: {e}");
                }
            }

            [HarmonyFinalizer]
            private static void Finalizer(Player __instance, float __state)
            {
                if (float.IsNaN(__state))
                {
                    return;
                }

                try
                {
                    MovementContext context = __instance.MovementContext;
                    if (context != null)
                    {
                        context._CharacterMovementSpeed_k__BackingField = __state;
                    }
                }
                catch (Exception e)
                {
                    EffectsManager.Log.LogError($"EFTEffectManager: sprint HUD restore failed: {e}");
                }
            }
        }
    }
}
