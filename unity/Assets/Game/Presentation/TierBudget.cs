using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// Per-tier presentation budgets from research/07 (quality levels 0 Low, 1 Mid, 2 High, 3 Ultra).
    /// Presentation only: nothing here touches game rules.
    /// </summary>
    public static class TierBudget
    {
        /// <summary>Realtime lights allowed to cast shadows: Low 0, Mid 1 (the flashlight on the monster), High 3.</summary>
        public static int ShadowedLights(int tier) => tier <= 0 ? 0 : tier == 1 ? 1 : tier == 2 ? 3 : 4;

        /// <summary>Realtime lights drawn (research/07): Low 3, Mid 5, High 6. With five players, Low lights only the
        /// player's flashlight and the two nearest teammates'.</summary>
        public static int RealtimeLights(int tier) => tier <= 0 ? 3 : tier == 1 ? 5 : tier == 2 ? 6 : 8;

        /// <summary>Fog cards drawn: Low 3, Mid and High 6.</summary>
        public static int FogCards(int tier) => tier <= 0 ? 3 : 6;

        /// <summary>Whether flashlight beam cones are drawn (additive overdraw): Mid and up.</summary>
        public static bool Beams(int tier) => tier >= 1;

        public static int CurrentTier => Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, 3);
    }
}
