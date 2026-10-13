using UnityEngine;

namespace HollowLaws.Game.Audio
{
    /// <summary>
    /// The world's volume as one number: the capture pulls it down so the room goes unnaturally quiet before she takes
    /// you (research/30). Sources that belong to the world carry DuckedAudio; her voice and the capture's own sounds don't.
    /// </summary>
    public static class AudioDuck
    {
        public static float Level { get; private set; } = 1f;
        private static float _target = 1f, _rate = 4f;

        /// <summary>Glide to a level over the given seconds (0 = at once).</summary>
        public static void To(float level, float seconds)
        {
            _target = Mathf.Clamp01(level);
            if (seconds <= 0f) { Level = _target; _rate = 100f; }
            else _rate = Mathf.Abs(_target - Level) / seconds;
        }

        public static void Tick(float dt) => Level = Mathf.MoveTowards(Level, _target, _rate * dt);

        public static void Reset() { Level = _target = 1f; }
    }

    /// <summary>Scales this source by AudioDuck.Level (its own volume is kept as the base).</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class DuckedAudio : MonoBehaviour
    {
        private AudioSource _src;
        private float _base;
        private static int _lastTickFrame = -1;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _base = _src.volume;
        }

        private void Update()
        {
            if (Time.frameCount != _lastTickFrame) { _lastTickFrame = Time.frameCount; AudioDuck.Tick(Time.unscaledDeltaTime); }
            _src.volume = _base * AudioDuck.Level;
        }
    }
}
