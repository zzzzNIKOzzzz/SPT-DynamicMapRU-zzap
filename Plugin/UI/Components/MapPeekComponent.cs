using System;
using DynamicMaps.Config;
using DynamicMaps.Utils;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;

namespace DynamicMaps.UI.Components
{
    internal class MapPeekComponent : MonoBehaviour
    {
        public MapPeekComponent(IntPtr pointer) : base(pointer) { }

        [HideFromIl2Cpp]
        public ModdedMapScreen MapScreen { get; set; }
        [HideFromIl2Cpp]
        public RectTransform MapScreenTrueParent { get; set; }

        [HideFromIl2Cpp]
        public RectTransform RectTransform { get; private set; }
        [HideFromIl2Cpp]
        public KeyboardShortcut PeekShortcut { get; set; }
        [HideFromIl2Cpp]
        public KeyboardShortcut HideMinimapShortcut { get; set; }
        [HideFromIl2Cpp]
        public bool HoldForPeek { get; set; }  // opposite is peek toggle
        [HideFromIl2Cpp]
        public bool IsPeeking { get; private set; }
        private static bool IsMiniMapEnabled => Settings.MiniMapEnabled.Value;
        [HideFromIl2Cpp]
        public bool ShowingMiniMap { get; private set; }
        [HideFromIl2Cpp]
        public bool WasMiniMapActive { get; set; }
        private bool IsMiniMapHidden = false;
        
        internal static MapPeekComponent Create(GameObject parent)
        {
            var go = UIUtils.CreateUIGameObject(parent, "MapPeek");
            go.GetRectTransform().sizeDelta = parent.GetRectTransform().sizeDelta;

            var component = go.AddComponent<MapPeekComponent>();

            return component;
        }

        private void Awake()
        {
            RectTransform = gameObject.GetRectTransform();
        }

        private void Update()
        {
            if (!GameUtils.ShouldShowMapInRaid())
            {
                if (ShowingMiniMap)
                {
                    EndMiniMap();
                }

                if (IsPeeking)
                {
                    EndPeek();
                }

                return;
            }
            
            HandleMinimapState();
            HandlePeekState();
        }

        [HideFromIl2Cpp]
        private void HandleMinimapState()
        {
            if (!IsMiniMapEnabled)
            {
                if (ShowingMiniMap)
                {
                    EndMiniMap();
                    WasMiniMapActive = false;
                }
                
                return;
            }
            
            if (HideMinimapShortcut.BetterIsDown())
            {
                IsMiniMapHidden = !IsMiniMapHidden;
                
                if (!IsMiniMapHidden && !ShowingMiniMap)
                {
                    BeginMiniMap(false);
                }
                else
                {
                    EndMiniMap();
                }

                return;
            }

            if (IsMiniMapHidden) return;
            
            if (!IsPeeking && !MapScreen.IsShowingMapScreen)
            {
                BeginMiniMap();
            }
            else
            {
                EndMiniMap();
            }
        }

        [HideFromIl2Cpp]
        private void HandlePeekState()
        {
            if (HoldForPeek && PeekShortcut.BetterIsPressed() != IsPeeking)
            {
                // hold for peek
                if (PeekShortcut.BetterIsPressed())
                {
                    WasMiniMapActive = ShowingMiniMap;
                    MapScreen.SaveMainMapPos();
                    EndMiniMap();
                    BeginPeek(WasMiniMapActive && !IsMiniMapHidden);
                }
                else
                {
                    EndPeek();
                }
            }
            else if (!HoldForPeek && PeekShortcut.BetterIsDown())
            {
                // toggle peek
                if (!IsPeeking)
                {
                    WasMiniMapActive = ShowingMiniMap;
                    MapScreen.SaveMainMapPos();
                    EndMiniMap();
                    BeginPeek(WasMiniMapActive);
                }
                else
                {
                    EndPeek();
                }
            }
        }
        
        [HideFromIl2Cpp]
        private void BeginPeek(bool playAnimation = true)
        {
            if (IsPeeking) return;
            
            // just in case something else is attached and tries to be in front
            transform.SetAsLastSibling();

            IsPeeking = true;
            
            // attach map screen to peek mask
            MapScreen.transform.SetParent(RectTransform);
            MapScreen.Show(playAnimation);
        }

        [HideFromIl2Cpp]
        internal void EndPeek()
        {
            if (!IsPeeking) return;

            IsPeeking = false;
            
            // un-attach map screen and re-attach to true parent
            MapScreen.Hide();
            MapScreen.transform.SetParent(MapScreenTrueParent);

            if (WasMiniMapActive)
            {
                BeginMiniMap();
            }
        }
    
        [HideFromIl2Cpp]
        internal void BeginMiniMap(bool playAnimation = true)
        {
            if (ShowingMiniMap) return;
            
            ShowingMiniMap = true;
            MapScreen.MapView.IsMiniMapActive = true;
            MapScreen.MapView.ApplyMiniMapZoom();
            
            // just in case something else is attached and tries to be in front
            transform.SetAsLastSibling();
            
            MapScreen.transform.SetParent(RectTransform);
            MapScreen.Show(playAnimation);
        }

        [HideFromIl2Cpp]
        internal void EndMiniMap()
        {
            if (!ShowingMiniMap) return;
            
            ShowingMiniMap = false;
            MapScreen.MapView.IsMiniMapActive = false;
            
            MapScreen.Hide();
            MapScreen.transform.SetParent(MapScreenTrueParent);
        }
    }
}
