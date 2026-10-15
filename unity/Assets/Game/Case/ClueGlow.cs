using HollowLaws.Game.Player;
using UnityEngine;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// A clue you can spot in the dark without it looking like a game pickup: a faint warm edge that breathes slowly,
    /// a little stronger when you are near or your torch beam is on it, eased in and out (and from nothing when the clue
    /// appears). An additive shell over the prop's own meshes (HollowLaws/ClueGlow): no lights, so the tier light
    /// budget is untouched, and nothing allocated per frame. Presentation only; CaseView attaches it.
    /// </summary>
    public sealed class ClueGlow : MonoBehaviour
    {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int RimId = Shader.PropertyToID("_RimPower");
        private static readonly int FaceId = Shader.PropertyToID("_Face");

        private ClueGlowSettings _s;
        private Camera _cam;
        private Material _mat;
        private float _level, _phase;
        private static FirstPersonArms _arms;
        private static int _armsSearchFrame = -1000;

        /// <summary>The level right now (tests, captures).</summary>
        public float Level => _level;

        /// <summary>Give this clue object its glow (no-op without settings or a glow material).</summary>
        public static ClueGlow Attach(GameObject go, ClueGlowSettings settings, Camera viewer)
        {
            if (go == null || settings == null || settings.material == null) return null;
            var g = go.GetComponent<ClueGlow>() ?? go.AddComponent<ClueGlow>();
            g._s = settings;
            g._cam = viewer;
            g._mat = new Material(settings.material) { name = settings.material.name + " (" + go.name + ")" };
            g._mat.SetColor(ColorId, settings.color);            // a Color property: Unity linearises it
            g._mat.SetFloat(RimId, settings.rimPower);
            g._mat.SetFloat(FaceId, settings.faceShare);
            g._mat.SetFloat(IntensityId, 0f);
            g._phase = ((go.name.GetHashCode() & 0x7fffffff) % 1000) / 1000f;     // clues never breathe in step
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var src = mf.GetComponent<MeshRenderer>();
                if (src == null || mf.sharedMesh == null) continue;
                string n = mf.name;
                if (n.Contains("_LOD") && !n.EndsWith("_LOD0")) continue;        // the near mesh only (one shell, not one per LOD)
                var shell = new GameObject("Glow");
                shell.transform.SetParent(mf.transform, false);
                shell.layer = mf.gameObject.layer;
                shell.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = shell.AddComponent<MeshRenderer>();
                var mats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = g._mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.allowOcclusionWhenDynamic = true;
            }
            return g;
        }

        /// <summary>
        /// The level the glow eases toward: idle far away, 'near' within nearDistance (a smooth ramp, none past
        /// farDistance), plus 'beam' when the torch lights it, times a slow breath; never above max.
        /// </summary>
        public static float Target(ClueGlowSettings s, float distance, float beamAmount, float time, float phase = 0f)
        {
            if (s == null || distance >= s.farDistance) return 0f;
            float nearT = 1f - Mathf.Clamp01((distance - s.nearDistance) / Mathf.Max(0.01f, s.nearDistance));   // 1 inside, 0 at 2x
            float far = 1f - Mathf.Clamp01((distance - (s.farDistance - 3f)) / 3f);                              // fade out over the last 3 m
            float level = Mathf.Lerp(s.idle, s.near, nearT * nearT * (3f - 2f * nearT)) + s.beam * Mathf.Clamp01(beamAmount);
            float breath = 0.5f + 0.5f * Mathf.Sin((time / Mathf.Max(0.1f, s.breathePeriod) + phase) * 2f * Mathf.PI);
            level *= 1f - s.breatheDepth * (1f - breath);
            return Mathf.Min(s.max, level * far);
        }

        /// <summary>How fully a spot light lights this point: 1 inside the inner cone, 0 outside the cone or range.</summary>
        public static float BeamAmount(Light torch, Vector3 at)
        {
            if (torch == null || !torch.isActiveAndEnabled || torch.intensity <= 0f || torch.type != LightType.Spot) return 0f;
            var to = at - torch.transform.position;
            float d = to.magnitude;
            if (d > torch.range || d < 1e-3f) return d < 1e-3f ? 1f : 0f;
            float ang = Vector3.Angle(torch.transform.forward, to);
            float outer = torch.spotAngle * 0.5f, inner = Mathf.Min(outer - 0.1f, torch.innerSpotAngle * 0.5f);
            return 1f - Mathf.Clamp01((ang - inner) / Mathf.Max(0.1f, outer - inner));
        }

        /// <summary>Set the level directly for a viewer and torch (captures; play mode uses Update).</summary>
        public void Evaluate(Vector3 eye, Light torch, float time, bool snap)
        {
            var at = transform.position + Vector3.up * 0.1f;
            float target = Target(_s, Vector3.Distance(eye, at), BeamAmount(torch, at), time, _phase);
            _level = snap ? target : Mathf.MoveTowards(_level, target, Time.deltaTime * Mathf.Max(_s.near, 0.01f) / Mathf.Max(0.05f, _s.ease));
            _mat.SetFloat(IntensityId, _level);
        }

        private void OnEnable()
        {
            _level = 0f;                                   // a clue that appears (a hidden Law revealed) fades in
            if (_mat != null) _mat.SetFloat(IntensityId, 0f);
        }

        private void Update()
        {
            if (_s == null || _mat == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Evaluate(_cam.transform.position, Torch(), Time.time, false);
        }

        private static Light Torch()
        {
            if (_arms == null && Time.frameCount - _armsSearchFrame > 120)
            {
                _armsSearchFrame = Time.frameCount;      // look again every couple of seconds at most (the player spawns late)
                _arms = FindAnyObjectByType<FirstPersonArms>();
            }
            return _arms != null ? _arms.torchLight : null;
        }

        private void OnDestroy()
        {
            if (_mat == null) return;
            if (Application.isPlaying) Destroy(_mat); else DestroyImmediate(_mat);
        }
    }
}
