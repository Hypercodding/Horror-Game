using UnityEngine;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// A camera micro-shake for an impact near you (a door slammed): a few degrees, decaying over a fraction of a second,
    /// laid over whatever the Warden's controller set this frame and taken off again, so look control never drifts.
    /// Deterministic wobble (sines, no Random); no allocation.
    /// </summary>
    public sealed class UneaseShake : MonoBehaviour
    {
        public Transform target;
        private float _until, _length, _degrees;
        private Quaternion _offset = Quaternion.identity, _written;
        private bool _applied;

        public bool Shaking => Time.time < _until;

        public void Kick(float degrees, float seconds)
        {
            _degrees = Mathf.Max(_degrees * (Shaking ? 1f : 0f), degrees);
            _length = Mathf.Max(0.05f, seconds);
            _until = Time.time + _length;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var current = target.localRotation;
            // the controller wrote the pivot this frame (it does every frame): start from that; else take our offset off
            var rest = _applied && current == _written ? current * Quaternion.Inverse(_offset) : current;
            if (!Shaking)
            {
                if (_applied) { target.localRotation = rest; _applied = false; _offset = Quaternion.identity; }
                return;
            }
            float k = (_until - Time.time) / _length, t = Time.time * 47f;
            float a = _degrees * k * k;
            _offset = Quaternion.Euler(Mathf.Sin(t) * a, Mathf.Sin(t * 1.37f + 1.1f) * a * 0.8f, Mathf.Sin(t * 0.71f + 2.3f) * a * 0.5f);
            _written = rest * _offset;
            target.localRotation = _written;
            _applied = true;
        }
    }
}
