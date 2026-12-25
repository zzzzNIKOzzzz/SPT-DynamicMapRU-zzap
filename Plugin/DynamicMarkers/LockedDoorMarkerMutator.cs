using System.Collections.Generic;
using System.IO;
using DynamicMaps.Data;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT.InventoryLogic;
using UnityEngine;

namespace DynamicMaps.DynamicMarkers
{
    public class LockedDoorMarkerMutator : IDynamicMarkerProvider
    {
        private static string doorWithKeyPath = Path.Combine(Plugin.Path, "Markers/door_with_key.png");
        private static string doorWithLockPath = Path.Combine(Plugin.Path, "Markers/door_with_lock.png");

        public void OnShowInRaid(MapView map)
        {
            var carried = ItemIds(GameUtils.GetMainPlayer().Inventory.Equipment);
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                var hasKey = carried.Contains(marker.AssociatedItemId);

                marker.Image.sprite = hasKey
                    ? TextureUtils.GetOrLoadCachedSprite(doorWithKeyPath)
                    : TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);

                marker.Color = hasKey
                    ? Color.green
                    : Color.red;
            }
        }

        public void OnShowOutOfRaid(MapView map)
        {
            var inventory = GameUtils.GetPlayerProfile().Inventory;
            var stash = ItemIds(inventory.Stash);
            var equipment = ItemIds(inventory.Equipment);
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                var keyInStash = stash.Contains(marker.AssociatedItemId);
                var keyInEquipment = equipment.Contains(marker.AssociatedItemId);

                marker.Image.sprite = (keyInStash || keyInEquipment)
                    ? TextureUtils.GetOrLoadCachedSprite(doorWithKeyPath)
                    : TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);

                marker.Color = keyInEquipment
                    ? Color.green
                    : keyInStash
                        ? Color.yellow
                        : Color.red;
            }
        }

        private static HashSet<string> ItemIds(Item container)
        {
            var ids = new HashSet<string>();
            foreach (var item in container.GetAllItems().ToManagedList())
            {
                ids.Add(item.TemplateId.ToString());
            }

            return ids;
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            if (GameUtils.IsInRaid())
            {
                OnShowInRaid(map);
            }
            else
            {
                OnShowOutOfRaid(map);
            }
        }

        public void OnDisable(MapView map)
        {
            var markers = map.GetMapMarkersByCategory("LockedDoor");

            foreach (var marker in markers)
            {
                if (string.IsNullOrWhiteSpace(marker.AssociatedItemId))
                {
                    continue;
                }

                marker.Image.sprite = TextureUtils.GetOrLoadCachedSprite(doorWithLockPath);
                marker.Color = Color.yellow;
            }
        }

        public void OnRaidEnd(MapView map)
        {
            // ничего
        }

        public void OnHideInRaid(MapView map)
        {
            // ничего
        }

        public void OnHideOutOfRaid(MapView map)
        {
            // ничего
        }
    }
}
