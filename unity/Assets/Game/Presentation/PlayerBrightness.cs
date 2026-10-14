using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The Settings brightness. It shifts every volume's own exposure by the player's offset: the scene's look, and each
    /// room's lights-out darkness, all move together, so a dark room stays darker than a lit one at any setting and
    /// nothing can out-vote the slider (owner QA 2026-10-14: -1 / 0 / +1.5 rendered the same frame). A global volume at
    /// the lowest priority carries the offset where no volume sets exposure at all.
    /// </summary>
    public static class PlayerBrightness
    {
        private static float _offset;
        private static Volume _floor;
        private static ColorAdjustments _floorGrade;
        private static readonly Dictionary<ColorAdjustments, float> _base = new Dictionary<ColorAdjustments, float>();
        private static readonly List<ColorAdjustments> _dead = new List<ColorAdjustments>();

        public static float Offset => _offset;

        public static void Apply(float offset)
        {
            _offset = offset;
            if (_floor == null) BuildFloor();
            _floorGrade.postExposure.value = offset;
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (v == _floor || (v.sharedProfile == null && !v.HasInstantiatedProfile())) continue;
                var profile = v.profile;                                   // this volume's runtime copy; the asset stays untouched
                if (!profile.TryGet(out ColorAdjustments ca) || !ca.postExposure.overrideState) continue;
                if (!_base.TryGetValue(ca, out var b)) _base[ca] = b = ca.postExposure.value;
                ca.postExposure.value = b + offset;
            }
            foreach (var k in _base.Keys) if (k == null) _dead.Add(k);     // volumes of scenes since unloaded
            foreach (var k in _dead) _base.Remove(k);
            _dead.Clear();
        }

        private static void BuildFloor()
        {
            var go = new GameObject("PlayerBrightness");
            _floor = go.AddComponent<Volume>();
            _floor.isGlobal = true;
            _floor.priority = -1000f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _floorGrade = profile.Add<ColorAdjustments>(false);
            _floorGrade.postExposure.overrideState = true;
            _floor.profile = profile;
        }
    }
}
