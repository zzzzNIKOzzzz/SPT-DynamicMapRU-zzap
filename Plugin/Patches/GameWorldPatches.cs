using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SPTushonka.Reflection.Patching;

namespace DynamicMaps.Patches
{
    internal class GameStartedPatch : ModulePatch
    {
        public static List<LootableContainer> HiddenStashes { get; } = [];
        
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
        }

        [PatchPostfix]
        public static void PatchPostfix(GameWorld __instance)
        {
            // Credit to RaiRai for finding the hidden stash names
            foreach (var container in LocationScene.GetAllObjects<LootableContainer>().ToManagedList())
            {
                var name = container.name;
                if (name.StartsWith("scontainer_wood_CAP") || name.StartsWith("scontainer_Blue_Barrel_Base_Cap"))
                {
                    HiddenStashes.Add(container);
                }
            }
        }
    }
    
    internal class GameWorldOnDestroyPatch : ModulePatch
    {
        internal static event Action OnRaidEnd;

        protected override MethodBase GetTargetMethod()
        {
            // GameWorld.OnDestroy is empty and shares its native body with thousands of methods; ClientGameWorld has its own
            return AccessTools.Method(typeof(ClientGameWorld), nameof(ClientGameWorld.OnDestroy));
        }

        [PatchPrefix]
        public static void PatchPrefix()
        {
            try
            {
                OnRaidEnd?.Invoke();
                GameStartedPatch.HiddenStashes.Clear();
            }
            catch(Exception e)
            {
                Plugin.Log.LogError($"Caught error while doing end of raid calculations");
                Plugin.Log.LogError($"{e.Message}");
                Plugin.Log.LogError($"{e.StackTrace}");
            }
        }
    }

    internal class GameWorldUnregisterPlayerPatch : ModulePatch
    {
        internal static event Action<IPlayer> OnUnregisterPlayer;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.UnregisterPlayer));
        }

        [PatchPostfix]
        public static void PatchPostfix(IPlayer iPlayer)
        {
            OnUnregisterPlayer?.Invoke(iPlayer);
        }
    }

    internal class LootItemInitPatch : ModulePatch
    {
        internal static event Action<LootItem> OnRegisterLoot;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LootItem), nameof(LootItem.Init),
            [
                typeof(Item), typeof(string), typeof(GameWorld), typeof(bool),
                typeof(Il2CppReferenceArray<MongoID>), typeof(string), typeof(bool)
            ]);
        }

        [PatchPostfix]
        public static void PatchPostfix(LootItem __instance, Item item)
        {
            if (item == null) return;
            OnRegisterLoot?.Invoke(__instance); 
        }
    }

    internal class GameWorldDestroyLootPatch : ModulePatch
    {
        internal static event Action<LootItem> OnDestroyLoot;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.DestroyLoot), [typeof(IKillable)]);
        }

        [PatchPrefix]
        public static void PatchPrefix(IKillable loot)
        {
            try
            {
                if (Il2.Is<LootItem>(loot, out var lootItem))
                {
                    OnDestroyLoot?.Invoke(lootItem);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Caught error while running DestroyLoot patch");
                Plugin.Log.LogError($"{e.Message}");
                Plugin.Log.LogError($"{e.StackTrace}");
            }
        }
    }
}
