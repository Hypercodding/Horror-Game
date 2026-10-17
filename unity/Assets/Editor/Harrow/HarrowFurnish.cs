using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Furniture after it is placed (owner play test 2026-10-17: "unable to go from there forward"; the walk audit found the
    /// 2D/3D living rooms and three box rooms impossible to enter). Pieces are recorded as they are placed; once their final
    /// positions are known (after HarrowBuilder.KeepInside) this:
    ///   1. measures each piece's real footprint from its meshes (the plan's rectangle is often smaller than the model),
    ///   2. walks every room with a player-sized body (radius 0.3 m) on a 0.1 m grid from its doors, and while a doorway is
    ///      blocked or too little of the room can be reached, takes out the least important piece (the one nearest a blocked
    ///      door first; hiding places and kitchen essentials are never taken),
    ///   3. builds the collision boxes and the sim's obstacle footprints from what is left, where it really stands.
    /// </summary>
    public static class HarrowFurnish
    {
        public sealed class Piece
        {
            public Room Room;
            public string Item;
            public int Floor;
            public Rect Plan;
            public float Height;
            public List<GameObject> Roots = new List<GameObject>();
            public bool Dressed => Roots.Count > 0;
            public Rect Footprint;
        }

        public static readonly List<Piece> Pieces = new List<Piece>();

        public static void BeginBuild() => Pieces.Clear();

        /// <summary>Lower goes first when a room must be cleared; items not listed are never taken (hiding places, the
        /// kitchen run, the 2B table, the porter's desk...).</summary>
        private static readonly Dictionary<string, int> Expendable = new Dictionary<string, int>
        {
            ["Plant"] = 0, ["StandardLamp"] = 1, ["Chest"] = 2, ["Shelves"] = 3, ["Bookcase"] = 3, ["Console"] = 4,
            ["HallTable"] = 4, ["TableLamp"] = 5, ["DressingTable"] = 5, ["Armchair"] = 6, ["CoffeeTable"] = 7, ["GasFire"] = 8,
            ["TV"] = 8, ["Sideboard"] = 9, ["Piano"] = 10, ["SofaSet"] = 11, ["Sofa"] = 11, ["Bed"] = 12,
            ["SheetedSofa"] = 2, ["Ladder"] = 1, ["SheetedBed"] = 6, ["Crates"] = 3, ["CardTable"] = 5, ["Tree"] = 4,
        };

        public const float Body = 0.37f, Cell = 0.1f, Wall = 0.07f;      // the player's capsule is 0.35 m (DarkCorridorBuilder), plus a little

        /// <summary>Measure, clear and collide one built level. Returns the obstacle rects for the sim.</summary>
        public static List<(int floor, Rect box, string name)> Finish(WorldMap map, int floor, Transform parent)
        {
            var mine = Pieces.Where(p => p.Floor == floor).ToList();
            foreach (var p in mine) p.Footprint = Measure(p);
            foreach (var room in mine.Select(p => p.Room).Distinct().ToList())
                Clear(room, mine);
            var obstacles = new List<(int, Rect, string)>();
            var holder = new GameObject($"FurnitureColliders_L{floor}");
            holder.transform.SetParent(parent, false);
            float y0 = HarrowGeometry.Base(floor);
            foreach (var p in mine.Where(p => p.Roots.Count > 0 || !p.Dressed))
            {
                if (p.Dressed && p.Roots.All(r => r == null)) continue;      // taken out
                var f = p.Footprint;
                var box = holder.AddComponent<BoxCollider>();
                box.center = new Vector3(f.center.x, y0 + p.Height / 2f, f.center.y);
                box.size = new Vector3(f.width, p.Height, f.height);
                obstacles.Add((floor, f, $"{p.Item} ({p.Room.Id})"));
            }
            return obstacles;
        }

        private static Rect Measure(Piece p)
        {
            if (!p.Dressed) return p.Plan;
            var rs = p.Roots.Where(r => r != null).SelectMany(r => r.GetComponentsInChildren<Renderer>())
                .Where(r => !r.name.Contains("_LOD1") && !r.name.Contains("_LOD2")).ToList();
            if (rs.Count == 0) return p.Plan;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            p.Height = Mathf.Max(0.3f, Mathf.Min(b.size.y, 2.2f));
            return Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
        }

        // ---------------------------------------------------------------- walkability

        private static void Clear(Room room, List<Piece> all)
        {
            for (int guard = 0; guard < 12; guard++)
            {
                var here = all.Where(p => p.Room == room && Alive(p)).ToList();
                var (blocked, reach, free) = Walk(room, here);
                bool small = room.W * room.D < 6f;                    // a council bathroom or box room is tight by nature
                bool ok = blocked.Count == 0 && reach >= (small ? 0.6f : 0.75f) && free >= (small ? 0.1f : 0.3f);
                if (ok) return;
                if (blocked.Count > 0)
                {
                    // the doorway first: take only what stands in it. A group's extra part (the coffee table of the sofa
                    // set, a lamp on its sideboard) goes before any whole piece; then the cheapest piece near that door.
                    var door = blocked[0].PointIn(room);
                    var dp = new Vector2(door.X, door.Y);
                    const float near = 0.9f + Body;
                    GameObject part = null; Piece partOf = null; float partD = float.MaxValue;
                    foreach (var p in here.Where(p => p.Dressed && p.Roots.Count > 1))
                        for (int i = 1; i < p.Roots.Count; i++)
                        {
                            if (p.Roots[i] == null) continue;
                            float d = Distance(Bounds2(p.Roots[i]), dp);
                            if (d < near && d < partD) { partD = d; part = p.Roots[i]; partOf = p; }
                        }
                    if (part != null)
                    {
                        Debug.Log($"[Harrow] declutter: took {part.name} (part of {partOf.Item}) out of {room.Id}'s doorway {blocked[0].Id}");
                        partOf.Roots.Remove(part);
                        Object.DestroyImmediate(part);
                        partOf.Footprint = Measure(partOf);
                        continue;
                    }
                    var byDoor = here.Where(p => Expendable.ContainsKey(p.Item) && Distance(p.Footprint, dp) < near)
                        .OrderBy(p => Expendable[p.Item]).ThenBy(p => Distance(p.Footprint, dp)).FirstOrDefault();
                    // a room's main piece (sofa, bed, sideboard...) slides along its wall out of the doorway rather than go
                    if (byDoor != null && Expendable[byDoor.Item] >= 9 && byDoor.Dressed && Slide(byDoor, room, here, blocked[0])) continue;
                    if (byDoor != null) { Take(byDoor, room, $"doorway {blocked[0].Id}"); continue; }
                }
                // a room that can be entered but not crossed: a spare chair at a table (a group's part) goes first
                var chairOf = here.FirstOrDefault(p => p.Dressed && p.Roots.Skip(1).Any(r => r != null && r.name.Contains("Chair")));
                if (chairOf != null)
                {
                    var chair = chairOf.Roots.Skip(1).Last(r => r != null && r.name.Contains("Chair"));
                    Debug.Log($"[Harrow] declutter: took {chair.name} (part of {chairOf.Item}) out of {room.Id} (reach {reach:0.00} free {free:0.00})");
                    chairOf.Roots.Remove(chair);
                    Object.DestroyImmediate(chair);
                    chairOf.Footprint = Measure(chairOf);
                    continue;
                }
                var cheapest = here.Where(p => Expendable.ContainsKey(p.Item) && Expendable[p.Item] < 11)   // never a sofa or a bed for space
                    .OrderBy(p => Expendable[p.Item]).ThenByDescending(p => p.Footprint.width * p.Footprint.height).FirstOrDefault();
                if (cheapest == null)
                {
                    Debug.Log($"[Harrow] WALK {room.Id}: still short (blocked {string.Join(", ", blocked.Select(d => d.Id))}) reach {reach:0.00} free {free:0.00}, nothing left to take");
                    return;
                }
                Take(cheapest, room, $"reach {reach:0.00} free {free:0.00}");
            }
        }

        /// <summary>Moves a piece (all its parts) the shortest distance along the room's axes that frees the doorway, staying
        /// inside the walls and off the other pieces. False if no such place within 1.8 m.</summary>
        private static bool Slide(Piece p, Room room, List<Piece> here, Door door)
        {
            var start = p.Footprint;
            var others = here.Where(o => o != p).ToList();
            float wx0 = room.X + Wall, wz0 = room.Y + Wall, wx1 = room.X + room.W - Wall, wz1 = room.Y + room.D - Wall;
            // only along the wall the piece backs onto (its picture stays on that wall)
            float toN = wz1 - start.yMax, toS = start.yMin - wz0, toE = wx1 - start.xMax, toW = start.xMin - wx0;
            bool backsNS = Mathf.Min(toN, toS) <= Mathf.Min(toE, toW);
            var dirs = backsNS ? new[] { Vector2.right, Vector2.left } : new[] { Vector2.up, Vector2.down };
            for (float d = 0.1f; d <= 1.8f; d += 0.1f)
                foreach (var dir in dirs)
                {
                    var off = dir * d;
                    var f = new Rect(start.position + off, start.size);
                    if (f.xMin < wx0 || f.yMin < wz0 || f.xMax > wx1 || f.yMax > wz1) continue;
                    if (others.Any(o => o.Footprint.Overlaps(f))) continue;
                    p.Footprint = f;
                    var (blocked, _, _) = Walk(room, here);
                    if (!blocked.Contains(door))
                    {
                        foreach (var r in p.Roots) if (r != null) r.transform.position += new Vector3(off.x, 0f, off.y);
                        Debug.Log($"[Harrow] declutter: slid {p.Item} in {room.Id} by ({off.x:0.0}, {off.y:0.0}) m out of {door.Id}");
                        return true;
                    }
                    p.Footprint = start;
                }
            return false;
        }

        private static void Take(Piece p, Room room, string why)
        {
            Debug.Log($"[Harrow] declutter: took {p.Item} out of {room.Id} ({why})");
            foreach (var r in p.Roots) if (r != null) Object.DestroyImmediate(r);
            p.Roots.Clear();
            p.Roots.Add(null);                                        // taken (Dressed stays true, all roots null)
        }

        private static Rect Bounds2(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Rect(go.transform.position.x, go.transform.position.z, 0f, 0f);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
        }

        private static bool Alive(Piece p) => !p.Dressed || p.Roots.Any(r => r != null);

        private static float Distance(Rect r, Vector2 p)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dz = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Doors whose way in is blocked, the share of the open floor reachable from the doors, and the share of the
        /// room that is open floor at all (for a body of radius Body).</summary>
        public static (List<Door> blocked, float reach, float free) Walk(Room room, List<Piece> pieces)
        {
            float x0 = room.X + Wall + Body, z0 = room.Y + Wall + Body, x1 = room.X + room.W - Wall - Body, z1 = room.Y + room.D - Wall - Body;
            int nx = Mathf.Max(1, Mathf.CeilToInt(room.W / Cell)), nz = Mathf.Max(1, Mathf.CeilToInt(room.D / Cell));
            var solid = pieces.Select(p => Rect.MinMaxRect(p.Footprint.xMin - Body, p.Footprint.yMin - Body, p.Footprint.xMax + Body, p.Footprint.yMax + Body)).ToList();
            var open = new bool[nx, nz];
            int openCount = 0;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = room.X + (i + 0.5f) * Cell, z = room.Y + (j + 0.5f) * Cell;
                    bool inside = x >= x0 && x <= x1 && z >= z0 && z <= z1;
                    bool o = inside && !solid.Any(s => s.Contains(new Vector2(x, z)));
                    open[i, j] = o;
                    if (o) openCount++;
                }
            var seen = new bool[nx, nz];
            var q = new Queue<(int, int)>();
            var blocked = new List<Door>();
            foreach (var d in room.Doors)
            {
                var p = d.PointIn(room);
                bool any = false;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        if (!open[i, j]) continue;
                        float x = room.X + (i + 0.5f) * Cell, z = room.Y + (j + 0.5f) * Cell;
                        if ((x - p.X) * (x - p.X) + (z - p.Y) * (z - p.Y) > 0.36f) continue;      // within 0.6 m of the way in
                        any = true;
                        if (!seen[i, j]) { seen[i, j] = true; q.Enqueue((i, j)); }
                    }
                if (!any) blocked.Add(d);
            }
            int reached = 0;
            while (q.Count > 0)
            {
                var (i, j) = q.Dequeue(); reached++;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = i + di, b = j + dj;
                    if (a < 0 || b < 0 || a >= nx || b >= nz || seen[a, b] || !open[a, b]) continue;
                    seen[a, b] = true; q.Enqueue((a, b));
                }
            }
            float reach = openCount > 0 ? reached / (float)openCount : 0f;
            float inner = Mathf.Max(1f, (room.W - 2 * Wall) * (room.D - 2 * Wall) / (Cell * Cell));
            return (blocked, room.Doors.Count == 0 ? 1f : reach, openCount / inner);
        }
    }
}
