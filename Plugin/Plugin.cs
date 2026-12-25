using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using DynamicMaps.Config;
using DynamicMaps.Patches;
using DynamicMaps.UI;
using DynamicMaps.Utils;
using EFT;
using EFT.UI;
using EFT.UI.Map;
using System.Reflection;

namespace DynamicMaps
{
    [BepInPlugin("com.mpstark.dynamicmaps", "DynamicMapsRU (zzap)", MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency("com.sptushonka.custom")]
    [BepInDependency("com.SamSWAT.HeliCrash.ArysReloaded", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.fika.headless", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public class Plugin : BasePlugin
    {
        public static Plugin Instance;
        public new static ManualLogSource Log { get; private set; }
        public static string Path = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        public ModdedMapScreen Map;

        public override void Load()
        {
            Instance = this;
            Log = base.Log;
            Log.LogInfo($"Перевод выполнил {MyPluginInfo.PLUGIN_TRANSLATOR}");
            VectorGraphics.Debug.Log = message => Log.LogWarning($"Map image: {message}");

            ExternalModSupport.ModDetection.CheckforMods();

            Settings.Init(Config);
            Config.SettingChanged += (x, y) =>
            {
                // zzap: zoom values change every frame while zooming, they don't need a full config re-read
                if (y.ChangedSetting == Settings.ZoomMainMap || y.ChangedSetting == Settings.ZoomMiniMap)
                {
                    return;
                }

                Map?.ReadConfig();
            };

            // patches
            new BattleUIScreenShowPatch().Enable();
            new CommonUIAwakePatch().Enable();
            new MapScreenShowPatch().Enable();
            new MapScreenClosePatch().Enable();
            new GameStartedPatch().Enable();
            new GameWorldOnDestroyPatch().Enable();
            new GameWorldUnregisterPlayerPatch().Enable();
            new LootItemInitPatch().Enable();
            new GameWorldDestroyLootPatch().Enable();
            new AirdropBoxOnBoxLandPatch().Enable();
            new PlayerOnDeadPatch().Enable();
            new PlayerInventoryThrowItemPatch().Enable();
            new ShowViewButtonPatch().Enable();
        }

        internal void TryAttachToMapScreen(MapScreen mapScreen)
        {
            if (Map != null) return;

            Log.LogInfo("Trying to attach to MapScreen");

            Map = ModdedMapScreen.Create(Singleton<CommonUI>.Instance.gameObject);
            Map.transform.SetParent(mapScreen.transform);

            _ = ServerConfig.LoadAsync();
        }

        internal void TryAttachToBattleUIScreen(EftBattleUIScreen battleUI)
        {
            if (Il2.Is<HideoutPlayer>(GameUtils.GetMainPlayer()))
            {
                return;
            }

            TryAttachToMapScreen(Singleton<CommonUI>.Instance.InventoryScreen._mapScreen);

            Map.TryAddPeekComponent(battleUI);
        }
    }
}
