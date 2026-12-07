using EFT.CameraControl;
using HarmonyLib;
using UnityEngine;

namespace EFTEffectManager.Patches
{
    [HarmonyPatch(typeof(SSAAImpl), "OnRenderImage")]
    internal static class BlurPatch
    {
        private static void Prefix(SSAAImpl __instance, SSAAPropagator ____ssaaPropagator)
        {
            if (!BlurInstance.AnyActive || ____ssaaPropagator == null || !CameraManager.Exist)
            {
                return;
            }

            Camera camera = CameraManager.Instance.Camera;
            if (camera == null || camera.gameObject != __instance.gameObject)
            {
                return;
            }

            // The real image is passed through this popagator
            // Stupid fucking fuck I HATE YOU I HATE YOU I HATE YOU
            if (____ssaaPropagator.GetSourceDestination(out RenderTexture image, out _))
            {
                BlurInstance.RenderAll(image);
            }
        }
    }
}
