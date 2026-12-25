#nullable disable
using System;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace Spt50
{
    public sealed class PluginRunner : MonoBehaviour
    {
        private static Action _update, _lateUpdate, _onGui;

        public PluginRunner(IntPtr pointer) : base(pointer) { }

        internal static void Start(BasePlugin plugin, Action update = null, Action lateUpdate = null, Action onGui = null)
        {
            _update = update;
            _lateUpdate = lateUpdate;
            _onGui = onGui;
            plugin.AddComponent<PluginRunner>();
        }

        private void Update() => _update?.Invoke();
        private void LateUpdate() => _lateUpdate?.Invoke();
        private void OnGUI() => _onGui?.Invoke();
    }
}
