using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court's shell from data/maps/harrow_court.yaml: per level, every wall once with its real thickness (0.3 m
    /// outside walls built outward, 0.2 m core walls, 0.14 m partitions), gaps for doors, openings, lift gates, the street
    /// and yard doors and windows; floor slabs, ceilings; the dog-leg stair from the map's flights and landings (steps
    /// to look at, a smooth ramp to walk), its spine wall, the void under the basement flight, the roof's balustrade.
    /// Two sections per level: the CORE (stairwell, lift shaft: always loaded) and the LEVEL (everything else: streamed).
    /// Sim (x east, y north, floor) is Unity (x, floor * storey, z).
    /// </summary>
    public static class HarrowGeometry
    {
        public const float Slab = 0.2f, Partition = 0.14f, CoreWall = 0.2f, Outer = 0.3f;
        public const float DoorW = 1.0f, DoorH = 2.2f, GateW = 1.1f, OpeningH = 2.4f, ParapetH = 1.1f;
        public const float WindowW = 1.1f, Sill = 0.9f, WindowTop = 2.15f;

        public static float Storey = 3f;
        public static float W = 26f, D = 15f;

        public sealed class WindowSpot { public Vector3 Pos; public Vector3 Out; public string RoomId = ""; }

        public sealed class Shell
        {
            public readonly List<WindowSpot> Windows = new List<WindowSpot>();
        }

        public static bool IsCore(Room r) => r.Def.Kind == "stairs" || r.Def.Kind == "lift" || r.Id == "room.lift_pit";
        public static bool IsShut(Room r) => r.Id.EndsWith("_riser") || (r.Def.Kind == "room" && r.Doors.Any(d => d.Def.StartsLocked) && r.Doors.Count == 1);
        public static float Base(int floor) => floor * Storey;

        /// <summary>Clear height of a room (the ceiling under the next slab): flats 2.6 m, halls and the lobby 2.75 m.</summary>
        public static float Clear(Room r) => r.Def.Kind == "corridor" || r.Def.Kind == "entry" || r.Floor == 0 || r.Floor == 5 || r.Def.Kind == "stairs" ? 2.75f : 2.6f;

        public static string FloorMat(Room r) => HarrowArt.FloorMat(r);

        private struct Edge { public bool H; public float C, A, B; public Room R; public int Side; }
        private sealed class Gap { public float A, B, Bottom, Top; }

        /// <summary>Walls, floors and ceilings of one level's section (core or not); the stair too for the core.</summary>
        public static Shell Build(WorldMap map, int floor, bool core, Transform parent, List<GameObject> statics)
        {
            Storey = map.Def.StoreyHeightM;
            var shell = new Shell();
            var walls = new HarrowMesh();
            Walls(map, floor, core, walls, shell);
            walls.Emit($"Walls_L{floor}_{(core ? "Core" : "Level")}", parent, true, statics);
            var floors = new HarrowMesh();
            var ceilings = new HarrowMesh();
            FloorsAndCeilings(map, floor, core, floors, ceilings);
            Thresholds(map, floor, core, floors);
            var floorGo = floors.Emit($"Floors_L{floor}_{(core ? "Core" : "Level")}", parent, true, statics);
            // each room's slab is its own lightmap chart: where two open rooms meet (the lobby and the ground-floor hall)
            // the chart edges showed as a crisp pale line on Android (owner QA 2026-10-21); stitch the shared edges
            if (floorGo != null) floorGo.GetComponent<MeshRenderer>().stitchLightmapSeams = true;
            ceilings.Emit($"Ceilings_L{floor}_{(core ? "Core" : "Level")}", parent, false, statics);
            if (core) Stair(map, floor, parent, statics);
            return shell;
        }

        // ---------------------------------------------------------------- walls

        private static void Walls(WorldMap map, int floor, bool core, HarrowMesh mb, Shell shell)
        {
            float y0 = Base(floor);
            var edges = new List<Edge>();
            foreach (var r in map.Rooms.Where(r => r.Floor == floor))
            {
                edges.Add(new Edge { H = true, C = r.Y, A = r.X, B = r.X + r.W, R = r, Side = +1 });
                edges.Add(new Edge { H = true, C = r.Y + r.D, A = r.X, B = r.X + r.W, R = r, Side = -1 });
                edges.Add(new Edge { H = false, C = r.X, A = r.Y, B = r.Y + r.D, R = r, Side = +1 });
                edges.Add(new Edge { H = false, C = r.X + r.W, A = r.Y, B = r.Y + r.D, R = r, Side = -1 });
            }
            foreach (var line in edges.GroupBy(e => (e.H, Mathf.Round(e.C * 100f))))
            {
                bool h = line.Key.H;
                float c = line.First().C;
                var cuts = line.SelectMany(e => new[] { e.A, e.B }).Distinct().OrderBy(v => v).ToList();
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    float s = cuts[i], e = cuts[i + 1];
                    if (e - s < 0.01f) continue;
                    float mid = (s + e) / 2f;
                    var plus = line.Where(x => x.Side > 0 && x.A <= mid && x.B >= mid).Select(x => x.R).ToList();
                    var minus = line.Where(x => x.Side < 0 && x.A <= mid && x.B >= mid).Select(x => x.R).ToList();
                    var all = plus.Concat(minus).ToList();
                    if (all.Count == 0) continue;
                    if (all.Any(IsCore) != core) continue;
                    bool outdoor = all.All(r => r.Def.Outdoor);
                    if (outdoor && plus.Count > 0 && minus.Count > 0) continue;     // open roof between two roof areas
                    float max = h ? W : D;
                    bool exterior = Mathf.Abs(c - Outer) < 0.01f || Mathf.Abs(c - ((h ? D : W) - Outer)) < 0.01f;
                    float c0, c1;
                    if (plus.Count > 0 && minus.Count > 0) { float t = core ? CoreWall : Partition; c0 = c - t / 2f; c1 = c + t / 2f; }
                    else { float t = exterior ? Outer : CoreWall; if (plus.Count > 0) { c0 = c - t; c1 = c; } else { c0 = c; c1 = c + t; } }
                    float top = y0 + (outdoor ? ParapetH : Storey);
                    if (exterior) { if (s < Outer + 0.01f) s = 0f; if (e > max - Outer - 0.01f) e = max; }
                    var gaps = GapsOn(map, floor, h, c, s, e, plus, minus, exterior && !(plus.Count > 0 && minus.Count > 0), shell, c0, c1);
                    // P6: each face takes the surface of the room it faces (HarrowArt); outside faces brick, voids bare block
                    var faceHigh = plus.Count > 0 ? HarrowArt.WallMat(plus[0]) : exterior ? "HarrowBrick" : "HarrowWallBare";
                    var faceLow = minus.Count > 0 ? HarrowArt.WallMat(minus[0]) : exterior ? "HarrowBrick" : "HarrowWallBare";
                    Run(mb, h, c0, c1, s, e, y0, top, gaps, faceLow, faceHigh, minus.Count > 0 ? minus[0] : null, plus.Count > 0 ? plus[0] : null);
                }
            }
        }

        private static List<Gap> GapsOn(WorldMap map, int floor, bool h, float c, float s, float e, List<Room> plus, List<Room> minus, bool exterior, Shell shell, float c0, float c1)
        {
            float y0 = Base(floor);
            var gaps = new List<Gap>();
            foreach (var d in map.Doors)
            {
                if (d.Stairs || d.A.Floor != floor || d.B.Floor != floor) continue;
                if (d.A.Def.Outdoor && d.B.Def.Outdoor) continue;
                float px = d.Def.Pos[0], py = d.Def.Pos[1];
                float along = h ? px : py, across = h ? py : px;
                if (Mathf.Abs(across - c) > 0.05f || along < s - 0.01f || along > e + 0.01f) continue;
                float w, top;
                switch (d.Def.Kind)
                {
                    case "lift_gate": w = GateW; top = DoorH; break;
                    case "opening":
                        float shared = Mathf.Min(h ? Mathf.Min(d.A.X + d.A.W, d.B.X + d.B.W) : Mathf.Min(d.A.Y + d.A.D, d.B.Y + d.B.D),
                                                 1e9f) - (h ? Mathf.Max(d.A.X, d.B.X) : Mathf.Max(d.A.Y, d.B.Y));
                        w = shared >= 4.5f ? 3.0f : Mathf.Min(1.6f, shared - 0.3f); top = OpeningH; break;
                    default: w = DoorW; top = DoorH; break;
                }
                gaps.Add(new Gap { A = along - w / 2f, B = along + w / 2f, Bottom = y0, Top = y0 + top });
            }
            foreach (var x in map.Def.Exits)
            {
                float along = h ? x.Pos[0] : x.Pos[1], across = h ? x.Pos[1] : x.Pos[0];
                if (!map.TryRoom(x.Room, out var room) || room.Floor != floor || Mathf.Abs(across - c) > 0.05f || along < s || along > e) continue;
                gaps.Add(new Gap { A = along - x.Width / 2f, B = along + x.Width / 2f, Bottom = y0, Top = y0 + (x.Width > 1.2f ? 2.4f : DoorH) });
            }
            // windows in the outside walls of the rooms people live and work in, every ~3.2 m
            if (exterior && floor >= 1 && floor <= 4)
            {
                var room = plus.Count > 0 ? plus[0] : minus[0];
                bool lives = !IsCore(room) && !IsShut(room) && !room.Def.Outdoor;
                float len = e - s;
                if (lives && len >= 1.6f)
                {
                    float rs = Mathf.Max(s, h ? room.X : room.Y), re = Mathf.Min(e, h ? room.X + room.W : room.Y + room.D);
                    float rl = re - rs;
                    int n = rl < 2.0f ? 1 : Mathf.Max(1, Mathf.FloorToInt(rl / 3.2f));
                    for (int i = 0; i < n; i++)
                    {
                        float m = rs + rl * (i + 0.5f) / n;
                        if (gaps.Any(g => g.B > m - WindowW / 2f - 0.6f && g.A < m + WindowW / 2f + 0.6f)) continue;
                        gaps.Add(new Gap { A = m - WindowW / 2f, B = m + WindowW / 2f, Bottom = Base(floor) + Sill, Top = Base(floor) + WindowTop });
                        float outC = plus.Count > 0 ? c0 : c1;
                        var outward = h ? new Vector3(0, 0, plus.Count > 0 ? -1 : 1) : new Vector3(plus.Count > 0 ? -1 : 1, 0, 0);
                        var pos = h ? new Vector3(m, Base(floor) + (Sill + WindowTop) / 2f, outC) : new Vector3(outC, Base(floor) + (Sill + WindowTop) / 2f, m);
                        shell.Windows.Add(new WindowSpot { Pos = pos, Out = outward, RoomId = room.Id });
                    }
                }
            }
            return gaps;
        }

        /// <summary>A wall from s to e along a line, across c0..c1, from y0 to top, with gaps (box strips: real thickness,
        /// reveals included). The low face (c0) takes faceLow, the high face (c1) faceHigh; skirting runs along the foot of a
        /// face whose room is skirted, stopping at every doorway.</summary>
        private static void Run(HarrowMesh mb, bool h, float c0, float c1, float s, float e, float y0, float top, List<Gap> gaps, string faceLow, string faceHigh, Room low, Room high)
        {
            var xs = new List<float> { s, e };
            foreach (var g in gaps) { xs.Add(Mathf.Clamp(g.A, s, e)); xs.Add(Mathf.Clamp(g.B, s, e)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float a = xs[i], b = xs[i + 1];
                if (b - a < 0.005f) continue;
                float m = (a + b) / 2f;
                var g = gaps.FirstOrDefault(x => x.A < m && x.B > m);
                if (g == null) Strip(mb, h, c0, c1, a, b, y0, top, faceLow, faceHigh, low, high, true);
                else
                {
                    if (g.Bottom > y0 + 0.01f) Strip(mb, h, c0, c1, a, b, y0, g.Bottom, faceLow, faceHigh, low, high, true);
                    if (g.Top < top - 0.01f) Strip(mb, h, c0, c1, a, b, g.Top, top, faceLow, faceHigh, low, high, false);
                }
            }
        }

        private static void Strip(HarrowMesh mb, bool h, float c0, float c1, float a, float b, float yb, float yt, string faceLow, string faceHigh, Room low, Room high, bool onFloor)
        {
            var min = h ? new Vector3(a, yb, c0) : new Vector3(c0, yb, a);
            var max = h ? new Vector3(b, yt, c1) : new Vector3(c1, yt, b);
            // reveals, ends and the top take the inner (room) surface: the hall's paint wins in a doorway
            string rest = faceHigh == "HarrowWallHall" || faceLow == "HarrowWallHall" ? "HarrowWallHall" : faceHigh != "HarrowBrick" ? faceHigh : faceLow;
            if (h) mb.BoxSides(min, max, rest, rest, faceLow, faceHigh, rest);
            else mb.BoxSides(min, max, faceLow, faceHigh, rest, rest, rest);
            if (!onFloor) return;
            const float t = HarrowArt.SkirtT, sh = HarrowArt.SkirtH;
            if (HarrowArt.Skirted(high))
            {
                if (h) mb.Box("HarrowGloss", new Vector3(a, yb, c1), new Vector3(b, yb + sh, c1 + t), bottom: false);
                else mb.Box("HarrowGloss", new Vector3(c1, yb, a), new Vector3(c1 + t, yb + sh, b), bottom: false);
            }
            if (HarrowArt.Skirted(low))
            {
                if (h) mb.Box("HarrowGloss", new Vector3(a, yb, c0 - t), new Vector3(b, yb + sh, c0), bottom: false);
                else mb.Box("HarrowGloss", new Vector3(c0 - t, yb, a), new Vector3(c0, yb + sh, b), bottom: false);
            }
        }

        // ---------------------------------------------------------------- thresholds

        /// <summary>
        /// A slim wooden threshold strip across every doorway and opening, as a real block has. Each room's floor is its
        /// own lightmap chart, so where two rooms meet in a doorway the charts' edges showed on Android as a crisp pale
        /// line across the floor (owner QA 2026-10-21, the lobby into the ground-floor hall); the strip covers the joint.
        /// Same widths as the wall gaps (Walls), 9 cm across, 6 mm proud.
        /// </summary>
        private static void Thresholds(WorldMap map, int floor, bool core, HarrowMesh mb)
        {
            float y0 = Base(floor);
            foreach (var d in map.Doors)
            {
                if (d.A.Floor != floor || d.B.Floor != floor || d.Def.Kind == "lift_gate") continue;
                if (d.A.Def.Kind == "stairs" && d.B.Def.Kind == "stairs") continue;
                if ((IsCore(d.A) || IsCore(d.B)) != core) continue;
                var ca = d.A.Center; var cb = d.B.Center;
                bool h = Mathf.Abs(ca.Y - cb.Y) >= Mathf.Abs(ca.X - cb.X);   // rooms either side in z: the joint runs along x
                float w;
                if (d.Def.Kind == "opening")
                {
                    float shared = (h ? Mathf.Min(d.A.X + d.A.W, d.B.X + d.B.W) - Mathf.Max(d.A.X, d.B.X)
                                      : Mathf.Min(d.A.Y + d.A.D, d.B.Y + d.B.D) - Mathf.Max(d.A.Y, d.B.Y));
                    w = shared >= 4.5f ? 3.0f : Mathf.Min(1.6f, shared - 0.3f);
                }
                else w = DoorW;
                float px = d.Def.Pos[0], pz = d.Def.Pos[1];
                const float half = 0.045f, rise = 0.006f;
                if (h) mb.Box("HarrowFrameWood", new Vector3(px - w / 2f, y0, pz - half), new Vector3(px + w / 2f, y0 + rise, pz + half), bottom: false);
                else mb.Box("HarrowFrameWood", new Vector3(px - half, y0, pz - w / 2f), new Vector3(px + half, y0 + rise, pz + w / 2f), bottom: false);
            }
        }

        // ---------------------------------------------------------------- floors and ceilings

        private static void FloorsAndCeilings(WorldMap map, int floor, bool core, HarrowMesh floors, HarrowMesh ceilings)
        {
            float y0 = Base(floor);
            foreach (var r in map.Rooms.Where(r => r.Floor == floor && IsCore(r) == core))
            {
                bool slab = r.Def.Kind != "stairs" && r.Def.Kind != "lift" && !(floor == 5 && !core);
                if (slab) floors.Box(HarrowArt.FloorMat(r), new Vector3(r.X, y0 - Slab, r.Y), new Vector3(r.X + r.W, y0, r.Y + r.D));
                bool ceiling = !r.Def.Outdoor && r.Def.Kind != "lift" && r.Id != "room.lift_pit" && (r.Def.Kind != "stairs" || floor == 5);
                if (ceiling)
                {
                    float yc = y0 + Clear(r);
                    ceilings.Quad(r.Floor == 0 ? "Ceiling" : "HarrowCeiling", new Vector3(r.X, yc, r.Y), new Vector3(r.X + r.W, yc, r.Y), new Vector3(r.X + r.W, yc, r.Y + r.D), new Vector3(r.X, yc, r.Y + r.D), Vector3.down);
                    // indoor rooms on the roof get a roof
                    if (floor == 5) floors.Box("FloorConcrete", new Vector3(r.X - 0.2f, y0 + Storey - Slab, r.Y - 0.2f), new Vector3(r.X + r.W + 0.2f, y0 + Storey, r.Y + r.D + 0.2f));
                }
            }
            // the roof deck: one slab over the whole block but the stairwell (it caps the lift shaft and the service void)
            if (floor == 5 && !core)
            {
                var stair = map.Rooms.First(r => r.Floor == 5 && r.Def.Kind == "stairs");
                foreach (var p in Subtract(Rect.MinMaxRect(0f, 0f, W, D), Rect.MinMaxRect(stair.X, stair.Y, stair.X + stair.W, stair.Y + stair.D)))
                    floors.Box("FloorConcrete", new Vector3(p.xMin, y0 - Slab, p.yMin), new Vector3(p.xMax, y0, p.yMax));
            }
            // the stair's landings (the floor's own and the half landing above it)
            if (core)
                foreach (var l in map.Def.Landings.Where(l => l.Floor == floor))
                {
                    float yl = y0 + l.Height;
                    floors.Box("HarrowTerrazzo", new Vector3(l.Box[0], yl - Slab, l.Box[1]), new Vector3(l.Box[2], yl, l.Box[3]));
                }
        }

        private static List<Rect> Subtract(Rect r, Rect hole)
        {
            var parts = new List<Rect>();
            if (hole.yMin > r.yMin) parts.Add(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, hole.yMin));
            if (hole.yMax < r.yMax) parts.Add(Rect.MinMaxRect(r.xMin, hole.yMax, r.xMax, r.yMax));
            if (hole.xMin > r.xMin) parts.Add(Rect.MinMaxRect(r.xMin, hole.yMin, hole.xMin, hole.yMax));
            if (hole.xMax < r.xMax) parts.Add(Rect.MinMaxRect(hole.xMax, hole.yMin, r.xMax, hole.yMax));
            return parts;
        }

        // ---------------------------------------------------------------- the stair

        /// <summary>A square rail of half-width h from a to b (a sloping box: four long faces and the ends).</summary>
        private static void Rail(HarrowMesh mb, Vector3 a, Vector3 b, float h)
        {
            var dir = (b - a).normalized;
            var side = Vector3.Cross(dir, Vector3.up).normalized;
            var up = Vector3.Cross(side, dir).normalized;
            Vector3 C(Vector3 o, int i) => o + side * (i == 0 || i == 3 ? -h : h) + up * (i < 2 ? -h : h);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                var n = (C(Vector3.zero, i) + C(Vector3.zero, j)).normalized;
                mb.Quad("HarrowRail", C(a, i), C(a, j), C(b, j), C(b, i), n);
            }
            mb.Quad("HarrowRail", C(a, 0), C(a, 1), C(a, 2), C(a, 3), -dir);
            mb.Quad("HarrowRail", C(b, 0), C(b, 1), C(b, 2), C(b, 3), dir);
        }

        private static void Stair(WorldMap map, int floor, Transform parent, List<GameObject> statics)
        {
            float y0 = Base(floor);
            var mb = new HarrowMesh();
            var ramps = new List<(Vector3 foot, Vector3 head, float width)>();
            foreach (var f in map.Def.Flights.Where(f => f.Floor == floor))
            {
                float x0 = f.Box[0], z0 = f.Box[1], x1 = f.Box[2], z1 = f.Box[3];
                int n = Mathf.Max(2, Mathf.RoundToInt((f.To - f.From) / 0.15f));
                float run = (z1 - z0) / n, rise = (f.To - f.From) / n;
                bool north = f.Climbs == "north";
                for (int i = 0; i < n; i++)
                {
                    float za = north ? z0 + run * i : z1 - run * (i + 1), zb = za + run;
                    float top = y0 + f.From + rise * (i + 1);
                    // closed underneath: an open-bottomed step showed as a gap you could see through, from below and when
                    // climbing (owner QA 2026-10-21, "gaps in the floor when we walk up the stairs"). The stepped underside
                    // is the flight's soffit now (the old sloped quad sat behind the steps' bottoms and was never seen).
                    mb.Box("HarrowStair", new Vector3(x0, top - rise - 0.12f, za), new Vector3(x1, top, zb), bottom: true);
                }
                var foot = new Vector3((x0 + x1) / 2f, y0 + f.From, north ? z0 : z1);
                var head = new Vector3((x0 + x1) / 2f, y0 + f.To, north ? z1 : z0);
                ramps.Add((foot, head, x1 - x0));
                // P6: painted steel handrails on both walls, 0.9 m over the pitch line, on brackets every metre
                foreach (float rx in new[] { x0 + 0.07f, x1 - 0.07f })
                {
                    var a0 = new Vector3(rx, foot.y + 0.9f, foot.z); var a1 = new Vector3(rx, head.y + 0.9f, head.z);
                    Rail(mb, a0, a1, 0.022f);
                    int nb = Mathf.Max(2, Mathf.RoundToInt((a1 - a0).magnitude));
                    float wallX = rx < (x0 + x1) / 2f ? x0 : x1;
                    for (int k = 0; k <= nb; k++)
                    {
                        var p = Vector3.Lerp(a0, a1, (k + 0.5f) / (nb + 1));
                        mb.Box("HarrowRail", new Vector3(Mathf.Min(wallX, p.x) - 0.006f, p.y - 0.07f, p.z - 0.006f), new Vector3(Mathf.Max(wallX, p.x) + 0.006f, p.y - 0.02f, p.z + 0.006f));
                    }
                }
            }
            // the spine between the flights, a full storey per floor (a rail on the roof), and the void's balustrade
            var spine = map.Def.Solids.FirstOrDefault(s => s.Floor == floor && s.Id.EndsWith("_stair_spine"));
            var flight = map.Def.Flights.FirstOrDefault(f => f.Floor == Mathf.Min(floor, 4) && f.Climbs == "north");
            var guards = new List<(Vector3 min, Vector3 max)>();
            if (spine != null && flight != null)
                guards.Add((new Vector3(spine.Box[0], y0, flight.Box[1]), new Vector3(spine.Box[2], y0 + Storey, flight.Box[3])));
            var under = map.Def.Solids.FirstOrDefault(s => s.Floor == floor && s.Id == "solid.b_under_stair");
            if (under != null) guards.Add((new Vector3(under.Box[0], y0, under.Box[1]), new Vector3(under.Box[2], y0 + Storey / 2f - Slab, under.Box[3])));
            var voidBox = map.Def.Solids.FirstOrDefault(s => s.Floor == floor && s.Id == "solid.r_stair_void");
            if (voidBox != null && flight != null)
            {
                guards.Add((new Vector3(voidBox.Box[0], y0, voidBox.Box[1] - 0.05f), new Vector3(voidBox.Box[2], y0 + 1.0f, voidBox.Box[1])));
                guards.Add((new Vector3(voidBox.Box[2] - 0.1f, y0, voidBox.Box[1]), new Vector3(voidBox.Box[2], y0 + 1.0f, flight.Box[3])));
            }
            foreach (var (min, max) in guards) mb.Box("HarrowWallHall", min, max);
            var go = mb.Emit($"Stair_L{floor}", parent, false, statics);
            if (go == null) { go = new GameObject($"Stair_L{floor}"); go.transform.SetParent(parent, false); }
            // collision: smooth ramps (steps snag the controller), the guards as boxes
            foreach (var (foot, head, width) in ramps)
            {
                var r = new GameObject("StairRamp").AddComponent<BoxCollider>();
                r.transform.SetParent(go.transform, false);
                var dir = head - foot;
                var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                r.transform.SetPositionAndRotation((foot + head) / 2f + rot * Vector3.down * 0.05f, rot);
                r.size = new Vector3(width, 0.1f, dir.magnitude + 0.1f);
            }
            foreach (var (min, max) in guards)
            {
                var g = go.AddComponent<BoxCollider>();
                g.center = (min + max) / 2f;
                g.size = max - min;
            }
        }
    }
}
