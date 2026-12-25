using Comfort.Common;
using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT;
using EFT.Interactive;
using EFT.UI.DragAndDrop;
using System.Collections.Generic;

namespace DynamicMaps.DynamicMarkers
{
    public class LootMarkerProvider : IDynamicMarkerProvider
    {
        private MapView _lastMapView;
        private Dictionary<LootItem, MapMarker> _lootMarkers = new();
        
        public void OnShowInRaid(MapView map)
        {
            _lastMapView = map;
            
            var wishList = GameUtils.GetWishListItems();
            if (wishList.Count == 0) return;

            foreach (var item in Singleton<GameWorld>.Instance.LootList)
            {
                if (!Il2.Is<LootItem>(item, out var loot)) continue;

                if (wishList.Contains(loot.TemplateId.ToString()))
                {
                    TryAddMarker(loot);
                }
            }
        }

        public void OnHideInRaid(MapView map)
        {
            // ничего
        }

        public void OnRaidEnd(MapView map)
        {
            TryRemoveMarkers();
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            _lastMapView = map;

            foreach (var item in _lootMarkers.Keys)
            {
                TryRemoveMarker(item);
                TryAddMarker(item);
            }
        }

        public void OnDisable(MapView map)
        {
            OnRaidEnd(map);
        }

        public void RefreshMarkers()
        {
            if (!GameUtils.IsInRaid()) return;

            foreach (var item in _lootMarkers.Keys)
            {
                TryRemoveMarker(item);
                TryAddMarker(item);
            }
        }
        
        private void TryAddMarker(LootItem item)
        {
            if (item == null || item.Item == null)
                return;
            
            if (_lootMarkers.ContainsKey(item)) return;
            if (Settings.ShowWishListItemsIntelLevel.Value > GameUtils.GetIntelLevel()) return;
            
            var staticIcons = EFTHardSettings.Instance.StaticIcons;
            var itemType = ItemViewFactory.GetItemType(item.Item.GetIl2CppType());
            staticIcons.ItemTypeSprites.TryGetValue(itemType, out var itemSprite);

            var transform = item.transform;
            if (transform == null)
                return;
            
            var markerDef = new MapMarkerDef
            {
                Category = "Loot",
                Color = Settings.LootItemColor.Value,
                Sprite = itemSprite,
                Position = MathUtils.ConvertToMapPosition(transform),
                Text = item.Item.TemplateId.LocalizedName()
            };
            
            var marker = _lastMapView.AddMapMarker(markerDef);
            _lootMarkers[item] = marker;
        }

        private void TryRemoveMarkers()
        {
            foreach (var item in _lootMarkers.Keys)
            {
                TryRemoveMarker(item);
            }
        }

        private void TryRemoveMarker(LootItem item)
        {
            if (!_lootMarkers.ContainsKey(item)) return;
            
            _lootMarkers[item].ContainingMapView.RemoveMapMarker(_lootMarkers[item]);
            _lootMarkers.Remove(item);
        }
        
        public void OnShowOutOfRaid(MapView map)
        {
            // ничего
        }

        public void OnHideOutOfRaid(MapView map)
        {
            // ничего
        }
    }
}
