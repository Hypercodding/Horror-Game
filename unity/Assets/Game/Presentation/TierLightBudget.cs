using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// Applies the tier budget to a scene: shadows on the first N flashlights (in priority order: the player's first),
    /// N fog cards, and beam cones only where the tier allows. Re-applies when the quality level changes.
    /// </summary>
    public sealed class TierLightBudget : MonoBehaviour
    {
        [Tooltip("Flashlights in priority order; element 0 is the player's (its shadow shows the monster).")]
        public Light[] flashlights = new Light[0];
        public GameObject[] fogCards = new GameObject[0];
        public GameObject[] beams = new GameObject[0];

        private int _appliedTier = -1;

        private void OnEnable() => Apply(TierBudget.CurrentTier);

        private void Update()
        {
            if (TierBudget.CurrentTier != _appliedTier) Apply(TierBudget.CurrentTier);
        }

        public void Apply(int tier)
        {
            _appliedTier = tier;
            int shadowed = TierBudget.ShadowedLights(tier);
            for (int i = 0; i < flashlights.Length; i++)
                if (flashlights[i] != null) flashlights[i].shadows = i < shadowed ? LightShadows.Soft : LightShadows.None;
            int cards = TierBudget.FogCards(tier);
            for (int i = 0; i < fogCards.Length; i++)
                if (fogCards[i] != null) fogCards[i].SetActive(i < cards);
            bool showBeams = TierBudget.Beams(tier);
            foreach (var b in beams)
                if (b != null) b.SetActive(showBeams);
        }
    }
}
