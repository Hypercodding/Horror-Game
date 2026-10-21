using HollowLaws.Game.Player;
using UnityEngine;

namespace HollowLaws.Game.Audio
{
    /// <summary>The player's footsteps on tile: one step per stride actually walked; softer crouched, heavier sprinting.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class FootstepAudio : MonoBehaviour
    {
        public WardenController warden;
        public AudioClip[] steps = new AudioClip[0];

        private AudioSource _src;
        private Vector3 _last;
        private float _travelled;
        private int _lastIndex = -1;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.spatialBlend = 0f;
            _src.playOnAwake = false;
            _last = transform.position;
        }

        private void Update()
        {
            var p = transform.position;
            var step = new Vector2(p.x - _last.x, p.z - _last.z).magnitude;
            _last = p;
            if (step > 1f) return;                       // a respawn, not a step
            _travelled += step;
            bool sprint = warden != null && warden.IsSprinting, crouch = warden != null && warden.IsCrouching;
            float stride = sprint ? 1.0f : crouch ? 0.55f : 0.72f;
            if (_travelled < stride || steps.Length == 0) return;
            _travelled = 0f;
            int i = Random.Range(0, steps.Length);
            if (i == _lastIndex) i = (i + 1) % steps.Length;
            _lastIndex = i;
            // a narrow pitch spread: +-8 % made the same shoe sound like different feet (owner QA 2026-10-21, "not normal")
            _src.pitch = Random.Range(0.97f, 1.03f) * (sprint ? 1.03f : 1f);
            _src.PlayOneShot(steps[i], sprint ? 0.85f : crouch ? 0.3f : 0.6f);
        }
    }
}
