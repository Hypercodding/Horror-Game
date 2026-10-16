using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// A hinged door: swings open or shut when used, slow to start like a heavy old leaf, and rattles when locked.
    /// Sits on the hinge; the leaf is its child. Presentation only: in the look-test scene no sim runs, so the door keeps
    /// its own open state. When a map is driven by the sim, the open/locked state comes from WorldState (CLAUDE.md
    /// rule 2) and this component only animates it.
    /// </summary>
    public sealed class DoorView : MonoBehaviour
    {
        [Tooltip("Degrees when fully open; positive swings into the room.")]
        public float openAngle = 100f;
        [Tooltip("Angle the scene starts at (0 = shut).")]
        public float startAngle;
        public float seconds = 1.2f;
        public bool locked;
        [Tooltip("Optional: what using it does instead of swinging (a lift button); return false when nothing happened.")]
        public System.Func<bool> onUse;
        [Tooltip("Optional: the prompt's word instead of OPEN / CLOSE (a lift button: \"LIFT 2\").")]
        public string useLabel;
        [Header("Sound (optional)")]
        public AudioSource audioSource;
        public AudioClip creakOpen, creakClose, shut, rattle;

        /// <summary>Every active door, for the interactor's reach test (no per-frame searches or allocations).</summary>
        public static readonly System.Collections.Generic.List<DoorView> All = new System.Collections.Generic.List<DoorView>();

        /// <summary>Centre of the doorway in world space (the leaf hangs along the hinge's local -X).</summary>
        public Vector3 Centre => transform.parent != null
            ? transform.parent.TransformPoint(transform.localPosition + new Vector3(-0.49f, 1.1f, 0f))
            : transform.position + Vector3.up * 1.1f;

        public bool IsOpen { get; private set; }
        public bool Moving => _t < 1f || _rattle > 0f;

        private float _angle, _from, _to, _t = 1f, _rattle;
        private bool _shutPending;

        private void Play(AudioClip clip)
        {
            if (audioSource == null || clip == null) return;
            audioSource.pitch = Random.Range(0.93f, 1.07f);
            audioSource.PlayOneShot(clip);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Awake()
        {
            _angle = _to = startAngle;
            IsOpen = startAngle > 1f;
            Apply(0f);
        }

        /// <summary>Opens or shuts the door. Returns false (and rattles it) when locked.</summary>
        public bool Use()
        {
            if (onUse != null) return onUse();
            if (locked) { _rattle = 0.45f; Play(rattle); return false; }
            IsOpen = !IsOpen;
            Play(IsOpen ? creakOpen : creakClose);
            _shutPending = !IsOpen;
            _from = _angle;
            _to = IsOpen ? openAngle : 0f;
            _t = 0f;
            return true;
        }

        private float _speed = 1f;

        /// <summary>Slammed by the building (a scare-director incident): an open door shuts in a fifth of the time; a shut
        /// one bangs in its frame. The incident plays its own loud sound, so this one stays quiet.</summary>
        public void Slam()
        {
            if (!IsOpen) { _rattle = 0.6f; return; }
            IsOpen = false;
            _shutPending = false;
            _from = _angle;
            _to = 0f;
            _t = 0f;
            _speed = 5f;
            _rattle = 0.5f;
        }

        /// <summary>Thrown open from the other side (a gurney crashing through): wide open in a blink.</summary>
        public void Burst()
        {
            if (IsOpen || locked) return;
            IsOpen = true;
            _shutPending = false;
            _from = _angle;
            _to = openAngle;
            _t = 0f;
            _speed = 7f;
            _rattle = 0.4f;
        }

        private void Update()
        {
            if (!Moving) return;
            float wobble = 0f;
            if (_rattle > 0f)
            {
                _rattle -= Time.deltaTime;
                wobble = Mathf.Sin(_rattle * 70f) * 1.6f * Mathf.Clamp01(_rattle / 0.45f);
            }
            if (_t < 1f)
            {
                _t = Mathf.Min(1f, _t + Time.deltaTime * _speed / Mathf.Max(0.05f, seconds));
                if (_t >= 1f) _speed = 1f;
                // heavy door: slow to start, eases into place
                float e = _t * _t * (3f - 2f * _t);
                e = e * e * (2f - e);
                _angle = Mathf.LerpUnclamped(_from, _to, e);
                if (_t >= 1f && _shutPending) { _shutPending = false; Play(shut); }   // the leaf meets the frame
            }
            Apply(wobble);
        }

        private void Apply(float wobble) => transform.localRotation = Quaternion.Euler(0f, _angle + wobble, 0f);
    }
}
