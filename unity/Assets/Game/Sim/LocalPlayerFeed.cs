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
            if (runner.Net != null)
            {
                // online: start where the master has this seat (the scene's player start is p1's spot, so a guest began
                // 3 m from its seat and every correction after that fought the joystick)
                if (!_placed) PlaceAtSeat();
                // the master moved us somewhere else (a stagger, hiding, waking at the entry): only if it is walkable
                if (runner.Net.TakeCorrection(out var fix)) Correct(fix);
            }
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
            // Saltmarsh's ward stair: the whole flight is the stairwell's (floor 0) until its landing, as for the sim's own
            // walkers. Near the top the flight runs under the Matron's office: on floor 1 there it was "in the office", and
            // the teammates following you went for the office over the stair hole (owner 2026-10-16).
            if (runner.Match.Map.Def.Id == "map.saltmarsh_slice" && HollowLaws.Game.Presentation.SaltmarshStairs.OnFlightProper(p.x, p.z) && p.y < h + 0.6f)
                _floor = 0;
            else if (p.y >= _floor * h + h - 0.6f) _floor++;
            else if (p.y <= _floor * h - h + 0.6f) _floor--;
            _floor = Mathf.Max(0, _floor);
            return new HollowLaws.Sim.Core.Vec2(p.x, p.z, _floor);
        }

        private Vector3 _blend;
        private bool _placed;
        /// <summary>Corrections refused because they led outside walkable space (diagnostics and tests).</summary>
        public int RejectedCorrections { get; private set; }

        private void PlaceAtSeat()
        {
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            if (me == null || runner.Net.LocalPlayerId == null) return;
            _placed = true;
            Respawn(SimSpace.ToUnity(me.Pos) + Vector3.up * 0.05f, transform.eulerAngles.y);
        }

        /// <summary>A sim position the master may put us at: inside a room on that floor, not inside furniture.</summary>
        private bool Walkable(HollowLaws.Sim.Core.Vec2 p)
        {
            var map = runner.Match.Map;
            var room = map.NearestRoom(p);
            if (room.Floor != p.Floor) return false;
            const float m = 0.25f;
            bool inside = p.X > room.X - m && p.X < room.X + room.W + m && p.Y > room.Y - m && p.Y < room.Y + room.D + m;
            return inside && !map.Blocked(p);
        }

        /// <summary>
        /// Apply the master's correction (client prediction): the phone owns its Warden's movement and look; the master
        /// only overrides it when it really refused a move (the Reconciler passes on persistent errors only). Never the
        /// view direction; never to a place outside walkable space; never a floor change halfway up a stair. A small one
        /// blends in over ~0.15 s; a big one (taken, woken at the entry, put in a hiding place) snaps.
        /// </summary>
        private void Correct(HollowLaws.Sim.Core.Vec2 delta)
        {
            var d = new Vector3(delta.X, 0f, delta.Y);
            var here = transform.position;
            var target = new HollowLaws.Sim.Core.Vec2(here.x + d.x + _blend.x, here.z + d.z + _blend.z, delta.Floor);
            bool onFloorPlane = Mathf.Abs(here.y - _floor * SimSpace.FloorHeight) < 0.6f;
            if (!Walkable(target) || (delta.Floor != _floor && !onFloorPlane))
            {
                RejectedCorrections++;
                Debug.Log($"[Net] correction refused: to {target} from {SimSpace.ToSim(here)} (floor {_floor})");
                return;
            }
            if (delta.Floor != _floor || d.sqrMagnitude > 4f)
            {
                var cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                transform.position += new Vector3(d.x + _blend.x, (delta.Floor - _floor) * SimSpace.FloorHeight, d.z + _blend.z);
                _floor = delta.Floor;
                _blend = Vector3.zero;
                if (cc != null) cc.enabled = true;
                return;
            }
            _blend += d;
        }

        private void LateUpdate()
        {
            if (_blend.sqrMagnitude < 1e-6f) return;
            var step = _blend * Mathf.Min(1f, Time.deltaTime * 12f);
            _blend -= step;
            var cc = GetComponent<CharacterController>();
            if (cc != null && cc.enabled) cc.Move(step);   // through the controller, so the blend never pushes into a wall
            else transform.position += step;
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
