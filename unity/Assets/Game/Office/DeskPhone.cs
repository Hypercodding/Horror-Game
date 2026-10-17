using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The desk's 1960s rotary phone (research/31 §8; built by Editor/Story/OfficeStoryProps, greybox until P6): when a
    /// story call waits it rings in double bursts and the handset rattles in its cradle. The ring is synthesised here
    /// (two mixed tones, the classic cadence), so no recording ships. Presentation only: OfficeStory decides when.
    /// </summary>
    public sealed class DeskPhone : MonoBehaviour
    {
        public Transform handset;
        public AudioSource source;

        public bool Ringing { get; private set; }
        private Vector3 _rest;
        private float _since;
        private static AudioClip _ring;

        private void Awake()
        {
            if (handset != null) _rest = handset.localPosition;
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.spatialBlend = 0.6f;
                source.playOnAwake = false;
                source.loop = true;
                source.volume = 0.55f;
            }
        }

        public void Ring(bool on)
        {
            if (Ringing == on) return;
            Ringing = on;
            _since = 0f;
            if (on)
            {
                // the GPO bell (tools/hl/sfx_harrow.py, P7) when bundled; the synthesised tones otherwise
                source.clip = HollowLaws.Game.Audio.Harrow.HarrowSounds.Get("ph_bell_ring") ?? RingClip();
                source.loop = true;
                source.Play();
            }
            else
            {
                source.Stop();
                if (handset != null) handset.localPosition = _rest;
            }
        }

        private void Update()
        {
            if (!Ringing || handset == null) return;
            _since += Time.unscaledDeltaTime;
            // in a burst (0.4 s on, 0.2 off, 0.4 on, 2 s off) the handset buzzes a few millimetres in the cradle
            float t = _since % 3f;
            bool burst = t < 0.4f || (t > 0.6f && t < 1.0f);
            handset.localPosition = _rest + (burst ? new Vector3(Mathf.Sin(_since * 160f) * 0.0015f, Mathf.Abs(Mathf.Sin(_since * 90f)) * 0.002f, 0f) : Vector3.zero);
        }

        /// <summary>A three-second loop: 400 + 450 Hz in two 0.4 s bursts, the rest silence.</summary>
        private static AudioClip RingClip()
        {
            if (_ring != null) return _ring;
            const int rate = 22050;
            int n = rate * 3;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                bool on = t < 0.4f || (t > 0.6f && t < 1.0f);
                if (!on) continue;
                float env = Mathf.Min(1f, Mathf.Min(t % 0.6f, 0.4f - (t % 0.6f)) * 60f);
                float bell = Mathf.Sin(2f * Mathf.PI * 400f * t) + Mathf.Sin(2f * Mathf.PI * 450f * t);
                float clatter = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 20f * t)) * 0.25f;                  // the hammer between the gongs
                data[i] = (bell * 0.35f + clatter * 0.08f) * Mathf.Clamp01(env);
            }
            _ring = AudioClip.Create("ring_synth", n, 1, rate, false);
            _ring.SetData(data, 0);
            return _ring;
        }
    }
}
