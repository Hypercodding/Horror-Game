using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Shared rules for buttons that belong to a thing in the world (READ, TAKE, HIDE, RING BELL...). Owner 2026-10-14:
    /// "I see RING BELL even from the other side of the wall; the icons should be on the things, like the door, and only
    /// when I point at them." A prompt shows only when you face the thing, can actually see it (nothing solid in between)
    /// and are close; it sits on the thing on screen, kept in the middle band so it never lands under a thumb control
    /// (the stick on the left, crouch/sprint on the right: why READ once could not be tapped).
    /// </summary>
    public static class WorldPrompt
    {
        /// <summary>Faces it, within reach, nothing in the way (a hit within <paramref name="tolerance"/> of the point is the thing itself).</summary>
        public static bool Sees(Camera cam, Vector3 focus, float reach, float maxAngle = 38f, float tolerance = 0.6f)
        {
            if (cam == null) return false;
            var from = cam.transform.position;
            var to = focus - from;
            float d = to.magnitude;
            if (d > reach || d < 1e-3f) return false;
            if (Vector3.Angle(cam.transform.forward, to) > maxAngle) return false;
            if (Physics.Raycast(from, to / d, out var hit, d, ~0, QueryTriggerInteraction.Ignore) && hit.distance < d - tolerance)
                return false;
            return true;
        }

        /// <summary>A screen point (pixels) kept in the middle band: right of the stick and its sprint chevron, left of the
        /// right-hand action buttons (both moved off a camera cutout), between the bottom lines and the top buttons.</summary>
        public static Vector2 Clamp(Vector3 sp)
        {
            float k = Screen.height / HudLayout.H;                       // canvas units to pixels
            var band = HudLayout.PromptBand(HudLayout.Current, HudLayout.TopCardBottom);
            return new Vector2(Mathf.Clamp(sp.x, band.xMin * k, band.xMax * k), Mathf.Clamp(sp.y, band.yMin * k, band.yMax * k));
        }

        /// <summary>Puts a button on the thing's screen position, clamped to the safe middle band.</summary>
        public static bool Place(RectTransform button, Camera cam, Vector3 focus, RectTransform avoid = null)
        {
            var sp = cam.WorldToScreenPoint(focus);
            if (sp.z < 0.2f) return false;
            button.anchorMin = button.anchorMax = new Vector2(0.5f, 0.5f);
            var at = Clamp(sp);
            // never on top of another prompt (POUR SALT sat on the door's OPEN button): step to its right
            if (avoid != null)
            {
                float gap = (avoid.rect.width + button.rect.width) * 0.5f * avoid.lossyScale.x + 16f;
                if (Mathf.Abs(at.x - avoid.position.x) < gap && Mathf.Abs(at.y - avoid.position.y) < gap)
                {
                    float max = Clamp(new Vector3(Screen.width, at.y, 1f)).x;
                    at.x = avoid.position.x + gap <= max ? avoid.position.x + gap : avoid.position.x - gap;   // no room right: left
                }
            }
            button.position = at;
            return true;
        }
    }
}
