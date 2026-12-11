using EFT.CameraControl;
using HarmonyLib;
using UnityEngine;

namespace EFTEffectManager.Patches
{
    // SSAAImpl to SSAAPropagator
    [HarmonyPatch(typeof(SSAAPropagator), nameof(SSAAPropagator.GetSourceDestination))]
    internal static class BlurPatch
    {
        private static int _lastFrame = -1;
        private static int _lastSourceId;

        private static void Postfix(SSAAPropagator __instance, ref RenderTexture source)
        {
            if (!BlurInstance.AnyActive || source == null || !CameraManager.Exist)
            {
                return;
            }

            Camera camera = CameraManager.Instance.Camera;
            if (camera == null || camera.gameObject != __instance.gameObject)
            {
                return;
            }

            int frame = Time.frameCount;
            int sourceId = source.GetInstanceID();
            if (_lastFrame == frame && _lastSourceId == sourceId)
            {
                return;
            }

            _lastFrame = frame;
            _lastSourceId = sourceId;
            BlurInstance.RenderAll(source);
        }
    }
}
