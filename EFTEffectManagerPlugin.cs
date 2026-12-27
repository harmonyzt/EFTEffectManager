using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace EFTEffectManager
{
    [BepInPlugin(Guid, "EFTEffectManager", Version)]
    public sealed class EFTEffectManagerPlugin : BasePlugin
    {
        internal const string Guid = "com.eft.effectmanager";
        internal const string Version = "2.0.1";

        public override void Load()
        {
            EffectsManager.Init();
        }
    }
}
