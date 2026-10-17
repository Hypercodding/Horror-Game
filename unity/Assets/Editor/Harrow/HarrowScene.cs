using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Story;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court's story dressing and light probes (Tomorrow's Files P6): flat 2B's kitchen as the case needs it (the
    /// kettle by the clock, the knife block one short, the tea service on the table, a pot on the cold cooker, the
    /// dumbwaiter hatch's frame), the case's fixtures as real objects (the stopped clocks at 11:20, the ticking one in
    /// Mrs Rook's hall, the hall mirrors, the darkroom safelight: data/scenarios/case1_kitchen_2b.yaml), and a light
    /// probe grid in every open room so moving things (people, the Echo, props you pick up) take the baked light.
    /// Positions are the data's; presentation only.
    /// </summary>
    public static class HarrowScene
    {
        private const string Case = "scenario.case1_kitchen_2b";

        public static GameObject PutAt(string model, Vector3 pos, float yaw, Transform parent, List<GameObject> statics, string name = null)
        {
            var prefab = HarrowProps.Load(model);
            if (prefab == null) { Debug.Log("[Harrow] no model " + model); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw + (HarrowProps.FacesPlusZ(model) ? 180f : 0f), 0));
            if (name != null) go.name = name;
            statics?.Add(go);
            if (model == "SM_HwCurtain") HarrowProps.Placed.Add(go);     // cloth hanging in a window bay: probe-lit, as the furniture
            return go;
        }

        /// <summary>Into the room from the wall nearest a point (as EchoKit.Inward).</summary>
        private static Vector3 Inward(Room r, float x, float y)
        {
            float dW = x - r.X, dE = r.X + r.W - x, dS = y - r.Y, dN = r.Y + r.D - y;
            float m = Mathf.Min(Mathf.Min(dW, dE), Mathf.Min(dS, dN));
            return m == dN ? Vector3.back : m == dS ? Vector3.forward : m == dE ? Vector3.left : Vector3.right;
        }

        /// <summary>The point on the wall face nearest (x, y): partitions 0.07 m, the outside walls are built outward.</summary>
        private static Vector3 OnWall(Room r, float x, float y, float height)
        {
            var inward = Inward(r, x, y);
            float t = HarrowGeometry.Partition / 2f;
            if (inward == Vector3.back) y = r.Y + r.D - t;
            else if (inward == Vector3.forward) y = r.Y + t;
            else if (inward == Vector3.left) x = r.X + r.W - t;
            else x = r.X + t;
            return new Vector3(x, HarrowGeometry.Base(r.Floor) + height, y);
        }

        public static void Dress(WorldMap map, int floor, string state, Transform parent, List<GameObject> statics, HarrowGeometry.Shell shell = null)
        {
            HarrowProps.Parent = parent;
            HarrowProps.Statics = statics;
            bool tomorrow = state == "tomorrow";
            if (floor == 3) Kitchen2B(map, tomorrow, parent, statics);
            Fixtures(map, floor, tomorrow, parent, statics);
            if (shell != null) Curtains(map, shell, parent, statics);
            Living(map, floor, parent, statics);
        }

        private static string Kind(Room r) { var id = r.Id.Substring(5); return id.Contains('_') ? id.Substring(id.LastIndexOf('_') + 1) : id; }

        /// <summary>A pair of floor-length curtains at every living-room and bedroom window, drawn back to the sides.</summary>
        private static void Curtains(WorldMap map, HarrowGeometry.Shell shell, Transform parent, List<GameObject> statics)
        {
            foreach (var w in shell.Windows)
            {
                if (!map.TryRoom(w.RoomId, out var r)) continue;
                string k = Kind(r);
                if (k != "living" && k != "bedroom" && k != "lounge") continue;
                var inside = w.Pos - w.Out * HarrowGeometry.Outer;
                var side = Vector3.Cross(Vector3.up, w.Out).normalized;
                float yaw = HarrowProps.Yaw(-w.Out);
                foreach (int sgn in new[] { -1, 1 })
                {
                    var p = inside + side * (0.62f * sgn);
                    p.y = HarrowGeometry.Base(r.Floor);
                    PutAt("SM_HwCurtain", p, yaw, parent, statics);
                }
            }
        }

        /// <summary>Living rooms: a worn rug in the middle, two family photographs on an inside wall.</summary>
        private static void Living(WorldMap map, int floor, Transform parent, List<GameObject> statics)
        {
            foreach (var r in map.Rooms.Where(r => r.Floor == floor && !HarrowGeometry.IsShut(r) && !HarrowGeometry.IsCore(r)))
            {
                string k = Kind(r);
                if (k != "living" && k != "lounge") continue;
                float y0 = HarrowGeometry.Base(r.Floor);
                var c = r.Center;
                HarrowProps.Put("SM_HwRug", c.X, c.Y, y0, r.D > r.W ? 0f : 90f);
                // photographs on the wall facing the corridor side (the flat's inside wall), at 1.5 m
                bool northInside = r.Y + r.D < HarrowGeometry.D - HarrowGeometry.Outer - 0.05f;
                float wy = northInside ? r.Y + r.D - HarrowGeometry.Partition / 2f : r.Y + HarrowGeometry.Partition / 2f;
                var inward = northInside ? Vector3.back : Vector3.forward;
                var spot = HarrowWalls.Clear(r, inward, c.X, 0.5f);         // the pair, clear of doors and windows
                if (spot != null)
                    foreach (var (dx, h) in new[] { (-0.25f, 1.45f), (0.22f, 1.55f) })
                        PutAt("SM_HwPhotoFrame", new Vector3(spot.Value + dx, y0 + h, wy), HarrowProps.Yaw(inward), parent, statics);
            }
        }

        private static void Kitchen2B(WorldMap map, bool tomorrow, Transform parent, List<GameObject> statics)
        {
            var k = map.Room("room.2b_kitchen");
            float y0 = HarrowGeometry.Base(k.Floor);
            float work = y0 + 0.9f;
            // on the worktop under the clock: the kettle (where its click comes from) and the knife block, one short
            HarrowProps.Put("SM_Kettle", 18.7f, 10.92f, work, 200f);
            HarrowProps.Put("SM_HwKnifeBlock", 18.25f, 11.08f, work, 180f + 12f);
            // the pot left on the cold cooker
            var cooker = statics.FirstOrDefault(g => g != null && g.name.StartsWith("SM_HwCooker") && Mathf.Abs(g.transform.position.y - y0) < 0.5f
                                                    && k.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, k.Floor)));
            if (cooker != null)
            {
                var top = cooker.transform.position + cooker.transform.rotation * new Vector3(0.12f, 0, 0.42f);
                HarrowProps.Put("SM_EnamelPot", top.x, top.z, y0 + 0.935f, 30f);
            }
            // the tea service on the table (the almond cup is a clue the Story places)
            var table = statics.FirstOrDefault(g => g != null && g.name.StartsWith("SM_HwKitchenTable") && Mathf.Abs(g.transform.position.y - y0) < 0.5f
                                                   && k.Contains(new HollowLaws.Sim.Core.Vec2(g.transform.position.x, g.transform.position.z, k.Floor)));
            if (table != null)
            {
                var c = table.GetComponentsInChildren<Renderer>().Select(rr => rr.bounds.center).FirstOrDefault();
                HarrowProps.Put("SM_TeaSet", c.x, c.z, y0 + 0.742f, 15f, 0.6f);
            }
            // the dumbwaiter hatch's frame round the opening in the west wall (the hatch itself: HarrowDressing.Hatches)
            foreach (var link in map.Links.Where(l => l.Kind == "dumbwaiter"))
                foreach (var n in link.Nodes.Where(n => n.Room == k))
                {
                    var pos = OnWall(k, n.Pos.X, n.Pos.Y, 0.54f);
                    PutAt("SM_HwHatchFrame", pos, HarrowProps.Yaw(Inward(k, n.Pos.X, n.Pos.Y)), parent, statics, "HatchFrame_2b_kitchen");
                }
        }

        private static CaseDef _case;

        private static void Fixtures(WorldMap map, int floor, bool tomorrow, Transform parent, List<GameObject> statics)
        {
            if (_case == null)
            {
                var content = SimContent.Load();
                content.Scenarios.TryGetValue(Case, out _case);
                if (_case == null) _case = content.Scenarios.Values.FirstOrDefault(c => c.Map == HarrowBuilder.MapId);
                if (_case == null) { Debug.LogWarning("[Harrow] no case for the fixtures"); return; }
            }
            foreach (var f in _case.Stages.Tomorrow.Fixtures)
            {
                if (!map.TryRoom(f.Room, out var r) || r.Floor != floor) continue;
                float x = f.Pos != null && f.Pos.Count >= 2 ? f.Pos[0] : r.X + r.W / 2f;
                float y = f.Pos != null && f.Pos.Count >= 2 ? f.Pos[1] : r.Y + r.D - 0.1f;
                // wall-hung fixtures hang on solid wall, never across a door or a window (owner play test 2026-10-17)
                if (f.Kind == "mirror" || f.Kind == "clock")
                {
                    var wi = HarrowWalls.InwardAt(r, x, y);
                    bool alongX = Mathf.Abs(wi.z) > 0.5f;
                    var a = HarrowWalls.Clear(r, wi, alongX ? x : y, f.Kind == "mirror" ? 0.45f : 0.2f);
                    if (a == null) { Debug.Log($"[Harrow] no clear wall for {f.Id} in {r.Id}"); continue; }
                    if (alongX) x = a.Value; else y = a.Value;
                }
                var inward = Inward(r, x, y);
                float yaw = HarrowProps.Yaw(inward);
                string name = "FixtureArt_" + f.Id;
                switch (f.Kind)
                {
                    case "clock":
                        string nm = (f.Name ?? "").ToLowerInvariant();
                        bool mantel = nm.Contains("mantel") || nm.Contains("carriage") || nm.Contains("piano");
                        if (mantel)
                        {
                            var p = OnWall(r, x, y, 0f) + inward * 0.28f;
                            var stand = HarrowProps.Put("SM_SideTable", p.x, p.z, p.y, yaw);
                            float top = stand != null ? p.y + HarrowProps.LocalBounds("SM_SideTable").size.y : p.y + 0.55f;
                            Tag(HarrowProps.Put("SM_MantelClock", p.x, p.z, top, yaw, 1f, name), f.Id, null);
                        }
                        else if (f.Ticking)
                            Tag(PutAt("SM_WallClock", OnWall(r, x, y, 1.95f) + inward * 0.005f, yaw, parent, statics, name), f.Id, null);
                        else
                            Tag(PutAt("SM_HwKitchenClock", OnWall(r, x, y, 2.06f), yaw, parent, statics, name), f.Id, null);
                        break;
                    case "mirror":
                        var mp = OnWall(r, x, y, 1.45f);
                        var b = HarrowProps.Load("SM_Mirror") != null ? HarrowProps.LocalBounds("SM_Mirror") : new Bounds();
                        Tag(HarrowProps.Put("SM_Mirror", mp.x + inward.x * b.extents.z, mp.z + inward.z * b.extents.z, mp.y - b.extents.y, yaw, 1f, name), f.Id, null);
                        break;
                    case "safelight":
                        // on the wall whose middle is furthest from the room's doors (never on the door)
                        var mids = new[] { new Vector2(r.X + r.W / 2f, r.Y + r.D), new Vector2(r.X + r.W / 2f, r.Y), new Vector2(r.X, r.Y + r.D / 2f), new Vector2(r.X + r.W, r.Y + r.D / 2f) };
                        var best = mids.OrderByDescending(mpt => r.Doors.Select(dd => Vector2.Distance(mpt, new Vector2(dd.Def.Pos[0], dd.Def.Pos[1]))).DefaultIfEmpty(9f).Min()).First();
                        var sp = OnWall(r, best.x, best.y, 0.35f);
                        var sl = PutAt("SM_HwSafelight", sp, HarrowProps.Yaw(Inward(r, best.x, best.y)), parent, statics, name);
                        Tag(sl, f.Id, "M_HwSafelight");
                        if (sl != null && tomorrow)
                        {
                            var off = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HwSafelight_Off.mat");
                            if (off != null)
                                foreach (var rr in sl.GetComponentsInChildren<MeshRenderer>())
                                    rr.sharedMaterials = rr.sharedMaterials.Select(m => m != null && m.name == "M_HwSafelight" ? off : m).ToArray();
                        }
                        break;
                }
            }
        }

        /// <summary>Tags a fixture's object for EchoFixtures (Game/Harrow/FixtureArt): its renderers, lit and dark materials.</summary>
        private static void Tag(GameObject go, string id, string litMat)
        {
            if (go == null) return;
            var fa = go.AddComponent<HollowLaws.Game.Harrow.FixtureArt>();
            fa.fixtureId = id;
            fa.renderers = go.GetComponentsInChildren<Renderer>();
            if (litMat != null)
            {
                fa.lit = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{litMat}.mat");
                fa.dark = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{litMat}_Off.mat");
            }
        }

        public static void Forget() => _case = null;

        // ---------------------------------------------------------------- light probes

        /// <summary>A light probe grid over every open room of a section (about one per 1.4 m, at knee and head height and
        /// under the ceiling); probes are in the level scenes, the core's in the core scene.</summary>
        public static void Probes(WorldMap map, int floor, bool core, Transform parent)
        {
            var pts = new List<Vector3>();
            var air = new List<Rect>();
            float y0 = HarrowGeometry.Base(floor);
            foreach (var r in map.Rooms.Where(r => r.Floor == floor && HarrowGeometry.IsCore(r) == core && !HarrowGeometry.IsShut(r)))
            {
                if (r.Def.Kind == "lift" || r.Id == "room.lift_pit") continue;
                air.Add(new Rect(r.X + 0.15f, r.Y + 0.15f, r.W - 0.3f, r.D - 0.3f));
                int nx = Mathf.Max(1, Mathf.RoundToInt((r.W - 0.6f) / 1.4f)), nz = Mathf.Max(1, Mathf.RoundToInt((r.D - 0.6f) / 1.4f));
                float top = r.Def.Outdoor ? 2.4f : HarrowGeometry.Clear(r) - 0.3f;
                for (int i = 0; i <= nx; i++)
                    for (int j = 0; j <= nz; j++)
                    {
                        float x = r.X + 0.3f + (r.W - 0.6f) * i / nx, z = r.Y + 0.3f + (r.D - 0.6f) * j / nz;
                        foreach (float h in new[] { 0.4f, 1.6f, top })
                            pts.Add(new Vector3(x, y0 + h, z));
                    }
            }
            // a probe inside a wardrobe, bookcase or curtain fold reads black and darkens whatever samples it (owner QA
            // 2026-10-17): keep only probes in the room's air, plus a ring of probes just in front of each tall piece
            var solids = HarrowProps.Placed.Where(go => go != null)
                .SelectMany(go => go.GetComponentsInChildren<Renderer>()).Select(r => r.bounds).ToList();
            bool Inside(Vector3 p) => solids.Any(b => { var e = b; e.Expand(0.1f); return e.Contains(p); });
            var front = new List<Vector3>();
            foreach (var b in solids.Where(b => b.size.y > 0.9f))
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                {
                    var q = b.center + Vector3.Scale(d, b.extents + Vector3.one * 0.25f);
                    foreach (float h in new[] { 0.5f, 1.4f })
                        front.Add(new Vector3(q.x, b.min.y + h, q.z));
                }
            pts = pts.Where(p => !Inside(p)).Concat(front.Where(p => !Inside(p) && air.Any(a => a.Contains(new Vector2(p.x, p.z))))).ToList();
            if (pts.Count == 0) return;
            var g = new GameObject($"LightProbes_L{floor}_{(core ? "Core" : "Level")}").AddComponent<LightProbeGroup>();
            g.transform.SetParent(parent, false);
            g.probePositions = pts.ToArray();
        }
    }
}
