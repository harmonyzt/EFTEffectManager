using System;
using EFT.CameraControl;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using RenderStackStructure.Core;

namespace EFTEffectManager.Patches
{
    [HarmonyPatch(typeof(CameraRenderer), nameof(CameraRenderer.Render))]
    internal static class BlurPatch
    {
        private static bool _registrationFailed;

        private static void Prefix(CameraRenderer __instance)
        {
            if (_registrationFailed || !BlurInstance.AnyActive || !CameraManager.Exist || __instance.Camera != CameraManager.Instance.Camera)
            {
                return;
            }

            try
            {
                if (!ClassInjector.IsTypeRegisteredInIl2Cpp<RenderStackBlur>())
                {
                    ClassInjector.RegisterTypeInIl2Cpp<RenderStackBlur>(new RegisterTypeOptions
                    {
                        Interfaces = new[] { typeof(IImageEffect) }
                    });
                }

                if (__instance._imageEffects.Get(Il2CppType.Of<RenderStackBlur>()) == null)
                {
                    __instance.AddImageEffect(new RenderStackBlur());
                    
                    EffectsManager.Log.LogInfo("EFTEffectManager: registered blur on the first-person RenderStack.");
                }
            }
            catch (Exception exception)
            {
                _registrationFailed = true;
                
                EffectsManager.Log.LogError($"EFTEffectManager: could not register RenderStack blur: {exception}");
            }
        }
    }
}
