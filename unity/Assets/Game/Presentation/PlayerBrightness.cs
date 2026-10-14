using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The Settings brightness, applied so it always shows (it did not: the slider changed whichever volume Unity found
    /// first, often a room's darkness volume, so nothing moved). One global volume above every other carries only the
    /// exposure: the scene's own exposure (its main global volume) plus the player's offset.
    /// </summary>
    public static class PlayerBrightness
    {
        private static Volume _volume;
        private static ColorAdjustments _grade;
        private static float _sceneExposure;

        public static void Apply(float offset)
        {
            if (_volume == null) Build();
            _grade.postExposure.value = _sceneExposure + offset;
        }

        private static void Build()
        {
            // the scene's own look: the main global volume (highest priority global one that sets exposure)
            _sceneExposure = 0f;
            float best = float.MinValue;
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isGlobal || v.sharedProfile == null || v.priority <= best) continue;
                if (v.sharedProfile.TryGet(out ColorAdjustments ca) && ca.postExposure.overrideState) { best = v.priority; _sceneExposure = ca.postExposure.value; }
            }
            var go = new GameObject("PlayerBrightness");
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 1000f;
            _volume.weight = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _grade = profile.Add<ColorAdjustments>(false);
            _grade.postExposure.overrideState = true;
            _volume.profile = profile;
        }
    }
}
