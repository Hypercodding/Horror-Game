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
                case "Basin": return Fit("SM_HwBasin", rect, y0, inward) != null;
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
            var b = HarrowClutter.WorldBounds(host);
            var rot = Quaternion.Euler(0, host.transform.eulerAngles.y, 0);
            var p = b.center + rot * new Vector3(offset.x, 0, offset.y);
            var go = HarrowProps.Put(model, p.x, p.z, b.max.y, host.transform.eulerAngles.y + yawExtra);
            if (go != null) { go.transform.SetParent(host.transform, true); HarrowProps.PlacedIn.Remove(go); }
            return go;
        }

        private static Vector3 Into(Room r, float x, float z) => HarrowWalls.InwardAt(r, x, z);

        // ================================================================ bathrooms

        /// <summary>A bathroom's fixtures beyond the catalogue's bath and basin (call for every room whose kind is "bath",
        /// Today and Tomorrow): the close-coupled WC (door-wall corner first, else a side wall), the mirror cabinet over
        /// the basin at 1.35 m, a towel on its rail at 1.0 m, the bath mat in front of the bath. 1B (renovation): the WC
        /// only.</summary>
        public static void Bathroom(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
            var p = new Plan(r, y0);
            var door = r.Doors.FirstOrDefault();
            Vector2? nearDoor = null;
            Vector3 doorWall = Vector3.forward;
            if (door != null)
            {
                var dp = door.PointIn(r);
                nearDoor = new Vector2(dp.X, dp.Y);
                doorWall = Into(r, dp.X, dp.Y);
            }
            // the WC: in a corner of the door's wall (behind the door's swing), else the nearest free side wall
            PlaceAnywhere(p, "SM_HwWC", "WC", new[] { doorWall, Quaternion.Euler(0, 90, 0) * doorWall, Quaternion.Euler(0, -90, 0) * doorWall }, nearDoor);
            if (Flat(r) == "1b") { End(); return; }
            var basin = Find(r, "SM_HwBasin");
            if (basin != null)
            {
                var bb = HarrowClutter.WorldBounds(basin);
                var inw = HarrowProps.Inward(r, Rect.MinMaxRect(bb.min.x, bb.min.z, bb.max.x, bb.max.z));
                OnWall(r, "SM_HwMirrorCabinet", inw, Mathf.Abs(inw.z) > 0.5f ? bb.center.x : bb.center.z, 1.33f, y0);
            }
            var bath = Find(r, "SM_HwBath", "SM_Bathtub");
            if (bath != null)
            {
                var b = HarrowClutter.WorldBounds(bath);
                var inw = HarrowProps.Inward(r, Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                // the towel rail on the bath's wall, past its tap end when there is wall, else beside the bath
                float along = Mathf.Abs(inw.z) > 0.5f ? b.max.x + 0.35f : b.max.z + 0.35f;
                if (OnWall(r, "SM_HwTowelRail", inw, along, 0.45f, y0) == null)
                    OnWall(r, "SM_HwTowelRail", Quaternion.Euler(0, 90, 0) * inw, Mathf.Abs(inw.z) > 0.5f ? b.center.z : b.center.x, 0.45f, y0);
                var front = new Vector3(b.center.x, 0, b.center.z) + inw * (Mathf.Abs(inw.z) > 0.5f ? b.extents.z : b.extents.x) + inw * 0.3f;
                if (Has("SM_HwBathMat")) HarrowProps.Put("SM_HwBathMat", front.x, front.z, y0, HarrowProps.Yaw(inw) + 3f);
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

        /// <summary>The basement laundry's extras (room.laundry): a line of washing across the room under the ceiling, the
        /// twin tub by the Belfast sink, a slatted bench, caged bulkheads (lit when the basement lights are on).</summary>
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
                // across the room's long axis, through its middle, its rods at the ceiling (2.75 m)
                var lb = HarrowProps.LocalBounds("SM_HwClothesLine");
                bool alongX = r.W >= r.D;
                float yaw = alongX ? 0f : 90f;
                var c = new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f - (alongX ? 0.4f : 0f));
                HarrowProps.Put("SM_HwClothesLine", c.x, c.y, y0 + HarrowGeometry.Clear(r) - lb.size.y, yaw);
            }
            Bulkheads(r, y0, lit, 2);
            End();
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
        /// HarrowScene.Dress): one kitchen chair tipped over by the table, the tape outline on the open floor, the cup and
        /// saucer and the opened pint on the table, black fingerprint powder on the table and the worktop, the officer's
        /// pocket book, numbered markers 1-6 (1 cup, 2 milk, 3 kettle, 4 knife block, 5 by the outline, 6 the dumbwaiter
        /// hatch). Tasteful: no blood. The overturned chair is the kit's SM_KitchenChair (Poly Haven) turned on its side.</summary>
        public static void CrimeScene(Room kitchen, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(kitchen, parent, statics);
            var r = kitchen;
            var p = new Plan(r, y0);
            var table = Find(r, "SM_HwKitchenTable");
            float tableTop = y0 + 0.742f;
            Vector3 tc = new Vector3(r.X + 0.6f, 0, r.Y + 0.5f);
            if (table != null) { var tb = HarrowClutter.WorldBounds(table); tableTop = tb.max.y; tc = new Vector3(tb.center.x, 0, tb.center.z); }
            // the chair she knocked over: the table's nearest kitchen chair, laid on its side
            var chair = HarrowProps.Placed.Where(g => g != null && g.name.StartsWith("SM_KitchenChair"))
                .OrderBy(g => Vector3.Distance(new Vector3(g.transform.position.x, 0, g.transform.position.z), tc)).FirstOrDefault();
            if (chair != null && Vector3.Distance(new Vector3(chair.transform.position.x, 0, chair.transform.position.z), tc) < 1.5f)
            {
                var side = chair.transform.rotation * Vector3.forward;
                chair.transform.rotation = Quaternion.AngleAxis(84f, side) * chair.transform.rotation * Quaternion.Euler(0, 25f, 0);
                var cb = HarrowClutter.WorldBounds(chair);
                chair.transform.position += Vector3.up * (y0 - cb.min.y) + (new Vector3(cb.center.x, 0, cb.center.z) - tc).normalized * 0.25f;
                chair.name = "SM_KitchenChair_Overturned";
            }
            // the outline on the clearest floor: the middle of the room's free floor, nearest the table and the cooker
            if (Has("SM_HwBodyOutline"))
            {
                var ob = HarrowProps.LocalBounds("SM_HwBodyOutline");
                var mid = new Vector2(r.X + r.W / 2f, r.Y + r.D / 2f);
                Vector2? best = null; float bestD = float.MaxValue; float bestYaw = 0f;
                foreach (float yaw in new[] { 8f, -12f, 95f, 80f })
                    for (float dx = -1.0f; dx <= 1.0f; dx += 0.1f)
                        for (float dz = -0.8f; dz <= 0.8f; dz += 0.1f)
                        {
                            var c = mid + new Vector2(dx, dz);
                            bool turned = Mathf.Abs(yaw) > 45f;
                            float w = (turned ? ob.size.z : ob.size.x) + 0.1f, d = (turned ? ob.size.x : ob.size.z) + 0.1f;
                            var f = new Rect(c.x - w / 2f, c.y - d / 2f, w, d);
                            if (f.xMin < p.X0 + 0.15f || f.xMax > p.X1 - 0.15f || f.yMin < p.Z0 + 0.15f || f.yMax > p.Z1 - 0.15f) continue;
                            if (p.Taken.Any(t => t.Overlaps(f))) continue;
                            float dist = Vector2.Distance(c, new Vector2(tc.x, tc.z)) * 0.6f + Vector2.Distance(c, mid);
                            if (dist < bestD) { bestD = dist; best = c; bestYaw = yaw; }
                        }
                if (best != null)
                {
                    var go = HarrowProps.Put("SM_HwBodyOutline", best.Value.x, best.Value.y, y0 + 0.001f, bestYaw);
                    if (go != null) foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
                    var head = Quaternion.Euler(0, bestYaw, 0) * Vector3.left * (ob.size.x / 2f + 0.15f);
                    Marker(5, new Vector3(best.Value.x, 0, best.Value.y) + head + Vector3.forward * 0.1f, y0, bestYaw + 30f);
                }
                else Debug.Log("[HarrowFixtures] no clear floor for the outline in " + r.Id);
            }
            // on the table: the cup (marker 1), the pint (2), powder, the pocket book
            var onTable = tc + Vector3.up * tableTop;
            Small("SM_HwCupSaucer", onTable + new Vector3(0.18f, 0, -0.12f), 20f);
            Marker(1, onTable + new Vector3(0.3f, 0, -0.25f), tableTop - y0 + y0, 200f);
            Small("SM_HwMilkBottle", onTable + new Vector3(-0.2f, 0, 0.1f), 0f);
            Marker(2, onTable + new Vector3(-0.32f, 0, 0.24f), tableTop, 160f);
            Decal(onTable + new Vector3(0.12f, 0, -0.05f), 15f);
            Small("SM_HwPocketBook", onTable + new Vector3(-0.28f, 0, -0.22f), -35f);
            // on the worktop: the kettle and the knife block are HarrowScene's (18.7, 10.92) and (18.25, 11.08) for 2B
            float work = y0 + 0.905f;
            var kettle = HarrowProps.Placed.FirstOrDefault(g => g != null && g.name.StartsWith("SM_Kettle") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)) && Mathf.Abs(g.transform.position.y - work) < 0.2f);
            var knives = HarrowProps.Placed.FirstOrDefault(g => g != null && g.name.StartsWith("SM_HwKnifeBlock") && r.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, r.Floor)));
            if (kettle != null) { Marker(3, kettle.transform.position + new Vector3(-0.16f, 0, -0.12f), work, 180f); Decal(kettle.transform.position + new Vector3(0.05f, 0, -0.18f), -10f, work); }
            if (knives != null) Marker(4, knives.transform.position + new Vector3(0.14f, 0, -0.16f), work, 170f);
            // the dumbwaiter hatch's floor (6)
            if (HarrowWalls.Map != null)
                foreach (var link in HarrowWalls.Map.Links.Where(l => l.Kind == "dumbwaiter"))
                    foreach (var n in link.Nodes.Where(n => n.Room == r))
                    {
                        var inw = Into(r, n.Pos.X, n.Pos.Y);
                        Marker(6, new Vector3(n.Pos.X, 0, n.Pos.Y) + inw * 0.45f + Vector3.forward * 0.2f, y0, HarrowProps.Yaw(inw) + 10f);
                    }
            End();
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

        /// <summary>Each household's signature things (call for every room of flats 1A, 2A, 2B, 3D, G1 and room.lobby, both
        /// states): 1A Mrs Rook: the stool by her front door's peephole, doilies under her ornaments, her pill box by her
        /// chair; 2A Mr Hurst: the piano comes from Dress (Piano); 2B the Vales: the wedding photograph on the living room's
        /// sideboard (or the bedroom's dressing table), Eric's work boots in the hall; 3D Harker: his camera on the living
        /// room's low furniture, the pin board of contact sheets on a clear wall at 1.15 m; G1 / lobby Ade: his cap on the
        /// porter's desk, the key board on the lobby wall behind the desk.</summary>
        public static void Household(Room r, float y0, Transform parent, List<GameObject> statics)
        {
            Begin(r, parent, statics);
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
            else if (flat == "1a" && kind == "hall")
            {
                // the stool beside the front door, against the wall, out of the swing: she stands on it to see out
                var front = r.Doors.FirstOrDefault(d => d.Id.EndsWith("_front"));
                if (front != null && Has("SM_PhStool"))
                {
                    var dp = front.PointIn(r);
                    PlaceAnywhere(p, "SM_PhStool", "Stool", null, new Vector2(dp.X, dp.Y));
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
            else if (flat == "2b" && kind == "hall")
            {
                var front = r.Doors.FirstOrDefault(d => d.Id.EndsWith("_front"));
                if (front != null && Has("SM_HwWorkBoots"))
                {
                    var dp = front.PointIn(r);
                    var b = HarrowProps.LocalBounds("SM_HwWorkBoots");
                    var s = p.Spot(b.size.x + 0.05f, b.size.z + 0.05f, null, new Vector2(dp.X, dp.Y));
                    if (s != null) Place(p, "SM_HwWorkBoots", s.Value, "Boots", 1f, 90f);
                }
            }
            else if (flat == "3d" && kind == "living")
            {
                var host = Find(r, "SM_PhCoffeeTable", "SM_HwCoffeeTable", "SM_PhSideboard", "SM_HwSideboard");
                if (host != null) OnTop(host, "SM_HwCamera35", new Vector2(-0.2f, 0.0f), 30f);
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
            End();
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
            AssetDatabase.SaveAssets();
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
