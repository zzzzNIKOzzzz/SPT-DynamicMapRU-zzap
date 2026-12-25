using System;
using System.Collections.Generic;
using Comfort.Common;
using DG.Tweening;
using DynamicMaps.Config;
using DynamicMaps.Data;
using DynamicMaps.DynamicMarkers;
using DynamicMaps.Patches;
using DynamicMaps.UI.Components;
using DynamicMaps.UI.Controls;
using DynamicMaps.Utils;
using DynamicMaps.ExternalModSupport;
using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.UI;
using DynamicMaps.ExternalModSupport.SamSWATHeliCrash;
using EFT;
using UnityEngine.EventSystems;
using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;

namespace DynamicMaps.UI
{
    public class ModdedMapScreen : MonoBehaviour
    {
        public ModdedMapScreen(IntPtr pointer) : base(pointer) { }

        #region Variables and Declarations
        private EventHandler _adjustMiniMapHandler;
        private UnityEngine.Events.UnityAction<Vector2> _scrollHandler;
        
        private const string MapRelPath = "Maps";

        private bool _initialized = false;
        private bool _loadedKorean;
        
        // zoom stuff
        private static readonly float PositionTweenTime = 0.25f;
        private static readonly float ScrollZoomScaler = 1.75f;
        private float _targetZoom = 0f;
        private Vector2 _zoomFocusPoint = Vector2.zero;
        private static readonly float ScrollZoomLerpSpeed = 8f;

        // vectors
        private static readonly Vector2 LevelSliderPosition = new Vector2(15f, 750f);
        private static readonly Vector2 MapSelectDropdownPosition = new Vector2(-780f, -50f);
        private static readonly Vector2 MapSelectDropdownSize = new Vector2(360f, 31f);
        private static readonly Vector2 MaskSizeModifierInRaid = new Vector2(0, -42f);
        private static readonly Vector2 MaskPositionInRaid = new Vector2(0, -20f);
        private static readonly Vector2 MaskSizeModifierOutOfRaid = new Vector2(0, -70f);
        private static readonly Vector2 MaskPositionOutOfRaid = new Vector2(0, -5f);
        private static readonly Vector2 TextAnchor = new Vector2(0f, 1f);
        private static readonly Vector2 CursorPositionTextOffset = new Vector2(15f, -52f);
        private static readonly Vector2 PlayerPositionTextOffset = new Vector2(15f, -68f);
        private static readonly float PositionTextFontSize = 15f;

        [HideFromIl2Cpp]
        private RectTransform RectTransform => gameObject.GetRectTransform();

        [HideFromIl2Cpp]
        private RectTransform ParentTransform => gameObject.transform.parent.TryCast<RectTransform>();

        private bool _isShown = false;

        // map and transport mechanism
        private ScrollRect _scrollRect;
        private Mask _scrollMask;
        [HideFromIl2Cpp]
        internal MapView MapView => _mapView;
        private MapView _mapView;

        // map controls
        private LevelSelectSlider _levelSelectSlider;
        private MapSelectDropdown _mapSelectDropdown;
        private CursorPositionText _cursorPositionText;
        private PlayerPositionText _playerPositionText;

        // peek
        private MapPeekComponent _peekComponent;
        [HideFromIl2Cpp]
        private bool IsPeeking => _peekComponent != null && _peekComponent.IsPeeking;
        [HideFromIl2Cpp]
        private bool ShowingMiniMap => _peekComponent != null && _peekComponent.ShowingMiniMap;
        private Vector2 _savedMainMapPos = Vector2.zero;
        
        [HideFromIl2Cpp]
        public bool IsShowingMapScreen { get; private set; }
        
        // dynamic map marker providers
        private readonly Dictionary<Type, IDynamicMarkerProvider> _dynamicMarkerProviders = [];
        
        // minimap throttle
        private float _miniMapUpdateInterval = 0.033f;
        private float _miniMapUpdateTimer = 0f;

        // config
        private bool _autoCenterOnPlayerMarker = true;
        private bool _autoSelectLevel = true;
        private bool _resetZoomOnCenter = false;
        private bool _rememberMapPosition = true;
        private bool _transitionAnimations = true;
        
        private float _centeringZoomResetPoint = 0f;
        private KeyboardShortcut _centerPlayerShortcut;
        private KeyboardShortcut _dumpShortcut;
        private KeyboardShortcut _moveMapUpShortcut;
        private KeyboardShortcut _moveMapDownShortcut;
        private KeyboardShortcut _moveMapLeftShortcut;
        private KeyboardShortcut _moveMapRightShortcut;
        private float _moveMapSpeed = 0.25f;
        private KeyboardShortcut _moveMapLevelUpShortcut;
        private KeyboardShortcut _moveMapLevelDownShortcut;

        private bool _zoomMainMapToMouse;
        private KeyboardShortcut _zoomMainMapInShortcut;
        private KeyboardShortcut _zoomMainMapOutShortcut;
        
        private KeyboardShortcut _zoomMiniMapInShortcut;
        private KeyboardShortcut _zoomMiniMapOutShortcut;

        private float _zoomMapHotkeySpeed = 2.5f;
        
        #endregion
        
