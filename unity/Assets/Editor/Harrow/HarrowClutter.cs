using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// The small things that make Harrow Court's flats look lived in (owner review 2026-10-17: "very fake"): Poly Haven CC0
    /// ornaments, books, clocks, crockery and the like (SM_Ph*, scripts/harrow_ph_props.sh, plus the kit's scanned props in
    /// Assets/Art/Props) stood on the tops of placed furniture. Deterministic: the choice, order, spacing and small turns
    /// come from a seed made of the piece's position and model, so every rebuild puts the same things in the same places.
    /// Each item is parented to the piece it stands on (HarrowBuilder.KeepInside moves them together). Items have no
    /// colliders (the furniture's footprint box is the obstacle) and missing models are skipped.
    /// </summary>
    public static class HarrowClutter
    {
        // what stands where (composites: "Fruit" a bowl with apples, "Smokes" a cigarette packet and a lighter)
        public static readonly string[] Sideboard = { "SM_MantelClock", "SM_PhPhotoFrame", "SM_PhVase", "SM_PhElephant", "SM_PhBooks", "SM_PhCandlestick", "SM_PhVaseWhite" };
        public static readonly string[] CoffeeTable = { "Smokes", "Fruit", "SM_Spectacles", "SM_PhBasket" };
        public static readonly string[] Chest = { "SM_PhPhotoFrame", "SM_PhVaseWhite", "SM_PhElephant", "SM_PhBooks", "SM_PhAlarmClock", "SM_PhBasket" };
        public static readonly string[] Bedside = { "SM_PhAlarmClock", "SM_Spectacles" };
        public static readonly string[] Worktop = { "SM_Kettle", "SM_PhBoard", "SM_PhJug", "SM_EnamelPot", "Fruit" };
        public static readonly string[] KitchenTable = { "Fruit", "SM_PhJug", "Smokes" };

        /// <summary>Real-world size (owner audit 2026-10-17: "giant teacups"): the scanned pieces that come in larger than
        /// life, as the factor that brings them to the size they are in a 1970s home (measured on the FBX: height x width).
        /// The cream jug was 0.21 m tall and 0.28 m across, a teacup the size of a kettle.</summary>
        private static readonly Dictionary<string, float> RealSize = new Dictionary<string, float>
        {
            ["SM_PhJug"] = 0.55f,          // a cream jug 0.12 m tall
            ["SM_PhVase"] = 0.7f,          // 0.34 m on a sideboard
            ["SM_PhVaseWhite"] = 0.8f,     // 0.27 m
            ["SM_PhAlarmClock"] = 0.8f,    // a wind-up clock 0.14 m
            ["SM_PhApple"] = 0.82f,        // 70 mm apples
            ["SM_PhBasket"] = 0.7f,        // a 0.28 m sewing basket
            ["SM_PhBowl"] = 0.9f,          // a 0.23 m fruit bowl
        };

        /// <summary>The scale a clutter model is put at (1 unless it is larger than life).</summary>
        public static float Scale(string model) => RealSize.TryGetValue(model, out var s) ? s : 1f;

        /// <summary>Stable FNV-1a hash (string.GetHashCode differs between runtimes).</summary>
        private static int Seed(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                return (int)(h & 0x7fffffff);
            }
        }

        private static System.Random Rng(GameObject under, string salt)
        {
            var p = under.transform.position;
            // the flat's id in the seed too: G1, 1A and 2A (and 1C, 2D, 3D) share a plan, not their things
            string room = HarrowProps.CurrentRoom != null ? HarrowProps.CurrentRoom.Id : "";
            return new System.Random(Seed($"{under.name}|{p.x:0.00}|{p.y:0.00}|{p.z:0.00}|{room}|{salt}"));
        }

        private static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>LOD0 world bounds of a placed piece, with everything parented to it (lamps, clutter).</summary>
        public static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(x => !x.name.Contains("_LOD1") && !x.name.Contains("_LOD2") && !x.name.Contains("_LOD3")).ToList();
            if (rs.Count == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var x in rs) b.Encapsulate(x.bounds);
            return b;
        }

        /// <summary>LOD0 world bounds of the piece itself, without the models stood on it (owner capture 2026-10-17: the
        /// sideboard's ornaments floated at the height of its lamp's shade, because the lamp was counted as its top).</summary>
        public static Bounds OwnBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(x => !x.name.Contains("_LOD1") && !x.name.Contains("_LOD2") && !x.name.Contains("_LOD3") && Own(go, x.transform)).ToList();
            if (rs.Count == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var x in rs) b.Encapsulate(x.bounds);
            return b;
        }

        /// <summary>Is this renderer part of the piece, not of another placed model parented to it?</summary>
        private static bool Own(GameObject root, Transform t)
        {
            for (var p = t; p != null && p != root.transform; p = p.parent)
                if (HarrowProps.Placed.Contains(p.gameObject)) return false;
            return true;
        }

        /// <summary>Width (along the surface) of an item or composite at its real size; 0 when its model is missing.</summary>
        private static float Width(string item)
        {
            switch (item)
            {
                case "Fruit": return HarrowProps.Load("SM_PhBowl") != null ? Footprint("SM_PhBowl") : 0f;
                case "Smokes": return HarrowProps.Load("SM_PhCigarettes") != null ? 0.17f : 0f;
                default: return HarrowProps.Load(item) != null ? Footprint(item) : 0f;
            }
        }

        private static float Footprint(string model)
        {
            var s = HarrowProps.LocalBounds(model).size * Scale(model);
            return Mathf.Max(s.x, s.z * 0.8f);
        }

        // ---------------------------------------------------------------- one of each per room, never on a story prop

        /// <summary>What each room already has on its surfaces (key: the level's root and the room), so a kitchen gets one
        /// kettle, not one per base unit (owner capture 2026-10-17: three identical kettles side by side in 2B).</summary>
        private static readonly Dictionary<string, HashSet<string>> Used = new Dictionary<string, HashSet<string>>();

        private static HashSet<string> UsedIn()
        {
            if (Used.Count > 4000) Used.Clear();
            string key = (HarrowProps.Parent != null ? HarrowProps.Parent.GetInstanceID() : 0) + "|" + (HarrowProps.CurrentRoom != null ? HarrowProps.CurrentRoom.Id : "?");
            if (!Used.TryGetValue(key, out var set)) Used[key] = set = new HashSet<string>();
            return set;
        }

        /// <summary>Story props put after the furniture (HarrowScene.Kitchen2B; the case's clocks): clutter keeps off their
        /// models and their places. 2B's kitchen: the kettle under the clock and the knife block (18.7, 10.92) and
        /// (18.25, 11.08), the pot on the cold cooker, the tea service on the table.</summary>
        private static readonly Dictionary<string, (string[] models, Vector2[] spots)> Story = new Dictionary<string, (string[], Vector2[])>
        {
            ["room.2b_kitchen"] = (new[] { "SM_Kettle", "SM_EnamelPot", "SM_HwKnifeBlock" }, new[] { new Vector2(18.7f, 10.92f), new Vector2(18.25f, 11.08f) }),
        };

        /// <summary>Rooms where the case puts a mantel, carriage or piano clock (data/scenarios: fixtures of kind clock): no
        /// second clock from the clutter.</summary>
        private static HashSet<string> _clockRooms;

        private static HashSet<string> ClockRooms()
        {
            if (_clockRooms != null) return _clockRooms;
            _clockRooms = new HashSet<string>();
            try
            {
                var content = HollowLaws.Game.Sim.SimContent.Load();
                foreach (var c in content.Scenarios.Values)
                    foreach (var f in c.Stages?.Tomorrow?.Fixtures ?? new List<HollowLaws.Sim.Data.FixtureDef>())
                    {
                        string nm = (f.Name ?? "").ToLowerInvariant();
                        if (f.Kind == "clock" && (nm.Contains("mantel") || nm.Contains("carriage") || nm.Contains("piano"))) _clockRooms.Add(f.Room);
                    }
            }
            catch (System.Exception e) { Debug.LogWarning("[HarrowClutter] case clocks not read: " + e.Message); }
            return _clockRooms;
        }

        private static bool Forbidden(string item, string roomId)
        {
            if (roomId == null) return false;
            if (Story.TryGetValue(roomId, out var s) && s.models.Contains(item)) return true;
            return item == "SM_MantelClock" && ClockRooms().Contains(roomId);
        }

        private const float MinGap = 0.06f;

        /// <summary>A few items from <paramref name="pool"/> along the top of <paramref name="under"/> (a piece whose front
        /// faces <paramref name="inward"/>), kept <paramref name="reserveRight"/> / <paramref name="reserveLeft"/> metres clear
        /// of its right / left end as the room sees it (a lamp stands there). The top is the piece's own highest point (not
        /// its lamp's). Each item at most once per room, at its real size, at least 6 cm apart, never on a story prop's place;
        /// on 2B's kitchen table (the tea service) nothing.</summary>
        public static void On(GameObject under, Vector3 inward, string[] pool, int count, float reserveRight = 0f, float reserveLeft = 0f, float topOverride = -1f)
        {
            if (under == null || count <= 0) return;
            string roomId = HarrowProps.CurrentRoom?.Id;
            if (roomId == "room.2b_kitchen" && under.name.StartsWith("SM_HwKitchenTable")) return;
            var used = UsedIn();
            var rng = Rng(under, string.Join(",", pool));
            var b = OwnBounds(under);
            var along = Quaternion.Euler(0, HarrowProps.Yaw(inward), 0) * Vector3.right;      // the room's left-to-right on the piece
            bool alongX = Mathf.Abs(along.x) > 0.5f;
            float len = alongX ? b.size.x : b.size.z, deep = alongX ? b.size.z : b.size.x;
            float top = topOverride >= 0f ? topOverride : b.max.y;
            const float margin = 0.05f;
            // the piece's right end, as the room sees it, is along +; reserve from each end
            float lo = -len / 2f + margin + reserveLeft, hi = len / 2f - margin - reserveRight;
            if (hi - lo < 0.08f) return;
            // pick: what the room has not got yet, shuffled; first-fit until count or no space
            var order = pool.Where(it => !used.Contains(it) && !Forbidden(it, roomId)).OrderBy(_ => rng.Next()).ToList();
            var chosen = new List<(string item, float w)>();
            float usedLen = 0f;
            foreach (var it in order)
            {
                if (chosen.Count >= count) break;
                float w = Width(it);
                if (w <= 0f || w > deep + 0.02f || usedLen + w + MinGap * (chosen.Count + 2) > hi - lo) continue;
                chosen.Add((it, w));
                usedLen += w;
            }
            if (chosen.Count == 0) return;
            // spacing: at least MinGap between things, the rest of the length shared out with random weights (things are
            // not set out with a ruler)
            float free = (hi - lo) - usedLen - MinGap * (chosen.Count + 1);
            var weights = Enumerable.Range(0, chosen.Count + 1).Select(_ => Range(rng, 0.4f, 1.6f)).ToArray();
            float wsum = weights.Sum();
            var centre = new Vector3(b.center.x, 0f, b.center.z);
            var spots = roomId != null && Story.TryGetValue(roomId, out var st) ? st.spots : new Vector2[0];
            float cursor = lo;
            for (int i = 0; i < chosen.Count; i++)
            {
                cursor += MinGap + free * weights[i] / wsum;
                float t = cursor + chosen[i].w / 2f;
                cursor += chosen[i].w;
                float back = Mathf.Max(0f, deep / 2f - margin - chosen[i].w / 2f) * Range(rng, 0.2f, 0.9f);    // toward the wall
                var p = centre + along * t - inward * back;
                if (spots.Any(s => Vector2.Distance(s, new Vector2(p.x, p.z)) < chosen[i].w / 2f + 0.14f)) continue;   // a story prop stands there
                float yaw = HarrowProps.Yaw(inward) + Range(rng, -22f, 22f);
                Item(chosen[i].item, p, top, yaw, along, rng, under.transform);
                used.Add(chosen[i].item);
            }
        }

        private static void Item(string item, Vector3 p, float y, float yaw, Vector3 along, System.Random rng, Transform under)
        {
            switch (item)
            {
                case "Fruit":
                {
                    float bs = Scale("SM_PhBowl");
                    Attach(HarrowProps.Put("SM_PhBowl", p.x, p.z, y, yaw, bs), under);
                    if (HarrowProps.Load("SM_PhApple") == null) return;
                    float r = HarrowProps.LocalBounds("SM_PhBowl").size.x * bs * 0.17f;
                    float lift = HarrowProps.LocalBounds("SM_PhBowl").size.y * bs * 0.3f;
                    int n = 2 + rng.Next(2);
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k * 360f / n + Range(rng, -20f, 20f)) * Mathf.Deg2Rad;
                        var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        Attach(HarrowProps.Put("SM_PhApple", q.x, q.z, y + lift + (k == n - 1 && n == 3 ? 0.03f : 0f), Range(rng, 0f, 360f), Scale("SM_PhApple")), under);
                    }
                    return;
                }
                case "Smokes":
                {
                    var a = p - along * 0.04f;
                    Attach(HarrowProps.Put("SM_PhCigarettes", a.x, a.z, y, yaw), under);
                    var l = p + along * 0.06f;
                    if (HarrowProps.Load("SM_PhLighter") != null) Attach(HarrowProps.Put("SM_PhLighter", l.x, l.z, y, yaw + Range(rng, 30f, 80f)), under);
                    return;
                }
                default:
                    Attach(HarrowProps.Put(item, p.x, p.z, y, yaw, Scale(item)), under);
                    return;
            }
        }

        private static void Attach(GameObject go, Transform under)
        {
            if (go == null) return;
            go.transform.SetParent(under, true);
            HarrowProps.PlacedIn.Remove(go);          // it moves with the piece it stands on
        }

        /// <summary>Two throw cushions on a sofa, one at each end, leaning back against it (the scanned cushion is modelled
        /// leaning back). <paramref name="seat"/> is the seat's height as a fraction of the model's height,
        /// <paramref name="towardBack"/> how far behind the sofa's centre the cushion's centre sits (fraction of its depth),
        /// <paramref name="arm"/> the arm's width as a fraction of its length.</summary>
        public static void Cushions(GameObject sofa, Vector3 inward, float seat, float towardBack, float arm)
        {
            const string cushion = "SM_PhCushion";
            if (sofa == null || HarrowProps.Load(cushion) == null) return;
            var rng = Rng(sofa, cushion);
            var b = OwnBounds(sofa);
            var along = Quaternion.Euler(0, HarrowProps.Yaw(inward), 0) * Vector3.right;
            bool alongX = Mathf.Abs(along.x) > 0.5f;
            float len = alongX ? b.size.x : b.size.z, deep = alongX ? b.size.z : b.size.x;
            var cb = HarrowProps.LocalBounds(cushion).size;
            var centre = new Vector3(b.center.x, 0f, b.center.z);
            foreach (int side in new[] { -1, 1 })
            {
                if (side < 0 && rng.NextDouble() < 0.25) continue;       // some homes have one
                float t = side * (len / 2f - len * arm - cb.x / 2f - 0.02f);
                float back = deep * towardBack;
                var p = centre + along * t - inward * back;
                var go = HarrowProps.Put(cushion, p.x, p.z, b.min.y + b.size.y * seat, HarrowProps.Yaw(inward) - side * Range(rng, 8f, 20f));
                if (go == null) continue;
                go.transform.RotateAround(new Vector3(p.x, b.min.y + b.size.y * seat, p.z), along, Range(rng, 0f, 5f));   // a little further back
                Attach(go, sofa.transform);
            }
        }

        /// <summary>A mousetrap set on the floor beside a kitchen run's end (some kitchens).</summary>
        public static void Mousetrap(Vector3 at, float y0, float yaw, string salt)
        {
            if (HarrowProps.Load("SM_PhMousetrap") == null) return;
            var rng = new System.Random(Seed(salt + $"{at.x:0.00}|{at.z:0.00}"));
            if (rng.NextDouble() < 0.4) return;
            HarrowProps.Put("SM_PhMousetrap", at.x, at.z, y0, yaw + Range(rng, -30f, 30f));
        }
    }
}
