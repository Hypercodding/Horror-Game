using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// The height of the walking surface on Harrow Court's dog-leg stair (owner play test 2026-10-17: "people do not walk
    /// down the stairs, they walk straight from the floor down"), as SaltmarshStairs is for the sanatorium. The sim moves
    /// people in plan (x, y, floor); this lifts a point onto the flight or half landing it stands on, from the map's own
    /// flights and landings, so residents, other Wardens and the Echo climb the treads. Pure arithmetic, no allocation.
    /// </summary>
    public static class HarrowStairs
    {
        /// <summary>World height of the surface under (p.X, p.Y) for a walker the sim places on floor p.Floor. At the half
        /// landing the sim hops a walker to the next floor's index on the same spot, so one point there can be two heights
        /// 3 m apart: `near` (the walker's height a moment ago) picks the one it is walking on.</summary>
        public static float SurfaceY(MapDef map, Vec2 p, float storey) => SurfaceY(map, p, storey, p.Floor * storey + 0.01f);

        public static float SurfaceY(MapDef map, Vec2 p, float storey, float near)
        {
            float flat = p.Floor * storey;
            if (map == null || map.Flights == null) return flat;
            float best = flat, bestGap = float.MaxValue;
            bool found = false;
            // a walker on a flight may still be counted on the floor it left or already on the one it reaches
            for (int i = 0; i < map.Flights.Count; i++)
            {
                var f = map.Flights[i];
                if (f.Box == null || f.Box.Count < 4 || (f.Floor != p.Floor && f.Floor != p.Floor - 1)) continue;
                float x0 = f.Box[0], z0 = f.Box[1], x1 = f.Box[2], z1 = f.Box[3];
                if (p.X < x0 || p.X > x1 || p.Y < z0 || p.Y > z1) continue;
                float t = f.Climbs == "south" ? (z1 - p.Y) / (z1 - z0) : (p.Y - z0) / (z1 - z0);
                if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
                float y = f.Floor * storey + f.From + (f.To - f.From) * t;
                float gap = y > near ? y - near : near - y;
                if (gap < bestGap) { bestGap = gap; best = y; found = true; }
            }
            if (map.Landings != null)
                for (int i = 0; i < map.Landings.Count; i++)
                {
                    var l = map.Landings[i];
                    if (l.Box == null || l.Box.Count < 4 || (l.Floor != p.Floor && l.Floor != p.Floor - 1)) continue;
                    if (p.X < l.Box[0] || p.X > l.Box[2] || p.Y < l.Box[1] || p.Y > l.Box[3]) continue;
                    float y = l.Floor * storey + l.Height;
                    float gap = y > near ? y - near : near - y;
                    if (!found || gap < bestGap) { bestGap = gap; best = y; found = true; }
                }
            return best;
        }
    }
}
