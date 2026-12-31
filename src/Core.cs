using MelonLoader;

[assembly: MelonInfo(typeof(DealerSubmenu.Core), "Dealer Submenu", "1.0.0", "J1gno", "https://github.com/J1gno/Dealer-Submenu")]
[assembly: MelonGame("TVGS", "Schedule I")]
[assembly: MelonPriority(-1000)] // sees the scene before the car mods do

namespace DealerSubmenu
{
    internal sealed class Core : MelonMod
    {
        internal static MelonLogger.Instance Log;

        public override void OnInitializeMelon() => Log = LoggerInstance;

        public override void OnSceneWasLoaded(int buildIndex, string sceneName) { if (sceneName == "Main") Submenu.RememberVanilla(); }

        public override void OnUpdate() => KeyGuard.Update();
    }
}
