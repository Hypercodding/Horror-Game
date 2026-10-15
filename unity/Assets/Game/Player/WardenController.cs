using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// First-person movement for the local Warden: walk / crouch / sprint, look, gravity. Speeds come from
    /// data/controller (via the sim's ControllerDef) and stamina uses the sim's own rule (HollowLaws.Sim.Rules.Stamina),
    /// so Unity adds feel only. If a SimRunner is assigned, the pose is sent to the sim every frame.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class WardenController : MonoBehaviour
    {
        public Transform cameraPivot;
        [Tooltip("Optional: forward this Warden's pose to the rules engine.")]
        public SimRunner simRunner;
        public float standingEyeHeight = 1.6f;
        public float crouchEyeHeight = 1.0f;
        public float acceleration = 14f;

        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public float Stamina01 => _controller.Stamina.MaxS > 0f ? _stamina / _controller.Stamina.MaxS : 0f;
        public bool Exhausted => _exhausted;
        public Vector3 Velocity => _velocity;

        private CharacterController _body;
        private ControllerDef _controller;
        private Vector2 _move;
        private Vector2 _lookDelta;
        private bool _wantSprint;
        private float _pitch;
        private float _stamina;
        private bool _exhausted;
        private Vector3 _velocity;
        private float _verticalSpeed;
        private bool _hasFeed;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            var content = SimContent.Load();
            _controller = content.Controllers.TryGetValue("controller.default", out var c) ? c : new ControllerDef();
            _stamina = _controller.Stamina.MaxS;
            _hasFeed = GetComponent<HollowLaws.Game.Sim.LocalPlayerFeed>() != null;
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
        }

        /// <summary>One frame of intent from WardenInput (or a test). Look is in degrees (yaw, pitch).</summary>
        public void SetIntent(Vector2 move, Vector2 lookDeltaDegrees, bool sprint)
        {
            _move = Vector2.ClampMagnitude(move, 1f);
            _lookDelta += lookDeltaDegrees;
            _wantSprint = sprint;
        }

        public void ToggleCrouch() => IsCrouching = !IsCrouching;

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            // look
            transform.Rotate(0f, _lookDelta.x, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - _lookDelta.y, -80f, 80f);
            _lookDelta = Vector2.zero;

            // gait: sprint cancels crouch; stamina is the sim's rule
            bool moving = _move.sqrMagnitude > 0.01f;
            if (_wantSprint && moving && IsCrouching) IsCrouching = false;
            IsSprinting = HollowLaws.Sim.Rules.Stamina.Step(ref _stamina, ref _exhausted, _wantSprint && moving && !IsCrouching, dt, _controller.Stamina);
            float speed = _controller.Speeds.For(IsCrouching, IsSprinting);

            var wish = (transform.right * _move.x + transform.forward * _move.y) * speed;
            _velocity = Vector3.MoveTowards(_velocity, wish, acceleration * dt);
            _verticalSpeed = _body.isGrounded ? -1f : _verticalSpeed - 9.81f * dt;
            _body.Move((_velocity + Vector3.up * _verticalSpeed) * dt);

            // camera height eases between standing and crouching
            if (cameraPivot != null)
            {
                float eye = IsCrouching ? crouchEyeHeight : standingEyeHeight;
                var lp = cameraPivot.localPosition;
                cameraPivot.localPosition = new Vector3(lp.x, Mathf.MoveTowards(lp.y, eye, 3f * dt), lp.z);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            _body.height = IsCrouching ? 1.2f : 1.8f;
            _body.center = new Vector3(0f, _body.height / 2f, 0f);

            // LocalPlayerFeed is the one input writer when present (it keeps the floor with hysteresis on stairs; two
            // writers with different floors made the master and the phone disagree mid-stair and snapped the view 4 m)
            if (simRunner != null && simRunner.Match != null && !_hasFeed)
                simRunner.SubmitInput(new PlayerInput
                {
                    Pos = SimSpace.ToSim(transform.position),
                    Facing = SimSpace.YawToFacing(transform.eulerAngles.y),
                    Sprinting = IsSprinting,
                    Crouching = IsCrouching,
                });
        }
    }
}