        internal static ModdedMapScreen Create(GameObject parent)
        {
            var go = UIUtils.CreateUIGameObject(parent, "ModdedMapBlock");
            return go.AddComponent<ModdedMapScreen>();
        }

        #region Unity Methods

        private void Awake()
        {
            // make our game object hierarchy
            var scrollRectGo = UIUtils.CreateUIGameObject(gameObject, "Scroll");
            var scrollMaskGo = UIUtils.CreateUIGameObject(scrollRectGo, "ScrollMask");

            _adjustMiniMapHandler = (_, _) => AdjustForMiniMap(false);
            Settings.MiniMapPosition.SettingChanged += _adjustMiniMapHandler;
            Settings.MiniMapScreenOffsetX.SettingChanged += _adjustMiniMapHandler;
            Settings.MiniMapScreenOffsetY.SettingChanged += _adjustMiniMapHandler;
            Settings.MiniMapSizeX.SettingChanged += _adjustMiniMapHandler;
            Settings.MiniMapSizeY.SettingChanged += _adjustMiniMapHandler;
            
            _mapView = MapView.Create(scrollMaskGo, "MapView");

            // set up mask; size will be set later in Raid/NoRaid
            var scrollMaskImage = scrollMaskGo.AddComponent<Image>();
            scrollMaskImage.color = new Color(0f, 0f, 0f, 0.5f);
            _scrollMask = scrollMaskGo.AddComponent<Mask>();

            // set up scroll rect
            OnDragStart(scrollRectGo, () =>
            {
                if (_mapView == null)
                    return;

                _targetZoom = 0f;
                _mapView.CancelPositionTween();
            });
            _scrollRect = scrollRectGo.AddComponent<ScrollRect>();
            _scrollRect.scrollSensitivity = 0;  // don't scroll on mouse wheel
            _scrollRect.movementType = ScrollRect.MovementType.Unrestricted;
            _scrollRect.viewport = _scrollMask.GetRectTransform();
            _scrollRect.content = _mapView.RectTransform;
            _scrollHandler = new Action<Vector2>(_ => _mapView.ClampToMapBounds());
            _scrollRect.onValueChanged.AddListener(_scrollHandler);
            // create map controls

            // level select slider
            var sliderPrefab = Singleton<CommonUI>.Instance.transform.Find("Common UI/InventoryScreen/Map Panel/MapBlock/ZoomScroll").gameObject;
            _levelSelectSlider = LevelSelectSlider.Create(sliderPrefab, RectTransform);
            _levelSelectSlider.OnLevelSelectedBySlider += _mapView.SelectTopLevel;
            _mapView.OnLevelSelected += (level) => _levelSelectSlider.SelectedLevel = level;
            _levelSelectSlider.gameObject.SetActive(false);

            // map select dropdown, this will call LoadMap on the first option
            var selectPrefab = Singleton<CommonUI>.Instance.transform.Find("Common UI/InventoryScreen/SkillsAndMasteringPanel/BottomPanel/SkillsPanel/Options/Filter").gameObject;
            _mapSelectDropdown = MapSelectDropdown.Create(selectPrefab, RectTransform);
            _mapSelectDropdown.OnMapSelected += ChangeMap;

            // texts
            _cursorPositionText = CursorPositionText.Create(gameObject, _mapView.RectTransform, PositionTextFontSize);
            _cursorPositionText.RectTransform.anchorMin = TextAnchor;
            _cursorPositionText.RectTransform.anchorMax = TextAnchor;

            _playerPositionText = PlayerPositionText.Create(gameObject, PositionTextFontSize);
            _playerPositionText.RectTransform.anchorMin = TextAnchor;
            _playerPositionText.RectTransform.anchorMax = TextAnchor;
            _playerPositionText.gameObject.SetActive(false);

            // read config before setting up marker providers
            ReadConfig();

            GameWorldOnDestroyPatch.OnRaidEnd += OnRaidEnd;
            
            // load initial maps from path
            _mapSelectDropdown.LoadMapDefsFromPath(MapRelPath);
            SvgUtils.Precache(_mapSelectDropdown.GetMapDefs());
        }

        // the trigger has to be added before the scroll rect: it stops a running move before the drag starts
        private static void OnDragStart(GameObject target, Action callback)
        {
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            entry.callback.AddListener(new Action<BaseEventData>(_ => callback()));
            target.AddComponent<EventTrigger>().triggers.Add(entry);
        }

        private void OnDestroy()
        {
            if (_scrollRect != null)
            {
                _scrollRect.onValueChanged.RemoveListener(_scrollHandler);
            }
            
            GameWorldOnDestroyPatch.OnRaidEnd -= OnRaidEnd;
            
            Settings.MiniMapPosition.SettingChanged -= _adjustMiniMapHandler;
            Settings.MiniMapScreenOffsetX.SettingChanged -= _adjustMiniMapHandler;
            Settings.MiniMapScreenOffsetY.SettingChanged -= _adjustMiniMapHandler;
            Settings.MiniMapSizeX.SettingChanged -= _adjustMiniMapHandler;
            Settings.MiniMapSizeY.SettingChanged -= _adjustMiniMapHandler;
        }

