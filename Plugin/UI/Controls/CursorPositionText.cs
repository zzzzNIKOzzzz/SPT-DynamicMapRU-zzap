using System;
using DynamicMaps.Utils;
using UnityEngine;

namespace DynamicMaps.UI.Controls
{
    public class CursorPositionText : AbstractTextControl
    {
        public CursorPositionText(IntPtr pointer) : base(pointer) { }

        private RectTransform _mapViewTransform;

        public static CursorPositionText Create(GameObject parent, RectTransform mapViewTransform, float fontSize)
        {
            var text = Create<CursorPositionText>(parent, "CursorPositionText", fontSize);
            text._mapViewTransform = mapViewTransform;

            return text;
        }

        private void Update()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _mapViewTransform, Input.mousePosition, null, out Vector2 mouseRelative);
            Text.text = $"{Lang.T("Cursor", "커서", "Курсор")}: {mouseRelative.x:F} {mouseRelative.y:F}";
        }
    }
}
