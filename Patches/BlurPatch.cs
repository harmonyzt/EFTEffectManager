using EFT.CameraControl;
using HarmonyLib;
using UnityEngine;

namespace EFTEffectManager.Patches
{
    // SSAAImpl to SSAAPropagator
    [HarmonyPatch(typeof(SSAAPropagator), nameof(SSAAPropagator.GetSourceDestination))]
    internal static class BlurPatch
    {
        private static void Postfix(SSAAPropagator __instance, ref RenderTexture source)
        {
            if (!BlurInstance.AnyActive || source == null || !CameraManager.Exist)
                return;

            Camera camera = CameraManager.Instance.Camera;
            if (camera == null || camera.gameObject != __instance.gameObject)
                return;

            if (camera.allowHDR || camera.actualRenderingPath == RenderingPath.DeferredShading)
            {
                return; 
            }

            BlurInstance.RenderAll(source);
        }
    }
}