        private void Update()
        {
            // because we have a scroll rect, it seems to eat OnScroll via IScrollHandler
            var scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f)
            {
                if (!_mapSelectDropdown.isActiveAndEnabled || !_mapSelectDropdown.IsDropdownOpen())
                {
                    OnScroll(scroll);
                }
            }
            
            OnScrollZoomUpdate();

            // change level hotkeys
            if (!ShowingMiniMap)
            {
                if (_moveMapLevelUpShortcut.BetterIsDown())
                {
                    _levelSelectSlider.ChangeLevelBy(1);
                }

                if (_moveMapLevelDownShortcut.BetterIsDown())
                {
                    _levelSelectSlider.ChangeLevelBy(-1);
                }
            }
            
            // shift hotkeys
            var shiftMapX = 0f;
            var shiftMapY = 0f;

            if (!ShowingMiniMap)
            {
                if (_moveMapUpShortcut.BetterIsPressed())
                {
                    shiftMapY += 1f;
                }

                if (_moveMapDownShortcut.BetterIsPressed())
                {
                    shiftMapY -= 1f;
                }

                if (_moveMapLeftShortcut.BetterIsPressed())
                {
                    shiftMapX -= 1f;
                }

                if (_moveMapRightShortcut.BetterIsPressed())
                {
                    shiftMapX += 1f;
                }
            }
            
            if (shiftMapX != 0f || shiftMapY != 0f)
            {
                _targetZoom = 0f;
                _mapView.CancelPositionTween();
                _mapView.ScaledShiftMap(new Vector2(shiftMapX, shiftMapY), _moveMapSpeed * Time.deltaTime, false);
                _mapView.ClampToMapBounds();
            }

            if (ShowingMiniMap)
            {
                OnZoomMini();
            }
            else
            {
                OnZoomMain();
            }
            
            OnCenter();
            
            if (_dumpShortcut.BetterIsDown())
            {
                DumpUtils.DumpExtracts();
                DumpUtils.DumpSwitches();
                DumpUtils.DumpLocks();
            }
        }

        // private void OnDisable()
        // {
        //     OnHide();
        // }

        #endregion

        #region Show And Hide Top Level

        [HideFromIl2Cpp]
        internal void OnMapScreenShow()
        {
            if (_peekComponent != null)
            {
                _peekComponent.WasMiniMapActive = ShowingMiniMap;
                
                _peekComponent.EndPeek();
                _peekComponent.EndMiniMap();
            }

            IsShowingMapScreen = true;
            
            transform.parent.Find("MapBlock").gameObject.SetActive(false);
            transform.parent.Find("EmptyBlock").gameObject.SetActive(false);
            transform.parent.gameObject.SetActive(true);

            Show(false);
        }

        [HideFromIl2Cpp]
        internal void OnMapScreenClose()
        {
            if (_rememberMapPosition)
            {
                _savedMainMapPos = _mapView.MainMapPos;
            }
            
            Hide();
            _mapView.FlushZoom();
            IsShowingMapScreen = false;
            
            if (_peekComponent != null && _peekComponent.WasMiniMapActive)
            {
                _mapView.ApplyMiniMapZoom();
                _peekComponent.BeginMiniMap();
            }
        }

        [HideFromIl2Cpp]
        internal void Show(bool playAnimation)
        {
            if (!_initialized)
            {
                //Plugin.Log.LogInfo("Map was not initialized, is resetting size and position");
                AdjustSizeAndPosition();
                _initialized = true;
            }
            
            _isShown = true;
            gameObject.SetActive(GameUtils.ShouldShowMapInRaid());

            // zzap: Auto follows the game language and F12 can switch it; read it before the dropdown names the maps
            Lang.Refresh();

            // populate map select dropdown
            _mapSelectDropdown.LoadMapDefsFromPath(MapRelPath);

            // labels and markers are made on load, so reload the open map on a language change
            if (_mapView.CurrentMapDef != null && _loadedKorean != Lang.IsKorean)
            {
                ChangeMap(_mapView.CurrentMapDef);
            }

            if (GameUtils.IsInRaid())
            {
                // Plugin.Log.LogInfo("Showing map in raid");
                OnShowInRaid(playAnimation);
            }
            else
            {
                // Plugin.Log.LogInfo("Showing map out-of-raid");
                OnShowOutOfRaid();
            }
        }

        [HideFromIl2Cpp]
        internal void Hide()
        {
            _mapSelectDropdown?.TryCloseDropdown();

            // close isn't called when hidden
            if (GameUtils.IsInRaid())
            {
                // Plugin.Log.LogInfo("Hiding map in raid");
                OnHideInRaid();
            }
            else
            {
                // Plugin.Log.LogInfo("Hiding map out-of-raid");
                OnHideOutOfRaid();
            }

            _isShown = false;
            gameObject.SetActive(false);
        }

        [HideFromIl2Cpp]
        private void OnRaidEnd()
        {
            if (!BattleUIScreenShowPatch.IsAttached) return;
            
            // Reset saved main map position
            _savedMainMapPos = Vector2.zero;
            _mapView.IsMiniMapActive = false;
            
            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnRaidEnd(_mapView);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in OnRaidEnd");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }

            // reset peek and remove reference, it will be destroyed very shortly with parent object
            // (the hideout has none)
            if (_peekComponent != null)
            {
                _peekComponent.EndPeek();
                _peekComponent.EndMiniMap();
                Destroy(_peekComponent.gameObject);
            }

            _peekComponent = null;

            // unload map completely when raid ends, since we've removed markers
            _mapView.UnloadMap();
        }
        
