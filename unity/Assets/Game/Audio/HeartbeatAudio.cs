using UnityEngine;

namespace HollowLaws.Game.Audio
{
    /// <summary>The player's heartbeat: silent when she is far, louder and faster as she closes in (presentation of
    /// distance only; the sim decides everything she does).</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class HeartbeatAudio : MonoBehaviour
    {
        public Transform matron;
        public float farMetres = 14f, nearMetres = 2.5f;

        private AudioSource _src;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.loop = true;
            _src.spatialBlend = 0f;
            _src.volume = 0f;
            _src.Play();
        }

        private void Update()
        {
            if (matron == null) return;
            float d = Vector3.Distance(transform.position, matron.position);
            float k = Mathf.InverseLerp(farMetres, nearMetres, d);
            _src.volume = Mathf.MoveTowards(_src.volume, 0.9f * k * k, Time.deltaTime * 0.8f);
            _src.pitch = Mathf.MoveTowards(_src.pitch, Mathf.Lerp(1.0f, 1.9f, k), Time.deltaTime * 0.6f);
        }
    }
}
