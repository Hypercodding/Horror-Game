using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// Moves along a smooth Catmull-Rom path through waypoints at a fixed speed (benchmark camera flythrough and the
    /// stand-in monster's walk). Time can be set directly so captures are reproducible.
    /// </summary>
    public sealed class WaypointMover : MonoBehaviour
    {
        public Vector3[] points = new Vector3[0];
        public float speed = 1.4f;
        public bool loop = true;
        [Tooltip("Face along the path (monster) or toward lookTargets (camera).")]
        public bool faceAlongPath = true;
        public Vector3[] lookTargets = new Vector3[0];
        public float time;

        private void Update()
        {
            time += Time.deltaTime;
            Place(time);
        }

        public float Duration
        {
            get
            {
                float length = 0f;
                for (int i = 0; i < Segments; i++) length += Vector3.Distance(Point(i), Point(i + 1));
                return speed > 0f ? length / speed : 0f;
            }
        }

        private int Segments => loop ? points.Length : points.Length - 1;

        private Vector3 Point(int i)
        {
            int n = points.Length;
            return loop ? points[((i % n) + n) % n] : points[Mathf.Clamp(i, 0, n - 1)];
        }

        /// <summary>Put the object where it is at time t (seconds).</summary>
        public void Place(float t)
        {
            if (points.Length < 2) return;
            float duration = Duration;
            float u = duration > 0f ? (loop ? Mathf.Repeat(t, duration) : Mathf.Min(t, duration)) / duration * Segments : 0f;
            int seg = Mathf.Min(Mathf.FloorToInt(u), Segments - 1);
            float f = u - seg;
            var pos = CatmullRom(Point(seg - 1), Point(seg), Point(seg + 1), Point(seg + 2), f);
            transform.position = pos;
            if (faceAlongPath)
            {
                var ahead = CatmullRom(Point(seg - 1), Point(seg), Point(seg + 1), Point(seg + 2), Mathf.Min(f + 0.05f, 1f)) - pos;
                ahead.y = 0f;
                if (ahead.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(ahead.normalized, Vector3.up);
            }
            else if (lookTargets.Length > 0)
            {
                int a = Mathf.Clamp(seg, 0, lookTargets.Length - 1), b = Mathf.Clamp(seg + 1, 0, lookTargets.Length - 1);
                var look = Vector3.Lerp(lookTargets[a], lookTargets[b], Mathf.SmoothStep(0f, 1f, f));
                transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }
    }
}
