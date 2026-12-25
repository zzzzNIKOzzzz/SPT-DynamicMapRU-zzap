using System;
using System.Linq;
using System.Collections.Generic;
using Comfort.Common;
using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.UI.Components;
using DynamicMaps.Utils;
using EFT;
using EFT.Interactive;
using UnityEngine;

namespace DynamicMaps.DynamicMarkers
{
    public class ExtractMarkerProvider : IDynamicMarkerProvider
    {
        private const string _extractCategory = "Extract";
        private const string _extractImagePath = "Markers/exit.png";

        private bool _showExtractStatusInRaid = true;
        public bool ShowExtractStatusInRaid
        {
            get
            {
                return _showExtractStatusInRaid;
            }

            set
            {
                if (_showExtractStatusInRaid == value)
                {
                    return;
                }

                _showExtractStatusInRaid = value;
                foreach (var extract in _extractMarkers.Keys)
                {
                    UpdateExtractStatus(extract, extract.Status);
                }
            }
        }

        private Dictionary<ExfiltrationPoint, MapMarker> _extractMarkers = new();
        private readonly Il2CppSystem.Action<ExfiltrationPoint, EExfiltrationStatus> _onStatusChanged;
        public ExtractMarkerProvider()
        {
            _onStatusChanged = new Action<ExfiltrationPoint, EExfiltrationStatus>(UpdateExtractStatus);
        }

        public void OnShowInRaid(MapView map)
        {
            if (_extractMarkers.Count == 0)
            {
                AddExtractMarkers(map);
            }

            foreach (var extract in _extractMarkers.Keys)
            {
                UpdateExtractStatus(extract, extract.Status);
                extract.add_OnStatusChanged(_onStatusChanged);
            }
        }

        public void OnHideInRaid(MapView map)
        {
            foreach (var extract in _extractMarkers.Keys)
            {
                extract.remove_OnStatusChanged(_onStatusChanged);
            }
        }

        public void OnRaidEnd(MapView map)
        {
            TryRemoveMarkers();
        }

        public void OnMapChanged(MapView map, MapDef mapDef)
        {
            foreach (var extract in _extractMarkers.Keys)
            {
                TryRemoveMarker(extract);
                TryAddMarker(map, extract);
            }
        }

        public void OnDisable(MapView map)
        {
            TryRemoveMarkers();
        }

        private void AddExtractMarkers(MapView map)
        {
            var gameWorld = Singleton<GameWorld>.Instance;
            var player = GameUtils.GetMainPlayer();

            var controller = gameWorld.ExfiltrationController;
            var extracts = GameUtils.IsScavRaid()
                ? Enumerable.Cast<ExfiltrationPoint>(controller.ScavExfiltrationPoints)
                : controller.ExfiltrationPoints;

            foreach (var extract in extracts.Where(p => p.isActiveAndEnabled && p.InfiltrationMatch(player)))
            {
                TryAddMarker(map, extract);
            }
        }

        private void TryRemoveMarkers()
        {
            foreach (var extract in _extractMarkers.Keys)
            {
                TryRemoveMarker(extract);
            }
        }

        private void UpdateExtractStatus(ExfiltrationPoint extract, EExfiltrationStatus status)
        {
            if (!_extractMarkers.ContainsKey(extract))
            {
                return;
            }

            var marker = _extractMarkers[extract];
            if (!_showExtractStatusInRaid)
            {
                marker.Color = Settings.ExtractDefaultColor.Value;
                return;
            }

            switch (extract.Status)
            {
                case EExfiltrationStatus.NotPresent:
                    marker.Color = Settings.ExtractClosedColor.Value;
                    break;
                case EExfiltrationStatus.UncompleteRequirements:
                    marker.Color = Settings.ExtractHasRequirementsColor.Value;
                    return;
                default:
                    marker.Color = Settings.ExtractOpenColor.Value;
                    break;
            }
        }

        private void TryAddMarker(MapView map, ExfiltrationPoint extract)
        {
            if (_extractMarkers.ContainsKey(extract))
            {
                return;
            }

            var markerDef = new MapMarkerDef
            {
                Category = _extractCategory,
                ImagePath = _extractImagePath,
                Text = extract.Settings.Name.BSGLocalized(),
                Position = MathUtils.ConvertToMapPosition(extract.transform)
            };

            var marker = map.AddMapMarker(markerDef);
            _extractMarkers[extract] = marker;

            UpdateExtractStatus(extract, extract.Status);
        }

        private void TryRemoveMarker(ExfiltrationPoint extract)
        {
            if (!_extractMarkers.ContainsKey(extract))
            {
                return;
            }

            extract.remove_OnStatusChanged(_onStatusChanged);

            _extractMarkers[extract].ContainingMapView.RemoveMapMarker(_extractMarkers[extract]);
            _extractMarkers.Remove(extract);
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
