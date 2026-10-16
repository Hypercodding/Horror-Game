using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>The seated Warden's eyes in the office: eases between views (desk, board, cabinet) and breathes a little.</summary>
    public sealed class OfficeCamera : MonoBehaviour
    {
        public Transform home, board, cabinet;
        [Tooltip("Looking down at the desk: the phone and the paper (Tomorrow's Files).")]
        public Transform desk;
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
            _override = null;
        }

        public void Home() => Show(home);

        /// <summary>Jump to a view at once (behind a fade: another room, never a glide through the walls).</summary>
        public void Cut(Transform view, Quaternion? rotation = null)
        {
            if (view == null) return;
            _target = view;
            _vel = Vector3.zero;
            _override = rotation;
            transform.SetPositionAndRotation(view.position, rotation ?? view.rotation);
        }

        private Quaternion? _override;

        private void LateUpdate()
        {
            if (_target == null) return;
            float t = Time.unscaledTime;
            // slow breathing sway: a held breath at the desk, not a bobbing camera
            var sway = new Vector3(Mathf.Sin(t * 0.37f) * 0.006f, Mathf.Sin(t * 0.61f) * 0.008f, 0f);
            var pos = Vector3.SmoothDamp(transform.position, _target.position + _target.rotation * sway, ref _vel, ease * 0.45f, Mathf.Infinity, Time.unscaledDeltaTime);
            var look = (_override ?? _target.rotation) * Quaternion.Euler(Mathf.Sin(t * 0.23f) * 0.35f, Mathf.Sin(t * 0.17f) * 0.5f, 0f);
            transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4.5f / ease)));
        }
    }
}
