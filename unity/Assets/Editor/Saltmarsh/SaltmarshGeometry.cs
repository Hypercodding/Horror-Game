using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// The sanatorium's shell, generated from the map data (data/maps/saltmarsh_slice.yaml): every room's floor and
    /// ceiling, every wall once (shared walls are never doubled: no z-fighting), real gaps for doors, openings, stairs and
    /// windows, and the ward stair (SaltmarshStairs). Surfaces use the kit's photoscan materials with world-scale UVs
    /// (blender/scripts/kit/modules.py TEX_SIZE), tiles to 1.5 m and paint above, like the kit walls.
    /// Meshes are saved as assets under Assets/Maps/Saltmarsh/Generated (made by code, never by hand).
    /// Sim space (x east, y north) maps to Unity (x, z); floor f sits at y = 4f.
    /// </summary>
    public static class SaltmarshGeometry
    {
        public const string MeshFolder = "Assets/Maps/Saltmarsh/Generated";
        public const float WallH = 3.5f, Thick = 0.2f, TileTop = 1.5f, FloorH = 4f;
        public const float DoorW = 1.0f, DoorH = 2.2f, OpeningW = 1.8f, OpeningH = 2.6f, WindowW = 1.0f, SillH = 1.0f, WindowTop = 2.6f;

        // texture sizes in metres (must match modules.py TEX_SIZE so the materials need no tiling)
        private static readonly Dictionary<string, Vector2> TexSize = new Dictionary<string, Vector2>
        {
            ["TileWall"] = new Vector2(1f, 1f), ["Plaster"] = new Vector2(1.8f, 1.8f), ["FloorTerrazzo"] = new Vector2(3f, 3f),
            ["Ceiling"] = new Vector2(2f, 2f), ["PaintedWood"] = new Vector2(0.76f, 0.76f), ["Rust"] = new Vector2(1f, 1f),
            // per-room floors (CC0 Poly Haven scans aged for the building, tools/hl/scans.py): sizes are the scans' real sizes
            ["FloorLino"] = new Vector2(1.99f, 1.99f), ["FloorSmallTile"] = new Vector2(2f, 2f), ["FloorConcrete"] = new Vector2(2f, 2f),
            ["FloorWood"] = new Vector2(2.03f, 2.03f), ["WallTileSmall"] = new Vector2(1.27f, 1.27f),
        };

        /// <summary>
        /// What each room's floor is made of (owner 2026-10-14: the one big checker made every room look the same):
        /// patients' rooms and corridors sheet linoleum, wet rooms small tiles, service rooms bare concrete, the matron's
        /// office and the sun room old boards.
        /// </summary>
        private static string FloorOf(Room room) => room.Id switch
        {
            "room.hydro_baths" or "room.morgue" => "FloorSmallTile",
            "room.boiler" or "room.ambulance_bay" => "FloorConcrete",
            "room.matron_office" or "room.solarium" => "FloorWood",
            _ => "FloorLino",
        };

        public sealed class Gap { public float A, B, Bottom, Top; public string Kind = "door"; public string DoorId = ""; }

        public sealed class WindowSpot { public Vector3 Pos; public float Yaw; public int Floor; public string RoomId = ""; }
        public sealed class DoorSpot { public Vector3 Pos; public float Yaw; public string Id = ""; public string Kind = ""; public string RoomA = "", RoomB = ""; }

        public sealed class Result
        {
            public readonly List<GameObject> Static = new List<GameObject>();
            public readonly List<WindowSpot> Windows = new List<WindowSpot>();
            public readonly List<DoorSpot> Doors = new List<DoorSpot>();
            public readonly List<(Vector3 pos, float yaw, string room)> Vents = new List<(Vector3, float, string)>();
        }

        // ---------------------------------------------------------------- mesh writer

        private sealed class MeshBuild
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly Dictionary<string, List<int>> Tris = new Dictionary<string, List<int>>();

            /// <summary>A quad a-b-c-d (a loop round its edge, either direction), facing `normal`; UVs by world projection.
            /// The winding is chosen from the normal, so every face is front-facing on the side it should be.</summary>
            public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, System.Func<Vector3, Vector2> uv)
            {
                if (!Tris.TryGetValue(mat, out var t)) Tris[mat] = t = new List<int>();
                int i = V.Count;
                foreach (var p in new[] { a, b, c, d }) { V.Add(p); N.Add(normal); var u = uv(p); var s = TexSize[mat]; UV.Add(new Vector2(u.x / s.x, u.y / s.y)); }
                bool asGiven = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;    // Unity: front = Cross(b-a, c-a)
                if (asGiven) t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                else t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            public Mesh ToMesh(string name, out string[] mats)
            {
                var m = new Mesh { name = name, indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, UV);
                mats = Tris.Keys.ToArray();
                m.subMeshCount = mats.Length;
                for (int i = 0; i < mats.Length; i++) m.SetTriangles(Tris[mats[i]], i);
                m.RecalculateBounds();
                m.RecalculateTangents();
                Unwrapping.GenerateSecondaryUVSet(m);
                return m;
            }
        }

        // ---------------------------------------------------------------- the build

        public static Result Build(WorldMap map, Transform root)
        {
            var res = new Result();
            Directory.CreateDirectory(MeshFolder);
            foreach (int floor in map.Rooms.Select(r => r.Floor).Distinct().OrderBy(f => f))
            {
                Walls(map, floor, root, res);
                foreach (var room in map.Rooms.Where(r => r.Floor == floor)) FloorAndCeiling(room, root, res);
            }
            Stair(root, res);
            return res;
        }

        private static float Base(int floor) => floor * FloorH;

        /// <summary>Holes cut out of floors and ceilings for the ward stair (sim x0, y0, x1, y1).</summary>
        private static IEnumerable<Rect> Holes(Room room, bool ceiling)
        {
            var stairHole = Rect.MinMaxRect(SaltmarshStairs.X0 - 0.1f, SaltmarshStairs.Y0, SaltmarshStairs.X1 + 0.05f, SaltmarshStairs.TopY);
            if (room.Id == "room.stairwell" && ceiling) yield return stairHole;
            if (room.Id == "room.matron_office" && !ceiling) yield return stairHole;
        }

        private static void FloorAndCeiling(Room room, Transform root, Result res)
        {
            var r = Rect.MinMaxRect(room.X, room.Y, room.X + room.W, room.Y + room.D);
            float y0 = Base(room.Floor), y1 = y0 + WallH;
            var mb = new MeshBuild();
            foreach (var piece in Subtract(r, Holes(room, false)))
                mb.Quad(FloorOf(room), P(piece.xMin, y0, piece.yMin), P(piece.xMin, y0, piece.yMax), P(piece.xMax, y0, piece.yMax), P(piece.xMax, y0, piece.yMin),
                    Vector3.up, p => new Vector2(p.x, p.z));
            foreach (var piece in Subtract(r, Holes(room, true)))
                mb.Quad("Ceiling", P(piece.xMin, y1, piece.yMin), P(piece.xMax, y1, piece.yMin), P(piece.xMax, y1, piece.yMax), P(piece.xMin, y1, piece.yMax),
                    Vector3.down, p => new Vector2(p.x, p.z));
            var go = Emit("Shell_" + room.Id.Replace("room.", ""), mb, root, res);
            // floor collision: a thin slab per floor piece (the ceiling needs none)
            foreach (var piece in Subtract(r, Holes(room, false)))
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(piece.center.x, y0 - 0.1f, piece.center.y);
                box.size = new Vector3(piece.width, 0.2f, piece.height);
            }
        }

        /// <summary>r minus the holes, as rectangles (holes are assumed to sit inside r; good enough for the stair cut).</summary>
        private static List<Rect> Subtract(Rect r, IEnumerable<Rect> holes)
        {
            var parts = new List<Rect> { r };
            foreach (var h0 in holes)
            {
                var next = new List<Rect>();
                foreach (var p in parts)
                {
                    var h = Rect.MinMaxRect(Mathf.Max(p.xMin, h0.xMin), Mathf.Max(p.yMin, h0.yMin), Mathf.Min(p.xMax, h0.xMax), Mathf.Min(p.yMax, h0.yMax));
                    if (h.width <= 0.01f || h.height <= 0.01f) { next.Add(p); continue; }
                    if (h.yMin > p.yMin) next.Add(Rect.MinMaxRect(p.xMin, p.yMin, p.xMax, h.yMin));
                    if (h.yMax < p.yMax) next.Add(Rect.MinMaxRect(p.xMin, h.yMax, p.xMax, p.yMax));
                    if (h.xMin > p.xMin) next.Add(Rect.MinMaxRect(p.xMin, h.yMin, h.xMin, h.yMax));
                    if (h.xMax < p.xMax) next.Add(Rect.MinMaxRect(h.xMax, h.yMin, p.xMax, h.yMax));
                }
                parts = next;
            }
            return parts;
        }

        // ---------------------------------------------------------------- walls

        private struct Edge { public bool Horizontal; public float C, A, B; public Room Room; public int Side; }   // Side: which side of the line the room is on (+1 / -1)

        private static float _wallTop = WallH;

        private static void Walls(WorldMap map, int floor, Transform root, Result res)
        {
            // ground-floor walls run up to the floor above (the band above the ceiling closes the gap between storeys)
            _wallTop = floor < map.Rooms.Max(r => r.Floor) ? FloorH : WallH;
            var edges = new List<Edge>();
            foreach (var r in map.Rooms.Where(r => r.Floor == floor))
            {
                edges.Add(new Edge { Horizontal = true, C = r.Y, A = r.X, B = r.X + r.W, Room = r, Side = +1 });
                edges.Add(new Edge { Horizontal = true, C = r.Y + r.D, A = r.X, B = r.X + r.W, Room = r, Side = -1 });
                edges.Add(new Edge { Horizontal = false, C = r.X, A = r.Y, B = r.Y + r.D, Room = r, Side = +1 });
                edges.Add(new Edge { Horizontal = false, C = r.X + r.W, A = r.Y, B = r.Y + r.D, Room = r, Side = -1 });
            }
            // the shaft above the ward stair on the upper floor: walled like a room so the void is closed
            if (floor == 1)
            {
                float x0 = 40f, x1 = 45f, y0 = 8f, y1 = 10f;
                edges.Add(new Edge { Horizontal = true, C = y1, A = x0, B = x1, Room = null, Side = -1 });
                edges.Add(new Edge { Horizontal = true, C = y0, A = x0, B = x1, Room = null, Side = +1 });
                edges.Add(new Edge { Horizontal = false, C = x0, A = y0, B = y1, Room = null, Side = +1 });
                edges.Add(new Edge { Horizontal = false, C = x1, A = y0, B = y1, Room = null, Side = -1 });
            }

            var mb = new MeshBuild();
            foreach (var line in edges.GroupBy(e => (e.Horizontal, Mathf.Round(e.C * 100f) / 100f)))
            {
                bool horiz = line.Key.Horizontal;
                float c = line.Key.Item2;
                var cuts = line.SelectMany(e => new[] { e.A, e.B }).Distinct().OrderBy(v => v).ToList();
                var gaps = GapsOn(map, floor, horiz, c, res);
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    float a = cuts[i], b = cuts[i + 1];
                    if (b - a < 0.01f) continue;
                    float mid = (a + b) / 2f;
                    var sides = line.Where(e => e.A <= mid && e.B >= mid).ToList();
                    if (sides.Count == 0) continue;
                    bool facePlus = sides.Any(e => e.Side > 0), faceMinus = sides.Any(e => e.Side < 0);
                    bool exterior = sides.Count == 1;
                    var segGaps = gaps.Where(g => g.B > a && g.A < b).ToList();
                    if (exterior && sides[0].Room != null) segGaps.AddRange(Windows(sides[0].Room, horiz, c, a, b, segGaps, sides[0].Side, floor, res));
                    WallRun(mb, horiz, c, a, b, Base(floor), segGaps, facePlus, faceMinus);
                }
            }
            // the hub's columns: four square piers, tiled to the rail like the walls
            foreach (var hub in map.Rooms.Where(r => r.Floor == floor && r.Def.Kind == "hub"))
                foreach (var (fx, fy) in new[] { (0.25f, 0.25f), (0.75f, 0.25f), (0.25f, 0.75f), (0.75f, 0.75f) })
                    Column(mb, hub.X + hub.W * fx, hub.Y + hub.D * fy, Base(floor));
            var go = Emit($"Walls_F{floor}", mb, root, res);
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        }

        /// <summary>Door, opening, stair and vent gaps lying on this wall line.</summary>
        private static List<Gap> GapsOn(WorldMap map, int floor, bool horiz, float c, Result res)
        {
            var gaps = new List<Gap>();
            // the ward stair climbs under the upper floor's y = 8 wall (office / stair shaft): open it over the flight
            if (floor == 1 && horiz && Mathf.Abs(c - 8f) < 0.01f)
                gaps.Add(new Gap { A = SaltmarshStairs.X0 - 0.1f, B = SaltmarshStairs.X1 + 0.05f, Bottom = Base(floor), Top = Base(floor) + WallH, Kind = "stairwell" });
            foreach (var d in map.Doors)
            {
                float px = d.Def.Pos[0], py = d.Def.Pos[1];
                float along = horiz ? px : py, across = horiz ? py : px;
                if (Mathf.Abs(across - c) > 0.3f) continue;
                int doorFloor = d.Stairs ? Mathf.Max(d.A.Floor, d.B.Floor) : d.A.Floor;
                bool onThisFloor = d.Backstage ? (d.A.Floor == floor || d.B.Floor == floor) : doorFloor == floor;
                if (!onThisFloor) continue;
                // the shaft between two rooms that do not touch: a vent in whichever room's wall this point is on
                if (d.Backstage)
                {
                    float vy = Base(floor) + 0.2f;
                    gaps.Add(new Gap { A = along - 0.4f, B = along + 0.4f, Bottom = vy, Top = vy + 0.9f, Kind = "vent", DoorId = d.Id });
                    res.Vents.Add((P(px, vy, py), horiz ? 0f : 90f, d.A.Id));
                    continue;
                }
                float w = d.Def.Kind == "door" ? DoorW : d.Stairs ? 1.2f : OpeningW;
                float h = d.Def.Kind == "door" ? DoorH : OpeningH;
                gaps.Add(new Gap { A = along - w / 2, B = along + w / 2, Bottom = Base(floor), Top = Base(floor) + h, Kind = d.Def.Kind, DoorId = d.Id });
                if (d.Def.Kind == "door" && !res.Doors.Any(x => x.Id == d.Id))
                    res.Doors.Add(new DoorSpot { Pos = P(px, Base(floor), py), Yaw = horiz ? 0f : 90f, Id = d.Id, Kind = d.Def.Kind, RoomA = d.A.Id, RoomB = d.B.Id });
            }
            return gaps;
        }

        /// <summary>Windows along an outside wall: wards, the hub and the office get them every ~3.5 m; the morgue, boiler,
        /// stores and stair get none (darker, and nothing outside to see).</summary>
        private static IEnumerable<Gap> Windows(Room room, bool horiz, float c, float a, float b, List<Gap> existing, int side, int floor, Result res)
        {
            string kind = room.Def.Kind;
            bool windows = kind == "room" || kind == "hub" || room.Id == "room.solarium" || room.Id == "room.ambulance_bay";
            if (!windows || b - a < 2.5f) yield break;
            int n = Mathf.Max(1, Mathf.FloorToInt((b - a) / 3.5f));
            float step = (b - a) / n;
            for (int i = 0; i < n; i++)
            {
                float m = a + step * (i + 0.5f);
                if (existing.Any(g => Mathf.Abs((g.A + g.B) / 2f - m) < 1.6f)) continue;
                var g = new Gap { A = m - WindowW / 2, B = m + WindowW / 2, Bottom = Base(floor) + SillH, Top = Base(floor) + WindowTop, Kind = "window" };
                // yaw: the direction looking OUT of the room (bars and the night quad are placed from it)
                float yaw = horiz ? (side > 0 ? 180f : 0f) : (side > 0 ? 270f : 90f);
                res.Windows.Add(new WindowSpot { Pos = horiz ? P(m, Base(floor), c) : P(c, Base(floor), m), Yaw = yaw, Floor = floor, RoomId = room.Id });
                yield return g;
            }
        }

        /// <summary>A wall from a to b along a line, with gaps. Faces: the + side (room at greater c) and the - side.</summary>
        private static void WallRun(MeshBuild mb, bool horiz, float c, float a, float b, float y0, List<Gap> gaps, bool facePlus, bool faceMinus)
        {
            // break the run into vertical strips between gap edges; each strip is solid from bottom to top except a gap
            var xs = new List<float> { a, b };
            foreach (var g in gaps) { xs.Add(Mathf.Clamp(g.A, a, b)); xs.Add(Mathf.Clamp(g.B, a, b)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float s = xs[i], e = xs[i + 1];
                if (e - s < 0.005f) continue;
                float m = (s + e) / 2f;
                var g = gaps.FirstOrDefault(x => x.A < m && x.B > m);
                if (g == null) Slab(mb, horiz, c, s, e, y0, y0 + _wallTop, facePlus, faceMinus, y0);
                else
                {
                    if (g.Bottom > y0 + 0.01f) Slab(mb, horiz, c, s, e, y0, g.Bottom, facePlus, faceMinus, y0);
                    if (g.Top < y0 + _wallTop - 0.01f) Slab(mb, horiz, c, s, e, g.Top, y0 + _wallTop, facePlus, faceMinus, y0);
                    // reveals: the wall's thickness inside the opening (sill, head, and the two jambs)
                    Reveal(mb, horiz, c, s, e, g, y0);
                }
            }
        }

        private static void Slab(MeshBuild mb, bool horiz, float c, float s, float e, float yb, float yt, bool facePlus, bool faceMinus, float y0)
        {
            // split at the tile line so tiles sit below 1.5 m and paint above
            float tileTop = y0 + TileTop;
            foreach (var (b0, t0, mat) in new[] { (yb, Mathf.Min(yt, tileTop), "TileWall"), (Mathf.Max(yb, tileTop), yt, "Plaster") })
            {
                if (t0 - b0 < 0.005f) continue;
                float h = Thick / 2f;
                if (facePlus) Face(mb, horiz, c + h, s, e, b0, t0, +1, mat, y0);
                if (faceMinus) Face(mb, horiz, c - h, s, e, b0, t0, -1, mat, y0);
            }
            // the tiled bullnose rail where the tiles stop (like the kit walls): only where this strip spans the line
            if (yb <= tileTop - 0.04f && yt >= tileTop + 0.04f)
            {
                if (facePlus) Rail(mb, horiz, c + Thick / 2f, s, e, tileTop, +1);
                if (faceMinus) Rail(mb, horiz, c - Thick / 2f, s, e, tileTop, -1);
            }
            // top cap is hidden by the ceiling; ends are covered by the next strip or a reveal
        }

        private static void Column(MeshBuild mb, float x, float y, float y0)
        {
            const float H = 0.3f;
            // four faces of a square pier, each a short wall run facing out (its own rail included)
            Slab(mb, true, y + H - Thick / 2f, x - H, x + H, y0, y0 + WallH, true, false, y0);
            Slab(mb, true, y - H + Thick / 2f, x - H, x + H, y0, y0 + WallH, false, true, y0);
            Slab(mb, false, x + H - Thick / 2f, y - H, y + H, y0, y0 + WallH, true, false, y0);
            Slab(mb, false, x - H + Thick / 2f, y - H, y + H, y0, y0 + WallH, false, true, y0);
        }

        private static void Rail(MeshBuild mb, bool horiz, float c, float s, float e, float y, int dir)
        {
            const float Out = 0.025f, Half = 0.03f;
            Vector3 A(float t, float h, float off) => horiz ? new Vector3(t, h, c + dir * off) : new Vector3(c + dir * off, h, t);
            Vector3 n = horiz ? new Vector3(0, 0, dir) : new Vector3(dir, 0, 0);
            Vector2 UV(Vector3 p) => new Vector2(horiz ? p.x : p.z, p.y);
            mb.Quad("TileWall", A(s, y - Half, Out), A(s, y + Half, Out), A(e, y + Half, Out), A(e, y - Half, Out), n, UV);
            mb.Quad("TileWall", A(s, y + Half, 0f), A(s, y + Half, Out), A(e, y + Half, Out), A(e, y + Half, 0f), Vector3.up, UV);
            mb.Quad("TileWall", A(s, y - Half, 0f), A(s, y - Half, Out), A(e, y - Half, Out), A(e, y - Half, 0f), Vector3.down, UV);
        }

        private static void Face(MeshBuild mb, bool horiz, float c, float s, float e, float yb, float yt, int dir, string mat, float y0)
        {
            Vector3 n = horiz ? new Vector3(0, 0, dir) : new Vector3(dir, 0, 0);
            Vector2 UV(Vector3 p) => new Vector2(horiz ? p.x : p.z, p.y - y0);
            Vector3 A(float t, float y) => horiz ? new Vector3(t, y, c) : new Vector3(c, y, t);
            mb.Quad(mat, A(s, yb), A(s, yt), A(e, yt), A(e, yb), n, UV);
        }

        private static void Reveal(MeshBuild mb, bool horiz, float c, float s, float e, Gap g, float y0)
        {
            float h = Thick / 2f;
            Vector3 A(float t, float y, float off) => horiz ? new Vector3(t, y, c + off) : new Vector3(c + off, y, t);
            Vector2 UV(Vector3 p) => new Vector2((horiz ? p.x : p.z) + (horiz ? p.z : p.x), p.y);
            // sill (window/vent bottom) facing up, head facing down
            if (g.Bottom > y0 + 0.01f) mb.Quad("Plaster", A(s, g.Bottom, -h), A(s, g.Bottom, h), A(e, g.Bottom, h), A(e, g.Bottom, -h), Vector3.up, UV);
            if (g.Top < y0 + _wallTop - 0.01f) mb.Quad("Plaster", A(s, g.Top, -h), A(e, g.Top, -h), A(e, g.Top, h), A(s, g.Top, h), Vector3.down, UV);
            // jambs at the gap's own edges
            if (Mathf.Abs(s - g.A) < 0.01f) Jamb(mb, horiz, c, s, g, +1);
            if (Mathf.Abs(e - g.B) < 0.01f) Jamb(mb, horiz, c, e, g, -1);
        }

        private static void Jamb(MeshBuild mb, bool horiz, float c, float t, Gap g, int facing)
        {
            float h = Thick / 2f;
            Vector3 A(float y, float off) => horiz ? new Vector3(t, y, c + off) : new Vector3(c + off, y, t);
            Vector3 n = horiz ? new Vector3(facing, 0, 0) : new Vector3(0, 0, facing);
            Vector2 UV(Vector3 p) => new Vector2(horiz ? p.z : p.x, p.y);
            mb.Quad("Plaster", A(g.Bottom, -h), A(g.Top, -h), A(g.Top, h), A(g.Bottom, h), n, UV);
        }

        // ---------------------------------------------------------------- the ward stair

        private static void Stair(Transform root, Result res)
        {
            var mb = new MeshBuild();
            float x0 = SaltmarshStairs.X0, x1 = SaltmarshStairs.X1, y0 = SaltmarshStairs.Y0, y1 = SaltmarshStairs.Y1;
            int n = SaltmarshStairs.Steps;
            float run = (y1 - y0) / n, rise = SaltmarshStairs.Rise / n;
            for (int i = 0; i < n; i++)
            {
                float za = y0 + run * i, zb = za + run, top = rise * (i + 1), bottom = rise * i;
                // tread and riser (worn painted wood)
                mb.Quad("PaintedWood", P(x0, top, za), P(x0, top, zb), P(x1, top, zb), P(x1, top, za), Vector3.up, p => new Vector2(p.x, p.z));
                mb.Quad("PaintedWood", P(x0, bottom, za), P(x0, top, za), P(x1, top, za), P(x1, bottom, za), Vector3.back, p => new Vector2(p.x, p.y));
                // the open side of the flight (east), so it reads as a stair from the stairwell
                mb.Quad("Plaster", P(x1, 0f, za), P(x1, top, za), P(x1, top, zb), P(x1, 0f, zb), Vector3.right, p => new Vector2(p.z, p.y));
            }
            // landing at the top, to the north wall
            mb.Quad("PaintedWood", P(x0, SaltmarshStairs.Rise, y1), P(x0, SaltmarshStairs.Rise, SaltmarshStairs.TopY), P(45f, SaltmarshStairs.Rise, SaltmarshStairs.TopY), P(45f, SaltmarshStairs.Rise, y1), Vector3.up, p => new Vector2(p.x, p.z));
            mb.Quad("Plaster", P(x1, 0f, y1), P(x1, SaltmarshStairs.Rise, y1), P(45f, SaltmarshStairs.Rise, y1), P(45f, 0f, y1), Vector3.back, p => new Vector2(p.x, p.y));
            // the shaft above the landing gets a ceiling; the stairwell opening gets its edges between the storeys
            mb.Quad("Ceiling", P(40f, FloorH + WallH, 8f), P(45f, FloorH + WallH, 8f), P(45f, FloorH + WallH, SaltmarshStairs.TopY), P(40f, FloorH + WallH, SaltmarshStairs.TopY), Vector3.down, p => new Vector2(p.x, p.z));
            float hx = x1 + 0.05f;
            mb.Quad("Plaster", P(hx, WallH, y0), P(hx, FloorH, y0), P(hx, FloorH, 8.6f), P(hx, WallH, 8.6f), Vector3.left, p => new Vector2(p.z, p.y));
            mb.Quad("Plaster", P(x0 - 0.1f, WallH, y0), P(x0 - 0.1f, FloorH, y0), P(hx, FloorH, y0), P(hx, WallH, y0), Vector3.forward, p => new Vector2(p.x, p.y));
            // a rail along the open side, and along the edge of the office floor's stairwell opening
            foreach (var (a, b) in new[] { (P(x1 + 0.03f, 1f, y0), P(x1 + 0.03f, SaltmarshStairs.Rise + 1f, y1)), (P(x1 + 0.05f, FloorH + 1f, y0), P(x1 + 0.05f, FloorH + 1f, 8f)), (P(x0, FloorH + 1f, y0 - 0.02f), P(x1, FloorH + 1f, y0 - 0.02f)) })
                Rail(mb, a, b);
            var go = Emit("WardStair", mb, root, res);
            // collision: a smooth ramp (steps would snag the controller) plus the landing, and a guard on the open side
            var ramp = new GameObject("StairRamp").AddComponent<BoxCollider>();
            ramp.transform.SetParent(go.transform, false);
            float len = Mathf.Sqrt((y1 - y0) * (y1 - y0) + SaltmarshStairs.Rise * SaltmarshStairs.Rise);
            float angle = Mathf.Atan2(SaltmarshStairs.Rise, y1 - y0) * Mathf.Rad2Deg;
            ramp.transform.localPosition = P((x0 + x1) / 2f, SaltmarshStairs.Rise / 2f - 0.08f, (y0 + y1) / 2f);
            ramp.transform.localRotation = Quaternion.Euler(-angle, 0, 0);
            ramp.size = new Vector3(x1 - x0, 0.1f, len);
            var landing = go.AddComponent<BoxCollider>();
            landing.center = P((x0 + 45f) / 2f, SaltmarshStairs.Rise - 0.1f, (y1 + SaltmarshStairs.TopY) / 2f);
            landing.size = new Vector3(45f - x0, 0.2f, SaltmarshStairs.TopY - y1);
            foreach (var (c, s) in new[] { (P(x1 + 0.05f, 2.4f, (y0 + y1) / 2f), new Vector3(0.1f, 4.8f, y1 - y0)), (P(x1 + 0.05f, FloorH + 0.6f, (y0 + 8f) / 2f), new Vector3(0.1f, 1.2f, 8f - y0)), (P((x0 + x1) / 2f, FloorH + 0.6f, y0 - 0.05f), new Vector3(x1 - x0, 1.2f, 0.1f)) })
            {
                var guard = go.AddComponent<BoxCollider>();
                guard.center = c; guard.size = s;
            }
        }

        private static void Rail(MeshBuild mb, Vector3 a, Vector3 b)
        {
            var dir = (b - a).normalized;
            var side = Vector3.Cross(dir, Vector3.up).normalized * 0.025f;
            var up = Vector3.up * 0.025f;
            mb.Quad("Rust", a + up - side, a + up + side, b + up + side, b + up - side, Vector3.up, p => new Vector2(p.x + p.z, p.y));
            mb.Quad("Rust", a - up + side, a + up + side, b + up + side, b - up + side, side.normalized, p => new Vector2(p.x + p.z, p.y));
            mb.Quad("Rust", a + up - side, a - up - side, b - up - side, b + up - side, -side.normalized, p => new Vector2(p.x + p.z, p.y));
        }

        // ---------------------------------------------------------------- output

        private static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        private static GameObject Emit(string name, MeshBuild mb, Transform root, Result res)
        {
            var mesh = mb.ToMesh(name, out var mats);
            string path = $"{MeshFolder}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = mats.Select(m => AssetDatabase.LoadAssetAtPath<Material>($"{KitMaterials.MaterialFolder}/M_{m}.mat")).ToArray();
            res.Static.Add(go);
            return go;
        }
    }
}
