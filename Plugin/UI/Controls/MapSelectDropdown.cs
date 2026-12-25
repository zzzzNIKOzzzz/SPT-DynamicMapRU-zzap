using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DynamicMaps.Data;
using DynamicMaps.Utils;
using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace DynamicMaps.UI.Controls
{
    public class MapSelectDropdown : MonoBehaviour
    {
        public MapSelectDropdown(IntPtr pointer) : base(pointer) { }

        private static readonly HashSet<string> AcceptableExtensions = new HashSet<string>{ "json", "jsonc" };

        [HideFromIl2Cpp]
        public event Action<MapDef> OnMapSelected;
        [HideFromIl2Cpp]
        public RectTransform RectTransform => gameObject.GetRectTransform();

        private DropDownBox _dropdown;
        private readonly Dictionary<string, DateTime> _writeTimes = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, MapDef> _mapDefs = new Dictionary<string, MapDef>();
        private List<MapDef> _selectableMapDefs;
        private bool _listKorean;
        private Il2CppSystem.Action _unsubscribeValueChanged;
        private string _nameFilter = null;

        public static MapSelectDropdown Create(GameObject prefab, Transform parent)
        {
            var go = GameObject.Instantiate(prefab);
            go.name = "MapSelectDropdown";

            var rectTransform = go.GetRectTransform();
            rectTransform.SetParent(parent);
            rectTransform.localScale = Vector3.one;

            var dropdown = go.AddComponent<MapSelectDropdown>();
            return dropdown;
        }

        private void Awake()
        {
            _dropdown = gameObject.GetComponentInChildren<DropDownBox>();
            _dropdown.SetLabelText(Lang.T("Select a Map", "지도 선택", "Выбор карты"));
        }

        private void OnDestroy()
        {
            _unsubscribeValueChanged?.Invoke();
            _unsubscribeValueChanged = null;
        }

        [HideFromIl2Cpp]
        private void OnSelectDropdownMap(int index)
        {
            OnMapSelected?.Invoke(_selectableMapDefs[index]);
        }

        [HideFromIl2Cpp]
        private void ChangeAvailableMapDefs(IEnumerable<MapDef> mapDefs)
        {
            // check if these are the same map defs as before
            // zzap: also rebuild when the language changed, the names are translated
            if (_selectableMapDefs != null && _listKorean == Lang.IsKorean && Enumerable.SequenceEqual(mapDefs, _selectableMapDefs))
            {
                return;
            }

            _listKorean = Lang.IsKorean;
            _selectableMapDefs = mapDefs.ToList();
            _dropdown.SetLabelText(Lang.T("Select a Map", "지도 선택"));

            _dropdown.Show(_selectableMapDefs.Select(def => def.LocalizedName).ToIl2CppList(), (Il2CppSystem.Func<int, bool>)null);

            // TODO: this references a BSG method of GInterface390
            // zzap: Show() keeps the old subscriptions, subscribe once or every list rebuild adds another callback
            if (_unsubscribeValueChanged == null)
            {
                _unsubscribeValueChanged = _dropdown.OnValueChanged.Subscribe(new Action<int>(OnSelectDropdownMap));
            }

            gameObject.SetActive(_selectableMapDefs.Count > 1);
        }

        [HideFromIl2Cpp]
        public void LoadMapDefsFromPath(string relPath)
        {
            var absolutePath = Path.Combine(Plugin.Path, relPath);
            var paths = Directory.EnumerateFiles(absolutePath, "*.*", SearchOption.AllDirectories)
                .Where(p => AcceptableExtensions.Contains(Path.GetExtension(p).TrimStart('.').ToLowerInvariant()));

            // NOTE: this will not catch deleted maps, which I'm fine with
            foreach (var path in paths)
            {
                var writeTime = File.GetLastWriteTimeUtc(path);
                if (_writeTimes.ContainsKey(path) && _writeTimes[path] == writeTime)
                {
                    // this is the same file as before
                    continue;
                }

                _writeTimes[path] = writeTime;

                Plugin.Log.LogInfo($"Trying to load MapDef from path: {path}");
                var mapDef = MapDef.LoadFromPath(path);
                if (mapDef != null)
                {
                    Plugin.Log.LogInfo($"Loaded MapDef with display name: {mapDef.DisplayName}");
                    _mapDefs[path] = mapDef;
                }
            }

            ChangeAvailableMapDefs(FilteredMapDefs());
        }

        [HideFromIl2Cpp]
        private IEnumerable<MapDef> FilteredMapDefs()
        {
            if (string.IsNullOrEmpty(_nameFilter))
            {
                return _mapDefs.Values.OrderBy(m => m.LocalizedName);
            }

            return _mapDefs.Values
                .Where(m => m.MapInternalNames.Contains(_nameFilter, StringComparer.OrdinalIgnoreCase))
                .OrderBy(m => m.LocalizedName);
        }

        [HideFromIl2Cpp]
        public IEnumerable<MapDef> GetMapDefs()
        {
            return _mapDefs.Values;
        }

        [HideFromIl2Cpp]
        public void LoadFirstAvailableMap()
        {
            if (_selectableMapDefs.Count  == 0)
            {
                return;
            }

            OnSelectDropdownMap(0);
        }

        [HideFromIl2Cpp]
        public void FilterByInternalMapName(string internalMapName)
        {
            _nameFilter = internalMapName;
            if (FilteredMapDefs().FirstOrDefault() == null)
            {
                _nameFilter = "";
                Plugin.Log.LogWarning($"Cannot filter by {internalMapName}, no MapDefs match that map");
            }

            ChangeAvailableMapDefs(FilteredMapDefs());
        }

        [HideFromIl2Cpp]
        public void ClearFilter()
        {
            _nameFilter = null;
            ChangeAvailableMapDefs(FilteredMapDefs());
        }

        [HideFromIl2Cpp]
        public void OnLoadMap(MapDef mapDef)
        {
            _dropdown.UpdateValue(_selectableMapDefs.IndexOf(mapDef));
        }

        [HideFromIl2Cpp]
        public bool IsDropdownOpen()
        {
            return _dropdown.CurrentState;
        }

        [HideFromIl2Cpp]
        public void TryCloseDropdown()
        {
            _dropdown.Close();
        }
    }
}
