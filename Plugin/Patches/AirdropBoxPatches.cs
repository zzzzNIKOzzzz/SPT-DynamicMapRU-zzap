using System;
using System.Collections.Generic;
using System.Reflection;
using EFT.Airdrop;
using EFT.SynchronizableObjects;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DynamicMaps.Patches
{
    internal class AirdropBoxOnBoxLandPatch : ModulePatch
    {
        internal static event Action<AirdropSynchronizableObject> OnAirdropLanded;
        internal static List<AirdropSynchronizableObject> Airdrops = [];

        private bool _hasRegisteredEvents = false;

        protected override MethodBase GetTargetMethod()
        {
            if (!_hasRegisteredEvents)
            {
                GameWorldOnDestroyPatch.OnRaidEnd += OnRaidEnd;
                _hasRegisteredEvents = true;
            }
            // thanks to TechHappy for the breadcrumb of what method to patch
            return AccessTools.Method(typeof(ClientAirDrop), nameof(ClientAirDrop.CloseParachute));
        }

        [PatchPostfix]
        public static void PatchPostfix(ClientAirDrop __instance)
        {
            var airdrop = __instance?._syncObject;
            if (airdrop != null && !Airdrops.Exists(known => Il2.Same(known, airdrop)))
            {
                Airdrops.Add(airdrop);
                OnAirdropLanded?.Invoke(airdrop);
            }
        }

        internal static void OnRaidEnd()
        {
            Airdrops.Clear();
        }
    }
}
