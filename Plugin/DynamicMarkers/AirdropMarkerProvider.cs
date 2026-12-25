using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.Patches;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT.SynchronizableObjects;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace DynamicMaps.DynamicMarkers
{
    public class AirdropMarkerProvider : IDynamicMarkerProvider
    {
        private MapView _lastMapView;
        private Dictionary<AirdropSynchronizableObject, MapMarker> _airdropMarkers = new();
        private const string _airdropName = "Airdrop";
        private const string _airdropCategory = "Airdrop";
        private const string _airdropImagePath = "Markers/airdrop.png";
        private static Vector2 _airdropPivot = new Vector2(0.5f, 0.25f);

        public void OnShowInRaid(MapView map)
        {
            _lastMapView = map;
            foreach (var airdrop in AirdropBoxOnBoxLandPatch.Airdrops)
            {
                TryAddMarker(airdrop);
            }
            AirdropBoxOnBoxLandPatch.OnAirdropLanded += TryAddMarker;
        }

        public void OnHideInRaid(MapView map)
        {
            AirdropBoxOnBoxLandPatch.OnAirdropLanded -= TryAddMarker;
        }

        public void OnRaidEnd(MapView map)
        {
            TryRemoveMarkers();
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            _lastMapView = map;
            foreach (var airdrop in _airdropMarkers.Keys)
            {
                TryRemoveMarker(airdrop);
                TryAddMarker(airdrop);
            }
        }

        public void OnDisable(MapView map)
        {
            OnRaidEnd(map);
        }

        public void RefreshMarkers()
        {
            if (!GameUtils.IsInRaid()) return;

            TryRemoveMarkers();

            foreach (var drop in AirdropBoxOnBoxLandPatch.Airdrops)
            {
                TryAddMarker(drop);
            }
        }
        
        private void TryAddMarker(AirdropSynchronizableObject airdrop)
        {
            if (_airdropMarkers.ContainsKey(airdrop))
            {
                return;
            }

            var intelLevel = GameUtils.GetIntelLevel();

            if (Settings.ShowAirdropIntelLevel.Value > intelLevel) return;
            
            var markerDef = new MapMarkerDef
            {
                Category = _airdropCategory,
                Color = Settings.AirdropColor.Value,
                ImagePath = _airdropImagePath,
                Position = MathUtils.ConvertToMapPosition(airdrop.transform),
                Pivot = _airdropPivot,
                Text = Lang.T(_airdropName, "보급품", "Аирдроп")
            };

            var marker = _lastMapView.AddMapMarker(markerDef);
            _airdropMarkers[airdrop] = marker;
        }

        private void TryRemoveMarkers()
        {
            foreach (var airdrop in _airdropMarkers.Keys)
            {
                TryRemoveMarker(airdrop);
            }
        }

        private void TryRemoveMarker(AirdropSynchronizableObject airdrop)
        {
            if (!_airdropMarkers.ContainsKey(airdrop))
            {
                return;
            }

            _airdropMarkers[airdrop].ContainingMapView.RemoveMapMarker(_airdropMarkers[airdrop]);
            _airdropMarkers.Remove(airdrop);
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
