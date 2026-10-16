using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// Shows the sim's entity as the Matron: follows its position and facing between 20 Hz ticks, and drives her
    /// animations from what the sim decides (CLAUDE.md rules 2 and 4: she never moves on her own here; the windup
    /// clip is timed to the sim's windup, so the tell the player sees is the real one).
    /// Animator parameters: Speed (m/s), Windup (trigger), WindupRate (clip speed), Strike (trigger).
    /// </summary>
    public sealed class MatronView : MonoBehaviour
    {
        public SimRunner runner;
        public Animator animator;
        [Tooltip("Turn added to the sim facing so the model's front matches it.")]
        public float modelYawOffset;
        [Tooltip("Length of the Matron_Windup clip in seconds.")]
        public float windupClipSeconds = 0.8f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int WindupId = Animator.StringToHash("Windup");
        private static readonly int WindupRateId = Animator.StringToHash("WindupRate");
        private static readonly int StrikeId = Animator.StringToHash("Strike");

        private const float MinCameraGap = 1.3f;
        private const float MinHeadGap = 1.1f;
        private Vector3 _prevPos, _curPos;
        private float _prevYaw, _curYaw;
        private int _lastTick = -1;
        private Match _match;

        private void OnEnable()
        {
            if (runner != null) runner.EventRaised += OnSimEvent;
        }

        private void OnDisable()
        {
            if (runner != null) runner.EventRaised -= OnSimEvent;
        }

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            if (m != _match) { _match = m; _lastTick = -1; }             // a restarted match: snap, don't glide
            if (m.Tick != _lastTick)
            {
                _prevPos = _curPos;
                _prevYaw = _curYaw;
                _curPos = SimSpace.ToUnity(m.Entity.Pos);
                _curYaw = SimSpace.FacingToYaw(m.Entity.Facing);
                if (_lastTick < 0) { _prevPos = _curPos; _prevYaw = _curYaw; }
                _lastTick = m.Tick;
            }
            if (HollowLaws.Game.Player.CaughtView.Holding) { HoldPose(); return; }   // she holds you; the capture owns the moment
            _holdT = -1f;
            float a = runner.Alpha;
            var pos = Vector3.Lerp(_prevPos, _curPos, a);
            float yaw = Mathf.LerpAngle(_prevYaw, _curYaw, a);
            // online on a non-master phone: her pose ~100 ms back, interpolated between digests (never predicted)
            if (runner.Net != null && runner.Net.EntityPose(out var np, out var nf)) { pos = SimSpace.ToUnity(np); yaw = SimSpace.FacingToYaw(nf); }
            // on Saltmarsh's ward stair she climbs it (the sim switches floors at the doorway; the body follows the steps)
            if (m.Map.Def.Id == "map.saltmarsh_slice" && SaltmarshStairs.OnFlight(pos.x, pos.z) && pos.y < SimSpace.FloorHeight * 0.5f)   // floor 0 only: on floor 1 that is the office
            {
                pos.x = Mathf.Max(pos.x, SaltmarshStairs.X0 + 0.45f);
                pos.y = SaltmarshStairs.HeightAt(pos.z);
            }
            // never inside the camera (owner's all-black screenshot): her body keeps just under a metre from your eyes (her reach in the windup poses).
            // Presentation only; the sim's position and reach are untouched.
            var cam = Camera.main;
            if (cam != null)
            {
                var d = pos - cam.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude < MinCameraGap * MinCameraGap && d.sqrMagnitude > 1e-6f)
                    pos = cam.transform.position + d.normalized * MinCameraGap + Vector3.up * (pos.y - cam.transform.position.y);
            }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw + modelYawOffset, 0f));
            // the gap above is from her feet; when she bows (binding, windup) her head leans in well under a metre and
            // fills the screen. Keep the head itself back too (the capture's close-up is CaughtView's, above).
            if (cam != null)
            {
                if (_head == null) foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "head") { _head = t; break; }
                if (_head != null)
                {
                    var h = _head.position - cam.transform.position;
                    h.y = 0f;
                    if (h.sqrMagnitude < MinHeadGap * MinHeadGap && h.sqrMagnitude > 1e-6f)
                        transform.position += h.normalized * (MinHeadGap - h.magnitude);
                }
            }
            if (animator != null)
            {
                float speed = (_curPos - _prevPos).magnitude / SimTime.Dt;
                animator.SetFloat(SpeedId, speed, 0.2f, Time.deltaTime);
            }
        }

        private float _holdT = -1f;
        private Transform _head;

        /// <summary>The stare (research/30): she stands upright square to you, her head tilting slowly; at the glimpse
        /// (CaughtView.HeadLift) her chin comes up, so the hair falls back from her face.</summary>
        private void HoldPose()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_holdT < 0f)
            {
                _holdT = 0f;
                if (animator != null) { animator.SetFloat(SpeedId, 0f); animator.CrossFade("Locomotion", 0.12f); }
                if (_head == null) foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "head") { _head = t; break; }
            }
            _holdT += Time.deltaTime;
            var d = cam.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + modelYawOffset, 0f);
            if (_head == null) return;
            var toCam = (cam.transform.position - _head.position).normalized;
            float tilt = 18f * Mathf.SmoothStep(0f, 1f, _holdT / 1.2f);
            float lift = 22f * HollowLaws.Game.Player.CaughtView.HeadLift;
            var right = Vector3.Cross(Vector3.up, toCam).normalized;
            _head.rotation = Quaternion.AngleAxis(-lift, right) * Quaternion.AngleAxis(tilt, toCam) * _head.rotation;
        }

        private void OnSimEvent(SimEvent e)
        {
            if (animator == null || e.Actor != "entity") return;
            if (e.Kind == "attack_windup")
            {
                var attack = runner.Match.Entity.CurrentAttack;
                float windup = attack != null ? attack.WindupS : windupClipSeconds;
                animator.SetFloat(WindupRateId, windupClipSeconds / Mathf.Max(0.3f, windup));
                animator.SetTrigger(WindupId);
            }
            else if (e.Kind == "attack_hit" || e.Kind == "attack_miss")
            {
                animator.SetTrigger(StrikeId);
            }
        }
    }
}
