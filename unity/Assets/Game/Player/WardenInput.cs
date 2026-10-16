using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Turns devices into WardenController intent. Touch: a floating stick on the left half (plants where the thumb lands),
    /// swipe-look on the right half; touches that start on a HUD button are left to the button. Gamepad: left stick moves
    /// (click to sprint), right stick looks. Keyboard: WASD, Shift sprint, C crouch, mouse look with the right button held.
    /// Optional gyro look adds to the swipe.
    /// </summary>
    public sealed class WardenInput : MonoBehaviour
    {
        public WardenController warden;
        public WardenHud hud;

        public GameSettings Settings { get; private set; }

        private int _stickFinger = -1, _lookFinger = -1;
        private Vector2 _stickOrigin, _lookPending;
        private bool _sprintZone, _sprintLock;

        /// <summary>Sprint locked on (released inside the SPRINT marker, PUBG-style): runs forward until the stick is touched.</summary>
        public bool SprintLocked => _sprintLock;
        private const float GamepadLookDegPerS = 160f;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            Settings = GameSettings.Load();
        }

        private void OnDisable() => EnhancedTouchSupport.Disable();

        public void ApplySettings(GameSettings s)
        {
            Settings = s;
            s.Save();
            if (s.gyroEnabled && UnityEngine.InputSystem.Gyroscope.current != null) InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
        }

        private void Update()
        {
            if (warden == null) return;
            if (hud != null && hud.SettingsOpen) { warden.SetIntent(Vector2.zero, Vector2.zero, false); return; }

            Vector2 move = Vector2.zero, look = Vector2.zero;
            bool sprint = false;
            float dt = Time.deltaTime;

            Vector2 touchLook = Vector2.zero;
            ReadTouch(ref move, ref touchLook, ref sprint);
            _sprintZone = sprint;
            if (_sprintLock && _stickFinger < 0) { move = Vector2.up; sprint = true; }
            look += StickMath.SmoothLook(ref _lookPending, touchLook, dt);

            var pad = Gamepad.current;
            if (pad != null)
            {
                var m = pad.leftStick.ReadValue();
                if (m.sqrMagnitude > 0.02f) { move = m; sprint |= pad.leftStickButton.isPressed; }
                look += pad.rightStick.ReadValue() * GamepadLookDegPerS * dt * (Settings.lookSensitivity / 180f);
                if (pad.buttonEast.wasPressedThisFrame) warden.ToggleCrouch();
                if (pad.buttonSouth.wasPressedThisFrame && hud != null) hud.Interact();
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                var k = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                if (k != Vector2.zero) { move = k.normalized; sprint |= kb.leftShiftKey.isPressed; }
                if (kb.cKey.wasPressedThisFrame) warden.ToggleCrouch();
                if (kb.eKey.wasPressedThisFrame && hud != null) hud.Interact();
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed && Touchscreen.current == null)
                look += mouse.delta.ReadValue() * 0.12f * (Settings.lookSensitivity / 180f);

            if (Settings.gyroEnabled && UnityEngine.InputSystem.Gyroscope.current != null && UnityEngine.InputSystem.Gyroscope.current.enabled)
            {
                // landscape: yaw is rotation about the device's portrait x axis, pitch about its y axis (UNTESTED on a phone)
                var av = UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue() * Mathf.Rad2Deg * Settings.gyroSensitivity * dt;
                float side = Screen.orientation == ScreenOrientation.LandscapeRight ? -1f : 1f;
                look += new Vector2(-av.x * side, av.y * side);
            }

            if (Settings.invertY) look.y = -look.y;
            warden.SetIntent(move, look, sprint);
            if (StateLogging) LogState(move, sprint);
            if (hud != null)
            {
                float r = Settings.joystickSize * Screen.height;
                var home = StickMath.Home(Screen.height, r, Screen.safeArea.xMin);
                bool touching = _stickFinger >= 0;
                hud.ShowStick(touching ? _stickOrigin : home, touching ? CurrentStickFinger() : home + (_sprintLock ? Vector2.up * r * Settings.sprintPull : Vector2.zero),
                    touching, _sprintZone || _sprintLock, _sprintLock);
            }
        }

        private Vector2 _stickNow;
        private float _nextLog;

        /// <summary>
        /// State logging for scripts/selftest_android.sh: development builds, or any build launched with "-selftest"
        /// (adb shell am start ... -e unity -selftest). Release builds can be self-tested this way, which matters because the
        /// emulator's Vulkan driver crashes on the debug object names development builds attach.
        /// </summary>
        public static bool StateLogging => _stateLogging ??= Debug.isDebugBuild || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-selftest") >= 0;
        private static bool? _stateLogging; // lazy: Unity forbids isDebugBuild in static/field initialisers

        /// <summary>Development builds only: one line a second for scripts/selftest_android.sh to read from logcat.</summary>
        private void LogState(Vector2 move, bool sprint)
        {
            if (Time.unscaledTime < _nextLog) return;
            _nextLog = Time.unscaledTime + 1f;
            var p = warden.transform.position;
            string gait = warden.IsSprinting ? "sprint" : warden.IsCrouching ? "crouch" : "walk";
            Debug.Log($"[Selftest] t={Time.time:0.0} pos={p.x:0.00},{p.z:0.00} yaw={warden.transform.eulerAngles.y:0} gait={gait} " +
                      $"stamina={warden.Stamina01:0.00} exhausted={warden.Exhausted} move={move.x:0.00},{move.y:0.00} wantSprint={sprint} " +
                      $"touches={Touch.activeTouches.Count} fps={1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):0}");
        }
        private Vector2 CurrentStickFinger() => _stickNow;

        private void ReadTouch(ref Vector2 move, ref Vector2 look, ref bool sprint)
        {
            float radius = Settings.joystickSize * Screen.height;
            bool stickSeen = false, lookSeen = false;
            foreach (var t in Touch.activeTouches)
            {
                int id = t.finger.index;
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (hud != null && hud.IsOverButton(t.screenPosition)) continue;
                    // the left half moves: grab the resting stick if the thumb lands on it, otherwise the stick jumps to
                    // the thumb (use the START position: down and first move can arrive in the same frame)
                    if (t.startScreenPosition.x < Screen.width * 0.5f && _stickFinger < 0)
                    {
                        _stickFinger = id;
                        _sprintLock = false;
                        var home = StickMath.Home(Screen.height, radius, Screen.safeArea.xMin);
                        _stickOrigin = (t.startScreenPosition - home).magnitude <= StickMath.GrabRadii * radius ? home : t.startScreenPosition;
                    }
                    else if (_lookFinger < 0) _lookFinger = id;
                }
                bool ended = t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (id == _stickFinger)
                {
                    if (ended)
                    {
                        // let go inside the SPRINT marker: sprint stays locked on (PUBG)
                        StickMath.Move(t.screenPosition - _stickOrigin, radius, Settings.deadZone, Settings.sprintPull, out bool lockIt);
                        _sprintLock = lockIt;
                        _stickFinger = -1;
                        continue;
                    }
                    stickSeen = true;
                    _stickNow = t.screenPosition;
                    move = StickMath.Move(t.screenPosition - _stickOrigin, radius, Settings.deadZone, Settings.sprintPull, out bool s);
                    sprint |= s;
                }
                else if (id == _lookFinger)
                {
                    if (ended) { _lookFinger = -1; continue; }
                    lookSeen = true;
                    // a swipe across the full screen width turns lookSensitivity degrees; fast flicks a little more
                    var widths = t.delta / Screen.width;
                    float speed = widths.magnitude / Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
                    look += widths * Settings.lookSensitivity * StickMath.LookAcceleration(speed);
                }
            }
            if (!stickSeen) _stickFinger = -1;
            if (!lookSeen) { _lookFinger = -1; }
        }
    }
}
