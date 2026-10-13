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
            float a = runner.Alpha;
            transform.SetPositionAndRotation(Vector3.Lerp(_prevPos, _curPos, a),
                Quaternion.Euler(0f, Mathf.LerpAngle(_prevYaw, _curYaw, a) + modelYawOffset, 0f));
            if (animator != null)
            {
                float speed = (_curPos - _prevPos).magnitude / SimTime.Dt;
                animator.SetFloat(SpeedId, speed, 0.2f, Time.deltaTime);
            }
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
