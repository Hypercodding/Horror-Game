using System.Collections;
using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The office is not safe either (owner: fear comes from sudden incidents). The desk lamp stutters now and then with
    /// a buzz, and once per visit, after a while, someone knocks at the door behind you. Presentation only.
    /// </summary>
    public sealed class OfficeIncidents : MonoBehaviour
    {
        public Light lamp;
        public Renderer lampBulb;
        public AudioSource buzz, knock;
        public AudioClip buzzClip, knockClip;

        private float _base;
        private Color _bulbColour;
        private bool _lampOn = true;

        public bool LampOn => _lampOn;

        private IEnumerator Start()
        {
            if (lamp != null) _base = lamp.intensity;
            if (lampBulb != null) _bulbColour = lampBulb.sharedMaterial.GetColor("_EmissionColor");
            float knockAt = Time.time + Random.Range(40f, 75f);
            bool knocked = false;
            float nextFlicker = Time.time + Random.Range(12f, 25f);
            while (true)
            {
                if (_lampOn && Time.time >= nextFlicker)
                {
                    nextFlicker = Time.time + Random.Range(18f, 45f);
                    yield return Flicker();
                }
                if (!knocked && Time.time >= knockAt && knock != null && knockClip != null)
                {
                    knocked = true;
                    knock.PlayOneShot(knockClip, 1f);
                }
                yield return null;
            }
        }

        private IEnumerator Flicker()
        {
            if (lamp == null) yield break;
            if (buzz != null && buzzClip != null) buzz.PlayOneShot(buzzClip, 0.8f);
            for (int i = 0; i < Random.Range(4, 9); i++)
            {
                Set(Random.value < 0.5f ? Random.Range(0f, 0.15f) : Random.Range(0.5f, 1f));
                yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
            }
            Set(_lampOn ? 1f : 0f);
        }

        /// <summary>Tapping the lamp switches it (the room goes to moonlight only).</summary>
        public void Toggle()
        {
            _lampOn = !_lampOn;
            Set(_lampOn ? 1f : 0f);
        }

        private void Set(float k)
        {
            if (lamp != null) lamp.intensity = _base * k;
            if (lampBulb != null) lampBulb.material.SetColor("_EmissionColor", _bulbColour * k);
        }
    }
}
