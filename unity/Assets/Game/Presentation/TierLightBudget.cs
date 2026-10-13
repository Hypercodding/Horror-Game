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

        /// <summary>Quality governor overrides (Day 27): fraction of fog cards kept, and whether teammates' lights may cast
        /// shadows. The player's flashlight (index 0) keeps its shadow whenever the tier allows one: it shows the monster.</summary>
        public static float GovernorFogCardFraction = 1f;
        public static bool GovernorTeammateShadows = true;

        public static void ReapplyAll()
        {
            foreach (var b in FindObjectsByType<TierLightBudget>(FindObjectsSortMode.None)) b.Apply(TierBudget.CurrentTier);
        }

        private int[] _rank = new int[0];       // flashlight indices, nearest first; 0 (the player) always leads
        private float[] _dist = new float[0];
        private float _nextRank;
        private const float RankEverySeconds = 0.5f;

        private void OnEnable() => Apply(TierBudget.CurrentTier);

        private void Update()
        {
            if (TierBudget.CurrentTier != _appliedTier) { Apply(TierBudget.CurrentTier); return; }
            // only matters when the realtime cap hides some lights: re-rank teammates by distance twice a second
            if (flashlights.Length > TierBudget.RealtimeLights(_appliedTier) && Time.unscaledTime >= _nextRank)
            {
                _nextRank = Time.unscaledTime + RankEverySeconds;
                if (Rank()) Apply(_appliedTier);
            }
        }

        /// <summary>Sorts teammates' lights by distance to the main camera (allocation-free insertion sort).
        /// Returns true when the order changed.</summary>
        public bool Rank()
        {
            EnsureRank();
            var cam = Camera.main;
            if (cam == null) return false;
            Vector3 eye = cam.transform.position;
            for (int i = 0; i < flashlights.Length; i++)
                _dist[i] = flashlights[i] == null ? float.MaxValue : (flashlights[i].transform.position - eye).sqrMagnitude;
            bool changed = false;
            for (int i = 2; i < _rank.Length; i++)
            {
                int v = _rank[i];
                int j = i - 1;
                while (j >= 1 && _dist[_rank[j]] > _dist[v]) { _rank[j + 1] = _rank[j]; j--; changed = true; }
                _rank[j + 1] = v;
            }
            return changed;
        }

        private void EnsureRank()
        {
            if (_rank.Length == flashlights.Length) return;
            _rank = new int[flashlights.Length];
            _dist = new float[flashlights.Length];
            for (int i = 0; i < _rank.Length; i++) _rank[i] = i;
        }

        public void Apply(int tier)
        {
            _appliedTier = tier;
            EnsureRank();
            int shadowed = TierBudget.ShadowedLights(tier);
            int realtime = TierBudget.RealtimeLights(tier);
            bool showBeams = TierBudget.Beams(tier);
            for (int r = 0; r < _rank.Length; r++)
            {
                int i = _rank[r];
                var light = flashlights[i];
                if (light == null) continue;
                bool on = r < realtime;
                light.enabled = on;
                light.shadows = on && r < shadowed && (i == 0 || GovernorTeammateShadows) ? LightShadows.Soft : LightShadows.None;
                // beams[k] belongs to teammate k (flashlights[k + 1]); a beam without its light would be a lie
                int beam = i - 1;
                if (beam >= 0 && beam < beams.Length && beams[beam] != null) beams[beam].SetActive(showBeams && on);
            }
            for (int k = flashlights.Length - 1; k < beams.Length; k++)
                if (k >= 0 && beams[k] != null) beams[k].SetActive(showBeams);
            int cards = Mathf.Max(1, Mathf.FloorToInt(TierBudget.FogCards(tier) * GovernorFogCardFraction));
            for (int i = 0; i < fogCards.Length; i++)
                if (fogCards[i] != null) fogCards[i].SetActive(i < cards);
        }
    }
}
