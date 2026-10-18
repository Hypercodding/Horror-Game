using UnityEngine;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// unease.steps_above: someone walks on the floor above you, in step with you. Each stride you take (measured as
    /// FootstepAudio measures them) is answered by one step overhead, a beat late and through the ceiling (low-passed); when
    /// you stop, it takes one more step and stops too, and does not go on. If you are standing still when it starts, it
    /// crosses the room above you in four slow steps and stops right over you. On the phone it plays for only. Clips: the
    /// building's own parquet steps (step_parquet_0..4). No allocation per frame.
    /// </summary>
    public sealed class UneaseSteps : MonoBehaviour
    {
        public StoryStage stage;
        public AudioSource voice;
        public AudioLowPassFilter filter;
        public AudioClip[] steps = new AudioClip[0];

        private const float Stride = 0.72f, Lag = 0.18f, MaxS = 16f;
        private bool _on, _moved, _lastDone;
        private float _until, _travelled, _stillFor, _nextAt = -1f;
        private int _played, _slow;
        private Vector3 _last;

        public int Played => _played;
        public bool Active => _on;

        public void Begin()
        {
            if (stage.player == null || steps.Length == 0) return;
            _on = true; _moved = false; _lastDone = false;
            _until = Time.time + MaxS;
            _travelled = 0f; _stillFor = 0f; _played = 0; _slow = 0;
            _last = stage.player.position;
            var v = stage.warden != null ? stage.warden.Velocity : Vector3.zero;
            if (new Vector2(v.x, v.z).magnitude < 0.2f) { _slow = 4; _nextAt = Time.time + 0.4f; }
            else _nextAt = -1f;
        }

        private void Step(float volume)
        {
            var p = stage.player.position;
            voice.transform.position = new Vector3(p.x + 0.6f, p.y + stage.Storey - 0.2f, p.z + 0.4f);
            voice.clip = steps[_played % steps.Length];
            voice.pitch = 0.9f + 0.03f * (_played % 3);
            voice.volume = volume;
            filter.cutoffFrequency = 320f;
            voice.Play();
            _played++;
        }

        private void Update()
        {
            if (!_on || stage.player == null) return;
            float now = Time.time;
            if (now > _until) { _on = false; return; }
            var p = stage.player.position;
            float d = new Vector2(p.x - _last.x, p.z - _last.z).magnitude;
            _last = p;
            if (d > 1f) { _on = false; return; }                                // a respawn: the moment is gone
            if (_slow > 0)
            {
                if (d > 0.01f) { _slow = 0; _moved = true; }                   // you moved: it walks with you now
                else if (now >= _nextAt) { Step(0.55f + 0.1f * (4 - _slow)); _slow--; _nextAt = now + 0.95f; if (_slow == 0) _on = false; }
                return;
            }
            if (_nextAt >= 0f && now >= _nextAt)
            {
                _nextAt = -1f;
                Step(0.8f);
                if (_lastDone) { _on = false; return; }
            }
            if (d > 0.005f)
            {
                _moved = true;
                _stillFor = 0f;
                _travelled += d;
                if (_travelled >= Stride) { _travelled = 0f; _nextAt = now + Lag; }
            }
            else if (_moved)
            {
                _stillFor += Time.deltaTime;
                if (_stillFor > 0.3f && !_lastDone) { _lastDone = true; _nextAt = now + 0.55f; }   // one more, then nothing
            }
        }
    }
}
