using System;
using System.Linq;
using System.Reflection;
using Comfort.Common;
using DynamicMaps.Config;
using DynamicMaps.Utils;
using EFT;
using EFT.UI;
using EFT.UI.Screens;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DynamicMaps.Patches
{
    internal class BattleUIScreenShowPatch : ModulePatch
    {
        public static bool IsAttached = false;
        
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BattleUIScreen<EftBattleUIScreen.EftBattleUIScreenController, EEftScreenType>),
                                      nameof(EftBattleUIScreen.Show),
                                      new Type[] { typeof(GamePlayerOwner) });
        }

        [PatchPostfix]
        public static void PatchPostfix(BattleUIScreen<EftBattleUIScreen.EftBattleUIScreenController, EEftScreenType> __instance)
        {
            IsAttached = GameUtils.ShouldShowMapInRaid();
            if (!IsAttached || !Il2.Is<EftBattleUIScreen>(__instance, out var battleUI)) return;
            
            Plugin.Instance.TryAttachToBattleUIScreen(battleUI);
        }
    }
}