        #endregion
        
        #region Size And Positioning

        [HideFromIl2Cpp]
        internal void SaveMainMapPos()
        {
            if (_rememberMapPosition)
            {
                _savedMainMapPos = _mapView.MainMapPos;
            }
        }
        
        [HideFromIl2Cpp]
        private void AdjustSizeAndPosition()
        {
            // set width and height based on inventory screen
            var rect = Singleton<CommonUI>.Instance.InventoryScreen.GetRectTransform().rect;
            RectTransform.sizeDelta = new Vector2(rect.width, rect.height);
            RectTransform.anchoredPosition = Vector2.zero;

            _scrollRect.GetRectTransform().sizeDelta = RectTransform.sizeDelta;

            _scrollMask.GetRectTransform().anchoredPosition = MaskPositionOutOfRaid;
            _scrollMask.GetRectTransform().sizeDelta = RectTransform.sizeDelta + MaskSizeModifierOutOfRaid;

            _levelSelectSlider.RectTransform.anchoredPosition = LevelSliderPosition;

            _mapSelectDropdown.RectTransform.sizeDelta = MapSelectDropdownSize;
            _mapSelectDropdown.RectTransform.anchoredPosition = MapSelectDropdownPosition;

            _cursorPositionText.RectTransform.anchoredPosition = CursorPositionTextOffset;
            _playerPositionText.RectTransform.anchoredPosition = PlayerPositionTextOffset;
        }

        [HideFromIl2Cpp]
        private void AdjustForOutOfRaid()
        {
            // adjust mask
            _scrollMask.GetRectTransform().anchoredPosition = MaskPositionOutOfRaid;
            _scrollMask.GetRectTransform().sizeDelta = RectTransform.sizeDelta + MaskSizeModifierOutOfRaid;

            // turn on cursor and off player position texts
            _cursorPositionText.gameObject.SetActive(true);
            _levelSelectSlider.gameObject.SetActive(true);
            _playerPositionText.gameObject.SetActive(false);
        }

