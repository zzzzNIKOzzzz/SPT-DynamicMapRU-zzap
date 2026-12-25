using System.Reflection;
using Comfort.Common;
using DynamicMaps.Config;
using DynamicMaps.Utils;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace DynamicMaps.Patches
{
    internal class CommonUIAwakePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(CommonUI), nameof(CommonUI.Awake));
        }

        [PatchPostfix]
        public static void PatchPostfix(CommonUI __instance)
        {
            Plugin.Instance.TryAttachToMapScreen(__instance.InventoryScreen._mapScreen);
        }
    }
}
