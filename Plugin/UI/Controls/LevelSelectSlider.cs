using System;
using System.Collections.Generic;
using System.Linq;
using DynamicMaps.Data;
using DynamicMaps.Utils;
using EFT.UI;
using TMPro;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DynamicMaps.UI.Controls
{
    public class LevelSelectSlider : MonoBehaviour
    {
        public LevelSelectSlider(IntPtr pointer) : base(pointer) { }

        private static readonly float LevelTextSize = 15f;
        private static readonly Vector2 LevelTextOffset = new Vector2(10f, 0f);

        [HideFromIl2Cpp]
        public event Action<int> OnLevelSelectedBySlider;
        [HideFromIl2Cpp]
        public RectTransform RectTransform => gameObject.GetRectTransform();

        private int _selectedLevel = int.MinValue;
        [HideFromIl2Cpp]
        public int SelectedLevel
        {
            get
            {
                return _selectedLevel;
            }

            set
            {
                if (_selectedLevel == value && !_levels.Contains(value))
                {
                    return;
                }

                if (_levels.Count == 1)
                {
                    _scrollbar.value = 0.5f;
                }
                else
                {
                    _scrollbar.value = _levels.IndexOf(value) / (_levels.Count - 1f);
                }

                _text.text = LevelName(value);
                _selectedLevel = value;
            }
        }

        private TextMeshProUGUI _text;
        private Scrollbar _scrollbar;
        private List<int> _levels = new List<int>();
        private bool _hasSetOutline = false;

        public static LevelSelectSlider Create(GameObject prefab, Transform parent)
        {
            var go = Instantiate(prefab);
            go.name = "LevelSelectScrollbar";
            go.transform.SetParent(parent);
            go.transform.localScale = Vector3.one;

            // remove useless component
            Destroy(go.GetComponent<MapZoomer>());

            var slider = go.AddComponent<LevelSelectSlider>();
            return slider;
        }

        private void Awake()
        {
            // create layer text
            var slidingArea = gameObject.transform.Find("Scrollbar/Sliding Area/Handle").gameObject;
            var layerTextGO = UIUtils.CreateUIGameObject(slidingArea, "SlidingLayerText");
            _text = layerTextGO.AddComponent<TextMeshProUGUI>();
            _text.fontSize = LevelTextSize;
            _text.alignment = TextAlignmentOptions.Left;
            _text.GetRectTransform().offsetMin = Vector2.zero;
            _text.GetRectTransform().offsetMax = Vector2.zero;
            _text.GetRectTransform().anchoredPosition = LevelTextOffset;

            _hasSetOutline = UIUtils.TrySetTMPOutline(_text);

            // setup the scrollbar component
            var actualScrollbarGO = gameObject.transform.Find("Scrollbar").gameObject;
            _scrollbar = actualScrollbarGO.GetComponent<Scrollbar>();
            _scrollbar.direction = Scrollbar.Direction.BottomToTop;
            TurnOffPrefabListeners(_scrollbar.onValueChanged);
            _scrollbar.onValueChanged.AddListener(new Action<float>(OnScrollbarChanged));

            // setup the +/- buttons
            var plusButton = gameObject.transform.Find("Plus").gameObject.GetComponent<Button>();
            TurnOffPrefabListeners(plusButton.onClick);
            plusButton.onClick.AddListener(new Action(() => ChangeLevelBy(1)));

            var minusButton = gameObject.transform.Find("Minus").gameObject.GetComponent<Button>();
            TurnOffPrefabListeners(minusButton.onClick);
            minusButton.onClick.AddListener(new Action(() => ChangeLevelBy(-1)));

            // initially hide until map loaded
            gameObject.SetActive(false);

        }

        // the copied control still calls the game's own zoom code
        private static void TurnOffPrefabListeners(UnityEventBase unityEvent)
        {
            for (var i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                unityEvent.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
        }

        private void OnEnable()
        {
            if (_hasSetOutline || _text == null)
            {
                return;
            }

            _hasSetOutline = UIUtils.TrySetTMPOutline(_text);
            _text.text = _text.text;  // try resetting text, since it seems like if outline fails, it doesn't size properly
        }

        private void OnDestroy()
        {
            OnLevelSelectedBySlider = null;
        }

        [HideFromIl2Cpp]
        private void OnScrollbarChanged(float newValue)
        {
            if (_levels.Count == 1)
            {
                _scrollbar.value = 0.5f;
                return;
            }

            var levelIndex = Mathf.RoundToInt(newValue * (_levels.Count - 1));
            var level = _levels[levelIndex];
            if (_selectedLevel != int.MinValue && _selectedLevel != level)
            {
                OnLevelSelectedBySlider?.Invoke(level);
            }
        }

        [HideFromIl2Cpp]
        public void ChangeLevelBy(int delta)
        {
            var newIndex = _levels.IndexOf(_selectedLevel) + delta;
            if (newIndex < 0 || newIndex >= _levels.Count)
            {
                return;
            }

            OnLevelSelectedBySlider?.Invoke(_levels[newIndex]);
        }

        // zzap: show the layer name ("Ground Floor" / "1층") instead of "Level 0"
        private readonly Dictionary<int, string> _levelNames = new Dictionary<int, string>();

        [HideFromIl2Cpp]
        private string LevelName(int level)
        {
            if (_levelNames.TryGetValue(level, out var name))
            {
                return Lang.Map(name);
            }

            return Lang.T($"Level {level}", $"{level}층",$"Уровень {level}");
        }

        [HideFromIl2Cpp]
        public void OnLoadMap(MapDef mapDef, int initialLevel)
        {
            _levels.Clear();
            _levelNames.Clear();
            foreach (var pair in mapDef.Layers)
            {
                // several layers can share a level, the first one names it
                if (!_levelNames.ContainsKey(pair.Value.Level))
                {
                    _levelNames[pair.Value.Level] = pair.Key;
                }
            }
            _selectedLevel = int.MinValue;

            // extract the unique levels from mapDef layers
            var uniqueLevels = new HashSet<int>();
            foreach (var layerDef in mapDef.Layers.Values)
            {
                uniqueLevels.Add(layerDef.Level);
            }

            _levels = uniqueLevels.ToList();
            _levels.Sort();

            _scrollbar.numberOfSteps = _levels.Count();
            SelectedLevel = initialLevel;

            gameObject.SetActive(_levels.Count > 1);
        }
    }
}
