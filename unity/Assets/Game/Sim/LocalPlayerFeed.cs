using HollowLaws.Game.Player;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Sim
{
    /// <summary>
    /// Sends the local player's position, facing and gait to the sim every frame (the sim clamps it to human speed).
    /// Runs before SimRunner so each step sees this frame's position. Voice stays 0 until the mic level is wired
    /// (only a level ever reaches the sim: CLAUDE.md rule 5).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class LocalPlayerFeed : MonoBehaviour
    {
        public SimRunner runner;
        public WardenController warden;
        public Transform view;

        private void Update()
        {
            if (runner == null || runner.Match == null) return;
            // online: the master moved us somewhere else (speed clamp, a stagger, hiding, waking at the entry)
            if (runner.Net != null && runner.Net.TakeCorrection(out var fix)) Correct(fix);
            runner.SubmitInput(new PlayerInput
            {
                Pos = SimPosition(),
                Facing = SimSpace.YawToFacing(view != null ? view.eulerAngles.y : transform.eulerAngles.y),
                Sprinting = warden != null && warden.IsSprinting,
                Crouching = warden != null && warden.IsCrouching,
                // online: the microphone's loudness (a level only, never audio: rule 5); offline nobody listens
                VoiceLevel = runner.Net != null && HollowLaws.Game.Online.NetService.Instance != null ? HollowLaws.Game.Online.NetService.Instance.MicLevel01 : 0f,
            });
        }

        private int _floor;

        /// <summary>Position in sim space. The floor only changes at the top or bottom of a stair (hysteresis): halfway up
        /// you are still on the floor you left, so the sim never puts you in a room above or below for a moment.</summary>
        private HollowLaws.Sim.Core.Vec2 SimPosition()
        {
            var p = transform.position;
            float h = SimSpace.FloorHeight;
            if (p.y >= _floor * h + h - 0.6f) _floor++;
            else if (p.y <= _floor * h - h + 0.6f) _floor--;
            _floor = Mathf.Max(0, _floor);
            return new HollowLaws.Sim.Core.Vec2(p.x, p.z, _floor);
        }

        /// <summary>Apply the master's correction (client prediction): shift by the error, onto the authoritative floor.</summary>
        private void Correct(HollowLaws.Sim.Core.Vec2 delta)
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position += new Vector3(delta.X, (delta.Floor - _floor) * SimSpace.FloorHeight, delta.Y);
            _floor = delta.Floor;
            if (cc != null) cc.enabled = true;
        }

        /// <summary>Puts the player back at a spawn point (after being taken).</summary>
        public void Respawn(Vector3 position, float yaw)
        {
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            _floor = Mathf.RoundToInt(position.y / SimSpace.FloorHeight);
            if (cc != null) cc.enabled = true;
        }
    }
}
