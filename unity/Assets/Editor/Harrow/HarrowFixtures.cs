using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court's round-3 fixtures (owner audit 2026-10-17: no bath or sink fixtures, a black empty basement, no 2B
    /// crime scene, no outside world or sky). Presentation only: every piece is a model from blender/scripts/harrow/fx_*.py
    /// (SM_Hw*, own work) or Poly Haven CC0 (SM_Ph*, the kit's SM_*), placed from the map's rooms (WorldMap), never moving a
    /// rule. Entry points (the builder calls them; nothing here runs by itself):
    ///   Dress(item, room, rect, y0)  a catalogue footprint (Bath, Basin, Boiler, Cage, SheetedSofa...): true when handled
    ///   Bathroom / KitchenSink / Laundry / Plant / Darkroom / Renovation / Household (room-level extras),
    ///   CrimeScene (2B kitchen, Tomorrow only), LandingDoors (the lift), Outside (street, facing blocks, lamps),
    ///   EnsureMaterials, SkyMaterial.
    /// Placement rule (checked by HarrowWalkAudit): nothing new stands in a door's swing (1.2 m along the wall, 1.05 m in)
    /// or in the 0.8 m path from each door toward the room's middle, and nothing tall stands across a window. A piece that
    /// finds no such spot is skipped and logged ("[HarrowFixtures] no room for ..."), never forced.
    /// </summary>
    public static class HarrowFixtures
    {
        /// <summary>Register floor pieces with HarrowFurnish (colliders and the sim's obstacle boxes come from where they
        /// end up, as for the catalogue's furniture). Off: presentation only.</summary>
        public static bool Register = true;

        private static Transform _parent;
        private static List<GameObject> _statics;

        private static void Begin(Room r, Transform parent, List<GameObject> statics)
        {
            _parent = parent; _statics = statics;
            HarrowProps.Parent = parent; HarrowProps.Statics = statics;
            HarrowProps.CurrentRoom = r;
        }

        private static void End() => HarrowProps.CurrentRoom = null;

        private static string Kind(Room r) { var id = r.Id.Substring(5); return id.Contains('_') ? id.Substring(id.LastIndexOf('_') + 1) : id; }
        private static string Flat(Room r) { var id = r.Id.Substring(5); return id.Contains('_') ? id.Substring(0, id.IndexOf('_')) : id; }
        private static bool Has(string model) => HarrowProps.Load(model) != null;

        // ================================================================ catalogue footprints

        /// <summary>Items of HarrowDressing's catalogue this class dresses (call from HarrowProps.Dress before its own cases:
        /// <c>if (HarrowFixtures.Dress(item, r, rect, y0)) return true;</c>). Same footprint, back to the same wall, so the
        /// sim's obstacles do not move. False when the model is missing or the item is not ours.</summary>
        public static bool Dress(string item, Room r, Rect rect, float y0)
        {
            var inward = HarrowProps.Inward(r, rect);
            switch (item)
            {
                case "Bath": return Fit("SM_HwBath", rect, y0, inward) != null;
                case "Basin": return (Kind(r) == "bath" && BathBasin(r, y0)) || Fit("SM_HwBasin", rect, y0, inward) != null;
                case "Boiler": return Fit("SM_HwBoiler", rect, y0, inward) != null;
                case "ExpansionTank": return Fit("SM_HwExpansionTank", rect, y0, inward) != null;
                case "CokeBin": return Fit("SM_HwCokeBin", rect, y0, inward) != null;
                case "Pump": return Fit("SM_HwPump", rect, y0, inward) != null;
                case "Cage": return Fit("SM_HwCageBay", rect, y0, inward) != null;
                case "Mangle": return Fit("SM_HwMangle", rect, y0, inward) != null;
                case "Sink": return Kind(r) == "laundry" && Fit("SM_HwBelfastSink", rect, y0, inward) != null;
                case "MilkCrates": return MilkCrates(rect, y0, inward);
                case "Bin": return Fit(((int)(rect.center.x * 10f) % 2 == 0 && Has("SM_TrashCanRusty")) ? "SM_TrashCanRusty" : "SM_TrashCan", rect, y0, inward) != null;
                case "SheetedSofa": return Fit("SM_HwDustSheetSofa", rect, y0, inward) != null;
                case "SheetedBed": return Fit("SM_HwDustSheetBed", rect, y0, inward, allowTurn: true) != null;
                case "Ladder": return Fit(Has("SM_PhStepladder") ? "SM_PhStepladder" : "SM_HwPastingTable", rect, y0, inward, allowTurn: true) != null;
                case "Piano": return Fit("SM_HwPiano", rect, y0, inward) != null;
                default: return false;
            }
        }

        /// <summary>Items Dress handles (the builder may skip its own models for them).</summary>
        public static readonly HashSet<string> Items = new HashSet<string>
        {
            "Bath", "Basin", "Boiler", "ExpansionTank", "CokeBin", "Pump", "Cage", "Mangle", "Sink", "MilkCrates", "Bin",
            "SheetedSofa", "SheetedBed", "Ladder", "Piano",
        };

        /// <summary>A model fitted into a footprint, back to the wall, never scaled up, down to 80 % at most (as
        /// HarrowProps.FitGo); allowTurn tries a quarter turn when it fits better.</summary>
        private static GameObject Fit(string model, Rect rect, float y0, Vector3 inward, bool allowTurn = false)
        {
            if (!Has(model)) return null;
            var b = HarrowProps.LocalBounds(model);
            float yaw = HarrowProps.Yaw(inward);
            float along = rect.width, deep = rect.height;
            if (Mathf.Abs(inward.x) > 0.5f) { along = rect.height; deep = rect.width; }
            float s0 = Mathf.Min(1f, Mathf.Min(along / b.size.x, deep / b.size.z));
            float s1 = allowTurn ? Mathf.Min(1f, Mathf.Min(along / b.size.z, deep / b.size.x)) : 0f;
            bool turn = s1 > s0 + 0.01f;
            float s = Mathf.Max(0.8f, turn ? s1 : s0);
            float depth = (turn ? b.size.x : b.size.z) * s;
            var back = -inward * Mathf.Max(0f, (deep - depth) / 2f);
            return HarrowProps.Put(model, rect.center.x + back.x, rect.center.y + back.z, y0, yaw + (turn ? 90f : 0f), s);
        }

        /// <summary>The dairy's crates in a 1.2 x 0.5 m footprint: three side by side, two more stacked on them.</summary>
        private static bool MilkCrates(Rect rect, float y0, Vector3 inward)
        {
            const string crate = "SM_HwMilkCrate";
            if (!Has(crate)) return false;
            var b = HarrowProps.LocalBounds(crate);
            float yaw = HarrowProps.Yaw(inward);
            var along = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var c = new Vector3(rect.center.x, 0, rect.center.y);
            float w = b.size.x + 0.01f;
            for (int i = -1; i <= 1; i++)
            {
                var p = c + along * (w * i);
                HarrowProps.Put(crate, p.x, p.z, y0, yaw + i * 2f);
            }
            for (int i = 0; i < 2; i++)
            {
                var p = c + along * (w * (i - 0.5f)) + inward * 0.02f;
                HarrowProps.Put(crate, p.x, p.z, y0 + b.size.y - 0.035f, yaw + (i == 0 ? -4f : 3f));
            }
            return true;
        }

        // ================================================================ a room's free floor and walls

        /// <summary>Where new things may stand in one room: the room's inside, minus each door's swing and its 0.8 m path to
        /// the middle, minus what is already there.</summary>
        private sealed class Plan
        {
            public readonly Room R;
            public readonly float Y0;
            public readonly List<Rect> Keep = new List<Rect>();
            public readonly List<Rect> Taken = new List<Rect>();
            public readonly float X0, Z0, X1, Z1;

            public Plan(Room r, float y0)
            {
                R = r; Y0 = y0;
                float t = HarrowGeometry.Partition / 2f;
                X0 = r.X + t; Z0 = r.Y + t; X1 = r.X + r.W - t; Z1 = r.Y + r.D - t;
                var mid = new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f);
                foreach (var d in r.Doors)
                {
                    var p = d.PointIn(r);
                    var dp = new Vector2(p.X, p.Y);
                    var inw = HarrowWalls.InwardAt(r, p.X, p.Y);
                    var n = new Vector2(inw.x, inw.z);
                    var side = new Vector2(-n.y, n.x);
                    float half = d.Def.Kind == "opening" ? 0.95f : 0.62f;
                    Keep.Add(Box(dp - side * half, dp + side * half + n * 1.05f));
                    // the path: 0.8 m wide from the door to the room's middle line
                    float reach = Mathf.Abs(Vector2.Dot(mid - dp, n));
                    Keep.Add(Box(dp - side * 0.42f, dp + side * 0.42f + n * Mathf.Max(1.05f, reach)));
                }
                // existing pieces in this room (the catalogue's furniture, clutter rides on it)
                foreach (var kv in HarrowProps.PlacedIn.Where(kv => kv.Value == r && kv.Key != null))
                {
                    var b = HarrowClutter.WorldBounds(kv.Key);
                    if (b.size.y > 0.05f) Taken.Add(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                }
                // the dumbwaiter and chute hatches, the cavity
                if (HarrowWalls.Map != null)
                    foreach (var link in HarrowWalls.Map.Links)
                        foreach (var nd in link.Nodes.Where(nd => nd.Room == r))
                            Keep.Add(new Rect(nd.Pos.X - 0.5f, nd.Pos.Y - 0.5f, 1.0f, 1.0f));
            }

            private static Rect Box(Vector2 a, Vector2 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

            public bool Free(Rect f, float gap = 0.04f)
            {
                if (f.xMin < X0 - 0.001f || f.yMin < Z0 - 0.001f || f.xMax > X1 + 0.001f || f.yMax > Z1 + 0.001f) return false;
                var g = new Rect(f.x - gap, f.y - gap, f.width + 2 * gap, f.height + 2 * gap);
                return !Keep.Any(k => k.Overlaps(f)) && !Taken.Any(t => t.Overlaps(g));
            }

            /// <summary>The footprint of a w (along the wall) x d (into the room) piece against wall `inward` at running
            /// coordinate `along` (its middle).</summary>
            public Rect At(Vector3 inward, float along, float w, float d)
            {
                if (inward == Vector3.back) return new Rect(along - w / 2f, Z1 - d, w, d);
                if (inward == Vector3.forward) return new Rect(along - w / 2f, Z0, w, d);
                if (inward == Vector3.left) return new Rect(X1 - d, along - w / 2f, d, w);
                return new Rect(X0, along - w / 2f, d, w);
            }

            /// <summary>A free spot for a w x d piece against one of `walls` (all four when null), nearest `near` (a point
            /// in plan) or else nearest a corner; null when there is none.</summary>
            public (Rect rect, Vector3 inward)? Spot(float w, float d, Vector3[] walls = null, Vector2? near = null, bool tall = false)
            {
                (Rect, Vector3)? best = null;
                float bestD = float.MaxValue;
                foreach (var inw in walls ?? new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right })
                {
                    bool alongX = Mathf.Abs(inw.z) > 0.5f;
                    float lo = (alongX ? X0 : Z0) + w / 2f, hi = (alongX ? X1 : Z1) - w / 2f;
                    var openings = tall ? HarrowWalls.Openings(R, inw) : new List<Vector2>();
                    for (float a = lo; a <= hi + 0.001f; a += 0.05f)
                    {
                        var f = At(inw, a, w, d);
                        if (!Free(f)) continue;
                        if (openings.Any(s => a + w / 2f > s.x && a - w / 2f < s.y)) continue;
                        var c = f.center;
                        float dist = near.HasValue ? Vector2.Distance(c, near.Value)
                                                   : Mathf.Min(Mathf.Min(c.x - X0, X1 - c.x), Mathf.Min(c.y - Z0, Z1 - c.y)) + Mathf.Min(Mathf.Abs(a - lo), Mathf.Abs(hi - a)) * 0.5f;
                        if (dist < bestD) { bestD = dist; best = (f, inw); }
                    }
                }
                return best;
            }
        }

        /// <summary>Puts a model in a free footprint (its back to the wall) and records it.</summary>
        private static GameObject Place(Plan p, string model, (Rect rect, Vector3 inward) spot, string item, float scale = 1f, float yawExtra = 0f)
        {
            if (!Has(model)) return null;
            var b = HarrowProps.LocalBounds(model);
            var f = spot.rect;
            float deep = Mathf.Abs(spot.inward.x) > 0.5f ? f.width : f.height;
            var back = -spot.inward * Mathf.Max(0f, (deep - b.size.z * scale) / 2f);
            var go = HarrowProps.Put(model, f.center.x + back.x, f.center.y + back.z, p.Y0, HarrowProps.Yaw(spot.inward) + yawExtra, scale);
            if (go == null) return null;
            p.Taken.Add(f);
            Record(p.R, item, f, Mathf.Min(b.size.y * scale, 2.2f), go);
            return go;
        }

        private static GameObject PlaceAnywhere(Plan p, string model, string item, Vector3[] walls = null, Vector2? near = null, bool tall = false, float pad = 0.02f)
        {
            if (!Has(model)) return null;
            var b = HarrowProps.LocalBounds(model);
            var s = p.Spot(b.size.x + pad, b.size.z + pad, walls, near, tall);
            if (s == null) { Debug.Log($"[HarrowFixtures] no room for {model} in {p.R.Id}"); return null; }
            return Place(p, model, s.Value, item);
        }

        private static void Record(Room r, string item, Rect f, float h, GameObject go)
        {
            if (!Register || h < 0.25f) return;
            var piece = new HarrowFurnish.Piece { Room = r, Item = item, Floor = r.Floor, Plan = f, Height = h };
            piece.Roots.Add(go);
            HarrowFurnish.Pieces.Add(piece);
        }

        /// <summary>A wall-hung model (cabinet, rail, board, light) on a clear stretch of wall (no door, no window), its
        /// bottom at height h; nearest `near` along the wall when given. Null when the wall has no clear stretch.</summary>
        private static GameObject OnWall(Room r, string model, Vector3 inward, float along, float h, float y0)
        {
            if (!Has(model)) return null;
            var b = HarrowProps.LocalBounds(model);
            var a = HarrowWalls.Clear(r, inward, along, b.size.x / 2f + 0.02f);
            if (a == null) { Debug.Log($"[HarrowFixtures] no clear wall for {model} in {r.Id}"); return null; }
            float t = HarrowGeometry.Partition / 2f;
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            float x = alongX ? a.Value : (inward == Vector3.left ? r.X + r.W - t : r.X + t);
            float z = alongX ? (inward == Vector3.back ? r.Y + r.D - t : r.Y + t) : a.Value;
            var p = new Vector3(x, 0, z) + inward * (b.size.z / 2f + 0.003f);
            var go = HarrowProps.Put(model, p.x, p.z, y0 + h, HarrowProps.Yaw(inward));
            if (go != null) foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>The first piece of furniture in the room whose model name starts with one of the names.</summary>
        private static GameObject Find(Room r, params string[] names) =>
            HarrowProps.PlacedIn.Where(kv => kv.Value == r && kv.Key != null).Select(kv => kv.Key)
                .FirstOrDefault(g => names.Any(n => g.name.StartsWith(n)));

        /// <summary>Puts a small model on top of a placed piece, `offset` (x along the piece, z toward its back) from the
        /// top's centre, turned by the piece's yaw + extra.</summary>
        private static GameObject OnTop(GameObject host, string model, Vector2 offset, float yawExtra = 0f)
        {
            if (host == null || !Has(model)) return null;
            var b = HarrowClutter.OwnBounds(host);            // its own top, not its lamp's (owner capture 2026-10-17)
            var rot = Quaternion.Euler(0, host.transform.eulerAngles.y, 0);
            var p = b.center + rot * new Vector3(offset.x, 0, offset.y);
            var go = HarrowProps.Put(model, p.x, p.z, b.max.y, host.transform.eulerAngles.y + yawExtra);
            if (go != null) { go.transform.SetParent(host.transform, true); HarrowProps.PlacedIn.Remove(go); }
            return go;
        }

        private static Vector3 Into(Room r, float x, float z) => HarrowWalls.InwardAt(r, x, z);

        // ================================================================ bathrooms

        /// <summary>A planned spot: footprint, the wall it backs onto (as the direction into the room), how far it stands
        /// from the nearest corner or the bath along its wall (0: snug).</summary>
        private sealed class Cand { public Rect F; public Vector3 In; public float Snug; }

        /// <summary>Per level root and room (each level scene is built under its own root).</summary>
        private static string Key(Room r) => (HarrowProps.Parent != null ? HarrowProps.Parent.GetInstanceID() : 0) + "|" + r.Id;

        private static readonly Dictionary<string, Dictionary<string, Cand>> BathPlans = new Dictionary<string, Dictionary<string, Cand>>();

        private static Rect Grow(Rect f, float g) => new Rect(f.x - g, f.y - g, f.width + 2 * g, f.height + 2 * g);

        private static float Gap(Rect a, Rect b)
        {
            float dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax)), dz = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static Rect Plan2(Bounds b) => Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);

        /// <summary>Is a footprint in a doorway's way in (the opening's width, 0.65 m into the room) or in the sweep of a door
        /// leaf that opens into this room? HarrowDressing hangs every leaf on the +x side of its frame (frames on a north or
        /// south wall) or the -z side (east or west wall), opening 100 degrees toward +z or +x: the leaf sweeps a quarter
        /// circle of 1 m round its hinge and rests a little past square.</summary>
        private static bool InDoorway(Room r, Rect f)
        {
            foreach (var d in r.Doors)
            {
                var pt = d.PointIn(r);
                var dp = new Vector2(pt.X, pt.Y);
                var inw = HarrowWalls.InwardAt(r, pt.X, pt.Y);
                var n = new Vector2(inw.x, inw.z);
                var side = new Vector2(-n.y, n.x);
                float half = d.Def.Kind == "opening" ? 0.95f : 0.5f;
                var a = dp - side * half; var b = dp + side * half + n * 0.65f;
                if (Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)).Overlaps(f)) return true;
                if (Swept(r, d, f)) return true;
            }
            return false;
        }

        private static bool Swept(Room r, Door d, Rect f)
        {
            if (d.Def.Kind != "door") return false;                      // openings, lift gates and stairs have no leaf
            float px = d.Def.Pos[0], pz = d.Def.Pos[1];
            bool h = Mathf.Abs(pz - d.A.Y) < 0.05f || Mathf.Abs(pz - (d.A.Y + d.A.D)) < 0.05f;
            Vector2 hinge = h ? new Vector2(px + 0.49f, pz) : new Vector2(px, pz - 0.49f);
            Vector2 swing = h ? Vector2.up : Vector2.right;               // the side the leaf opens to
            Vector2 shut = h ? Vector2.left : Vector2.up;                 // from the hinge along the shut leaf
            var mid = new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f);
            if (Vector2.Dot(mid - new Vector2(px, pz), swing) <= 0f) return false;     // it opens into the other room
            const float reach = 1.03f;
            for (float x = f.xMin; x <= f.xMax + 1e-4f; x += 0.04f)
                for (float z = f.yMin; z <= f.yMax + 1e-4f; z += 0.04f)
                {
                    var q = new Vector2(x, z) - hinge;
                    float m = q.magnitude;
                    if (m > reach || Vector2.Dot(q, swing) < -0.02f) continue;
                    if (Vector2.Dot(q, -shut) <= 0.18f * m + 0.04f) return true;
                }
            return false;
        }

        private static bool OnHatch(Room r, Rect f)
        {
            if (HarrowWalls.Map == null) return false;
            foreach (var link in HarrowWalls.Map.Links)
                foreach (var nd in link.Nodes.Where(nd => nd.Room == r))
                    if (new Rect(nd.Pos.X - 0.5f, nd.Pos.Y - 0.5f, 1.0f, 1.0f).Overlaps(f)) return true;
            return false;
        }

        /// <summary>Every place a fixture can stand against a wall of the bath room, back to the wall, facing in: clear of
        /// what stands there, the doorways and door leaves and the hatches; not on the bath's own wall.</summary>
        private static List<Cand> Candidates(Plan p, Room r, string model, Vector3 bathWall, Rect? bathRect)
        {
            var list = new List<Cand>();
            if (!Has(model)) return list;
            var b = HarrowProps.LocalBounds(model);
            float w = b.size.x + 0.02f, d = b.size.z + 0.02f;
            foreach (var inw in new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right })
            {
                if (inw == bathWall) continue;
                bool alongX = Mathf.Abs(inw.z) > 0.5f;
                float s0 = alongX ? p.X0 : p.Z0, s1 = alongX ? p.X1 : p.Z1;
                for (float a = s0 + w / 2f; a <= s1 - w / 2f + 0.001f; a += 0.05f)
                {
                    var f = p.At(inw, a, w, d);
                    if (p.Taken.Any(t => t.Overlaps(Grow(f, 0.04f))) || OnHatch(r, f) || InDoorway(r, f)) continue;
                    float snug = Mathf.Min(a - w / 2f - s0, s1 - (a + w / 2f));
                    if (bathRect != null) snug = Mathf.Min(snug, Gap(f, bathRect.Value));
                    list.Add(new Cand { F = f, In = inw, Snug = snug });
                }
            }
            return list;
        }

        /// <summary>The footprint a recorded piece really covers now (its models' bounds), else its plan.</summary>
        private static Rect Covered(HarrowFurnish.Piece pc)
        {
            var roots = pc.Roots.Where(g => g != null).ToList();
            if (roots.Count == 0) return pc.Plan;
            var b = HarrowClutter.WorldBounds(roots[0]);
            foreach (var g in roots.Skip(1)) b.Encapsulate(HarrowClutter.WorldBounds(g));
            return Plan2(b);
        }

        /// <summary>The bathroom's layout, planned once when its basin is dressed (owner capture 2026-10-17: "no room for
        /// SM_HwWC" in every bathroom; the catalogue's basin took the one corner the door's 1.2 m clearance box left).
        /// A 1960s council bathroom of 2.5 x 2.2 m: the bath along one long wall (the map's tub hide, unmoved), the WC and
        /// the basin side by side on an end wall, else across the room by the door, each clear of the doorway and of the
        /// door leaf's real sweep (not a box round it). Every pair of spots is walked with the player's body
        /// (HarrowFurnish.Walk: no doorway blocked, 60 % of the floor reached, 10 % open) and the snuggest pair that walks
        /// wins. Keys "WC" and "Basin" (1B, mid-renovation: the WC only).</summary>
        private static Dictionary<string, Cand> PlanBathroom(Room r, float y0, bool withBasin)
        {
            string key = Key(r);
            if (BathPlans.TryGetValue(key, out var done)) return done;
            if (BathPlans.Count > 400) BathPlans.Clear();
            var result = new Dictionary<string, Cand>();
            BathPlans[key] = result;
            var p = new Plan(r, y0);
            var bath = Find(r, "SM_HwBath", "SM_Bathtub");
            Rect? bathRect = null;
            var bathWall = Vector3.zero;
            if (bath != null) { bathRect = Plan2(HarrowClutter.WorldBounds(bath)); bathWall = HarrowProps.Inward(r, bathRect.Value); }
            var standing = HarrowFurnish.Pieces.Where(pc => pc.Room == r && pc.Roots.Any(g => g != null)).Select(Covered).ToList();
            var wcs = Candidates(p, r, "SM_HwWC", bathWall, bathRect);
            var basins = withBasin ? Candidates(p, r, "SM_HwBasin", bathWall, bathRect) : new List<Cand> { null };
            if (wcs.Count == 0 || basins.Count == 0) { Debug.Log($"[HarrowFixtures] no room for SM_HwWC{(withBasin ? " and SM_HwBasin" : "")} in {r.Id}"); return result; }
            float best = float.MaxValue; Cand bw = null, bb = null; bool bestOk = false;
            foreach (var w in wcs)
                foreach (var b in basins)
                {
                    if (b != null && Grow(w.F, 0.05f).Overlaps(b.F)) continue;
                    var rects = standing.Concat(new[] { w.F }).Concat(b != null ? new[] { b.F } : new Rect[0]);
                    var pieces = rects.Select(f => new HarrowFurnish.Piece { Room = r, Footprint = f }).ToList();
                    var (blocked, reach, free) = HarrowFurnish.Walk(r, pieces);
                    bool ok = blocked.Count == 0 && reach >= 0.6f && free >= 0.1f;
                    float score = (ok ? 0f : 1000f) + WallCost(w.In, bathWall) + w.Snug * 2f - free;
                    if (b != null) score += WallCost(b.In, bathWall) + (b.In == w.In ? 0f : 1f) + b.Snug * 2f;
                    if (score < best) { best = score; bw = w; bb = b; bestOk = ok; }
                }
            if (bw == null) { Debug.Log($"[HarrowFixtures] no room for SM_HwWC beside SM_HwBasin in {r.Id}"); return result; }
            if (!bestOk) Debug.Log($"[HarrowFixtures] {r.Id}: no layout keeps the walk (reach 0.6, free 0.1); kept the best");
            result["WC"] = bw;
            if (bb != null) result["Basin"] = bb;
            return result;
        }

        /// <summary>The end walls first; the wall opposite the bath (the door's) after.</summary>
        private static float WallCost(Vector3 inw, Vector3 bathWall) => bathWall != Vector3.zero && inw == -bathWall ? 1.5f : 0f;

        /// <summary>A model standing in a planned spot, back to its wall.</summary>
        private static GameObject Stand(Cand c, string model, float y0)
        {
            if (c == null || !Has(model)) return null;
            var b = HarrowProps.LocalBounds(model);
            float deep = Mathf.Abs(c.In.x) > 0.5f ? c.F.width : c.F.height;
            var back = -c.In * Mathf.Max(0f, (deep - b.size.z) / 2f);
            return HarrowProps.Put(model, c.F.center.x + back.x, c.F.center.y + back.z, y0, HarrowProps.Yaw(c.In));
        }

        /// <summary>The catalogue's basin in a bathroom: where the bathroom's plan puts it (false: the plan found no place,
        /// the caller fits it in the catalogue's footprint as before).</summary>
        private static bool BathBasin(Room r, float y0)
        {
            var plan = PlanBathroom(r, y0, withBasin: true);
            return plan.TryGetValue("Basin", out var c) && Stand(c, "SM_HwBasin", y0) != null;
        }

        /// <summary>A bathroom's fixtures beyond the catalogue's bath and basin (call for every room whose kind is "bath",
        /// Today and Tomorrow): the close-coupled WC where the bathroom's plan put it (beside the basin on an end wall), the
        /// mirror cabinet over the basin at 1.33 m, the towel over the bath on its rail (the towel's hem above the rim),
        /// the bath mat in front of the bath on the open floor. 1B (renovation): the WC only.</summary>
        public static void Bathroom(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
            var plan = PlanBathroom(r, y0, withBasin: false);
            if (!plan.ContainsKey("WC")) { BathPlans.Remove(Key(r)); plan = PlanBathroom(r, y0, withBasin: false); }   // the basin went in by the catalogue: plan round it
            Rect? wcRect = null;
            if (plan.TryGetValue("WC", out var wc))
            {
                var go = Stand(wc, "SM_HwWC", y0);
                if (go != null) { wcRect = wc.F; Record(r, "WC", wc.F, 0.8f, go); }
            }
            else Debug.Log($"[HarrowFixtures] no room for SM_HwWC in {r.Id}");
            if (Flat(r) == "1b") { End(); return; }
            var basin = Find(r, "SM_HwBasin");
            Rect? basinRect = null;
            if (basin != null)
            {
                var bb = HarrowClutter.WorldBounds(basin);
                basinRect = Plan2(bb);
                var inw = HarrowProps.Inward(r, basinRect.Value);
                OnWall(r, "SM_HwMirrorCabinet", inw, Mathf.Abs(inw.z) > 0.5f ? bb.center.x : bb.center.z, 1.33f, y0);
            }
            var bath = Find(r, "SM_HwBath", "SM_Bathtub");
            if (bath != null)
            {
                var b = HarrowClutter.WorldBounds(bath);
                var inw = HarrowProps.Inward(r, Plan2(b));
                bool alongX = Mathf.Abs(inw.z) > 0.5f;
                // the towel on its rail over the bath, toward the end away from the WC; its hem 0.07 m above the rim
                float lo = alongX ? b.min.x : b.min.z, hi = alongX ? b.max.x : b.max.z;
                float wcAt = wcRect != null ? (alongX ? wcRect.Value.center.x : wcRect.Value.center.y) : lo;
                float along = Mathf.Abs(wcAt - lo) < Mathf.Abs(wcAt - hi) ? hi - 0.45f : lo + 0.45f;
                OnWall(r, "SM_HwTowelRail", inw, along, Mathf.Min(b.size.y, 0.56f) + 0.07f, y0);
                // the mat on the open floor in front of the bath (never under the WC or the basin)
                if (Has("SM_HwBathMat"))
                {
                    var mb = HarrowProps.LocalBounds("SM_HwBathMat");
                    var axis = alongX ? Vector3.right : Vector3.forward;
                    var front = new Vector3(b.center.x, 0, b.center.z) + inw * ((alongX ? b.extents.z : b.extents.x) + mb.size.z / 2f + 0.03f);
                    foreach (float shift in new[] { 0f, 0.25f, -0.25f, 0.45f, -0.45f })
                    {
                        var c = front + axis * shift;
                        var mr = alongX ? new Rect(c.x - mb.size.x / 2f, c.z - mb.size.z / 2f, mb.size.x, mb.size.z) : new Rect(c.x - mb.size.z / 2f, c.z - mb.size.x / 2f, mb.size.z, mb.size.x);
                        if ((wcRect != null && wcRect.Value.Overlaps(mr)) || (basinRect != null && basinRect.Value.Overlaps(mr))) continue;
                        HarrowProps.Put("SM_HwBathMat", c.x, c.z, y0, HarrowProps.Yaw(inw) + 3f);
                        break;
                    }
                }
            }
            End();
        }

        // ================================================================ kitchens

        /// <summary>A kitchen's gas water heater (Ascot-style) on the wall over the sink unit, beside the wall cupboards
        /// (call for every kitchen except 1B's, Today and Tomorrow). The sink unit itself is the catalogue's
        /// SM_HwSinkUnit (stainless single drainer, pillar taps: unchanged).</summary>
        public static void KitchenSink(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
            var sink = Find(r, "SM_HwSinkUnit");
            if (sink != null)
            {
                var b = HarrowClutter.WorldBounds(sink);
                var inw = HarrowProps.Inward(r, Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                bool alongX = Mathf.Abs(inw.z) > 0.5f;
                // the heater hangs over the bowl end, its spout over the bowl, the wall cupboards are 1.42 m up: it sits
                // lower, at 1.25 m, so its flue clears the cupboard line
                var axis = Quaternion.Euler(0, HarrowProps.Yaw(inw), 0) * Vector3.right;
                var bowl = b.center - axis * 0.25f;
                OnWall(r, "SM_HwWaterHeater", inw, alongX ? bowl.x : bowl.z, 0.88f, y0);
            }
            End();
        }

        // ================================================================ basement

        /// <summary>The basement laundry's extras (room.laundry): the twin tub by the Belfast sink, a slatted bench, caged
        /// bulkheads (lit when the basement lights are on), and a line of washing along a wall in the corner furthest from
        /// the door (owner capture 2026-10-17: it hung at eye level across the middle of the room). The line's rods reach
        /// the ceiling, the washing hangs 0.3 m off the wall over floor nobody crosses, and it is an obstacle (a body does
        /// not walk through wet sheets).</summary>
        public static void Laundry(Room r, float y0, Transform parent, List<GameObject> statics, bool lit = true)
        {
            Begin(r, parent, statics);
            var p = new Plan(r, y0);
            var sink = Find(r, "SM_HwBelfastSink");
            Vector2? nearSink = null;
            if (sink != null) { var b = HarrowClutter.WorldBounds(sink); nearSink = new Vector2(b.center.x, b.center.z); }
            PlaceAnywhere(p, "SM_HwTwinTub", "TwinTub", null, nearSink);
            PlaceAnywhere(p, Has("SM_WoodBench") ? "SM_WoodBench" : "SM_HwPastingTable", "Bench", new[] { Vector3.forward, Vector3.right, Vector3.left });
            if (Has("SM_HwClothesLine"))
            {
                var lb = HarrowProps.LocalBounds("SM_HwClothesLine");
                var s = p.Spot(lb.size.x + 0.1f, 0.6f, null, FarCorner(r));
                if (s == null) Debug.Log($"[HarrowFixtures] no clear wall for SM_HwClothesLine in {r.Id}");
                else
                {
                    var f = s.Value.rect; var inw = s.Value.inward;
                    bool alongX = Mathf.Abs(inw.z) > 0.5f;
                    float wall = inw == Vector3.back ? p.Z1 : inw == Vector3.forward ? p.Z0 : inw == Vector3.left ? p.X1 : p.X0;
                    var c = alongX ? new Vector3(f.center.x, 0, wall) : new Vector3(wall, 0, f.center.y);
                    c += inw * 0.3f;
                    var go = HarrowProps.Put("SM_HwClothesLine", c.x, c.z, y0 + HarrowGeometry.Clear(r) - lb.size.y, HarrowProps.Yaw(inw));
                    if (go != null) { p.Taken.Add(f); Record(r, "ClothesLine", f, 2.0f, go); }
                }
            }
            Bulkheads(r, y0, lit, 2);
            End();
        }

        /// <summary>The room's inside corner furthest from all its doors.</summary>
        private static Vector2 FarCorner(Room r)
        {
            var corners = new[] { new Vector2(r.X, r.Y), new Vector2(r.X + r.W, r.Y), new Vector2(r.X, r.Y + r.D), new Vector2(r.X + r.W, r.Y + r.D) };
            return corners.OrderByDescending(c => r.Doors.Select(d => { var q = d.PointIn(r); return Vector2.Distance(c, new Vector2(q.X, q.Y)); }).DefaultIfEmpty(0f).Min()).First();
        }

        /// <summary>The basement plant rooms' extras, by room: boiler room, pump room, storage cages (boxes and cases in the
        /// cages; 3D's cage with Harker's spare chemicals), bin store, the passage: caged bulkheads on the walls (lit / off),
        /// for the boiler room the coke in its sacks by the bunker. The plant itself comes from Dress (Boiler,
        /// ExpansionTank, CokeBin, Pump, Cage, Bin).</summary>
        public static void Plant(Room r, float y0, Transform parent, List<GameObject> statics, bool lit = true)
        {
            Begin(r, parent, statics);
            switch (r.Id)
            {
                case "room.storage_cages":
                    int k = 0;
                    foreach (var cage in HarrowProps.PlacedIn.Where(kv => kv.Value == r && kv.Key != null && kv.Key.name.StartsWith("SM_HwCageBay")).Select(kv => kv.Key).ToList())
                    {
                        var b = HarrowClutter.WorldBounds(cage);
                        var rot = Quaternion.Euler(0, cage.transform.eulerAngles.y + (HarrowProps.FacesPlusZ("SM_HwCageBay") ? 180f : 0f), 0);
                        // things at the back of the cage (its back is the wall: local +Z of a front-facing model is the back)
                        string[] fill = k == 0 ? new[] { "SM_HwChemBottles", "SM_CardboardBox", "SM_Suitcase01" }
                                               : new[] { "SM_CardboardBox", "SM_Suitcase02", "SM_Toolbox", "SM_CardboardBox" }.Skip(k % 2).ToArray();
                        for (int i = 0; i < fill.Length; i++)
                        {
                            if (!Has(fill[i])) continue;
                            var at = b.center + rot * new Vector3(-0.6f + 0.45f * i, 0, 0.35f);
                            var go = HarrowProps.Put(fill[i], at.x, at.z, y0, cage.transform.eulerAngles.y + 7f * i);
                            if (go != null) { go.transform.SetParent(cage.transform, true); HarrowProps.PlacedIn.Remove(go); }
                        }
                        k++;
                    }
                    Bulkheads(r, y0, lit, 3);
                    break;
                case "room.boiler": Bulkheads(r, y0, lit, 2); break;
                case "room.b_pumps": Bulkheads(r, y0, lit, 1); break;
                case "room.bin_store": Bulkheads(r, y0, lit, 2); break;
                case "room.b_passage": Bulkheads(r, y0, lit, 5); break;
                default: Bulkheads(r, y0, lit, 1); break;
            }
            End();
        }

        /// <summary>n caged bulkheads at 2.2 m on the room's long walls, on clear wall, evenly spaced; the lit or _Off
        /// material (M_HwBulkhead / M_HwBulkhead_Off). Lit ones carry no light of their own: the builder's room lights
        /// stay the light sources (they cast no shadow: the lamp is inside).</summary>
        public static void Bulkheads(Room r, float y0, bool lit, int n)
        {
            if (!Has("SM_HwBulkhead")) return;
            bool alongX = r.W >= r.D;
            var walls = alongX ? new[] { Vector3.back, Vector3.forward } : new[] { Vector3.left, Vector3.right };
            for (int i = 0; i < n; i++)
            {
                var inw = walls[i % 2];
                float t = (i + 0.5f) / n;
                float along = alongX ? r.X + r.W * t : r.Y + r.D * t;
                var go = OnWall(r, "SM_HwBulkhead", inw, along, 2.15f, y0);
                if (go == null) continue;
                go.name = lit ? "Bulb" : "SM_HwBulkhead";     // EchoView flickers renderers named Bulb near the Echo
                if (!lit) Swap(go, "M_HwBulkhead", "M_HwBulkhead_Off");
            }
        }

        private static void Swap(GameObject go, string from, string to)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{to}.mat");
            if (m == null) return;
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
                rr.sharedMaterials = rr.sharedMaterials.Select(x => x != null && x.name == from ? m : x).ToArray();
        }

        // ================================================================ 3D: the darkroom

        /// <summary>Harker's darkroom (room.3d_darkroom): on the catalogue's bench (three base units), the enlarger at one end,
        /// the three trays at the other, the chemicals at the back; the drying line of prints across the room at 2.15 m.
        /// The red safelight is HarrowScene's case fixture (SM_HwSafelight, lit / off by the story).</summary>
        public static void Darkroom(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
            var units = HarrowProps.PlacedIn.Where(kv => kv.Value == r && kv.Key != null && kv.Key.name.StartsWith("SM_HwBaseUnit")).Select(kv => kv.Key).ToList();
            if (units.Count > 0)
            {
                var b = HarrowClutter.WorldBounds(units[0]);
                foreach (var u in units.Skip(1)) b.Encapsulate(HarrowClutter.WorldBounds(u));
                var inw = HarrowProps.Inward(r, Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                float yaw = HarrowProps.Yaw(inw);
                var axis = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                float half = (Mathf.Abs(inw.z) > 0.5f ? b.size.x : b.size.z) / 2f;
                float top = y0 + 0.9f;
                var c = new Vector3(b.center.x, 0, b.center.z);
                Put("SM_HwEnlarger", c - axis * (half - 0.3f) - inw * 0.0f, top, yaw);
                Put("SM_HwDevTrays", c + axis * (half - 0.52f) + inw * 0.02f, top, yaw);
                Put("SM_HwChemBottles", c - inw * 0.18f + axis * 0.05f, top, yaw + 4f);
            }
            if (Has("SM_HwDryingLine"))
            {
                var lb = HarrowProps.LocalBounds("SM_HwDryingLine");
                bool alongX = r.W >= r.D;
                HarrowProps.Put("SM_HwDryingLine", r.X + r.W / 2f, r.Y + r.D / 2f + (alongX ? 0.25f : 0f), y0 + 2.15f - (lb.size.y - 0.03f), alongX ? 0f : 90f);
            }
            End();
        }

        private static GameObject Put(string model, Vector3 at, float y, float yaw) => HarrowProps.Put(model, at.x, at.z, y, yaw);

        // ================================================================ 2B: the scene (Tomorrow)

        /// <summary>2B's kitchen as the police left it at 23:52 (call for room.2b_kitchen in state "tomorrow" only, after
        /// HarrowScene.Dress). Owner audit 2026-10-17: the scene read weakly; now it is unmistakable, and still tasteful (no
        /// blood): the tape outline on the lino beside the table; the kitchen chair she knocked over lying on its side at
        /// the outline's feet; her cup broken on the floor by the outline's hand, the tea and milk spilled round it; the
        /// dumbwaiter hatch left ajar; black fingerprint powder on the hatch panel, its frame, the cup cupboard's door, the
        /// worktop by the kettle and the table; numbered markers 1-6 (1 the broken cup, 2 the spill, 3 the kettle, 4 the
        /// knife block one short, 5 the outline's head, 6 the hatch); the officer's pocket book and the opened pint on the
        /// table; POLICE tape across the kitchen doorway from the hall.</summary>
        public static void CrimeScene(Room kitchen, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(kitchen, parent, statics);
            var r = kitchen;
            var p = new Plan(r, y0);
            var table = Find(r, "SM_HwKitchenTable");
            float tableTop = y0 + 0.742f;
            var tc = new Vector3(r.X + 0.6f, 0, r.Y + 0.5f);
            Rect tableRect = new Rect(tc.x - 0.45f, tc.z - 0.4f, 0.9f, 0.8f);
            if (table != null) { var tb = HarrowClutter.OwnBounds(table); tableTop = tb.max.y; tc = new Vector3(tb.center.x, 0, tb.center.z); tableRect = Plan2(tb); }
            // the chair she knocked over: the table's nearest kitchen chair (it is moved to the outline, so not an obstacle here)
            var chair = HarrowProps.Placed.Where(g => g != null && g.name.StartsWith("SM_KitchenChair") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)))
                .OrderBy(g => Vector3.Distance(new Vector3(g.transform.position.x, 0, g.transform.position.z), tc)).FirstOrDefault();
            Rect? chairRect = chair != null ? Plan2(HarrowClutter.WorldBounds(chair)) : (Rect?)null;
            var taken = p.Taken.Where(t => chairRect == null || !t.Equals(chairRect.Value)).ToList();

            // 1. the outline: on open lino beside the table (0.15-0.5 m from it), clear of the doorways' way in
            Vector3 oc = Vector3.zero, axis = Vector3.right, across = Vector3.forward;
            float olen = 1.75f, owid = 0.8f;
            bool haveOutline = false;
            if (Has("SM_HwBodyOutline"))
            {
                var ob = HarrowProps.LocalBounds("SM_HwBodyOutline");
                olen = ob.size.x; owid = ob.size.z;
                Vector2? best = null; float bestD = float.MaxValue, bestYaw = 0f;
                foreach (float yaw in new[] { 8f, -12f, 95f, 80f, 170f, 188f })
                    for (float x = p.X0; x <= p.X1; x += 0.05f)
                        for (float z = p.Z0; z <= p.Z1; z += 0.05f)
                        {
                            bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 45f;
                            float w = (turned ? ob.size.z : ob.size.x) + 0.08f, d = (turned ? ob.size.x : ob.size.z) + 0.08f;
                            var f = new Rect(x - w / 2f, z - d / 2f, w, d);
                            if (f.xMin < p.X0 + 0.1f || f.xMax > p.X1 - 0.1f || f.yMin < p.Z0 + 0.1f || f.yMax > p.Z1 - 0.1f) continue;
                            if (taken.Any(t => t.Overlaps(f)) || OnHatch(r, f)) continue;
                            if (r.Doors.Any(dd => { var q = dd.PointIn(r); return Vector2.Distance(new Vector2(q.X, q.Y), f.center) < 0.35f + Mathf.Max(w, d) / 2f && DoorwayBox(r, dd).Overlaps(f); })) continue;
                            float gap = Gap(f, tableRect);
                            float score = Mathf.Abs(gap - 0.25f) * 3f + Vector2.Distance(f.center, new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f)) * 0.3f;
                            // her raised arm (the outline's local -z, by the head) reaching toward the table
                            var arm = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                            if (Vector3.Dot(arm, tc - new Vector3(f.center.x, 0, f.center.y)) < 0f) score += 0.6f;
                            if (score < bestD) { bestD = score; best = f.center; bestYaw = yaw; }
                        }
                if (best != null)
                {
                    var go = HarrowProps.Put("SM_HwBodyOutline", best.Value.x, best.Value.y, y0 + 0.0012f, bestYaw);
                    if (go != null)
                    {
                        foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
                        Swap(go, "M_HwBodyOutline", "M_HwBodyOutline_Fresh");        // fresh white tape: it reads on the lino at night
                        HarrowProps.PlacedIn.Remove(go);
                        haveOutline = true;
                        oc = new Vector3(best.Value.x, 0, best.Value.y);
                        axis = Quaternion.Euler(0, bestYaw, 0) * Vector3.right;
                        across = Quaternion.Euler(0, bestYaw, 0) * Vector3.forward;
                        // the head is the outline's -axis end, her raised arm on the `across` side (blender/scripts/harrow/
                        // fx_rooms.py _OUTLINE: head at -X, the arm at +Y, which the FBX brings out as Unity +X, -Z, turned 180)
                    }
                }
                else Debug.Log("[HarrowFixtures] no clear floor for the outline in " + r.Id);
            }

            // 2. the chair on its side at the outline's feet (one end), else by the table as before
            if (chair != null)
            {
                var side = chair.transform.rotation * Vector3.forward;
                var was = new Vector3(chair.transform.position.x, 0, chair.transform.position.z);
                chair.transform.rotation = Quaternion.AngleAxis(84f, side) * chair.transform.rotation * Quaternion.Euler(0, 25f, 0);
                var cb = HarrowClutter.WorldBounds(chair);
                chair.transform.position += Vector3.up * (y0 - cb.min.y);
                // where it fell: at the outline's feet, else beside her, else where it stood, pushed back from the table;
                // the first spot inside the walls and off the furniture and the tape
                var outlineRect = haveOutline ? Plan2(new Bounds(oc, new Vector3(Mathf.Abs(axis.x) * olen + Mathf.Abs(across.x) * owid, 0, Mathf.Abs(axis.z) * olen + Mathf.Abs(across.z) * owid))) : new Rect();
                var spots = new List<Vector3>();
                if (haveOutline) spots.AddRange(new[] { oc + axis * (olen / 2f + 0.3f), oc + axis * (olen / 2f + 0.3f) - across * 0.3f, oc - across * (owid / 2f + 0.35f) + axis * 0.4f, oc + across * (owid / 2f + 0.35f) + axis * 0.5f });
                spots.Add(was + (was - tc).normalized * 0.25f);
                spots.Add(was);
                foreach (var s0 in spots)
                {
                    cb = HarrowClutter.WorldBounds(chair);
                    chair.transform.position += new Vector3(s0.x - cb.center.x, 0, s0.z - cb.center.z);
                    cb = HarrowClutter.WorldBounds(chair);
                    var cr = Plan2(cb);
                    bool inside = cb.min.x >= p.X0 && cb.max.x <= p.X1 && cb.min.z >= p.Z0 && cb.max.z <= p.Z1;
                    if (inside && !taken.Any(t => t.Overlaps(cr)) && !(haveOutline && Grow(outlineRect, -0.1f).Overlaps(cr))) break;
                }
                chair.name = "SM_KitchenChair_Overturned";
                // its own obstacle now, not part of the table's (a chair dragged away would stretch the table's box)
                foreach (var pc in HarrowFurnish.Pieces.Where(pc => pc.Roots.Contains(chair)).ToList()) pc.Roots.Remove(chair);
                var piece = new HarrowFurnish.Piece { Room = r, Item = "OverturnedChair", Floor = r.Floor, Plan = Plan2(cb), Height = 0.5f };
                piece.Roots.Add(chair);
                if (Register) HarrowFurnish.Pieces.Add(piece);
            }

            // 3. the broken cup by her hand, the spill round it (markers 1 and 2), the head (marker 5)
            if (haveOutline)
            {
                var hand = oc - axis * 0.6f + across * (owid / 2f + 0.2f);
                BrokenCup(r, hand, y0, axis);
                Spill(r, hand + across * 0.06f + axis * 0.12f, y0, Vector3.SignedAngle(Vector3.right, axis, Vector3.up) + 20f, 0.55f, 0.36f);
                Marker(1, hand - axis * 0.2f + across * 0.08f, y0, HarrowProps.Yaw(-across) + 12f);
                Marker(2, hand + axis * 0.42f + across * 0.2f, y0, HarrowProps.Yaw(-across) - 18f);
                Marker(5, oc - axis * (olen / 2f + 0.14f) - across * 0.1f, y0, HarrowProps.Yaw(-axis) + 25f);
            }

            // 4. on the table: the opened pint, the officer's pocket book, powder (the tea service is HarrowScene's)
            var onTable = tc + Vector3.up * tableTop;
            Small("SM_HwMilkBottle", onTable + new Vector3(-0.22f, 0, 0.12f), 0f);
            Small("SM_HwPocketBook", onTable + new Vector3(0.24f, 0, -0.2f), -35f);
            Decal(onTable + new Vector3(0.1f, 0, -0.04f), 15f);

            // 5. the worktop: the kettle (3) and the knife block (4) are HarrowScene's (18.7, 10.92) and (18.25, 11.08)
            float work = y0 + 0.905f;
            var kettle = HarrowProps.Placed.FirstOrDefault(g => g != null && g.name.StartsWith("SM_Kettle") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)) && Mathf.Abs(g.transform.position.y - work) < 0.2f);
            var knives = HarrowProps.Placed.FirstOrDefault(g => g != null && g.name.StartsWith("SM_HwKnifeBlock") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)));
            if (kettle != null) { Marker(3, kettle.transform.position + new Vector3(-0.17f, 0, -0.14f), work, 180f); Decal(kettle.transform.position + new Vector3(0.05f, 0, -0.18f), -10f, work); }
            if (knives != null) Marker(4, knives.transform.position + new Vector3(0.14f, 0, -0.16f), work, 170f);

            // 6. the hatch left ajar, powder on its panel and frame, marker 6 on the floor under it
            if (HarrowWalls.Map != null)
                foreach (var link in HarrowWalls.Map.Links.Where(l => l.Kind == "dumbwaiter"))
                    foreach (var n in link.Nodes.Where(n => n.Room == r))
                    {
                        var inw = Into(r, n.Pos.X, n.Pos.Y);
                        HatchAjar(r, n.Pos.X, n.Pos.Y, inw, y0);
                        Marker(6, new Vector3(n.Pos.X, 0, n.Pos.Y) + inw * 0.4f + Vector3.Cross(Vector3.up, inw) * 0.22f, y0, HarrowProps.Yaw(inw) + 10f);
                    }

            // 7. powder on the cup cupboard's door (the wall cupboard over the worktop nearest the kettle)
            var cupboard = HarrowProps.Placed.Where(g => g != null && g.name.StartsWith("SM_HwWallUnit") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)))
                .OrderBy(g => kettle != null ? Vector3.Distance(g.transform.position, kettle.transform.position) : 0f).FirstOrDefault();
            if (cupboard != null)
            {
                var cb = HarrowClutter.OwnBounds(cupboard);
                var cin = HarrowProps.Inward(r, Plan2(cb));
                var face = new Vector3(cb.center.x, cb.center.y, cb.center.z) + cin * ((Mathf.Abs(cin.x) > 0.5f ? cb.extents.x : cb.extents.z) + 0.004f);
                var along = Vector3.Cross(Vector3.up, cin);
                WallDecal(face + along * 0.18f + Vector3.up * 0.06f, cin, 0.55f, 20f);
                WallDecal(face - along * 0.22f - Vector3.up * 0.1f, cin, 0.45f, -35f);
            }

            // 8. POLICE tape across the kitchen's doorway from the hall (the front door's tape is HarrowDressing's)
            foreach (var d in r.Doors)
            {
                var other = d.Other(r);
                if (other == null || !other.Id.EndsWith("_hall")) continue;
                DoorTape(r, d);
            }
            End();
        }

        /// <summary>The way in through a doorway: its width, 0.65 m into the room.</summary>
        private static Rect DoorwayBox(Room r, Door d)
        {
            var pt = d.PointIn(r);
            var dp = new Vector2(pt.X, pt.Y);
            var inw = HarrowWalls.InwardAt(r, pt.X, pt.Y);
            var n = new Vector2(inw.x, inw.z);
            var side = new Vector2(-n.y, n.x);
            var a = dp - side * 0.5f; var b = dp + side * 0.5f + n * 0.65f;
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Her cup broken on the lino: the cup and saucer on its side, and the china's shards scattered round it
        /// (small flat pieces, own mesh in M_HarrowChina).</summary>
        private static void BrokenCup(Room r, Vector3 at, float y0, Vector3 axis)
        {
            if (Has("SM_HwCupSaucer"))
            {
                var go = HarrowProps.Put("SM_HwCupSaucer", at.x, at.z, y0, HarrowProps.Yaw(axis) + 40f);
                if (go != null)
                {
                    HarrowProps.PlacedIn.Remove(go);
                    go.transform.RotateAround(new Vector3(at.x, y0, at.z), axis, 78f);       // on its side
                    var b = HarrowClutter.WorldBounds(go);
                    go.transform.position += Vector3.up * (y0 + 0.002f - b.min.y);
                    go.name = "BrokenCup";
                }
            }
            var mb = new HarrowMesh();
            var rng = new System.Random(1964 + (int)(at.x * 100) + (int)(at.z * 7));
            for (int k = 0; k < 9; k++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, dist = 0.06f + (float)rng.NextDouble() * 0.28f;
                var c = at + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * dist;
                float s = 0.012f + (float)rng.NextDouble() * 0.022f, spin = (float)rng.NextDouble() * 360f;
                var q = Quaternion.Euler(0, spin, 0);
                float y = y0 + 0.003f;
                var p0 = c + q * new Vector3(-s, 0, -s * 0.6f); var p1 = c + q * new Vector3(s * 1.1f, 0, -s * 0.3f);
                var p2 = c + q * new Vector3(s * 0.5f, 0, s * 0.8f); var p3 = c + q * new Vector3(-s * 0.7f, 0, s * 0.5f);
                mb.Quad("HarrowChina", new Vector3(p0.x, y, p0.z), new Vector3(p1.x, y, p1.z), new Vector3(p2.x, y, p2.z), new Vector3(p3.x, y, p3.z), Vector3.up);
                // the broken edge: a thin rim so the shard stands off the floor
                mb.Quad("HarrowChina", new Vector3(p0.x, y0, p0.z), new Vector3(p1.x, y0, p1.z), new Vector3(p1.x, y, p1.z), new Vector3(p0.x, y, p0.z), (q * Vector3.back));
            }
            var shards = mb.Emit("Shards_" + r.Id.Substring(5), _parent, false, null);
            if (shards != null) foreach (var rr in shards.GetComponentsInChildren<MeshRenderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveGI = ReceiveGI.LightProbes; }
        }

        /// <summary>A spill on the floor (tea and milk, a tide-marked puddle: T_HarrowSpill, transparent), w x d metres.</summary>
        private static void Spill(Room r, Vector3 at, float y0, float yaw, float w, float d)
        {
            var mb = new HarrowMesh();
            var q = Quaternion.Euler(0, yaw, 0);
            float y = y0 + 0.0018f;
            Vector3 P(float u, float v) { var o = at + q * new Vector3((u - 0.5f) * w, 0, (v - 0.5f) * d); return new Vector3(o.x, y, o.z); }
            mb.QuadUV("HarrowSpill", P(0, 0), P(0, 1), P(1, 1), P(1, 0), Vector3.up, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            var go = mb.Emit("Spill_" + r.Id.Substring(5), _parent, false, null);
            if (go != null) foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveGI = ReceiveGI.LightProbes; }
        }

        /// <summary>The dumbwaiter's panel swung open 35 degrees on its left-hand edge in front of the dark shaft (its hinge
        /// on the frame), black powder on it and on the frame's head.</summary>
        private static void HatchAjar(Room r, float x, float z, Vector3 inw, float y0)
        {
            const string panel = "SM_HwHatchPanel";
            float t = HarrowGeometry.Partition / 2f;
            var wall = new Vector3(x, 0, z) + inw * t;
            if (inw == Vector3.left || inw == Vector3.right) wall.x = inw == Vector3.right ? r.X + t : r.X + r.W - t;
            else wall.z = inw == Vector3.forward ? r.Y + t : r.Y + r.D - t;
            var side = Vector3.Cross(Vector3.up, inw);                     // along the wall
            var front = wall + inw * 0.065f;                                // in front of the shaft's dark face and the frame
            if (Has(panel))
            {
                var go = HarrowScene.PutAt(panel, front + Vector3.up * (y0 + 0.55f), HarrowProps.Yaw(inw), _parent, _statics, "HatchPanel_Ajar");
                if (go != null)
                {
                    var b = HarrowClutter.WorldBounds(go);
                    var hinge = new Vector3(front.x, 0, front.z) - side * (Mathf.Abs(side.x) > 0.5f ? b.extents.x : b.extents.z);
                    go.transform.RotateAround(hinge, Vector3.up, -35f);            // the free edge toward the room
                    // make sure it swung into the room, not into the wall
                    var nb = HarrowClutter.WorldBounds(go);
                    if (Vector3.Dot(new Vector3(nb.center.x, 0, nb.center.z) - new Vector3(wall.x, 0, wall.z), inw) < 0.08f)
                        go.transform.RotateAround(hinge, Vector3.up, 70f);
                    foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
                    var pb = HarrowClutter.WorldBounds(go);
                    var normal = go.transform.rotation * (HarrowProps.FacesPlusZ(panel) ? Vector3.back : Vector3.forward);
                    if (Vector3.Dot(normal, inw) < 0f) normal = -normal;
                    WallDecal(pb.center + normal * 0.02f + Vector3.up * 0.08f, normal, 0.5f, 10f);
                }
            }
            WallDecal(wall + inw * 0.022f + Vector3.up * (y0 + 1.28f), inw, 0.45f, 0f);
        }

        /// <summary>The fingerprint powder decal (SM_HwPowderDecal, flat) stood on a vertical face facing `normal`.</summary>
        private static void WallDecal(Vector3 at, Vector3 normal, float scale, float spin)
        {
            const string decal = "SM_HwPowderDecal";
            if (!Has(decal)) return;
            var go = HarrowProps.Put(decal, at.x, at.z, at.y, 0f, scale);
            if (go == null) return;
            HarrowProps.PlacedIn.Remove(go);
            var lb = HarrowProps.LocalBounds(decal);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, spin, 0);
            go.transform.position = at - go.transform.rotation * (lb.center * scale);
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveGI = ReceiveGI.LightProbes; }
        }

        /// <summary>POLICE tape across a doorway, two bands in an X on the room's side of the frame (as
        /// HarrowDressing.Tape for the front door: M_HarrowTape, both faces, no collider: you duck under).</summary>
        private static void DoorTape(Room r, Door d)
        {
            float px = d.Def.Pos[0], pz = d.Def.Pos[1];
            bool h = Mathf.Abs(pz - d.A.Y) < 0.05f || Mathf.Abs(pz - (d.A.Y + d.A.D)) < 0.05f;
            var pos = new Vector3(px, HarrowGeometry.Base(r.Floor), pz);
            var rot = Quaternion.Euler(0, h ? 0f : 90f, 0);
            // the frame's local -z or +z: whichever is this room's side
            var c = new Vector3(r.X + r.W / 2f, 0, r.Y + r.D / 2f);
            float sgn = Vector3.Dot(rot * Vector3.forward, c - new Vector3(px, 0, pz)) > 0f ? 1f : -1f;
            var mb = new HarrowMesh();
            foreach (var (a, b) in new[] { (new Vector3(-0.5f, 0.55f, 0.13f * sgn), new Vector3(0.5f, 1.65f, 0.13f * sgn)), (new Vector3(-0.5f, 1.55f, 0.14f * sgn), new Vector3(0.5f, 0.75f, 0.14f * sgn)), (new Vector3(-0.5f, 1.1f, 0.15f * sgn), new Vector3(0.5f, 1.12f, 0.15f * sgn)) })
            {
                var dir = (b - a).normalized;
                var up = Vector3.Cross(Vector3.forward, dir).normalized * 0.04f;
                float u = (b - a).magnitude / 1.7f;
                var n = rot * (sgn > 0 ? Vector3.forward : Vector3.back);
                mb.QuadUV("HarrowTape", pos + rot * (a - up), pos + rot * (a + up), pos + rot * (b + up), pos + rot * (b - up), n,
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(u, 1), new Vector2(u, 0));
            }
            var go = mb.Emit("PoliceTape_" + d.Id.Substring(5), _parent, false, null);
            if (go != null) foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Small(string model, Vector3 at, float yaw)
        {
            var go = HarrowProps.Put(model, at.x, at.z, at.y, yaw);
            if (go != null) HarrowProps.PlacedIn.Remove(go);
        }

        private static void Marker(int n, Vector3 at, float y, float yaw)
        {
            var go = HarrowProps.Put("SM_HwEvidence" + n, at.x, at.z, y, yaw);
            if (go != null) { HarrowProps.PlacedIn.Remove(go); go.name = "EvidenceMarker_" + n; }
        }

        private static void Decal(Vector3 at, float yaw, float y = float.NaN)
        {
            var go = HarrowProps.Put("SM_HwPowderDecal", at.x, at.z, (float.IsNaN(y) ? at.y : y) + 0.0015f, yaw);
            if (go == null) return;
            HarrowProps.PlacedIn.Remove(go);
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveGI = ReceiveGI.LightProbes; }
        }

        // ================================================================ 1B: the renovation

        /// <summary>Flat 1B mid-renovation (call for every 1b_* room, both states): the dust-sheeted suite and bed come from
        /// Dress (SheetedSofa, SheetedBed), the stepladder from Dress (Ladder: SM_PhStepladder). Here: the pasting table and
        /// paint tins in the living room, a sheeted armchair, paint tins in the kitchen and hall. The walls' stripped paper is
        /// a wall set: HarrowArt.WallMat should return "HarrowWallStripped" for 1B's dry rooms (see the round-3 report).</summary>
        public static void Renovation(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            if (Flat(r) != "1b") return;
            Begin(r, parent, statics);
            var p = new Plan(r, y0);
            switch (Kind(r))
            {
                case "living":
                    PlaceAnywhere(p, "SM_HwPastingTable", "PastingTable", null, new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f));
                    PlaceAnywhere(p, "SM_HwDustSheetChair", "SheetedChair");
                    PlaceAnywhere(p, "SM_HwPaintTins", "PaintTins");
                    break;
                case "kitchen": PlaceAnywhere(p, "SM_HwPaintTins", "PaintTins"); break;
                case "hall": PlaceAnywhere(p, "SM_HwPaintTins", "PaintTins"); break;
                case "bedroom": PlaceAnywhere(p, "SM_HwPaintTins", "PaintTins"); break;
            }
            End();
        }

        // ================================================================ who lives here

        private static readonly HashSet<string> HouseholdDone = new HashSet<string>();

        /// <summary>Each household's signature things (call for any room; once per room and level root, so the builder's
        /// call and Identity's do not double up). Owner audit 2026-10-17: the flats were clones (G1 = 1A = 2A, 1C = 2D =
        /// 3D share a plan); each now reads as the people in it.
        ///   Lobby, Ade the porter: his cap on the desk, the key board behind it. G1, Ade's flat: his work shoes by the
        ///     front door; the radio on the sideboard; a framed print of the Nigerian flag on the living room wall.
        ///   1A Mrs Rook: the stool by her front door's peephole; doilies under her ornaments and on the coffee table; her
        ///     pill box on the coffee table and by her bed.
        ///   1C the Pryces (they argue): a dinner plate broken against the wall and on the floor, a full ashtray on the
        ///     coffee table, a cushion and the books thrown down.
        ///   2A Mr Hurst: the piano (Dress: Piano), his sheet music on it.
        ///   2B the Vales: the wedding photograph, Eric's work boots in the hall.
        ///   2D the nurse: her uniform (the blue-and-white striped dress, the fob watch pinned on it) hung on the bedroom's
        ///     wardrobe door, else on a clear wall.
        ///   3D Harker: his camera on the living room's low furniture, contact sheets beside it, the pin board of contact
        ///     sheets on a clear wall at 1.15 m.
        /// Then the living room's own sofa leather and cushions (Homes).</summary>
        public static void Household(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
            if (!HouseholdDone.Add(Key(r))) { End(); return; }
            if (HouseholdDone.Count > 4000) HouseholdDone.Clear();
            var p = new Plan(r, y0);
            string flat = Flat(r), kind = Kind(r);
            if (r.Id == "room.lobby")
            {
                var desk = Find(r, "SM_OfficeDesk");
                if (desk != null)
                {
                    OnTop(desk, "SM_HwPorterCap", new Vector2(0.45f, 0.05f), 160f);
                    var b = HarrowClutter.WorldBounds(desk);
                    var inw = HarrowProps.Inward(r, Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                    OnWall(r, "SM_HwKeyBoard", inw, Mathf.Abs(inw.z) > 0.5f ? b.center.x : b.center.z, 1.25f, y0);
                }
            }
            else if ((flat == "1a" || flat == "2b" || flat == "g1") && kind == "hall")
            {
                // 1A: the stool beside the front door, out of the swing (she stands on it to see out); 2B: Eric's work
                // boots; G1: Ade's work shoes (the porter's polished boots)
                var front = r.Doors.FirstOrDefault(d => d.Id.EndsWith("_front"));
                string model = flat == "1a" ? "SM_PhStool" : "SM_HwWorkBoots";
                if (front != null && Has(model))
                {
                    var dp = front.PointIn(r);
                    if (Beside(p, r, model, flat == "1a" ? "Stool" : "Boots", new Vector2(dp.X, dp.Y)) == null)
                        Debug.Log($"[HarrowFixtures] no room for {model} by {front.Id}");
                }
            }
            else if (flat == "1a" && kind == "living")
            {
                foreach (var host in new[] { Find(r, "SM_PhSideboard", "SM_HwSideboard"), Find(r, "SM_PhChest", "SM_HwChest") })
                    if (host != null) OnTop(host, "SM_HwDoily", new Vector2(-0.25f, 0.0f), 0f);
                var table = Find(r, "SM_PhCoffeeTable", "SM_HwCoffeeTable");
                if (table != null) { OnTop(table, "SM_HwDoily", Vector2.zero, 0f); OnTop(table, "SM_HwPillBox", new Vector2(0.25f, 0.05f), 20f); }
            }
            else if (flat == "1a" && kind == "bedroom")
            {
                var bs = Find(r, "SM_HwBedside", "SM_Nightstand");
                if (bs != null) OnTop(bs, "SM_HwPillBox", new Vector2(-0.08f, 0.02f), -15f);
            }
            else if (flat == "2b" && kind == "living")
            {
                var host = Find(r, "SM_PhSideboard", "SM_HwSideboard", "SM_PhChest", "SM_HwChest");
                if (host != null) OnTop(host, "SM_HwWeddingPhoto", new Vector2(0.15f, 0.08f), 12f);
            }
            else if (flat == "2b" && kind == "bedroom")
            {
                var host = Find(r, "SM_HwDressingTable", "SM_PhChest", "SM_HwChest");
                if (host != null && Find(r.Doors.Select(d => d.Other(r)).FirstOrDefault(o => Kind(o) == "living") ?? r, "SM_HwWeddingPhoto") == null)
                    OnTop(host, "SM_HwWeddingPhoto", new Vector2(0.3f, 0.1f), -10f);
            }
            else if (flat == "3d" && kind == "living")
            {
                var host = Find(r, "SM_PhCoffeeTable", "SM_HwCoffeeTable", "SM_PhSideboard", "SM_HwSideboard");
                if (host != null)
                {
                    OnTop(host, "SM_HwCamera35", new Vector2(-0.2f, 0.0f), 30f);
                    Sheets(r, host, "HarrowContactSheet", new[] { (new Vector2(0.18f, 0.02f), 12f), (new Vector2(0.26f, -0.06f), -20f) }, 0.2f, 0.25f);
                }
                foreach (var inw in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right })
                {
                    bool alongX = Mathf.Abs(inw.z) > 0.5f;
                    // only on a wall with nothing tall in front of it
                    float along = alongX ? r.X + r.W / 2f : r.Y + r.D / 2f;
                    var f = p.At(inw, along, 1.0f, 0.4f);
                    if (p.Taken.Any(t => t.Overlaps(f))) continue;
                    if (OnWall(r, "SM_HwContactBoard", inw, along, 1.15f, y0) != null) break;
                }
            }
            else if (flat == "g1" && kind == "living")
            {
                var sb = Find(r, "SM_PhSideboard", "SM_HwSideboard", "SM_PhChest", "SM_HwChest");
                if (sb != null) OnTop(sb, "SM_CassettePlayer", new Vector2(-0.45f, 0.06f), 8f);      // the radio
                FramedPrint(r, p, y0, "HarrowFlagPrint", 0.42f, 0.32f, 1.5f);                         // home: Nigeria's flag
            }
            else if (flat == "1c" && kind == "living")
            {
                var table = Find(r, "SM_PhCoffeeTable", "SM_HwCoffeeTable");
                if (table != null) Ashtray(r, table, new Vector2(-0.22f, 0.04f));
                BrokenPlate(r, p, y0);
                Thrown(r, p, y0);
            }
            else if (flat == "2a" && kind == "living")
            {
                var piano = Find(r, "SM_HwPiano");
                if (piano != null) Sheets(r, piano, "HarrowSheetMusic", new[] { (new Vector2(-0.35f, 0.05f), 4f), (new Vector2(-0.3f, 0.03f), -9f), (new Vector2(0.25f, 0.04f), 14f) }, 0.31f, 0.23f);
                else Debug.Log("[HarrowFixtures] 2A: no piano for the sheet music in " + r.Id);
            }
            else if (flat == "2d" && kind == "bedroom")
                Uniform(r, p, y0);
            if (kind == "living") Furnishings(r);
            End();
        }

        /// <summary>A small floor piece by a door (boots, a stool): against a wall, nearest `near`, clear of every doorway's
        /// way in and every leaf's sweep (not the planner's full 1.2 m box), and only where the room still walks (no
        /// doorway blocked, 75 % of the floor reached).</summary>
        private static GameObject Beside(Plan p, Room r, string model, string item, Vector2 near)
        {
            var b = HarrowProps.LocalBounds(model);
            float w = b.size.x + 0.04f, d = b.size.z + 0.04f;
            var standing = HarrowFurnish.Pieces.Where(pc => pc.Room == r && pc.Roots.Any(g => g != null)).Select(Covered).ToList();
            var cands = new List<(Rect f, Vector3 inw, float dist)>();
            foreach (var inw in new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right })
            {
                bool alongX = Mathf.Abs(inw.z) > 0.5f;
                float s0 = alongX ? p.X0 : p.Z0, s1 = alongX ? p.X1 : p.Z1;
                for (float a = s0 + w / 2f; a <= s1 - w / 2f + 0.001f; a += 0.05f)
                {
                    var f = p.At(inw, a, w, d);
                    if (p.Taken.Any(t => t.Overlaps(Grow(f, 0.04f))) || OnHatch(r, f) || InDoorway(r, f)) continue;
                    cands.Add((f, inw, Vector2.Distance(f.center, near)));
                }
            }
            foreach (var c in cands.OrderBy(c => c.dist))
            {
                var pieces = standing.Concat(new[] { c.f }).Select(f => new HarrowFurnish.Piece { Room = r, Footprint = f }).ToList();
                var (blocked, reach, _) = HarrowFurnish.Walk(r, pieces);
                if (blocked.Count > 0 || reach < 0.75f) continue;
                return Place(p, model, (c.f, c.inw), item);
            }
            return null;
        }

        /// <summary>Flat things laid on a piece's top (sheet music on the piano, contact sheets on a table): quads of a
        /// printed texture, w x d metres, at offsets from the top's centre (x along the piece, z toward its back).</summary>
        private static void Sheets(Room r, GameObject host, string mat, (Vector2 at, float yaw)[] sheets, float w, float d)
        {
            var b = HarrowClutter.OwnBounds(host);
            var rot = Quaternion.Euler(0, host.transform.eulerAngles.y, 0);
            var mb = new HarrowMesh();
            float y = b.max.y + 0.001f;
            int k = 0;
            foreach (var (at, yaw) in sheets)
            {
                var c = b.center + rot * new Vector3(at.x, 0, at.y);
                var q = rot * Quaternion.Euler(0, yaw, 0);
                float yy = y + 0.0015f * k++;
                Vector3 P(float u, float v) { var o = c + q * new Vector3((u - 0.5f) * w, 0, (v - 0.5f) * d); return new Vector3(o.x, yy, o.z); }
                mb.QuadUV(mat, P(0, 0), P(0, 1), P(1, 1), P(1, 0), Vector3.up, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }
            var go = mb.Emit(mat.Substring(6) + "_" + r.Id.Substring(5), _parent, false, null);
            if (go == null) return;
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveGI = ReceiveGI.LightProbes; }
            go.transform.SetParent(host.transform, true);              // rides the piece (HarrowBuilder.KeepInside)
        }

        /// <summary>A framed print on a clear stretch of wall (no door, window or tall piece in front), its centre at h.</summary>
        private static void FramedPrint(Room r, Plan p, float y0, string mat, float w, float hgt, float h)
        {
            foreach (var inw in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right })
            {
                bool alongX = Mathf.Abs(inw.z) > 0.5f;
                float mid = alongX ? r.X + r.W / 2f : r.Y + r.D / 2f;
                var a = HarrowWalls.Clear(r, inw, mid, w / 2f + 0.05f);
                if (a == null) continue;
                var f = p.At(inw, a.Value, w + 0.1f, 0.5f);
                if (p.Taken.Any(t => t.Overlaps(f) && t.height * t.width > 0f && TallAt(t))) continue;
                float wall = inw == Vector3.back ? p.Z1 : inw == Vector3.forward ? p.Z0 : inw == Vector3.left ? p.X1 : p.X0;
                var c = alongX ? new Vector3(a.Value, y0 + h, wall) : new Vector3(wall, y0 + h, a.Value);
                var side = Vector3.Cross(Vector3.up, inw);
                var mb = new HarrowMesh();
                var face = c + inw * 0.022f;
                Vector3 P(float u, float v) => face + side * ((u - 0.5f) * w) + Vector3.up * ((v - 0.5f) * hgt);
                mb.QuadUV(mat, P(0, 0), P(1, 0), P(1, 1), P(0, 1), inw, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
                // the frame's edge: a thin dark box behind the print
                var lo = c - side * (w / 2f) - Vector3.up * (hgt / 2f);
                var hi = c + side * (w / 2f) + Vector3.up * (hgt / 2f) + inw * 0.02f;
                mb.Box("HarrowFrameWood", Vector3.Min(lo, hi), Vector3.Max(lo, hi), bottom: true);
                var go = mb.Emit(mat.Substring(6) + "_" + r.Id.Substring(5), _parent, false, _statics);
                if (go != null) foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
                return;
            }
            Debug.Log($"[HarrowFixtures] no clear wall for {mat} in {r.Id}");
        }

        /// <summary>Is a recorded footprint a tall piece (anything put in this room taller than 1.2 m stands there)?</summary>
        private static bool TallAt(Rect t) => HarrowProps.PlacedIn.Any(kv => kv.Key != null && HarrowClutter.WorldBounds(kv.Key) is var b && b.size.y > 1.2f && Plan2(b).Overlaps(t));

        /// <summary>1C: a glass ashtray brimming with stubs on the coffee table (own mesh: M_HarrowGlass, ash, filters).</summary>
        private static void Ashtray(Room r, GameObject table, Vector2 offset)
        {
            var b = HarrowClutter.OwnBounds(table);
            var rot = Quaternion.Euler(0, table.transform.eulerAngles.y, 0);
            var c = b.center + rot * new Vector3(offset.x, 0, offset.y);
            float y = b.max.y;
            var mb = new HarrowMesh();
            const int n = 14;
            const float R = 0.065f, H = 0.026f, Rin = 0.05f;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 D(float a, float rr, float yy) => new Vector3(c.x + Mathf.Cos(a) * rr, yy, c.z + Mathf.Sin(a) * rr);
                var mid = new Vector3(Mathf.Cos((a0 + a1) / 2f), 0, Mathf.Sin((a0 + a1) / 2f));
                mb.Quad("HarrowGlass", D(a0, R, y), D(a1, R, y), D(a1, R, y + H), D(a0, R, y + H), mid);                    // outside
                mb.Quad("HarrowGlass", D(a0, R, y + H), D(a1, R, y + H), D(a1, Rin, y + H), D(a0, Rin, y + H), Vector3.up);  // rim
                mb.Quad("HarrowGlass", D(a0, Rin, y + 0.008f), D(a1, Rin, y + 0.008f), D(a1, Rin, y + H), D(a0, Rin, y + H), -mid);
                mb.Quad("HarrowAsh", D(a0, 0f, y + 0.009f), D(a1, 0f, y + 0.009f), D(a1, Rin, y + 0.009f), D(a0, Rin, y + 0.009f), Vector3.up);
            }
            var rng = new System.Random((int)(c.x * 100) + (int)(c.z * 1000));
            for (int k = 0; k < 6; k++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, rr = 0.012f + (float)rng.NextDouble() * 0.03f, yaw = (float)rng.NextDouble() * 180f;
                var q = Quaternion.Euler(0, yaw, 0);
                var s = new Vector3(c.x + Mathf.Cos(a) * rr, y + 0.01f, c.z + Mathf.Sin(a) * rr);
                var e = s + q * Vector3.right * 0.028f + Vector3.up * (k % 2 == 0 ? 0.012f : 0.004f);
                var side = q * Vector3.forward * 0.0045f;
                mb.Quad("HarrowChina", s - side, s + side, e + side, e - side, Vector3.up);
                mb.Quad("HarrowFilter", e - side, e + side, e + side + (e - s).normalized * 0.012f, e - side + (e - s).normalized * 0.012f, Vector3.up);
            }
            var go = mb.Emit("Ashtray_" + r.Id.Substring(5), _parent, false, null);
            if (go == null) return;
            foreach (var x in go.GetComponentsInChildren<MeshRenderer>()) x.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.SetParent(table.transform, true);
        }

        /// <summary>1C: a dinner plate thrown at the wall: three big pieces and splinters on the floor under a clear stretch
        /// of wall, a chip out of the paper above (a powder-grey scuff decal would need a texture: not done).</summary>
        private static void BrokenPlate(Room r, Plan p, float y0)
        {
            var s = p.Spot(0.6f, 0.4f, null, new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f));
            if (s == null) { Debug.Log("[HarrowFixtures] no clear floor for the broken plate in " + r.Id); return; }
            var c = new Vector3(s.Value.rect.center.x, y0 + 0.003f, s.Value.rect.center.y) - s.Value.inward * 0.05f;
            var mb = new HarrowMesh();
            var rng = new System.Random((int)(c.x * 97) + (int)(c.z * 13));
            const float R = 0.125f;
            // three wedges of the plate, flung apart
            float[] cuts = { 0f, 2.1f, 3.9f, Mathf.PI * 2f };
            for (int w = 0; w < 3; w++)
            {
                var off = new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f) * 0.35f;
                var q = Quaternion.Euler(0, (float)rng.NextDouble() * 60f - 30f, 0);
                var o = c + off;
                int segs = 5;
                for (int i = 0; i < segs; i++)
                {
                    float a0 = Mathf.Lerp(cuts[w], cuts[w + 1], i / (float)segs), a1 = Mathf.Lerp(cuts[w], cuts[w + 1], (i + 1) / (float)segs);
                    var p0 = o + q * new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * R;
                    var p1 = o + q * new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * R;
                    var tip = o + q * new Vector3(Mathf.Cos((a0 + a1) / 2f), 0, Mathf.Sin((a0 + a1) / 2f)) * 0.02f;
                    mb.Quad("HarrowChina", tip, p0, p1, tip + (p1 - tip) * 0.001f, Vector3.up);
                    mb.Quad("HarrowChina", p0, p1, p1 + Vector3.up * 0.012f, p0 + Vector3.up * 0.012f, (p0 + p1) / 2f - o);   // the rim
                }
            }
            for (int k = 0; k < 10; k++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 0.1f + (float)rng.NextDouble() * 0.35f, sz = 0.01f + (float)rng.NextDouble() * 0.018f;
                var q = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                var o = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d;
                mb.Quad("HarrowChina", o + q * new Vector3(-sz, 0, -sz * 0.5f), o + q * new Vector3(sz, 0, -sz * 0.3f), o + q * new Vector3(sz * 0.4f, 0, sz), o + q * new Vector3(-sz * 0.6f, 0, sz * 0.4f), Vector3.up);
            }
            var go = mb.Emit("BrokenPlate_" + r.Id.Substring(5), _parent, false, null);
            if (go != null) foreach (var x in go.GetComponentsInChildren<MeshRenderer>()) { x.shadowCastingMode = ShadowCastingMode.Off; x.receiveGI = ReceiveGI.LightProbes; }
        }

        /// <summary>1C: a cushion flung on the floor and the books swept off the shelf onto the floor.</summary>
        private static void Thrown(Room r, Plan p, float y0)
        {
            var sofa = Find(r, "SM_PhSofa", "SM_HwSofa", "SM_Sofa");
            if (sofa != null && Has("SM_PhCushion"))
            {
                var b = HarrowClutter.OwnBounds(sofa);
                var inw = HarrowProps.Inward(r, Plan2(b));
                var spot = new Vector3(b.center.x, 0, b.center.z) + inw * ((Mathf.Abs(inw.x) > 0.5f ? b.extents.x : b.extents.z) + 0.35f) + Vector3.Cross(Vector3.up, inw) * 0.55f;
                var go = HarrowProps.Put("SM_PhCushion", spot.x, spot.z, y0, HarrowProps.Yaw(inw) + 37f);
                if (go != null)
                {
                    HarrowProps.PlacedIn.Remove(go);
                    go.transform.RotateAround(new Vector3(spot.x, y0, spot.z), Quaternion.Euler(0, HarrowProps.Yaw(inw), 0) * Vector3.right, 70f);   // lying on its face
                    var cb = HarrowClutter.WorldBounds(go);
                    go.transform.position += Vector3.up * (y0 - cb.min.y);
                }
            }
            var shelf = Find(r, "SM_HwBookcase", "SM_WoodShelves");
            if (shelf != null && Has("SM_PhBooks"))
            {
                var b = HarrowClutter.OwnBounds(shelf);
                var inw = HarrowProps.Inward(r, Plan2(b));
                var at = new Vector3(b.center.x, 0, b.center.z) + inw * ((Mathf.Abs(inw.x) > 0.5f ? b.extents.x : b.extents.z) + 0.25f);
                var go = HarrowProps.Put("SM_PhBooks", at.x, at.z, y0, HarrowProps.Yaw(inw) + 62f);
                if (go != null)
                {
                    HarrowProps.PlacedIn.Remove(go);
                    go.transform.RotateAround(at + Vector3.up * y0, Quaternion.Euler(0, HarrowProps.Yaw(inw) + 62f, 0) * Vector3.forward, 75f);  // a stack fallen over
                    var bb = HarrowClutter.WorldBounds(go);
                    go.transform.position += Vector3.up * (y0 - bb.min.y);
                }
            }
        }

        /// <summary>2D: her uniform on a wire hanger: the striped dress with its white collar and belt, the fob watch pinned
        /// at the breast (one printed cut-out, both faces: M_HarrowUniform), on the wardrobe's door, else on a clear wall.</summary>
        private static void Uniform(Room r, Plan p, float y0)
        {
            const float W = 0.52f, H = 1.08f, top = 1.92f;
            Vector3 c, inw;
            var wardrobe = Find(r, "SM_HwWardrobe", "SM_Wardrobe");
            if (wardrobe != null)
            {
                var b = HarrowClutter.OwnBounds(wardrobe);
                inw = HarrowProps.Inward(r, Plan2(b));
                var side = Vector3.Cross(Vector3.up, inw);
                c = new Vector3(b.center.x, 0, b.center.z) + inw * ((Mathf.Abs(inw.x) > 0.5f ? b.extents.x : b.extents.z) + 0.035f) + side * ((Mathf.Abs(side.x) > 0.5f ? b.extents.x : b.extents.z) * 0.45f);
            }
            else
            {
                inw = Vector3.zero; c = Vector3.zero;
                foreach (var w in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right })
                {
                    bool alongX = Mathf.Abs(w.z) > 0.5f;
                    var a = HarrowWalls.Clear(r, w, alongX ? r.X + r.W / 2f : r.Y + r.D / 2f, W / 2f + 0.05f);
                    if (a == null) continue;
                    var f = p.At(w, a.Value, W + 0.1f, 0.4f);
                    if (p.Taken.Any(t => t.Overlaps(f))) continue;
                    float wall = w == Vector3.back ? p.Z1 : w == Vector3.forward ? p.Z0 : w == Vector3.left ? p.X1 : p.X0;
                    c = (alongX ? new Vector3(a.Value, 0, wall) : new Vector3(wall, 0, a.Value)) + w * 0.06f;
                    inw = w;
                    break;
                }
                if (inw == Vector3.zero) { Debug.Log("[HarrowFixtures] no wall for the uniform in " + r.Id); return; }
            }
            var s2 = Vector3.Cross(Vector3.up, inw);
            var mb = new HarrowMesh();
            float yb = y0 + top - H;
            Vector3 P(float u, float v) => c + s2 * ((u - 0.5f) * W) + Vector3.up * (yb + v * H);
            mb.QuadUV("HarrowUniform", P(0, 0), P(1, 0), P(1, 1), P(0, 1), inw, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
            mb.QuadUV("HarrowUniform", P(0, 0) - inw * 0.012f, P(0, 1) - inw * 0.012f, P(1, 1) - inw * 0.012f, P(1, 0) - inw * 0.012f, -inw, new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0));
            // the wire hanger's hook over the door's top edge
            var hook = c + Vector3.up * (y0 + top + 0.01f);
            void Bar(Vector3 a, Vector3 b) => mb.Box("HarrowChrome", Vector3.Min(a, b), Vector3.Max(a, b));
            Bar(hook - s2 * 0.2f - inw * 0.004f + Vector3.down * 0.004f, hook + s2 * 0.2f + inw * 0.004f + Vector3.up * 0.004f);      // the shoulders
            Bar(hook - inw * 0.045f - s2 * 0.004f, hook + inw * 0.004f + Vector3.up * 0.008f + s2 * 0.004f);                        // over the door's edge
            Bar(hook - s2 * 0.004f - inw * 0.004f, hook + Vector3.up * 0.06f + s2 * 0.004f + inw * 0.004f);
            var go = mb.Emit("Uniform_" + r.Id.Substring(5), _parent, false, null);
            if (go == null) return;
            foreach (var x in go.GetComponentsInChildren<MeshRenderer>()) { x.shadowCastingMode = ShadowCastingMode.Off; x.receiveGI = ReceiveGI.LightProbes; }
            if (wardrobe != null) go.transform.SetParent(wardrobe.transform, true);
        }

        // ================================================================ each home its own

        /// <summary>What a household chose for its rooms (owner audit 2026-10-17: flats were clones): curtain fabric in the
        /// living room and the bedroom, the rug, the sofa's and armchair's leather, the cushions. Null keeps the kit's own
        /// (burnt-orange print, terracotta rug, oxblood leather, orange zigzag): 2B keeps them all (the case's flat, as
        /// the golden captures know it). Variants: tools/hl/harrow_variants.py textures (M_*_<variant>, EnsureMaterials).</summary>
        private sealed class Home { public string Curtain, BedCurtain, Rug, Leather, Cushion; }

        private static readonly Dictionary<string, Home> Homes = new Dictionary<string, Home>
        {
            ["g1"] = new Home { Curtain = "Mustard", BedCurtain = "Brown", Rug = "Green", Leather = "Tan", Cushion = "Brown" },
            ["1a"] = new Home { Curtain = "Avocado", BedCurtain = "Blue", Rug = "Blue", Leather = "Green", Cushion = "Green" },
            ["1c"] = new Home { Curtain = "Brown", BedCurtain = null, Rug = null, Leather = null, Cushion = null },
            ["2a"] = new Home { Curtain = "Blue", BedCurtain = "Avocado", Rug = "Brown", Leather = "Navy", Cushion = "Brown" },
            ["2b"] = new Home(),
            ["2d"] = new Home { Curtain = "Mustard", BedCurtain = "Avocado", Rug = "Green", Leather = "Navy", Cushion = "Green" },
            ["3d"] = new Home { Curtain = "Avocado", BedCurtain = "Brown", Rug = "Brown", Leather = "Tan", Cushion = null },
        };

        public static readonly string[] CurtainVariants = { "Avocado", "Brown", "Blue", "Mustard" };
        public static readonly string[] RugVariants = { "Green", "Blue", "Brown" };
        public static readonly string[] CushionVariants = { "Brown", "Green" };

        /// <summary>Leather tints over the scanned sofa's and armchair's near-black hide (multiplied into the albedo, as
        /// HarrowBuilder.TuneMaterials' oxblood): bottle green, tan, navy.</summary>
        private static readonly Dictionary<string, (Color sofa, Color chair)> Leathers = new Dictionary<string, (Color, Color)>
        {
            ["Green"] = (new Color(1.4f, 2.5f, 1.7f), new Color(1.05f, 1.6f, 1.15f)),
            ["Tan"] = (new Color(5.2f, 3.5f, 2.2f), new Color(2.5f, 1.85f, 1.3f)),
            ["Navy"] = (new Color(1.3f, 1.7f, 3.1f), new Color(0.95f, 1.15f, 1.9f)),
        };

        /// <summary>The living room's sofa, armchair and cushions in the household's leather and fabric.</summary>
        private static void Furnishings(Room r)
        {
            if (!Homes.TryGetValue(Flat(r), out var home)) return;
            foreach (var go in HarrowProps.PlacedIn.Where(kv => kv.Value == r && kv.Key != null).Select(kv => kv.Key).ToList())
            {
                if (home.Leather != null && go.name.StartsWith("SM_PhSofa")) Swap(go, "M_PhSofa", "M_PhSofa_" + home.Leather);
                if (home.Leather != null && go.name.StartsWith("SM_PhArmchair")) Swap(go, "M_PhArmchair_1", "M_PhArmchair_1_" + home.Leather);
                if (home.Cushion != null)
                    foreach (var t in go.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("SM_PhCushion")))
                        Swap(t.gameObject, "M_PhCushion", "M_PhCushion_" + home.Cushion);
            }
        }

        /// <summary>Who lives on this level, after HarrowScene.Dress (call once per level build, after HarrowScene.Dress
        /// and before HarrowFurnish.Finish): every flat room's Household (the builder's Fixtures pass calls it only for 1A,
        /// 2B, 3D and the lobby; once per room either way), then each home's curtains (living room and bedroom) and rug,
        /// which HarrowScene puts after the fixtures pass.</summary>
        public static void Identity(WorldMap map, int floor, Transform root, List<GameObject> statics)
        {
            float y0 = HarrowGeometry.Base(floor);
            var rooms = map.Rooms.Where(r => r.Floor == floor && !HarrowGeometry.IsCore(r) && !HarrowGeometry.IsShut(r)).ToList();
            foreach (var r in rooms.Where(r => Homes.ContainsKey(Flat(r))))
                Household(r, y0, root, statics);
            HarrowProps.Parent = root; HarrowProps.Statics = statics;
            foreach (Transform t in root)
            {
                bool curtain = t.name.StartsWith("SM_HwCurtain"), rug = t.name.StartsWith("SM_HwRug");
                if (!curtain && !rug) continue;
                var pos = t.GetComponentsInChildren<Renderer>().Select(x => x.bounds.center).DefaultIfEmpty(t.position).First();
                var room = rooms.Where(r => pos.x > r.X - 0.4f && pos.x < r.X + r.W + 0.4f && pos.z > r.Y - 0.4f && pos.z < r.Y + r.D + 0.4f && Homes.ContainsKey(Flat(r)))
                    .OrderBy(r => (Kind(r) == "living" || Kind(r) == "bedroom" || Kind(r) == "lounge") ? 0 : 1)
                    .ThenBy(r => Mathf.Max(0f, Mathf.Max(r.X - pos.x, pos.x - (r.X + r.W))) + Mathf.Max(0f, Mathf.Max(r.Y - pos.z, pos.z - (r.Y + r.D))))
                    .FirstOrDefault();
                if (room == null || !Homes.TryGetValue(Flat(room), out var home)) continue;
                if (curtain)
                {
                    string v = Kind(room) == "bedroom" ? home.BedCurtain : home.Curtain;
                    if (v != null) Swap(t.gameObject, "M_HwCurtain", "M_HwCurtain_" + v);
                }
                else if (home.Rug != null) Swap(t.gameObject, "M_HwRug", "M_HwRug_" + home.Rug);
            }
        }

        // ================================================================ the lift's landing doors

        public struct LandingDoorSet { public Transform Root, LeafA, LeafB; public GameObject Surround, Sign; }

        /// <summary>The 1960s two-leaf steel landing doors for one lift gate (door.*_lift), to replace HarrowLift's lattice
        /// landing gate: a surround with the floor dial on the corridor wall, and the pair of leaves (SM_HwLiftDoorLeaf,
        /// 0.565 m each, meeting in the middle) under Root, which stands where HarrowLift puts its gate root (gate position,
        /// z + 0.12). outOfOrder hangs the card on the leaves (Tomorrow: the lift is stuck between floors 1 and 2).
        /// Wiring into LiftView (it slides ONE transform per landing by -slide * open along x): give it Root and set
        /// LiftView.slide to 1.15 (both leaves slide together into the wall pocket, as a single-slide pair), or, for a
        /// true two-speed telescopic door, slide LeafB twice as far as LeafA (a LiftView change, yours).</summary>
        public static LandingDoorSet LandingDoors(WorldMap map, string gateDoorId, Transform parent, List<GameObject> statics, bool outOfOrder)
        {
            var set = new LandingDoorSet();
            var gate = map.Door(gateDoorId);
            var room = gate.A.Def.Kind == "corridor" ? gate.A : gate.B;
            float y = room.Floor * map.Def.StoreyHeightM;
            HarrowProps.Parent = parent; HarrowProps.Statics = statics;
            float gx = gate.Def.Pos[0], gz = gate.Def.Pos[1];
            // the surround on the corridor's wall face (the corridor is south of the lift: the face is half a core wall in)
            set.Surround = Has("SM_HwLiftSurround") ? HarrowScene.PutAt("SM_HwLiftSurround", new Vector3(gx, y, gz - HarrowGeometry.CoreWall / 2f), 0f, parent, statics, "LiftSurround_" + gateDoorId.Substring(5)) : null;
            var root = new GameObject("LandingDoors_" + gateDoorId.Substring(5)).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(gx, y, gz + 0.12f);
            set.Root = root;
            if (Has("SM_HwLiftDoorLeaf"))
            {
                float w = HarrowProps.LocalBounds("SM_HwLiftDoorLeaf").size.x;
                set.LeafA = HarrowScene.PutAt("SM_HwLiftDoorLeaf", root.position + Vector3.left * (w / 2f - 0.005f), 0f, root, null, "LeafA")?.transform;
                set.LeafB = HarrowScene.PutAt("SM_HwLiftDoorLeaf", root.position + Vector3.right * (w / 2f - 0.005f) + Vector3.back * 0.035f, 0f, root, null, "LeafB")?.transform;
            }
            if (outOfOrder && Has("SM_HwOutOfOrder") && set.LeafA != null)
            {
                var at = root.position + Vector3.back * (0.035f + 0.02f) + Vector3.up * 1.42f;
                set.Sign = HarrowScene.PutAt("SM_HwOutOfOrder", at, 0f, set.LeafB != null ? set.LeafB : root, null, "OutOfOrder");
            }
            return set;
        }

        // ================================================================ outside

        /// <summary>Region of the facade atlas (tools/hl/harrow_backdrop.py FACADE_REGIONS): u0, v0, u1, v1 and the metres it
        /// covers (width, height).</summary>
        private static readonly Dictionary<string, (float u0, float v0, float u1, float v1, float w, float h)> Facade =
            new Dictionary<string, (float, float, float, float, float, float)>
            {
                ["flats"] = (0f, 0.5f, 1f, 1f, 12.8f, 5.6f),
                ["terrace"] = (0f, 0f, 1f, 0.5f, 10f, 6f),
            };

        /// <summary>The street round Harrow Court, seen from its windows, its roof and its street door (call once per
        /// level-scene group, e.g. into the core scene; night = the Deadline and Tomorrow): the road and pavements along
        /// both long sides at street level (the ground floor, floor 1), a 1960s slab of flats across the south street, a
        /// terrace with slate roofs and chimneys across the north street, terraces closing both ends, 1960s concrete lamp
        /// columns along the near kerb (lit at night). Meshes are made here (HarrowMesh, unlit by the bake: lit by the
        /// sun/ambient and their emission). The block spans x 0..26, z 0..15. HarrowDressing.Windows' WindowSky_* quads,
        /// 0.6 m outside every window, hide all of this: drop them when calling Outside. Returns the root.</summary>
        public static GameObject Outside(Transform parent, bool night, List<GameObject> statics = null)
        {
            EnsureMaterials();
            float g = HarrowGeometry.Base(1);                           // street level: the ground floor
            var root = new GameObject(night ? "Outside_Night" : "Outside_Day");
            root.transform.SetParent(parent, false);
            string fac = night ? "HarrowFacadeNight" : "HarrowFacade";
            var street = new HarrowMesh();
            var build = new HarrowMesh();
            const float W = 26f, D = 15f;
            // streets: pavement 2.5 m, road 8 m, far pavement 2.5 m, both long sides; short ends: pavement and a lane
            foreach (int s in new[] { -1, 1 })
            {
                float z0 = s < 0 ? 0f : D;
                Ground(street, "HarrowPavement", -40f, z0, 66f, z0 + s * 2.5f, g + 0.12f);
                Ground(street, "HarrowAsphalt", -40f, z0 + s * 2.5f, 66f, z0 + s * 10.5f, g);
                Ground(street, "HarrowPavement", -40f, z0 + s * 10.5f, 66f, z0 + s * 13f, g + 0.12f);
                Kerb(street, -40f, 66f, z0 + s * 2.5f, g, s);
                Kerb(street, -40f, 66f, z0 + s * 10.5f, g, -s);
            }
            Ground(street, "HarrowPavement", -40f, 0f, 0f, D, g + 0.12f);
            Ground(street, "HarrowPavement", W, 0f, 66f, D, g + 0.12f);
            // across the south street: a five-storey slab of flats, 51.2 m (4 modules), its face toward the block
            Block(build, fac, "flats", -12.6f, 38.6f, -13.2f, -23.2f, g, 5, 2.8f, faceNorth: true);
            // across the north street: a terrace of 8 houses (two modules a pair), slate roofs, chimneys
            Terrace(build, fac, -14f, 40f, D + 13.2f, g, faceSouth: true);
            // the terrace runs on past the block at both ends
            Terrace(build, fac, -30f, -14.5f, D + 13.2f, g, faceSouth: true);
            Terrace(build, fac, 40.5f, 56f, D + 13.2f, g, faceSouth: true);
            var sgo = street.Emit(night ? "Outside_Street_Night" : "Outside_Street", root.transform, false, null);
            var bgo = build.Emit(night ? "Outside_Buildings_Night" : "Outside_Buildings", root.transform, false, null);
            foreach (var go in new[] { sgo, bgo })
                if (go != null)
                    foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) { rr.receiveGI = ReceiveGI.LightProbes; rr.shadowCastingMode = ShadowCastingMode.Off; }
            // lamp columns on the near kerbs, every 22 m, arms over the road; lit at night (M_HwStreetLamp), else _Off
            HarrowProps.Parent = root.transform; HarrowProps.Statics = statics;
            if (Has("SM_HwStreetLamp"))
                foreach (int s in new[] { -1, 1 })
                    for (float x = -8f; x <= 34f; x += 22f)
                    {
                        float z = (s < 0 ? 0f : D) + s * 2.2f;
                        var lamp = HarrowProps.Put("SM_HwStreetLamp", x, z, g + 0.12f, s < 0 ? 180f : 0f);
                        if (lamp != null && !night) Swap(lamp, "M_HwStreetLamp", "M_HwStreetLamp_Off");
                    }
            return root;
        }

        private static void Ground(HarrowMesh m, string mat, float x0, float z0, float x1, float z1, float y)
        {
            float t = HarrowArt.TileSize.TryGetValue(mat, out var ts) ? ts : Size(mat);
            float ax = Mathf.Min(x0, x1), bx = Mathf.Max(x0, x1), az = Mathf.Min(z0, z1), bz = Mathf.Max(z0, z1);
            var a = new Vector3(ax, y, az); var b = new Vector3(ax, y, bz); var c = new Vector3(bx, y, bz); var d = new Vector3(bx, y, az);
            m.QuadUV(mat, a, b, c, d, Vector3.up, new Vector2(ax, az) / t, new Vector2(ax, bz) / t, new Vector2(bx, bz) / t, new Vector2(bx, az) / t);
        }

        private static float Size(string mat) => mat == "HarrowAsphalt" ? 3f : mat == "HarrowPavement" ? 1.8f : 1f;

        private static void Kerb(HarrowMesh m, float x0, float x1, float z, float y, int towardPavement)
        {
            float z0 = Mathf.Min(z, z + towardPavement * 0.15f), z1 = Mathf.Max(z, z + towardPavement * 0.15f);
            m.Box("HarrowPavement", new Vector3(x0, y - 0.05f, z0), new Vector3(x1, y + 0.125f, z1), bottom: false);
        }

        /// <summary>A slab block: its long face (toward the street) tiled with the atlas region, brick ends and back, a flat
        /// concrete roof with a parapet.</summary>
        private static void Block(HarrowMesh m, string fac, string region, float x0, float x1, float zFace, float zBack, float g, int storeys, float storey, bool faceNorth)
        {
            var r = Facade[region];
            float h = storeys * storey;
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / r.w));
            float mw = (x1 - x0) / nx;
            int ny = Mathf.CeilToInt(h / r.h);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float y0 = g + j * r.h, y1 = Mathf.Min(g + h, y0 + r.h);
                    float vf = (y1 - y0) / r.h;
                    bool flip = (i + j) % 2 == 1;                      // mirror alternate modules: the windows' pattern repeats less
                    float ua = flip ? r.u1 : r.u0, ub = flip ? r.u0 : r.u1;
                    float va = r.v0, vb = r.v0 + (r.v1 - r.v0) * vf;
                    float xa = x0 + i * mw, xb = xa + mw;
                    var n = faceNorth ? Vector3.forward : Vector3.back;
                    if (faceNorth)
                        m.QuadUV(fac, new Vector3(xb, y0, zFace), new Vector3(xa, y0, zFace), new Vector3(xa, y1, zFace), new Vector3(xb, y1, zFace), n,
                                 new Vector2(ua, va), new Vector2(ub, va), new Vector2(ub, vb), new Vector2(ua, vb));
                    else
                        m.QuadUV(fac, new Vector3(xa, y0, zFace), new Vector3(xb, y0, zFace), new Vector3(xb, y1, zFace), new Vector3(xa, y1, zFace), n,
                                 new Vector2(ua, va), new Vector2(ub, va), new Vector2(ub, vb), new Vector2(ua, vb));
                }
            float za = Mathf.Min(zFace, zBack), zb = Mathf.Max(zFace, zBack);
            // ends and back in brick, the roof slab, the parapet
            m.Quad("HarrowBrick", new Vector3(x0, g, zb), new Vector3(x0, g, za), new Vector3(x0, g + h, za), new Vector3(x0, g + h, zb), Vector3.left);
            m.Quad("HarrowBrick", new Vector3(x1, g, za), new Vector3(x1, g, zb), new Vector3(x1, g + h, zb), new Vector3(x1, g + h, za), Vector3.right);
            float zBackFace = faceNorth ? za : zb;
            m.Quad("HarrowBrick", new Vector3(x1, g, zBackFace), new Vector3(x0, g, zBackFace), new Vector3(x0, g + h, zBackFace), new Vector3(x1, g + h, zBackFace), faceNorth ? Vector3.back : Vector3.forward);
            m.Box("HarrowStair", new Vector3(x0 - 0.1f, g + h, za - 0.1f), new Vector3(x1 + 0.1f, g + h + 0.25f, zb + 0.1f), bottom: false);
            m.Box("HarrowStair", new Vector3(x0 - 0.1f, g + h + 0.25f, zFace - 0.15f), new Vector3(x1 + 0.1f, g + h + 1.0f, zFace + 0.15f), bottom: false);
        }

        /// <summary>A terrace of houses (10 m modules = two houses): the street face from the atlas, a pitched slate roof
        /// (dark gloss over the brick's scan), a chimney stack on each party wall.</summary>
        private static void Terrace(HarrowMesh m, string fac, float x0, float x1, float zFace, float g, bool faceSouth)
        {
            var r = Facade["terrace"];
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / r.w));
            float mw = (x1 - x0) / nx;
            float depth = 8f, h = r.h;
            float zBack = zFace + (faceSouth ? depth : -depth);
            for (int i = 0; i < nx; i++)
            {
                float xa = x0 + i * mw, xb = xa + mw;
                bool flip = i % 2 == 1;
                float ua = flip ? r.u1 : r.u0, ub = flip ? r.u0 : r.u1;
                m.QuadUV(fac, new Vector3(xa, g, zFace), new Vector3(xb, g, zFace), new Vector3(xb, g + h, zFace), new Vector3(xa, g + h, zFace), faceSouth ? Vector3.back : Vector3.forward,
                         new Vector2(ua, r.v0), new Vector2(ub, r.v0), new Vector2(ub, r.v1), new Vector2(ua, r.v1));
                // chimney stacks on the party walls
                foreach (float cx in new[] { xa, xa + mw / 2f })
                    m.Box("HarrowBrick", new Vector3(cx - 0.35f, g + h + 1.2f, zFace + (faceSouth ? 3.4f : -4.4f)), new Vector3(cx + 0.35f, g + h + 3.0f, zFace + (faceSouth ? 4.4f : -3.4f)), bottom: false);
            }
            // the roof: two slopes to a ridge 2.8 m above the gutter
            float zr = (zFace + zBack) / 2f, yr = g + h + 2.8f;
            var n1 = new Vector3(0, depth / 2f, faceSouth ? -2.8f : 2.8f).normalized;
            float slope = Mathf.Sqrt(depth * depth / 4f + 2.8f * 2.8f) / 3f;          // the slate scan tiles every 3 m
            m.QuadUV("HarrowSlate", new Vector3(x0, g + h, zFace), new Vector3(x1, g + h, zFace), new Vector3(x1, yr, zr), new Vector3(x0, yr, zr), n1,
                     new Vector2(x0 / 3f, 0f), new Vector2(x1 / 3f, 0f), new Vector2(x1 / 3f, slope), new Vector2(x0 / 3f, slope));
            m.QuadUV("HarrowSlate", new Vector3(x1, g + h, zBack), new Vector3(x0, g + h, zBack), new Vector3(x0, yr, zr), new Vector3(x1, yr, zr), new Vector3(0, n1.y, -n1.z),
                     new Vector2(x1 / 3f, 0f), new Vector2(x0 / 3f, 0f), new Vector2(x0 / 3f, slope), new Vector2(x1 / 3f, slope));
            m.Quad("HarrowBrick", new Vector3(x0, g, zBack), new Vector3(x0, g, zFace), new Vector3(x0, g + h, zFace), new Vector3(x0, g + h, zBack), Vector3.left);
            m.Quad("HarrowBrick", new Vector3(x1, g, zFace), new Vector3(x1, g, zBack), new Vector3(x1, g + h, zBack), new Vector3(x1, g + h, zFace), Vector3.right);
        }

        // ================================================================ materials

        /// <summary>Makes (or refreshes) the round-3 surface materials the builder's meshes use by name: the wall sets
        /// M_HarrowWallTiled, M_HarrowWallStripped (tools/hl/harrow_scans.py), the street M_HarrowAsphalt,
        /// M_HarrowPavement, the backdrop M_HarrowFacade / M_HarrowFacadeNight (tools/hl/harrow_backdrop.py; the night one
        /// glows in its lit windows), M_HarrowSlate (the terraces' roofs), and the two skies. The props'
        /// own M_Hw* materials come from HarrowArt.PropSets (HarrowArt.EnsureMaterials).</summary>
        public static void EnsureMaterials()
        {
            Directory.CreateDirectory(HarrowArt.MaterialFolder);
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new System.Exception("URP Lit shader not found");
            foreach (var set in new[] { "HarrowWallTiled", "HarrowWallStripped", "HarrowAsphalt", "HarrowPavement", "HarrowSlate" })
                Surface("M_" + set, set, lit, null, Color.black);
            Surface("M_HarrowFacade", "HarrowFacade", lit, null, Color.black);
            Surface("M_HarrowFacadeNight", "HarrowFacade", lit, "HarrowFacade", new Color(1f, 0.82f, 0.6f) * 1.8f);
            SkyMaterial(false); SkyMaterial(true);
            Dressing(lit);
            AssetDatabase.SaveAssets();
        }

        public const string DressingTextures = HarrowArt.TextureFolder + "/Dressing";
        public const string VariantTextures = HarrowArt.TextureFolder + "/Variants";

        /// <summary>The audit round's own surfaces (tools/hl/harrow_dressing.py, harrow_variants.py): printed things on
        /// HarrowMesh quads (the tea spill, the nurse's uniform, sheet music, contact sheets, the flag print), plain colours
        /// (china, ash, filter tips, frame wood, chrome), the outline's fresh tape, and each household's fabric and leather
        /// variants of the kit's materials (a copy with another albedo or tint).</summary>
        private static void Dressing(Shader lit)
        {
            Printed("M_HarrowSpill", "T_HarrowSpill_A", lit, blend: true);
            Printed("M_HarrowUniform", "T_HarrowUniform_A", lit, cutout: true);
            Printed("M_HarrowSheetMusic", "T_HarrowSheetMusic_A", lit);
            Printed("M_HarrowContactSheet", "T_HarrowContactSheet_A", lit, smooth: 0.55f);
            Printed("M_HarrowFlagPrint", "T_HarrowFlagPrint_A", lit, smooth: 0.6f);
            Plain("M_HarrowChina", new Color(0.93f, 0.92f, 0.88f), 0.85f, lit);
            Plain("M_HarrowAsh", new Color(0.36f, 0.35f, 0.33f), 0.05f, lit);
            Plain("M_HarrowFilter", new Color(0.78f, 0.52f, 0.25f), 0.1f, lit);
            Plain("M_HarrowFrameWood", new Color(0.16f, 0.1f, 0.06f), 0.45f, lit);
            Plain("M_HarrowChrome", new Color(0.75f, 0.75f, 0.76f), 0.85f, lit, metallic: 1f);
            Variant("M_HwBodyOutline", "Fresh", null, new Color(1.35f, 1.35f, 1.35f));
            foreach (var v in CurtainVariants) Variant("M_HwCurtain", v, $"{VariantTextures}/T_HwCurtain_{v}_A.png", null);
            foreach (var v in RugVariants) Variant("M_HwRug", v, $"{VariantTextures}/T_HwRug_{v}_A.png", null);
            foreach (var v in CushionVariants) Variant("M_PhCushion", v, $"{VariantTextures}/T_PhCushion_{v}_A.png", null);
            foreach (var kv in Leathers)
            {
                Variant("M_PhSofa", kv.Key, null, kv.Value.sofa);
                Variant("M_PhArmchair_1", kv.Key, null, kv.Value.chair);
            }
        }

        private static Material Asset(string name, Shader lit)
        {
            string path = $"{HarrowArt.MaterialFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            return m;
        }

        private static void Printed(string name, string tex, Shader lit, bool blend = false, bool cutout = false, float smooth = 0.25f)
        {
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DressingTextures}/{tex}.png");
            if (a == null) { Debug.LogWarning($"[HarrowFixtures] no {DressingTextures}/{tex}.png (run tools/hl/harrow_dressing.py)"); return; }
            var m = Asset(name, lit);
            m.SetTexture("_BaseMap", a);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", blend ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", blend ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", blend ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", blend ? 0f : 1f);
            m.SetOverrideTag("RenderType", blend ? "Transparent" : cutout ? "TransparentCutout" : "Opaque");
            if (blend) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f); m.SetFloat("_Cutoff", 0.5f);
            if (cutout) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = blend ? (int)RenderQueue.Transparent - 10 : cutout ? (int)RenderQueue.AlphaTest : -1;
            m.SetFloat("_Cull", cutout ? 0f : 2f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        private static void Plain(string name, Color c, float smooth, Shader lit, float metallic = 0f)
        {
            var m = Asset(name, lit);
            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        /// <summary>M_{base}_{variant}: a copy of a kit material with another albedo (texture) and/or base colour (tint).</summary>
        private static void Variant(string baseName, string variant, string texture, Color? tint)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{baseName}.mat");
            if (src == null) { Debug.LogWarning($"[HarrowFixtures] no {baseName} for its {variant} variant"); return; }
            Texture2D a = null;
            if (texture != null)
            {
                a = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
                if (a == null) { Debug.LogWarning($"[HarrowFixtures] no {texture} (run tools/hl/harrow_variants.py)"); return; }
            }
            string path = $"{HarrowArt.MaterialFolder}/{baseName}_{variant}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src) { name = $"{baseName}_{variant}" }; AssetDatabase.CreateAsset(m, path); }
            else { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
            m.shaderKeywords = src.shaderKeywords;
            if (a != null) m.SetTexture("_BaseMap", a);
            if (tint != null) m.SetColor("_BaseColor", tint.Value);
            EditorUtility.SetDirty(m);
        }

        private static Material Surface(string matName, string set, Shader lit, string emissionSet, Color emission)
        {
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"{HarrowArt.TextureFolder}/T_{set}_A.png");
            if (a == null) { Debug.LogWarning($"[HarrowFixtures] no T_{set}_A.png (run tools/hl/harrow_scans.py / harrow_backdrop.py)"); return null; }
            string path = $"{HarrowArt.MaterialFolder}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit) { name = matName }; AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            m.SetTexture("_BaseMap", a);
            m.SetColor("_BaseColor", Color.white);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{HarrowArt.TextureFolder}/T_{set}_N.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{HarrowArt.TextureFolder}/T_{set}_MS.png");
            if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            var e = emissionSet != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{HarrowArt.TextureFolder}/T_{emissionSet}_E.png") : null;
            if (e != null)
            {
                m.SetTexture("_EmissionMap", e); m.SetColor("_EmissionColor", emission); m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The sky as a Skybox/Panoramic material over T_HarrowSkyDay / T_HarrowSkyNight (2048 x 1024 equirect,
        /// tools/hl/harrow_sky.py): set RenderSettings.skybox to it per scene (day: Today; night: the Deadline and
        /// Tomorrow), and use it as the environment lighting source if the scene's ambient comes from the skybox.</summary>
        public static Material SkyMaterial(bool night)
        {
            string name = night ? "M_HarrowSkyNight" : "M_HarrowSkyDay";
            string path = $"{HarrowArt.MaterialFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Skybox/Panoramic");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{HarrowArt.TextureFolder}/Sky/T_HarrowSky{(night ? "Night" : "Day")}.png");
            if (shader == null || tex == null) { Debug.LogWarning("[HarrowFixtures] sky: Skybox/Panoramic or its texture missing"); return m; }
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Mapping", 1f);                 // latitude-longitude layout
            m.SetFloat("_ImageType", 0f);               // 360 degrees
            m.SetFloat("_Exposure", night ? 1.0f : 1.1f);
            m.SetFloat("_Rotation", night ? 0f : 200f); // the day's sun to the south-west: an afternoon
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
