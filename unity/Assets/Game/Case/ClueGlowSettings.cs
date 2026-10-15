using UnityEngine;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// How strongly clues glow (owner: "glowing so that they can be recognised clearly, but not very much"). Built by
    /// the editor script ClueGlowSetup into Resources/ClueGlowSettings.asset; dial the numbers there (or in the builder,
    /// which owns them). Levels are the additive edge brightness in linear units; bloom starts at 0.9, keep well under.
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Laws/Clue Glow Settings")]
    public sealed class ClueGlowSettings : ScriptableObject
    {
        public const string ResourcePath = "ClueGlowSettings";

        [Tooltip("HollowLaws/ClueGlow material (each clue gets its own copy).")]
        public Material material;
        [Tooltip("Warm, like old paper catching a lamp.")]
        public Color color = new Color(1f, 0.72f, 0.42f);
        [Tooltip("Far away and outside the torch beam: barely there.")]
        public float idle = 0.05f;
        [Tooltip("Within nearDistance of the player.")]
        public float near = 0.11f;
        [Tooltip("In the torch beam (adds to near; capped by max).")]
        public float beam = 0.09f;
        [Tooltip("Never brighter than this (bloom threshold is 0.9 after the surface's own light).")]
        public float max = 0.2f;
        [Tooltip("Metres: inside this the glow is at its 'near' level.")]
        public float nearDistance = 4f;
        [Tooltip("Metres: beyond this the glow is off (fog fades it before that too).")]
        public float farDistance = 14f;
        [Tooltip("Seconds per slow breath.")]
        public float breathePeriod = 3f;
        [Tooltip("0..1: how much the breath dims the glow at its low point.")]
        [Range(0f, 1f)] public float breatheDepth = 0.35f;
        [Tooltip("Seconds to ease to a new level (the beam passing over, walking up).")]
        public float ease = 0.5f;
        [Tooltip("Edge falloff: higher = a thinner rim.")]
        public float rimPower = 2.2f;
        [Tooltip("0..1: share of the glow on surfaces facing you (flat paper seen from above).")]
        [Range(0f, 1f)] public float faceShare = 0.3f;
        [Tooltip("Binding items glow too.")]
        public bool items = false;

        private static ClueGlowSettings _loaded;
        private static bool _tried;

        /// <summary>The project's settings (Resources), or null when the builder has not made them.</summary>
        public static ClueGlowSettings Load()
        {
            if (!_tried) { _loaded = Resources.Load<ClueGlowSettings>(ResourcePath); _tried = true; }
            return _loaded;
        }
    }
}
