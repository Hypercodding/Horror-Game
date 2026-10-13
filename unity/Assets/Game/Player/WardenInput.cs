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
        private Vector2 _stickOrigin;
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

            ReadTouch(ref move, ref look, ref sprint);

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
            if (hud != null) hud.ShowStick(_stickFinger >= 0, _stickOrigin, CurrentStickFinger());
        }

        private Vector2 _stickNow;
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
                    if (t.screenPosition.x < Screen.width * 0.5f && _stickFinger < 0) { _stickFinger = id; _stickOrigin = t.screenPosition; }
                    else if (_lookFinger < 0) _lookFinger = id;
                }
                bool ended = t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
                if (id == _stickFinger)
                {
                    if (ended) { _stickFinger = -1; continue; }
                    stickSeen = true;
                    _stickNow = t.screenPosition;
                    move = StickMath.Move(t.screenPosition - _stickOrigin, radius, Settings.deadZone, Settings.sprintThreshold, out bool s);
                    sprint |= s;
                }
                else if (id == _lookFinger)
                {
                    if (ended) { _lookFinger = -1; continue; }
                    lookSeen = true;
                    // a swipe across the full screen width turns lookSensitivity degrees
                    look += t.delta / Screen.width * Settings.lookSensitivity;
                }
            }
            if (!stickSeen) _stickFinger = -1;
            if (!lookSeen) _lookFinger = -1;
        }
    }
}
