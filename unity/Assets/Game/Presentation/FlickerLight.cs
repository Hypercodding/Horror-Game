using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// A failing lamp: mostly steady, now and then a burst of stutters with a buzz, sometimes dead for a few seconds.
    /// The bulb's glow follows the light. Presentation only; realtime and unshadowed (cheap on every tier).
    /// </summary>
    public sealed class FlickerLight : MonoBehaviour
    {
        public Light lamp;
        public Renderer bulb;
        [Tooltip("The bulb's glow card: it flickers with the bulb.")]
        public Renderer halo;
        public AudioSource buzz;
        public AudioClip buzzClip;
        [Tooltip("Chance a stutter ends with the tube dead for a few seconds.")]
        public float deadChance = 0.25f;
        [Tooltip("Seconds of steady light between stutters (min, max).")]
        public Vector2 gap = new Vector2(4f, 14f);

        private float _base, _next, _until, _deadUntil;
        private Color _glow, _haloColor;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _haloMpb;
        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            _base = lamp != null ? lamp.intensity : 1f;
            if (bulb != null) { _glow = bulb.sharedMaterial.GetColor(EmissionId); _mpb = new MaterialPropertyBlock(); }
            if (halo != null) { _haloColor = halo.sharedMaterial.GetColor(BaseColorId); _haloMpb = new MaterialPropertyBlock(); }
            _next = Time.time + Random.Range(3f, 9f);
        }

        /// <summary>Stutter now for about this long (a scripted moment: the next Warden steps into the light).</summary>
        public void Stutter(float seconds)
        {
            _until = Time.time + seconds;
            _next = _until + Random.Range(4f, 14f);
            _deadUntil = 0f;
            if (buzz != null && buzzClip != null) buzz.PlayOneShot(buzzClip, 0.6f);
        }

        private void Update()
        {
            float now = Time.time, k = 1f;
            if (now < _deadUntil) k = 0f;
            else if (now < _until) k = Random.value < 0.45f ? Random.Range(0f, 0.2f) : Random.Range(0.6f, 1.1f);
            else if (now >= _next)
            {
                _until = now + Random.Range(0.25f, 1.1f);
                _next = _until + Random.Range(gap.x, gap.y);
                if (Random.value < deadChance) _deadUntil = _until + Random.Range(1.5f, 4f);
                if (buzz != null && buzzClip != null) buzz.PlayOneShot(buzzClip, 0.9f);
            }
            if (lamp != null) lamp.intensity = _base * k;
            if (bulb != null)
            {
                _mpb.SetColor(EmissionId, _glow * k);
                bulb.SetPropertyBlock(_mpb);
            }
            if (halo != null)
            {
                _haloMpb.SetColor(BaseColorId, _haloColor * Mathf.Min(k, 1.2f));
                halo.SetPropertyBlock(_haloMpb);
            }
        }
    }
}
