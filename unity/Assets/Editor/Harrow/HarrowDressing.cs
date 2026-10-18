using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// What stands in Harrow Court's greybox: the golden kit's door frames and leaves on every door (locked flats locked,
    /// 2B taped tomorrow), placeholder furniture blocks per room (the map's hiding places become the wardrobes and baths
    /// they are), hatches on the shafts, the street and yard doors, the sky in the windows, and the lamps of each state.
    /// The furniture's footprints go to data/obstacles/harrow_court.yaml for the sim's walkers (as Saltmarsh's do).
    /// Real art replaces all of it in P6.
    /// </summary>
    public static class HarrowDressing
    {
        private const string Kit = "Assets/Art/Environment/";
        public static readonly List<(int floor, Rect box, string name)> Obstacles = new List<(int, Rect, string)>();

        public static void BeginBuild() => Obstacles.Clear();

        // ---------------------------------------------------------------- doors

        public static void Doors(WorldMap map, int floor, Transform parent, MapStateDef state, List<GameObject> statics)
        {
            float y0 = HarrowGeometry.Base(floor);
            if (state.Lights != "on") LightUnderDoors(map, floor, parent, state);
            foreach (var d in map.Doors)
            {
                if (d.Def.Kind != "door" || d.A.Floor != floor || d.B.Floor != floor) continue;
                bool h = Mathf.Abs(d.Def.Pos[1] - d.A.Y) < 0.05f || Mathf.Abs(d.Def.Pos[1] - (d.A.Y + d.A.D)) < 0.05f;
                var pos = new Vector3(d.Def.Pos[0], y0, d.Def.Pos[1]);
                float yaw = h ? 0f : 90f;
                // inside a flat: the clean white-gloss frame (same dimensions as the kit's); front doors keep the kit frame
                var frame = Kitted(LeafFor(d).EndsWith("SM_HwRoomDoor") ? "Harrow/Models/SM_HwDoorFrame" : "SM_DoorFrame", pos, yaw, parent, statics);
                frame.name = "Door_" + d.Id.Substring(5);
                var hinge = new GameObject("DoorHinge").transform;
                hinge.SetParent(frame.transform, false);
                hinge.localPosition = new Vector3(0.49f, 0, 0);
                var view = hinge.gameObject.AddComponent<DoorView>();
                bool taped = state.TapedDoors.Contains(d.Id);
                view.locked = d.Def.StartsLocked || state.LockedDoors.Contains(d.Id);
                view.startAngle = taped ? 35f : 0f;
                view.openAngle = 100f;
                hinge.localRotation = Quaternion.Euler(0, view.startAngle, 0);
                var leaf = Kitted(LeafFor(d), Vector3.zero, 0f, hinge, null, collider: false);
                leaf.transform.localPosition = Vector3.zero;
                leaf.transform.localRotation = Quaternion.identity;
                var box = leaf.AddComponent<BoxCollider>();
                box.center = new Vector3(-0.49f, 1.09f, 0f);
                box.size = new Vector3(0.98f, 2.18f, 0.07f);
                hinge.gameObject.AddComponent<SimDoorTag>().doorId = d.Id;
                Numbers(d, leaf.transform, h);
                if (taped) Tape(pos, yaw, parent, statics);
            }
        }

        /// <summary>Tomorrow (audit C1): where a lamp was left on, its light shows under the door into the dark: a bright
        /// line at the gap and a faint warm spill on the dark side's floor. Not baked (it would only add a hot spot).</summary>
        private static void LightUnderDoors(WorldMap map, int floor, Transform parent, MapStateDef state)
        {
            var mb = new HarrowMesh();
            float y0 = HarrowGeometry.Base(floor);
            foreach (var d in map.Doors.Where(d => d.Def.Kind == "door" && d.A.Floor == floor && d.B.Floor == floor))
            {
                bool litA = state.DimRooms.Contains(d.A.Id), litB = state.DimRooms.Contains(d.B.Id);
                if (litA == litB) continue;
                var dark = litA ? d.B : d.A;
                var p = d.PointIn(dark);
                var c = new Vector3(d.Def.Pos[0], y0, d.Def.Pos[1]);
                var into = new Vector3(p.X - c.x, 0f, p.Y - c.z);
                if (into.sqrMagnitude < 1e-4f) continue;
                into.Normalize();
                var side = Vector3.Cross(Vector3.up, into) * (HarrowGeometry.DoorW / 2f - 0.05f);
                var g = c + into * 0.035f + Vector3.up * 0.003f;
                mb.Quad("HW_DoorGap", g - side, g + side, g + side + Vector3.up * 0.012f, g - side + Vector3.up * 0.012f, into);
                var s0 = c + into * 0.04f + Vector3.up * 0.004f;
                var s1 = c + into * 0.42f + Vector3.up * 0.004f;
                mb.Quad("HW_DoorSpill", s0 - side, s0 + side, s1 + side * 0.8f, s1 - side * 0.8f, Vector3.up);
            }
            var go = mb.Emit($"LightUnderDoors_L{floor}", parent, false, null);
            if (go != null) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
        }

        /// <summary>P6: the flat's number in cast brass letters on its front door's corridor face, at 1.62 m (the leaf's
        /// child, so it swings with it).</summary>
        private static void Numbers(Door d, Transform leaf, bool h)
        {
            if (!LeafFor(d).EndsWith("SM_HwFlatDoor")) return;
            var flatRoom = d.A.Def.Kind == "corridor" || d.A.Def.Kind == "entry" || d.A.Id == "room.lobby" || d.A.Id == "room.g_hall" ? d.B : d.A;
            var publicRoom = flatRoom == d.A ? d.B : d.A;
            string id = flatRoom.Id.Substring(5);
            string label = (id.Contains('_') ? id.Substring(0, id.IndexOf('_')) : id).ToUpperInvariant();
            const string glyphs = "0123ABCDG";
            // which face of the leaf looks at the corridor: the leaf's local +z is world +z (h) or +x (turned 90)
            var pc = publicRoom.Center;
            float side = h ? Mathf.Sign(pc.Y - d.Def.Pos[1]) : Mathf.Sign(pc.X - d.Def.Pos[0]);
            var mb = new HarrowMesh();
            const float gh = 0.075f, gw = 0.06f;
            float z = side * 0.0245f;
            var n = new Vector3(0, 0, side);
            // t runs left to right as the corridor sees the face; the viewer's right is local -x on the +z face
            float X(float t) => -0.49f + (side > 0 ? -t : t);
            for (int i = 0; i < label.Length; i++)
            {
                int k = glyphs.IndexOf(label[i]);
                if (k < 0) continue;
                float u0 = k / 16f, u1 = (k + 1) / 16f;
                float t0 = -gw * label.Length / 2f + gw * i, t1 = t0 + gw;
                mb.QuadUV("HarrowNumbers", new Vector3(X(t0), 1.62f - gh / 2, z), new Vector3(X(t1), 1.62f - gh / 2, z), new Vector3(X(t1), 1.62f + gh / 2, z), new Vector3(X(t0), 1.62f + gh / 2, z), n,
                    new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
            }
            var go = mb.Emit("Numbers_" + d.Id.Substring(5), leaf, false, null);
            if (go != null) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>P6: a flat's front door (corridor or lobby to a flat) is the council front door (letter plate, peephole,
        /// Yale latch); a door between two rooms of one flat the flat's cream inside door; anything else the kit's leaf.</summary>
        private static string LeafFor(Door d)
        {
            string Flat(Room r)
            {
                var id = r.Id.Substring(5);
                var head = id.Contains('_') ? id.Substring(0, id.IndexOf('_')) : id;          // 2b_kitchen -> 2b, 2c -> 2c, g1_hall -> g1
                bool flat = head.Length == 2 && ((char.IsDigit(head[0]) && char.IsLetter(head[1])) || (head[0] == 'g' && char.IsDigit(head[1])));
                return flat ? head : null;
            }
            bool Public(Room r) => r.Def.Kind == "corridor" || r.Def.Kind == "entry" || r.Id == "room.lobby" || r.Id == "room.g_hall";
            string fa = Flat(d.A), fb = Flat(d.B);
            string model = null;
            if ((fa != null && Public(d.B)) || (fb != null && Public(d.A))) model = "Harrow/Models/SM_HwFlatDoor";
            else if (fa != null && fa == fb) model = "Harrow/Models/SM_HwRoomDoor";
            return model != null && AssetDatabase.LoadAssetAtPath<GameObject>(Kit + model + ".fbx") != null ? model : "SM_DoorLeaf";
        }

        /// <summary>Police tape across a doorway (tomorrow, 2B): two yellow bands in an X, no collider (you duck under).</summary>
        private static void Tape(Vector3 pos, float yaw, Transform parent, List<GameObject> statics)
        {
            var mb = new HarrowMesh();
            var rot = Quaternion.Euler(0, yaw, 0);
            bool printed = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HarrowTape.mat") != null;
            foreach (var (a, b) in new[] { (new Vector3(-0.5f, 0.6f, -0.12f), new Vector3(0.5f, 1.7f, -0.12f)), (new Vector3(-0.5f, 1.6f, -0.13f), new Vector3(0.5f, 0.8f, -0.13f)) })
            {
                var dir = (b - a).normalized;
                var up = Vector3.Cross(Vector3.forward, dir).normalized * 0.04f;
                if (printed)
                {
                    // P6: the printed tape (POLICE LINE DO NOT CROSS), 1.7 m of print per texture tile, read from both sides
                    float u = (b - a).magnitude / 1.7f;
                    mb.QuadUV("HarrowTape", pos + rot * (a - up), pos + rot * (a + up), pos + rot * (b + up), pos + rot * (b - up), rot * Vector3.back,
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(u, 1), new Vector2(u, 0));
                    continue;
                }
                mb.Quad("HW_Tape", pos + rot * (a - up), pos + rot * (a + up), pos + rot * (b + up), pos + rot * (b - up), rot * Vector3.back);
                mb.Quad("HW_Tape", pos + rot * (a - up), pos + rot * (b - up), pos + rot * (b + up), pos + rot * (a + up), rot * Vector3.forward);
            }
            var go = mb.Emit("PoliceTape_" + Mathf.RoundToInt(pos.x * 10) + "_" + Mathf.RoundToInt(pos.z * 10), parent, false, null);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject Kitted(string model, Vector3 pos, float yaw, Transform parent, List<GameObject> statics, bool collider = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + model + ".fbx") ?? throw new FileNotFoundException("kit model missing: " + model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.name.EndsWith("_LOD0") || !mf.name.Contains("_LOD"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            statics?.Add(go);
            return go;
        }

        // ---------------------------------------------------------------- hatches, exits, windows

        /// <summary>The shafts' hatches on the walls of this section's rooms: dark where they open, painted over where not;
        /// the 1B cavity a rough dark hole in the kitchen wall.</summary>
        public static void Hatches(WorldMap map, int floor, bool core, Transform parent, List<GameObject> statics)
        {
            var mb = new HarrowMesh();
            float y0 = HarrowGeometry.Base(floor);
            foreach (var link in map.Links)
                foreach (var n in link.Nodes)
                {
                    if (n.Room.Floor != floor || HarrowGeometry.IsCore(n.Room) != core) continue;
                    if (link.Kind == "lift" && n.StopIndex >= 0) continue;                       // the gates are the lift's
                    if (n.Room.Def.Kind == "lift" || n.Room.Id == "room.lift_pit") continue;    // inside the shaft
                    var p = n.Pos;
                    var r = n.Room;
                    // which wall: the nearest edge; the panel sits on the room's face of it
                    float l = Mathf.Abs(p.X - r.X), rt = Mathf.Abs(p.X - (r.X + r.W)), b = Mathf.Abs(p.Y - r.Y), t = Mathf.Abs(p.Y - (r.Y + r.D));
                    float m = Mathf.Min(Mathf.Min(l, rt), Mathf.Min(b, t));
                    var inward = m == l ? Vector3.right : m == rt ? Vector3.left : m == b ? Vector3.forward : Vector3.back;
                    float half = (core ? HarrowGeometry.CoreWall : HarrowGeometry.Partition) / 2f + 0.012f;
                    float size = link.Kind == "dumbwaiter" ? 0.6f : link.Kind == "chute" ? 0.45f : 0.8f;
                    float hgt = link.Kind == "cavity" ? 1.2f : size;
                    float centre = link.Kind == "cavity" ? 0.8f : HatchHeight(map, n.Room, p) + 0.9f;
                    var c = new Vector3(p.X, y0 + centre, p.Y) + inward * half;
                    var side = Vector3.Cross(Vector3.up, inward).normalized;
                    string mat = n.Def.Openable ? "HW_HatchDark" : "HW_HatchShut";
                    var min = Vector3.Min(c - side * size / 2f - Vector3.up * hgt / 2f, c - side * size / 2f - Vector3.up * hgt / 2f + inward * 0.03f);
                    var max = Vector3.Max(c + side * size / 2f + Vector3.up * hgt / 2f, c + side * size / 2f + Vector3.up * hgt / 2f + inward * 0.03f);
                    mb.Box(mat, Vector3.Min(min, max), Vector3.Max(min, max));
                }
            mb.Emit($"Hatches_L{floor}_{(core ? "Core" : "Level")}", parent, false, statics);
        }

        /// <summary>A hatch on the stair wall sits a step above the flight beside it; elsewhere above the floor.</summary>
        private static float HatchHeight(WorldMap map, Room room, Sim.Core.Vec2 p)
        {
            if (room.Def.Kind != "stairs" || room.Floor == 0) return 0f;
            // on this floor's plan the east half is the flight arriving from the half landing below (1.5 m down at its far end)
            var f = map.Def.Flights.FirstOrDefault(x => x.Floor == room.Floor - 1 && x.Climbs == "south");
            if (f == null || p.Y < f.Box[1] || p.Y > f.Box[3]) return 0f;
            return -(f.To - f.From) * (p.Y - f.Box[1]) / (f.Box[3] - f.Box[1]);
        }

        public static void Exits(WorldMap map, int floor, Transform parent, List<GameObject> statics)
        {
            var mb = new HarrowMesh();
            foreach (var x in map.Def.Exits)
            {
                if (!map.TryRoom(x.Room, out var r) || r.Floor != floor) continue;
                float y0 = HarrowGeometry.Base(floor), hgt = x.Width > 1.2f ? 2.4f : HarrowGeometry.DoorH;
                // shut (greybox): a panelled door set in the outside wall's thickness
                mb.Box("PaintedWood", new Vector3(x.Pos[0] - x.Width / 2f, y0, x.Pos[1] - 0.2f), new Vector3(x.Pos[0] + x.Width / 2f, y0 + hgt, x.Pos[1] - 0.12f));
            }
            mb.Emit($"Exits_L{floor}", parent, true, statics);
        }

        public static void Windows(HarrowGeometry.Shell shell, int floor, string state, Transform parent, List<GameObject> statics)
        {
            if (shell.Windows.Count == 0) return;
            var mb = new HarrowMesh();
            string mat = state == "tomorrow" ? "HW_SkyTomorrow" : Daylight ? "HW_SkyDay" : "HW_SkyToday";
            foreach (var w in shell.Windows)
            {
                // big enough that no line of sight through the glass passes its edge (the audit saw a strip of nothing
                // under every box-room window when looking down through it)
                var c = w.Pos + w.Out * 0.45f;
                var side = Vector3.Cross(Vector3.up, w.Out).normalized * 1.6f;
                var up = Vector3.up * 1.8f;
                mb.Quad(mat, c - side - up, c + side - up, c + side + up, c - side + up, -w.Out);
            }
            // by day the sky takes part in the bake (it is the rooms' main light); it casts no shadow, so the sun gets in
            // round 3: the street (HarrowFixtures.Outside) and the sky are outside now: no painted sky card in the window
            GameObject go = null;
            foreach (var w in shell.Windows)
                {
                    if (!Daylight && state == "today") continue;
                    // the sky through the window, as a soft baked area light filling the opening (a window's skylight is far
                    // stronger than its emissive sky alone carries into the bake): the room is lit from its windows by day
                    var sky = new GameObject("WindowDaylight").AddComponent<Light>();
                    sky.transform.SetParent(parent, false);
                    sky.transform.SetPositionAndRotation(w.Pos - w.Out * 0.2f + Vector3.up * 0.0f, Quaternion.LookRotation(-w.Out));
                    sky.type = LightType.Rectangle;
                    sky.areaSize = new Vector2(HarrowGeometry.WindowW, HarrowGeometry.WindowTop - HarrowGeometry.Sill);
                    // afternoon sky (warm-neutral), the Deadline's street (sodium orange, low), Tomorrow's moon (cold, low):
                    // the window's shape lands on the floor, so a dark room still shows its shape (audit C1, C3)
                    bool night = state == "tonight", scene = state == "tomorrow";
                    sky.color = night ? new Color(1f, 0.62f, 0.32f) : scene ? new Color(0.55f, 0.65f, 0.9f) : new Color(0.95f, 0.95f, 0.92f);
                    sky.intensity = night ? 0.9f : scene ? 0.7f : 8f;
                    sky.range = 8f;
                    sky.lightmapBakeType = LightmapBakeType.Baked;
                }
            if (go != null) foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
            // P6: the window itself: a painted timber frame with a mullion and a transom, an inside sill board, and old
            // glass (grimy, faintly reflective) in the middle of the wall's thickness
            var fr = new HarrowMesh();
            var glass = new HarrowMesh();
            const float W = HarrowGeometry.WindowW, H = HarrowGeometry.WindowTop - HarrowGeometry.Sill, f = 0.055f, d = 0.07f;
            foreach (var w in shell.Windows)
            {
                var side = Vector3.Cross(Vector3.up, w.Out).normalized;
                var c = w.Pos - w.Out * 0.12f;                                  // the frame's plane, inside the 0.3 m wall
                Vector3 P(float u, float v, float n) => c + side * u + Vector3.up * v + w.Out * n;
                void Bar(float u0, float v0, float u1, float v1, float n0, float n1, string m)
                {
                    var a = P(u0, v0, n0); var b = P(u1, v1, n1);
                    fr.Box(m, Vector3.Min(a, b), Vector3.Max(a, b));
                }
                Bar(-W / 2, -H / 2, -W / 2 + f, H / 2, -d / 2, d / 2, "HarrowGloss");
                Bar(W / 2 - f, -H / 2, W / 2, H / 2, -d / 2, d / 2, "HarrowGloss");
                Bar(-W / 2, -H / 2, W / 2, -H / 2 + f, -d / 2, d / 2, "HarrowGloss");
                Bar(-W / 2, H / 2 - f, W / 2, H / 2, -d / 2, d / 2, "HarrowGloss");
                Bar(-0.022f, -H / 2, 0.022f, H / 2, -d / 2 + 0.01f, d / 2 - 0.01f, "HarrowGloss");          // mullion
                Bar(-W / 2, 0.22f, W / 2, 0.26f, -d / 2 + 0.01f, d / 2 - 0.01f, "HarrowGloss");             // transom
                Bar(-W / 2 - 0.04f, -H / 2 - 0.03f, W / 2 + 0.04f, -H / 2, -0.2f, 0.0f, "HarrowGloss");     // inside sill board
                var g0 = P(-W / 2, -H / 2, 0f); var g1 = P(W / 2, -H / 2, 0f); var g2 = P(W / 2, H / 2, 0f); var g3 = P(-W / 2, H / 2, 0f);
                glass.Quad("HarrowGlass", g0, g1, g2, g3, -w.Out);
                glass.Quad("HarrowGlass", g0, g3, g2, g1, w.Out);
            }
            fr.Emit($"WindowFrames_L{floor}", parent, false, statics);
            var gl = glass.Emit($"WindowGlass_L{floor}", parent, false, null);
            if (gl != null) foreach (var r in gl.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
        }

        // ---------------------------------------------------------------- furniture

        private sealed class Item { public string Name, Mat; public float W, Dp, H; public Item(string n, float w, float d, float h, string m) { Name = n; W = w; Dp = d; H = h; Mat = m; } }

        private static Item[] Catalogue(Room r)
        {
            string id = r.Id.Substring(5);
            string kind = id.Contains('_') ? id.Substring(id.LastIndexOf('_') + 1) : id;
            if (id.StartsWith("1b_"))   // the empty flat mid-renovation: dust sheets over what is left
                return kind == "kitchen" ? new[] { new Item("Crates", 1.2f, 0.5f, 0.6f, "PaintedWood") }
                     : kind == "living" ? new[] { new Item("SheetedSofa", 2.0f, 0.9f, 0.9f, "HW_DustSheet"), new Item("Ladder", 1.8f, 0.5f, 1.6f, "PaintedWood") }
                     : kind == "bedroom" ? new[] { new Item("SheetedBed", 1.9f, 0.9f, 0.7f, "HW_DustSheet") } : new Item[0];
            switch (kind)
            {
                case "kitchen": return new[] { new Item("Counter", 2.0f, 0.6f, 0.9f, "PaintedWood"), new Item("Fridge", 0.6f, 0.6f, 1.6f, "Enamel"), new Item("Table", 0.9f, 0.8f, 0.75f, "PaintedWood") };
                case "living":
                {
                    // the 1970s room (Today: a home people keep): the sofa group (sofa, coffee table, a print over it), the
                    // sideboard with its lamp, the gas fire under the mirror, the television, the bookcase, the armchair, a
                    // standard lamp, a rubber plant. TrySpot fills the walls north, east, south, west, so the order is per
                    // flat orientation: tall pieces on inside walls, low ones under the windows (checked for every living
                    // room against its doors and windows; HarrowProps still swaps a tall piece that meets a window).
                    bool northOut = r.Y + r.D > HarrowGeometry.D - HarrowGeometry.Outer - 0.05f;
                    bool eastOut = r.X + r.W > HarrowGeometry.W - HarrowGeometry.Outer - 0.05f;
                    var pieces = new Dictionary<string, Item>
                    {
                        ["SofaSet"] = new Item("SofaSet", 2.0f, 1.65f, 0.9f, "Fabric"),
                        ["Sideboard"] = new Item("Sideboard", 1.6f, 0.45f, 0.78f, "PaintedWood"),
                        ["GasFire"] = new Item("GasFire", 1.4f, 0.4f, 1.05f, "PaintedWood"),
                        ["TV"] = new Item("TV", 0.75f, 0.5f, 0.95f, "CabinetSteel"),
                        ["Bookcase"] = new Item("Bookcase", 0.95f, 0.35f, 1.5f, "PaintedWood"),
                        ["Armchair"] = new Item("Armchair", 0.86f, 0.86f, 0.87f, "Fabric"),
                        ["StandardLamp"] = new Item("StandardLamp", 0.45f, 0.45f, 1.62f, "PaintedWood"),
                        ["Plant"] = new Item("Plant", 0.5f, 0.5f, 1.15f, "Fabric"),
                    };
                    string order = northOut
                        ? (eastOut ? "SofaSet Sideboard TV Armchair StandardLamp Plant GasFire Bookcase" : "SofaSet Sideboard GasFire Armchair TV Bookcase StandardLamp Plant")
                        : (eastOut ? "SofaSet Sideboard Bookcase Armchair StandardLamp Plant GasFire TV" : "SofaSet Sideboard GasFire TV Bookcase Armchair StandardLamp Plant");
                    var l = order.Split(' ').Select(n => pieces[n]).ToList();
                    if (id == "2a_living") l.Add(new Item("Piano", 1.5f, 0.6f, 1.25f, "PaintedWood"));
                    return l.ToArray();
                }
                case "bedroom": return new[] { new Item("Bed", 2.0f, 1.4f, 0.55f, "Fabric"), new Item("Chest", 0.8f, 0.45f, 0.9f, "PaintedWood"),
                                               new Item("DressingTable", 1.1f, 0.45f, 0.75f, "PaintedWood"), new Item("TableLamp", 0.45f, 0.4f, 0.5f, "PaintedWood") };
                case "bath": return new[] { new Item("Basin", 0.5f, 0.4f, 0.85f, "Enamel") };
                case "darkroom": return new[] { new Item("Bench", 1.6f, 0.6f, 0.9f, "PaintedWood"), new Item("Basin", 0.5f, 0.4f, 0.85f, "Enamel") };
                // a flat's hall: the telephone table in the one free corner (0.55 m between the doors' clearances); not the
                // ground-floor public corridor (room.g_hall)
                case "hall": return r.Def.Kind == "corridor" ? new Item[0] : new[] { new Item("Console", 0.55f, 0.34f, 0.76f, "PaintedWood") };
                // box room: the low chest under the window, the bookcase on the inside wall
                case "box":
                {
                    bool windowNorth = r.Y + r.D > HarrowGeometry.D - HarrowGeometry.Outer - 0.05f;
                    var chest = new Item("Chest", 0.8f, 0.45f, 0.9f, "PaintedWood");
                    var shelves = new Item("Shelves", 0.95f, 0.35f, 1.5f, "PaintedWood");
                    return windowNorth ? new[] { chest, shelves } : new[] { shelves, chest };
                }
                case "lounge": return new[] { new Item("TV", 0.9f, 0.5f, 0.7f, "CabinetSteel"), new Item("Sofa", 2.0f, 0.85f, 0.8f, "Fabric"), new Item("CardTable", 0.9f, 0.9f, 0.75f, "PaintedWood"), new Item("CardTable", 0.9f, 0.9f, 0.75f, "PaintedWood"), new Item("Tree", 0.9f, 0.9f, 1.8f, "Fabric") };
                case "lobby": return new[] { new Item("PortersDesk", 2.0f, 0.7f, 1.05f, "PaintedWood"), new Item("Mailboxes", 2.4f, 0.3f, 1.6f, "CabinetSteel"), new Item("Bench", 1.5f, 0.45f, 0.45f, "PaintedWood") };
                case "boiler": return new[] { new Item("Boiler", 2.4f, 1.4f, 2.2f, "Rust"), new Item("ExpansionTank", 1.0f, 1.0f, 1.8f, "Rust"), new Item("CokeBin", 1.5f, 1.0f, 1.0f, "Rust") };
                case "laundry": return new[] { new Item("Mangle", 1.2f, 0.7f, 1.1f, "Rust"), new Item("Mangle", 1.2f, 0.7f, 1.1f, "Rust"), new Item("MilkCrates", 1.2f, 0.5f, 0.6f, "PaintedWood"), new Item("Sink", 1.2f, 0.6f, 0.9f, "Enamel") };
                case "cages": return Enumerable.Range(0, 5).Select(_ => new Item("Cage", 2.0f, 1.4f, 2.2f, "HW_Cage")).ToArray();
                case "store": return Enumerable.Range(0, 4).Select(_ => new Item("Bin", 0.8f, 0.8f, 1.2f, "CabinetSteel")).ToArray();
                case "pumps": return new[] { new Item("Pump", 1.2f, 0.8f, 1.0f, "Rust"), new Item("Pump", 1.2f, 0.8f, 1.0f, "Rust") };
                case "tanks": return new[] { new Item("WaterTank", 3.0f, 2.0f, 2.2f, "Rust"), new Item("WaterTank", 3.0f, 2.0f, 2.2f, "Rust") };
                case "room": return id == "lift_motor_room" ? new[] { new Item("WindingGear", 1.8f, 1.2f, 1.4f, "Rust"), new Item("ControlPanel", 1.0f, 0.4f, 1.8f, "CabinetSteel") } : new Item[0];
                default: return new Item[0];
            }
        }

        /// <summary>Furniture blocks for a level's rooms: the map's hiding places first (a wardrobe at each closet, a bath at
        /// each tub), then the room's set against its walls, clear of every doorway, opening and hatch. Deterministic.</summary>
        public static void Furniture(WorldMap map, int floor, Transform parent, List<GameObject> statics)
        {
            var mb = new HarrowMesh();
            var cols = new List<(Vector3 c, Vector3 s)>();
            float y0 = HarrowGeometry.Base(floor);
            HarrowProps.Parent = parent;            // P6: real furniture in the blocks' footprints (HarrowProps)
            HarrowProps.Statics = statics;
            foreach (var r in map.Rooms.Where(r => r.Floor == floor && !HarrowGeometry.IsCore(r) && !HarrowGeometry.IsShut(r)))
            {
                var placed = new List<Rect>();
                var keepClear = new List<Rect>();
                foreach (var d in r.Doors)
                {
                    var p = d.PointIn(r);
                    keepClear.Add(new Rect(p.X - 0.6f, p.Y - 0.6f, 1.2f, 1.2f));
                }
                foreach (var link in map.Links)
                    foreach (var n in link.Nodes)
                        if (n.Room == r) keepClear.Add(new Rect(n.Pos.X - 0.6f, n.Pos.Y - 0.6f, 1.2f, 1.2f));
                foreach (var h in r.Def.Hides)
                {
                    if (h.Type == "cavity") continue;
                    var it = h.Type == "closet" ? new Item("Wardrobe", 1.0f, 0.6f, 2.0f, "PaintedWood") : new Item("Bath", 1.7f, 0.75f, 0.55f, "Enamel");
                    var rect = new Rect(h.Pos[0] - it.W / 2f, h.Pos[1] - it.Dp / 2f, it.W, it.Dp);
                    Place(mb, cols, r, rect, it, y0, placed, floor);
                }
                foreach (var it in Catalogue(r))
                {
                    if (TrySpot(r, it, placed, keepClear, out var rect)) Place(mb, cols, r, rect, it, y0, placed, floor);
                    else Debug.Log($"[Harrow] no room for {it.Name} in {r.Id}");
                }
            }
            mb.Emit($"Furniture_L{floor}", parent, false, statics);   // greybox blocks for anything without a model
        }

        private static void Place(HarrowMesh mb, List<(Vector3, Vector3)> cols, Room r, Rect rect, Item it, float y0, List<Rect> placed, int floor)
        {
            var min = new Vector3(rect.xMin, y0, rect.yMin);
            var max = new Vector3(rect.xMax, y0 + it.H, rect.yMax);
            HarrowProps.CurrentRoom = r;
            int first = HarrowProps.PutLog.Count;
            bool dressed = HarrowProps.Dress(it.Name, r, rect, y0);
            HarrowProps.CurrentRoom = null;
            if (!dressed) mb.Box(it.Mat, min, max, bottom: false);
            placed.Add(rect);
            // collision and the sim's obstacle come later from where the piece really ends up (HarrowFurnish.Finish)
            var piece = new HarrowFurnish.Piece { Room = r, Item = it.Name, Floor = floor, Plan = rect, Height = it.H };
            if (dressed)
                for (int i = first; i < HarrowProps.PutLog.Count; i++)
                {
                    var g = HarrowProps.PutLog[i];
                    if (g != null && g.transform.parent == HarrowProps.Parent) piece.Roots.Add(g);   // clutter rides its piece
                }
            HarrowFurnish.Pieces.Add(piece);
        }

        private static bool TrySpot(Room r, Item it, List<Rect> placed, List<Rect> keepClear, out Rect spot)
        {
            const float inset = 0.1f, gap = 0.1f;
            float x0 = r.X + inset, y0 = r.Y + inset, x1 = r.X + r.W - inset, y1 = r.Y + r.D - inset;
            // walls in a fixed order: north, east, south, west; along each from one end in 0.25 m steps
            for (int wall = 0; wall < 4; wall++)
            {
                bool along = wall % 2 == 0;                          // north/south walls run along x
                float w = it.W, d = it.Dp;
                float len = along ? x1 - x0 : y1 - y0;
                if (w > len) continue;
                for (float t = 0f; t + w <= len + 0.001f; t += 0.25f)
                {
                    Rect cand = wall switch
                    {
                        0 => new Rect(x0 + t, y1 - d, w, d),
                        1 => new Rect(x1 - d, y0 + t, d, w),
                        2 => new Rect(x0 + t, y0, w, d),
                        _ => new Rect(x0, y0 + t, d, w),
                    };
                    if (cand.xMin < x0 - 0.001f || cand.yMin < y0 - 0.001f || cand.xMax > x1 + 0.001f || cand.yMax > y1 + 0.001f) continue;
                    var grown = new Rect(cand.x - gap, cand.y - gap, cand.width + 2 * gap, cand.height + 2 * gap);
                    if (placed.Any(p => p.Overlaps(grown)) || keepClear.Any(k => k.Overlaps(cand))) continue;
                    spot = cand;
                    return true;
                }
            }
            spot = default;
            return false;
        }

        /// <summary>Writes the furniture footprints for the sim (data/obstacles/harrow_court.yaml).</summary>
        public static void ExportObstacles()
        {
            var lines = Obstacles.OrderBy(o => o.floor).Select(o => string.Format(CultureInfo.InvariantCulture,
                "  - [{0}, {1:0.00}, {2:0.00}, {3:0.00}, {4:0.00}]   # {5}", o.floor, o.box.xMin, o.box.yMin, o.box.xMax, o.box.yMax, o.name));
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data", "obstacles", "harrow_court.yaml"));
            File.WriteAllText(path, "# Generated by the Harrow Court greybox builder (HarrowDressing.ExportObstacles). Do not edit by hand:\n"
                + "# rebuild the scenes. Footprints [floor, x0, y0, x1, y1] in sim metres of the placeholder furniture.\n"
                + "id: obstacles.harrow_court\nmap: map.harrow_court\nboxes:\n" + string.Join("\n", lines) + "\n");
            Debug.Log($"[Harrow] obstacles: {Obstacles.Count} footprints -> {path}");
        }

        // ---------------------------------------------------------------- light

        private static readonly Color Tungsten = new Color(1f, 0.78f, 0.55f);
        /// <summary>By day (D-24 afternoon) a lamp beside daylight reads near-neutral, about 3500 K: the orange tungsten made
        /// Today's halls and lobby look like evening (emulator QA 2026-10-18: "Today still brown").</summary>
        private static readonly Color DayLamp = new Color(1f, 0.9f, 0.79f);

        /// <summary>A lived-in room on floors 1-4 against the block's outside wall has windows (HarrowGeometry's rule): by day
        /// it needs no lamp. Inner kitchens (2B's, by the lift), halls and bathrooms keep theirs.</summary>
        /// <summary>The scene being built is the afternoon look (set by HarrowBuilder per scene).</summary>
        public static bool Daylight;

        public static bool HasDaylight(Room r)
        {
            if (r.Floor < 1 || r.Floor > 4 || r.Def.Kind != "room") return false;
            const float o = HarrowGeometry.Outer, e = 0.05f;
            return Mathf.Abs(r.X - o) < e || Mathf.Abs(r.Y - o) < e || Mathf.Abs(r.X + r.W - (HarrowGeometry.W - o)) < e || Mathf.Abs(r.Y + r.D - (HarrowGeometry.D - o)) < e;
        }

        /// <summary>The room's lamps in this state: today by its light level (lit: one per ~14 m², dim: one weak),
        /// tomorrow dark but for the state's dim rooms. Baked (lightmaps), a bulb you can see; no realtime cost.</summary>
        public static void Lights(WorldMap map, int floor, bool core, Transform parent, MapStateDef state, List<GameObject> statics, bool lightsOnly = false)
        {
            float y0 = HarrowGeometry.Base(floor);
            foreach (var r in map.Rooms.Where(r => r.Floor == floor && HarrowGeometry.IsCore(r) == core && r.Def.Kind != "lift"))
            {
                string level = state.Lights == "on" ? r.Def.Light : state.DimRooms.Contains(r.Id) ? "dim" : "dark";
                if (r.Def.Kind == "stairs" && state.Lights == "on") level = "dim";
                // D-24 afternoon: rooms with windows are lit by the day, their ceiling lamps off (the fitting stays, unlit)
                if (Daylight && state.Lights == "on" && HasDaylight(r)) level = "dark";
                // the Deadline at 23:10: a living room or bedroom is lit by its table and standard lamps, the ceiling light
                // off (owner audit H1: "brighter at night than in the afternoon"); its switch turns the ceiling light on
                string kindNight = r.Id.Substring(r.Id.LastIndexOf('_') + 1);
                if (!Daylight && state.Lights == "on" && (kindNight == "living" || kindNight == "bedroom")) level = "dark";
                if (HarrowGeometry.IsShut(r)) continue;
                if (level == "dark")
                {
                    if (lightsOnly) continue;
                    // P6: the fitting is there, dead (where today a lamp burns). Today and the Deadline: a light switch by
                    // the door turns it on, so no room is ever pitch black (owner play test 2026-10-17); even the basement
                    // plant gets its bulkhead. Tomorrow the building is dark at the scene: no switches, the torch.
                    if (r.Def.Outdoor) continue;
                    if (r.Def.Light == "dark" && state.Lights != "on") continue;
                    HarrowProps.Parent = parent; HarrowProps.Statics = statics;
                    float cy = y0 + HarrowGeometry.Clear(r);
                    var at = r.Def.Kind == "stairs" ? new Vector3(r.X + r.W / 2f, 0, r.Y + 0.7f) : new Vector3(r.X + r.W / 2f, 0, r.Y + r.D / 2f);
                    var fit = HarrowProps.Fitting(r, at, cy, lit: false);
                    if (state.Lights == "on" && r.Def.Kind != "stairs")
                        HarrowSwitches.Add(r, fit, new Vector3(at.x, cy - 0.45f, at.z), parent);
                    continue;
                }
                var spots = new List<Vector2>();
                bool along = r.W >= r.D;
                float lenM = Mathf.Max(r.W, r.D);
                int n = r.Def.Kind == "corridor" ? Mathf.Max(2, Mathf.RoundToInt(lenM / (state.Lights == "on" ? 4.5f : 6.5f))) : level == "lit" ? Mathf.Clamp(Mathf.RoundToInt(r.W * r.D / 14f), 1, 3) : 1;
                if (level == "dim" && r.Def.Kind == "corridor" && state.Lights != "on") n = Mathf.Max(1, n / 2);   // tomorrow: one left on
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n;
                    spots.Add(along ? new Vector2(r.X + r.W * t, r.Y + r.D / 2f) : new Vector2(r.X + r.W / 2f, r.Y + r.D * t));
                }
                if (r.Def.Kind == "stairs") spots = new List<Vector2> { new Vector2(r.X + r.W / 2f, r.Y + 0.7f) };   // over the floor's landing
                // and over the half landing, by day and at night (owner play test: dark gaps on the stairs; audit P6)
                var half = r.Def.Kind == "stairs" && state.Lights == "on" ? map.Def.Landings.FirstOrDefault(l => l.Floor == floor && l.Box.Count >= 4) : null;
                if (half != null) spots.Add(new Vector2((half.Box[0] + half.Box[2]) / 2f, (half.Box[1] + half.Box[3]) / 2f));
                float range = Mathf.Clamp(Mathf.Sqrt(r.W * r.D / n) * (state.Lights == "on" ? 2.0f : 1.4f), state.Lights == "on" ? 5f : 3.5f, 8f);
                foreach (var s in spots)
                {
                    bool onHalf = half != null && Mathf.Abs(s.y - (half.Box[1] + half.Box[3]) / 2f) < 0.01f;
                    float clear = onHalf ? half.Height + 2.75f : HarrowGeometry.Clear(r);
                    float hy = y0 + (r.Def.Outdoor ? 2.4f : clear) - 0.25f;
                    var l = new GameObject("Lamp_" + r.Id.Substring(5)).AddComponent<Light>();
                    l.transform.SetParent(parent, false);
                    l.transform.position = new Vector3(s.x, hy, s.y);
                    l.type = LightType.Point;
                    l.color = Daylight && state.Lights == "on" ? DayLamp : Tungsten;
                    // today (D-24, afternoon): halls and stairs have no windows and keep their lamps; a flat's rooms are lit by
                    // their windows, a lamp on low; tomorrow a lamp left on
                    bool windowless = r.Def.Kind == "corridor" || r.Def.Kind == "stairs" || r.Def.Kind == "entry";
                    // afternoon: halls, stairs and wet rooms ~2/3 of before (audit H2: brighter than the daylit rooms);
                    // night: kitchens and halls on, softer; tomorrow: the few lamps left on read as lamps (audit C1)
                    l.intensity = state.Lights != "on" ? 1.6f : Daylight ? (windowless ? 2.6f : 2.0f) : (level == "lit" ? 3.2f : 2.4f);
                    l.range = range;
                    l.shadows = LightShadows.Soft;
                    l.lightmapBakeType = LightmapBakeType.Baked;
                    if (lightsOnly)
                    {
                        // a level's lamp copied into the core's bake: the core walls a flat shares (lift, stair, corridor) get
                        // that flat's light, or they bake black beside a lit room. No fitting (the level has it).
                        l.name = "CoreBake_" + l.name;
                        if (!r.Def.Outdoor) l.transform.position = new Vector3(s.x, y0 + clear - (state.Lights == "on" ? 0.5f : 0.14f), s.y);
                        continue;
                    }
                    if (r.Def.Outdoor)
                    {
                        var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        Object.DestroyImmediate(bulb.GetComponent<Collider>());
                        bulb.name = "Bulb";
                        bulb.transform.SetParent(parent, false);
                        bulb.transform.position = new Vector3(s.x, hy + 0.12f, s.y);
                        bulb.transform.localScale = new Vector3(0.07f, 0.1f, 0.07f);
                        bulb.GetComponent<MeshRenderer>().sharedMaterial = HarrowMesh.Mat(level == "lit" ? "HW_BulbLit" : "HW_BulbDim");
                        bulb.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                        statics.Add(bulb);
                    }
                    else
                    {
                        // P6: a real fitting round the lamp (opal flush light or enamel pendant), the lamp inside it
                        HarrowProps.Parent = parent; HarrowProps.Statics = statics;
                        HarrowProps.Fitting(r, new Vector3(s.x, 0, s.y), y0 + clear, lit: true);
                        // today the lamp's centre sits lower so the ceiling takes a broad wash, not a burnt disc round the fitting
                        l.transform.position = new Vector3(s.x, y0 + clear - (state.Lights == "on" ? 0.5f : 0.14f), s.y);
                    }
                }
            }
        }
    }
}
