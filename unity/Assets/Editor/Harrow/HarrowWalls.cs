using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Where a wall-hung piece (mirror, picture, clock) may hang (owner play test 2026-10-17: a door opened and its mirror
    /// stayed hanging in the doorway). The openings in one wall of a room: its doors (1.0 m leaves, kept 0.15 m clear) and,
    /// on the block's outside walls of floors 1-4, its windows (HarrowGeometry's rule: one per ~3.2 m, evenly spaced).
    /// </summary>
    public static class HarrowWalls
    {
        public static WorldMap Map;

        /// <summary>The wall a point on a room's edge belongs to, as the direction into the room.</summary>
        public static Vector3 InwardAt(Room r, float x, float z)
        {
            float dN = Mathf.Abs(r.Y + r.D - z), dS = Mathf.Abs(z - r.Y), dE = Mathf.Abs(r.X + r.W - x), dW = Mathf.Abs(x - r.X);
            float m = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));
            return m == dN ? Vector3.back : m == dS ? Vector3.forward : m == dE ? Vector3.left : Vector3.right;
        }

        /// <summary>Openings along the wall (as [from, to] in the wall's running coordinate: x for north/south walls, z for east/west).</summary>
        public static List<Vector2> Openings(Room r, Vector3 inward)
        {
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            float line = inward == Vector3.back ? r.Y + r.D : inward == Vector3.forward ? r.Y : inward == Vector3.left ? r.X + r.W : r.X;
            var spans = new List<Vector2>();
            if (Map != null)
                foreach (var d in Map.Doors.Where(d => d.A == r || d.B == r))
                {
                    float px = d.Def.Pos[0], pz = d.Def.Pos[1];
                    float across = alongX ? pz : px, along = alongX ? px : pz;
                    if (Mathf.Abs(across - line) > 0.12f) continue;
                    float half = d.Def.Kind == "opening" ? 0.9f : d.Def.Kind == "lift_gate" ? HarrowGeometry.GateW / 2f : HarrowGeometry.DoorW / 2f;
                    spans.Add(new Vector2(along - half - 0.15f, along + half + 0.15f));
                }
            // windows: lived-in rooms on floors 1-4 against the outside walls
            const float o = HarrowGeometry.Outer;
            float far = alongX ? HarrowGeometry.D - o : HarrowGeometry.W - o;
            if (r.Floor >= 1 && r.Floor <= 4 && (Mathf.Abs(line - o) < 0.06f || Mathf.Abs(line - far) < 0.06f))
            {
                float a0 = alongX ? r.X : r.Y, len = alongX ? r.W : r.D;
                int n = len < 2f ? 1 : Mathf.Max(1, Mathf.FloorToInt(len / 3.2f));
                for (int i = 0; i < n; i++)
                {
                    float m = a0 + len * (i + 0.5f) / n;
                    spans.Add(new Vector2(m - HarrowGeometry.WindowW / 2f - 0.1f, m + HarrowGeometry.WindowW / 2f + 0.1f));
                }
            }
            return spans;
        }

        /// <summary>The nearest running coordinate to `along` where a piece `halfWidth` wide hangs clear of every opening and
        /// of the corners; null when the wall has no such place.</summary>
        public static float? Clear(Room r, Vector3 inward, float along, float halfWidth)
        {
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            float lo = (alongX ? r.X : r.Y) + 0.15f + halfWidth, hi = (alongX ? r.X + r.W : r.Y + r.D) - 0.15f - halfWidth;
            if (lo > hi) return null;
            var spans = Openings(r, inward);
            bool Ok(float a) => spans.All(s => a + halfWidth <= s.x || a - halfWidth >= s.y);
            float start = Mathf.Clamp(along, lo, hi);
            for (float d = 0f; d <= hi - lo + 0.05f; d += 0.05f)
            {
                if (start + d <= hi && Ok(start + d)) return start + d;
                if (start - d >= lo && Ok(start - d)) return start - d;
            }
            return null;
        }
    }
}
