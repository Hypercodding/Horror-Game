using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Floating thumbstick maths: dead zone, rescale, clamp, and PUBG-style sprint: drag the thumb up past the ring
    /// (into the SPRINT marker) to sprint. Pushing hard sideways or backwards only walks.
    /// </summary>
    public static class StickMath
    {
        /// <summary>Sprint only within this many degrees of straight up.</summary>
        public const float SprintConeDegrees = 30f;

        /// <param name="offsetPx">Finger position minus where the stick was planted, in pixels.</param>
        /// <param name="radiusPx">Stick radius in pixels.</param>
        /// <param name="deadZone">Fraction of the radius that gives no movement.</param>
        /// <param name="sprintPull">How far up to drag to sprint, in radii (1.3 = 30 % past the ring).</param>
        public static Vector2 Move(Vector2 offsetPx, float radiusPx, float deadZone, float sprintPull, out bool sprint)
        {
            sprint = false;
            if (radiusPx <= 0f) return Vector2.zero;
            float raw = offsetPx.magnitude / radiusPx;
            if (raw <= deadZone) return Vector2.zero;
            sprint = offsetPx.y >= sprintPull * radiusPx && Vector2.Angle(Vector2.up, offsetPx) <= SprintConeDegrees;
            float scaled = Mathf.Clamp01((raw - deadZone) / (1f - deadZone)); // full range outside the dead zone
            return offsetPx / offsetPx.magnitude * scaled;
        }

        /// <summary>The joystick's resting place (screen pixels, origin bottom-left): bottom-left, clear of the screen edge.</summary>
        public static Vector2 Home(float screenHeight, float radiusPx) =>
            new Vector2(radiusPx + 0.11f * screenHeight, radiusPx + 0.10f * screenHeight);

        /// <summary>Home, moved right of a camera cutout on the left edge (Screen.safeArea.xMin, pixels).</summary>
        public static Vector2 Home(float screenHeight, float radiusPx, float safeLeftPx) =>
            Home(screenHeight, radiusPx) + new Vector2(safeLeftPx, 0f);

        /// <summary>A touch this close to the resting stick grabs it where it is; anywhere else on the left half,
        /// the stick jumps to the thumb (fixed when you aim for it, floating when you don't).</summary>
        public const float GrabRadii = 1.25f;

        /// <summary>Where the knob is drawn: the finger, but never past the rim (unless sprinting: then it rides up to the marker).</summary>
        public static Vector2 KnobOffset(Vector2 offsetPx, float radiusPx, float maxRadii = 1f) =>
            offsetPx.magnitude > radiusPx * maxRadii ? offsetPx.normalized * radiusPx * maxRadii : offsetPx;

        /// <summary>
        /// Smooths a bursty touch-look stream: deltas are banked and paid out with a short time constant, so the total
        /// turn is exactly what the finger asked for, just spread over a few frames. Fast flicks turn a little extra.
        /// </summary>
        public static Vector2 SmoothLook(ref Vector2 pending, Vector2 addDegrees, float dt, float timeConstant = 0.03f)
        {
            pending += addDegrees;
            float k = 1f - Mathf.Exp(-dt / Mathf.Max(1e-4f, timeConstant));
            var outDeg = pending * k;
            pending -= outDeg;
            return outDeg;
        }

        /// <summary>Gain for a swipe moving at speed (screen widths per second): 1 when slow, up to 1.5 when flicking.</summary>
        public static float LookAcceleration(float screenWidthsPerSecond) =>
            1f + 0.5f * Mathf.Clamp01((screenWidthsPerSecond - 0.6f) / 1.8f);
    }
}
