using System;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>Whatever shows the settings screen: the in-match HUD, or the office (home screen).</summary>
    public interface ISettingsHost
    {
        Font UiFont { get; }
        Sprite RoundedSprite { get; }
        Sprite DiscSprite { get; }
        void ApplyVisualSettings(GameSettings s);
        /// <summary>Saves and hides the settings screen (its Done button).</summary>
        void CloseSettings(GameSettings s);
        /// <summary>The "Leave to office" button's action, or null for no such button (in the office itself).</summary>
        Action Leave { get; }
    }
}
