using System;
using DynamicMaps.Utils;
using EFT;
using UnityEngine;

namespace DynamicMaps.UI.Controls
{
    public class PlayerPositionText : AbstractTextControl
    {
        public PlayerPositionText(IntPtr pointer) : base(pointer) { }

        public static PlayerPositionText Create(GameObject parent, float fontSize)
        {
            var text = Create<PlayerPositionText>(parent, "PlayerPositionText", fontSize);
            return text;
        }

        private void Update()
        {
            var player = GameUtils.GetMainPlayer();
            if (player == null)
            {
                return;
            }

            var mapPosition = MathUtils.ConvertToMapPosition(((IPlayer)player).Position);
            Text.text = $"{Lang.T("Player", "플레이어", "Игрок")}: {mapPosition.x:F} {mapPosition.y:F} {mapPosition.z:F}";
        }
    }
}