        [HideFromIl2Cpp]
        private void AdjustForInRaid(bool playAnimation)
        {
            var speed = playAnimation ? 0.35f : 0f;
            
            // adjust mask
            _scrollMask.GetRectTransform().DOSizeDelta(RectTransform.sizeDelta + MaskSizeModifierInRaid, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOAnchorPos(MaskPositionInRaid, _transitionAnimations ? speed : 0f);
            
            // turn both cursor and player position texts on
            _cursorPositionText.gameObject.SetActive(true);
            _playerPositionText.gameObject.SetActive(true);
            _levelSelectSlider.gameObject.SetActive(!ShowingMiniMap);
        }

        [HideFromIl2Cpp]
        private void AdjustForPeek(bool playAnimation)
        {
            var speed = playAnimation ? 0.35f : 0f;
            
            // adjust mask
            _scrollMask.GetRectTransform().DOAnchorPos(Vector2.zero, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOSizeDelta(RectTransform.sizeDelta, _transitionAnimations ? speed : 0f);
            
            // turn both cursor and player position texts off
            _cursorPositionText.gameObject.SetActive(false);
            _playerPositionText.gameObject.SetActive(false);
            _levelSelectSlider.gameObject.SetActive(false);
        }

        [HideFromIl2Cpp]
        private void AdjustForMiniMap(bool playAnimation)
        {
            var speed = playAnimation ? 0.35f : 0f;
            
            var cornerPosition = ConvertEnumToScreenPos(Settings.MiniMapPosition.Value);
            
            var offset = new Vector2(Settings.MiniMapScreenOffsetX.Value, Settings.MiniMapScreenOffsetY.Value);
            offset *= ConvertEnumToScenePivot(Settings.MiniMapPosition.Value);
            
            var size = new Vector2(Settings.MiniMapSizeX.Value, Settings.MiniMapSizeY.Value);
            
            _scrollMask.GetRectTransform().DOSizeDelta(size, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOAnchorPos(offset, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOAnchorMin(cornerPosition, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOAnchorMax(cornerPosition, _transitionAnimations ? speed : 0f);
            _scrollMask.GetRectTransform().DOPivot(cornerPosition, _transitionAnimations ? speed : 0f);
            
            _cursorPositionText.gameObject.SetActive(false);
            _playerPositionText.gameObject.SetActive(false);
            _levelSelectSlider.gameObject.SetActive(false);
        }

        [HideFromIl2Cpp]
        private Vector2 ConvertEnumToScreenPos(EMiniMapPosition pos)
        {
            // 0,0 Bottom left
            // 0,1 Top left
            // 1,1 Top right
            // 1,0 Bottom right
            
            switch (pos)
            {
                case EMiniMapPosition.TopRight:
                    return new Vector2(1, 1);
                
                case EMiniMapPosition.BottomRight:
                    return new Vector2(1, 0);
                
                case EMiniMapPosition.TopLeft:
                    return new Vector2(0, 1);
                
                case EMiniMapPosition.BottomLeft:
                    return new Vector2(0, 0);
            }

            return Vector2.zero;
        }

        [HideFromIl2Cpp]
        private Vector2 ConvertEnumToScenePivot(EMiniMapPosition pos)
        {
            // Top right = neg neg
            // Bottom right = neg pos
            // Top left = pos neg
            // Bottom left = pos pos
            
            switch (pos)
            {
                case EMiniMapPosition.TopRight:
                    return new Vector2(-1, -1);
                
                case EMiniMapPosition.BottomRight:
                    return new Vector2(-1, 1);
                
                case EMiniMapPosition.TopLeft:
                    return new Vector2(1, -1);
                
                case EMiniMapPosition.BottomLeft:
                    return new Vector2(1, 1);
            }

            return Vector2.zero;
        }
        
        #endregion

        #region Show And Hide Bottom Level

        [HideFromIl2Cpp]
        private void OnShowInRaid(bool playAnimation)
        {
            if (ShowingMiniMap)
            {
                AdjustForMiniMap(playAnimation);
            }
            else if (IsPeeking)
            {
                AdjustForPeek(playAnimation);
            }
            else
            {
                AdjustForInRaid(playAnimation);
            }
            
            // filter dropdown to only maps containing the internal map name
            var mapInternalName = GameUtils.GetCurrentMapInternalName();
            _mapSelectDropdown.FilterByInternalMapName(mapInternalName);
            _mapSelectDropdown.LoadFirstAvailableMap();
            
            if (ShowingMiniMap)
            {
                _levelSelectSlider.gameObject.SetActive(false);
            }

            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnShowInRaid(_mapView);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in OnShowInRaid");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }

            // rest of this function needs player
            var player = GameUtils.GetMainPlayer();
            if (player is null)
            {
                return;
            }

            var mapPosition = MathUtils.ConvertToMapPosition(((IPlayer)player).Position);

            // select layers to show
            if (_autoSelectLevel)
            {
                _mapView.SelectLevelByCoords(mapPosition);
            }

            // Don't set the map position if we're the mini-map, otherwise it can cause artifacting
            if (_rememberMapPosition && !ShowingMiniMap && _mapView.MainMapPos != Vector2.zero)
            {
                _mapView.ApplyMainMapZoom();
    
                var tweenTime = _transitionAnimations && _mapView.MainMapPos != _savedMainMapPos ? 0.35f : 0f;
                _mapView.SetMapPos(_savedMainMapPos, tweenTime);
                return;
            }
            
            if (!_rememberMapPosition && !_autoCenterOnPlayerMarker && !ShowingMiniMap)
            {
                _mapView.ApplyMainMapZoom();
                _mapView.SetMapZoom(_mapView.ZoomOpen, 0f);
                return;
            }
            
            // Auto centering while the minimap is active here can cause artifacting
            if (_autoCenterOnPlayerMarker && !ShowingMiniMap)
            {
                // Reset the zoom level
                _mapView.ApplyMainMapZoom();
                if (_resetZoomOnCenter && !ShowingMiniMap)
                {
                    // change zoom to desired level
                    _mapView.SetMapZoom(GetInRaidStartingZoom(), 0);
                }
                // shift map to player position, Vector3 to Vector2 discards z
                _mapView.ShiftMapToPlayer(mapPosition, 0, false);
            }
        }

        [HideFromIl2Cpp]
        private void OnHideInRaid()
        {
            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnHideInRaid(_mapView);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in OnHideInRaid");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }
        }

        [HideFromIl2Cpp]
        private void OnShowOutOfRaid()
        {
            AdjustForOutOfRaid();

            // clear filter on dropdown
            _mapSelectDropdown.ClearFilter();

            // load first available map if no maps loaded
            if (_mapView.CurrentMapDef == null)
            {
                _mapSelectDropdown.LoadFirstAvailableMap();
            }

            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnShowOutOfRaid(_mapView);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in OnShowOutOfRaid");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }
        }

        [HideFromIl2Cpp]
        private void OnHideOutOfRaid()
        {
            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnHideOutOfRaid(_mapView);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in OnHideOutOfRaid");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }
        }

        #endregion
        
        #region Map Manipulation
        
        [HideFromIl2Cpp]
        private void OnScroll(float scrollAmount)
        {
            if (IsPeeking || ShowingMiniMap)
            {
                return;
            }

            if (Input.GetKey(KeyCode.LeftShift))
            {
                if (scrollAmount > 0)
                {
                    _levelSelectSlider.ChangeLevelBy(1);
                }
                else
                {
                    _levelSelectSlider.ChangeLevelBy(-1);
                }
                return;
            }

            // Initialize target zoom if not set
            if (_targetZoom == 0f)
            {
                _targetZoom = _mapView.ZoomMain;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _mapView.RectTransform, Input.mousePosition, null, out Vector2 mouseRelative);

            _targetZoom = Mathf.Clamp(
                _targetZoom + scrollAmount * _targetZoom * ScrollZoomScaler,
                _mapView.ZoomMin,
                _mapView.ZoomMax);

            _zoomFocusPoint = mouseRelative;
        }
        
        [HideFromIl2Cpp]
        private void OnScrollZoomUpdate()
        {
            // Return early if there's nothing to change, this is in Update
            if (_targetZoom == 0f || IsPeeking || ShowingMiniMap) 
                return;

            var currentZoom = _mapView.ZoomMain;
            if (Mathf.Abs(currentZoom - _targetZoom) < 0.0001f)
            {
                _targetZoom = 0f;
                return;
            }

            var newZoom = Mathf.Lerp(currentZoom, _targetZoom, ScrollZoomLerpSpeed * Time.deltaTime);
            var zoomDelta = newZoom - currentZoom;

            _mapView.IncrementalZoomInto(zoomDelta, _zoomFocusPoint, 0f);
        }

        [HideFromIl2Cpp]
        private void OnZoomMain()
        {
            var zoomAmount = 0f;
            
            if (_zoomMainMapOutShortcut.BetterIsPressed())
            {
                zoomAmount -= 1f;
            }

            if (_zoomMainMapInShortcut.BetterIsPressed())
            {
                zoomAmount += 1f;
            }
            
            if (zoomAmount != 0f)
            {
                // Cancel any existing scroll zoom
                _targetZoom = 0f;
                
                zoomAmount = _mapView.ZoomMain * zoomAmount * (_zoomMapHotkeySpeed * Time.deltaTime);
                if (IsPeeking)
                {
                    var player = GameUtils.GetMainPlayer();
                    var mapPosition = MathUtils.ConvertToMapPosition(((IPlayer)player).Position);
                    _mapView.IncrementalZoomInto(zoomAmount, mapPosition, 0f);
                }
                else
                {
                    if (_zoomMainMapToMouse)
                    {
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(
                            _mapView.RectTransform, Input.mousePosition, null, out Vector2 mouseRelative);
                        _mapView.IncrementalZoomInto(zoomAmount, mouseRelative, 0f);
                    }
                    else
                    {
                        var currentCenter = _mapView.RectTransform.anchoredPosition / _mapView.ZoomMain;
                        _mapView.IncrementalZoomInto(zoomAmount, currentCenter, 0f);
                    }
                }
        
                return;
            }
            
            _mapView.SetMapZoom(_mapView.ZoomMain, 0f);
        }

        [HideFromIl2Cpp]
        private void OnZoomMini()
        {
            var zoomAmount = 0f;
            
            if (_zoomMiniMapOutShortcut.BetterIsPressed())
            {
                zoomAmount -= 1f;
            }
            
            if (_zoomMiniMapInShortcut.BetterIsPressed())
            {
                zoomAmount += 1f;
            }
            
            if (zoomAmount != 0f)
            {
                // Cancel any existing scroll zoom
                _targetZoom = 0f;
                
                var player = GameUtils.GetMainPlayer();
                var mapPosition = MathUtils.ConvertToMapPosition(((IPlayer)player).Position);
                zoomAmount = _mapView.ZoomMini * zoomAmount * (_zoomMapHotkeySpeed * Time.deltaTime);
                    
                _mapView.IncrementalZoomIntoMiniMap(zoomAmount, mapPosition, 0.0f);
                
                return;
            }
            
            _mapView.SetMapZoom(_mapView.ZoomMini, 0f, false, true);
        }

        [HideFromIl2Cpp]
        private void OnCenter()
        {
            if (_centerPlayerShortcut.BetterIsDown())
            {
                CenterOnPlayer(false);
                return;
            }
    
            if (ShowingMiniMap)
            {
                _miniMapUpdateTimer -= Time.deltaTime;
                if (_miniMapUpdateTimer > 0f)
                {
                    return;
                }
                _miniMapUpdateTimer = _miniMapUpdateInterval;
                CenterOnPlayer(true);
            }
        }

        [HideFromIl2Cpp]
        private void CenterOnPlayer(bool isMini)
        {
            var player = GameUtils.GetMainPlayer();
            if (player is null)
            {
                return;
            }
    
            var mapPosition = MathUtils.ConvertToMapPosition(((IPlayer)player).Position);
            _mapView.ShiftMapToCoordinate(mapPosition, isMini ? 0f : PositionTweenTime, isMini);
            _mapView.SelectLevelByCoords(mapPosition);
        }

        #endregion

        #region Config and Marker Providers

        [HideFromIl2Cpp]
        internal void ReadConfig()
        {
            _centerPlayerShortcut = Settings.CenterOnPlayerHotkey.Value;
            _dumpShortcut = Settings.DumpInfoHotkey.Value;

            _moveMapUpShortcut = Settings.MoveMapUpHotkey.Value;
            _moveMapDownShortcut = Settings.MoveMapDownHotkey.Value;
            _moveMapLeftShortcut = Settings.MoveMapLeftHotkey.Value;
            _moveMapRightShortcut = Settings.MoveMapRightHotkey.Value;
            _moveMapSpeed = Settings.MapMoveHotkeySpeed.Value;

            _moveMapLevelUpShortcut = Settings.ChangeMapLevelUpHotkey.Value;
            _moveMapLevelDownShortcut = Settings.ChangeMapLevelDownHotkey.Value;

            _zoomMainMapInShortcut = Settings.ZoomMapInHotkey.Value;
            _zoomMainMapOutShortcut = Settings.ZoomMapOutHotkey.Value;
            
            _zoomMiniMapInShortcut = Settings.ZoomInMiniMapHotkey.Value;
            _zoomMiniMapOutShortcut = Settings.ZoomOutMiniMapHotkey.Value;
            
            _zoomMapHotkeySpeed = Settings.ZoomMapHotkeySpeed.Value;

            _zoomMainMapToMouse = Settings.ZoomMainMapToMouse.Value;

            _autoCenterOnPlayerMarker = Settings.AutoCenterOnPlayerMarker.Value;
            _resetZoomOnCenter = Settings.ResetZoomOnCenter.Value;
            _rememberMapPosition = Settings.RetainMapPosition.Value;
            
            _autoSelectLevel = Settings.AutoSelectLevel.Value;
            _centeringZoomResetPoint = Settings.CenteringZoomResetPoint.Value;

            _transitionAnimations = Settings.MapTransitionEnabled.Value;
            _miniMapUpdateInterval = Settings.MiniMapUpdateInterval.Value;
            
            if (_peekComponent != null)
            {
                _peekComponent.PeekShortcut = Settings.PeekShortcut.Value;
                _peekComponent.HoldForPeek = Settings.HoldForPeek.Value;
                _peekComponent.HideMinimapShortcut = Settings.MiniMapShowOrHide.Value;
            }

            AddRemoveMarkerProvider<PlayerMarkerProvider>(Settings.ShowPlayerMarker.Value);
            AddRemoveMarkerProvider<QuestMarkerProvider>(Settings.ShowQuestsInRaid.Value);
            AddRemoveMarkerProvider<LockedDoorMarkerMutator>(Settings.ShowLockedDoorStatus.Value);
            AddRemoveMarkerProvider<BackpackMarkerProvider>(Settings.ShowDroppedBackpackInRaid.Value);
            AddRemoveMarkerProvider<BTRMarkerProvider>(Settings.ShowBTRInRaid.Value);
            AddRemoveMarkerProvider<AirdropMarkerProvider>(Settings.ShowAirdropsInRaid.Value);
            AddRemoveMarkerProvider<LootMarkerProvider>(Settings.ShowWishListItemsInRaid.Value);
            AddRemoveMarkerProvider<HiddenStashMarkerProvider>(Settings.ShowHiddenStashesInRaid.Value);
            AddRemoveMarkerProvider<TransitMarkerProvider>(Settings.ShowTransitPointsInRaid.Value);
            AddRemoveMarkerProvider<SecretMarkerProvider>(Settings.ShowSecretPointsInRaid.Value);
            
            if (Settings.ShowAirdropsInRaid.Value)
            {
                GetMarkerProvider<AirdropMarkerProvider>()
                    .RefreshMarkers();
            }

            if (Settings.ShowWishListItemsInRaid.Value)
            {
                GetMarkerProvider<LootMarkerProvider>()
                    .RefreshMarkers();
            }

            if (Settings.ShowHiddenStashesInRaid.Value)
            {
                GetMarkerProvider<HiddenStashMarkerProvider>()
                    .RefreshMarkers();
            }

            // Transits
            if (Settings.ShowTransitPointsInRaid.Value)
            {
                GetMarkerProvider<TransitMarkerProvider>()
                    .RefreshMarkers(_mapView);
            }

            // Secret Exfils
            AddRemoveMarkerProvider<SecretMarkerProvider>(Settings.ShowSecretPointsInRaid.Value);
            if (Settings.ShowSecretPointsInRaid.Value)
            {
                var provider = GetMarkerProvider<SecretMarkerProvider>();
                provider.ShowExtractStatusInRaid = Settings.ShowExtractStatusInRaid.Value;
            }

            // Exfils
            AddRemoveMarkerProvider<ExtractMarkerProvider>(Settings.ShowExtractsInRaid.Value);
            if (Settings.ShowExtractsInRaid.Value)
            {
                var provider = GetMarkerProvider<ExtractMarkerProvider>();
                provider.ShowExtractStatusInRaid = Settings.ShowExtractStatusInRaid.Value;
            }

            // other player markers
            var needOtherPlayerMarkers = Settings.ShowFriendlyPlayerMarkersInRaid.Value
                                      || Settings.ShowEnemyPlayerMarkersInRaid.Value
                                      || Settings.ShowBossMarkersInRaid.Value
                                      || Settings.ShowScavMarkersInRaid.Value;

            AddRemoveMarkerProvider<OtherPlayersMarkerProvider>(needOtherPlayerMarkers);
            
            if (needOtherPlayerMarkers)
            {
                var provider = GetMarkerProvider<OtherPlayersMarkerProvider>();
                provider.ShowFriendlyPlayers = ServerConfig.Current.AllowShowFriendlyPlayerMarkersInRaid && Settings.ShowFriendlyPlayerMarkersInRaid.Value;
                provider.ShowEnemyPlayers = ServerConfig.Current.AllowShowEnemyPlayerMarkersInRaid && Settings.ShowEnemyPlayerMarkersInRaid.Value;
                provider.ShowScavs = ServerConfig.Current.AllowShowScavMarkersInRaid && Settings.ShowScavMarkersInRaid.Value;
                provider.ShowBosses = ServerConfig.Current.AllowShowBossMarkersInRaid && Settings.ShowBossMarkersInRaid.Value;
                
                provider.RefreshMarkers();
            }

            // corpse markers
            var needCorpseMarkers = Settings.ShowFriendlyCorpsesInRaid.Value
                                 || Settings.ShowKilledCorpsesInRaid.Value
                                 || Settings.ShowFriendlyKilledCorpsesInRaid.Value
                                 || Settings.ShowBossCorpsesInRaid.Value
                                 || Settings.ShowOtherCorpsesInRaid.Value;

            AddRemoveMarkerProvider<CorpseMarkerProvider>(needCorpseMarkers);
            if (needCorpseMarkers)
            {
                var provider = GetMarkerProvider<CorpseMarkerProvider>();
                provider.ShowFriendlyCorpses = Settings.ShowFriendlyCorpsesInRaid.Value;
                provider.ShowKilledCorpses = Settings.ShowKilledCorpsesInRaid.Value;
                provider.ShowFriendlyKilledCorpses = Settings.ShowFriendlyKilledCorpsesInRaid.Value;
                provider.ShowBossCorpses = Settings.ShowBossCorpsesInRaid.Value;
                provider.ShowOtherCorpses = Settings.ShowOtherCorpsesInRaid.Value;
                
                provider.RefreshMarkers();
            }
            
            if (ModDetection.HeliCrashLoaded)
            {
                AddRemoveMarkerProvider<HeliCrashMarkerProvider>(Settings.ShowHeliCrashMarker.Value);
            }
        }

        [HideFromIl2Cpp]
        internal void TryAddPeekComponent(EftBattleUIScreen battleUI)
        {
            // Peek component already instantiated, return
            if (_peekComponent != null)
            {
                return;
            }

            Plugin.Log.LogInfo("Trying to attach peek component to BattleUI");

            _peekComponent = MapPeekComponent.Create(battleUI.gameObject);
            _peekComponent.MapScreen = this;
            _peekComponent.MapScreenTrueParent = ParentTransform;

            ReadConfig();
        }
        
        [HideFromIl2Cpp]
        public void AddRemoveMarkerProvider<T>(bool status) where T : IDynamicMarkerProvider, new()
        {
            if (status && !_dynamicMarkerProviders.ContainsKey(typeof(T)))
            {
                _dynamicMarkerProviders[typeof(T)] = new T();

                // if the map is shown, need to call OnShowXXXX
                if (_isShown && GameUtils.IsInRaid())
                {
                    _dynamicMarkerProviders[typeof(T)].OnShowInRaid(_mapView);
                }
                else if (_isShown && !GameUtils.IsInRaid())
                {
                    _dynamicMarkerProviders[typeof(T)].OnShowOutOfRaid(_mapView);
                }
            }
            else if (!status && _dynamicMarkerProviders.ContainsKey(typeof(T)))
            {
                _dynamicMarkerProviders[typeof(T)].OnDisable(_mapView);
                _dynamicMarkerProviders.Remove(typeof(T));
            }
        }

        [HideFromIl2Cpp]
        private T GetMarkerProvider<T>() where T : IDynamicMarkerProvider
        {
            if (!_dynamicMarkerProviders.ContainsKey(typeof(T)))
            {
                return default;
            }

            return (T)_dynamicMarkerProviders[typeof(T)];
        }

        #endregion

        #region Utils And Caching

        [HideFromIl2Cpp]
        private float GetInRaidStartingZoom()
        {
            var startingZoom = _mapView.ZoomMin;
            startingZoom += _centeringZoomResetPoint * (_mapView.ZoomMax - _mapView.ZoomMin);

            return startingZoom;
        }

        [HideFromIl2Cpp]
        private void ChangeMap(MapDef mapDef)
        {
            if (mapDef == null || (_mapView.CurrentMapDef == mapDef && _loadedKorean == Lang.IsKorean))
            {
                return;
            }

            var languageChanged = _loadedKorean != Lang.IsKorean;
            _loadedKorean = Lang.IsKorean;
            Plugin.Log.LogInfo($"MapScreen: Loading map {mapDef.DisplayName}");

            // Reset size and position when loading map and in raid
            if (GameUtils.IsInRaid())
            {
                // Plugin.Log.LogInfo($"MapScreen: Resetting Map Size");
                AdjustSizeAndPosition();
            }
            
            _mapView.CancelPositionTween();
            _targetZoom = 0f;
            _savedMainMapPos = Vector2.zero;
            
            _mapView.LoadMap(mapDef, _scrollMask.GetRectTransform(), languageChanged);

            _mapSelectDropdown.OnLoadMap(mapDef);
            _levelSelectSlider.OnLoadMap(mapDef, _mapView.SelectedLevel);

            foreach (var dynamicProvider in _dynamicMarkerProviders.Values)
            {
                try
                {
                    dynamicProvider.OnMapChanged(_mapView, mapDef);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Dynamic marker provider {dynamicProvider} threw exception in ChangeMap");
                    Plugin.Log.LogError($"  Exception given was: {e.Message}");
                    Plugin.Log.LogError($"  {e.StackTrace}");
                }
            }
        }

        #endregion
    }
}
