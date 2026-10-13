using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>Floating thumbstick maths: dead zone, rescale, clamp, and "push to the edge to sprint".</summary>
    public static class StickMath
    {
        /// <param name="offsetPx">Finger position minus where the stick was planted, in pixels.</param>
        /// <param name="radiusPx">Stick radius in pixels.</param>
        /// <param name="deadZone">Fraction of the radius that gives no movement.</param>
        /// <param name="sprintThreshold">Fraction of the radius past which the Warden sprints.</param>
        public static Vector2 Move(Vector2 offsetPx, float radiusPx, float deadZone, float sprintThreshold, out bool sprint)
        {
            sprint = false;
            if (radiusPx <= 0f) return Vector2.zero;
            float raw = offsetPx.magnitude / radiusPx;
            if (raw <= deadZone) return Vector2.zero;
            sprint = raw >= sprintThreshold;
            float scaled = Mathf.Clamp01((raw - deadZone) / (1f - deadZone)); // full range outside the dead zone
            return offsetPx / offsetPx.magnitude * scaled;
        }

        /// <summary>Where the knob is drawn: the finger, but never past the rim.</summary>
        public static Vector2 KnobOffset(Vector2 offsetPx, float radiusPx) =>
            offsetPx.magnitude > radiusPx ? offsetPx.normalized * radiusPx : offsetPx;
    }
}
