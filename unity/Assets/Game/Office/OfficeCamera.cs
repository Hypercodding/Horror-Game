using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>The seated Warden's eyes in the office: eases between views (desk, board, cabinet) and breathes a little.</summary>
    public sealed class OfficeCamera : MonoBehaviour
    {
        public Transform home, board, cabinet;
        [Tooltip("Seconds to settle on a new view.")]
        public float ease = 0.9f;

        private Transform _target;
        private Vector3 _vel;

        private void Start()
        {
            _target = home;
            if (home != null) transform.SetPositionAndRotation(home.position, home.rotation);
        }

        public void Show(Transform view)
        {
            if (view == null || view == _target) return;
            _target = view;
        }

        public void Home() => Show(home);

        private void LateUpdate()
        {
            if (_target == null) return;
            float t = Time.unscaledTime;
            // slow breathing sway: a held breath at the desk, not a bobbing camera
            var sway = new Vector3(Mathf.Sin(t * 0.37f) * 0.006f, Mathf.Sin(t * 0.61f) * 0.008f, 0f);
            var pos = Vector3.SmoothDamp(transform.position, _target.position + _target.rotation * sway, ref _vel, ease * 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);
            var look = _target.rotation * Quaternion.Euler(Mathf.Sin(t * 0.23f) * 0.35f, Mathf.Sin(t * 0.17f) * 0.5f, 0f);
            transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4.5f / ease)));
        }
    }
}
