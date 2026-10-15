using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// What was left in each room when Saltmarsh closed, densely: wards of iron beds with stained mattresses and
    /// nightstands, a waiting row in the rotunda, shelves of linen and bleach, tubs in the baths, tanks and tools in the
    /// boiler room. Then the grime: pools and dirt on floors, water blooms on upper walls, rust running under radiators
    /// and window bars (decal quads, tools/hl/decals.py). Props not converted yet are skipped (PropKit.Has).
    /// Layouts are hand-placed per room; small scatter uses a seeded RNG per room so builds are stable.
    /// </summary>
    public static class SaltmarshDressing
    {
        private static Transform _root;
        private static List<GameObject> _static;
        private static WorldMap _map;
        private static SaltmarshGeometry.Result _shell;
        private static System.Random _rng;

        public static void Dress(Room room, WorldMap map, SaltmarshGeometry.Result shell, Transform root, List<GameObject> statics)
        {
            _root = root; _static = statics; _map = map; _shell = shell;
            _rng = new System.Random(room.Id.Aggregate(17, (h, c) => h * 31 + c));
            Layout(room);
            Hides(room);
            UnderWindows(room);
            Grime(room);
        }

        // things hung on walls or ceilings stay where they are put; everything else set "on" something must rest on it
        private static readonly HashSet<string> WallMounted = new HashSet<string> { "SM_Mirror", "SM_CagedSconce", "SM_WallClock", "SM_FluorescentTwin", "SM_Chalkboard" };
        private static readonly List<GameObject> OnSomething = new List<GameObject>();

        /// <summary>Clears the settle list (call once before dressing the rooms).</summary>
        public static void BeginBuild() => OnSomething.Clear();

        /// <summary>
        /// Gravity for set dressing (owner 2026-10-14: boxes and bottles floated in the air beside a shelf). Everything put
        /// on a shelf, desk or table is dropped onto the first surface below its base: the real shelf board, the desk top,
        /// or the floor when its support was removed (KeepDoorwaysClear). Run after all rooms are dressed and cleared.
        /// </summary>
        public static int Settle()
        {
            Physics.SyncTransforms();
            int moved = 0;
            foreach (var go in OnSomething)
            {
                if (go == null) continue;
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var own = go.GetComponentsInChildren<Collider>();
                foreach (var c in own) c.enabled = false;
                float best = float.NegativeInfinity;
                // sample the footprint (centre and four inset corners): the highest support under the base wins
                var ex = b.extents * 0.6f;
                foreach (var o in new[] { Vector3.zero, new Vector3(ex.x, 0, ex.z), new Vector3(-ex.x, 0, ex.z), new Vector3(ex.x, 0, -ex.z), new Vector3(-ex.x, 0, -ex.z) })
                {
                    var from = new Vector3(b.center.x + o.x, b.min.y + 0.12f, b.center.z + o.z);
                    if (Physics.Raycast(from, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) best = Mathf.Max(best, hit.point.y);
                }
                foreach (var c in own) c.enabled = true;
                if (float.IsNegativeInfinity(best)) continue;
                float dy = best + 0.002f - b.min.y;
                if (Mathf.Abs(dy) < 0.004f) continue;
                go.transform.position += Vector3.up * dy;
                moved++;
            }
            Physics.SyncTransforms();
            return moved;
        }

        /// <summary>
        /// Every doorway and opening keeps a clear walkway on both sides (owner: a gurney blocked a door). Anything with
        /// collision inside a 1.4 m wide, 1.6 m deep box either side of the gap is removed. Walls, floors, doors and the
        /// stair are never touched. Run after all rooms are dressed.
        /// </summary>
        public static int KeepDoorwaysClear(WorldMap map, Transform root, List<GameObject> statics)
        {
            Physics.SyncTransforms();
            int removed = 0;
            foreach (var d in map.Doors.Where(d => !d.Backstage))
            {
                var a = d.A;
                float px = d.Def.Pos[0], py = d.Def.Pos[1];
                bool horiz = Mathf.Abs(py - a.Y) < 0.3f || Mathf.Abs(py - (a.Y + a.D)) < 0.3f;
                Vector3 normal = horiz ? Vector3.forward : Vector3.right;
                int floor = d.Stairs ? Mathf.Max(d.A.Floor, d.B.Floor) : d.A.Floor;
                var at = SaltmarshBuilder.U(px, py, floor, 1.0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    var centre = at + normal * side * 0.95f;
                    var half = horiz ? new Vector3(0.7f, 0.9f, 0.8f) : new Vector3(0.8f, 0.9f, 0.7f);
                    foreach (var col in Physics.OverlapBox(centre, half))
                    {
                        var prop = PropRoot(col.transform, root);
                        if (prop == null) continue;
                        statics.Remove(prop);
                        Object.DestroyImmediate(prop);
                        removed++;
                    }
                    Physics.SyncTransforms();
                }
            }
            return removed;
        }

        /// <summary>The placed prop a collider belongs to, or null for the building itself (walls, floors, doors, stair).</summary>
        private static GameObject PropRoot(Transform t, Transform root)
        {
            while (t != null && t.parent != root) t = t.parent;
            if (t == null) return null;
            string n = t.name;
            bool building = n.StartsWith("Hide_") || n.StartsWith("Walls_") || n.StartsWith("Shell_") || n.StartsWith("WardStair") || n.StartsWith("Door_")
                            || n.StartsWith("SM_Wall") || n.StartsWith("SM_Floor") || n.StartsWith("SM_Ceiling") || n.StartsWith("SM_DoorFrame") || n == "Radiator";
            return building ? null : t.gameObject;
        }

        // ---------------------------------------------------------------- placement helpers

        // scanned props face -Z: against the north wall use yaw 0, south 180, east wall 90, west wall -90
        private static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        private static bool Clear(Room room, float x, float y, float gap = 1.6f) =>
            _map.Doors.Where(d => (d.A == room || d.B == room) && !d.Backstage).All(d => Vector2.Distance(new Vector2(d.Def.Pos[0], d.Def.Pos[1]), new Vector2(x, y)) > gap)
            && !(room.Id == "room.stairwell" && x < 42.2f) && !(room.Id == "room.matron_office" && x < 42.2f && y > 2.3f);

        private static GameObject P(Room room, string name, float x, float y, float yaw, float up = 0f, bool col = true, bool force = false)
        {
            if (!PropKit.Has(name) || (!force && !Clear(room, x, y))) return null;
            var go = PropKit.Place(name, SaltmarshBuilder.U(x, y, room.Floor, up), yaw, _root, col);
            _static.Add(go);
            if (up > 0.01f && !WallMounted.Contains(name)) OnSomething.Add(go);
            return go;
        }

        /// <summary>Knocked over: lying on its side (chairs, bins, buckets).</summary>
        private static void Fallen(Room room, string name, float x, float y, float yaw, float side = 90f, float lift = 0.2f)
        {
            var go = P(room, name, x, y, yaw, lift, col: false);
            if (go != null) go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, side);
        }

        private static GameObject K(Room room, string name, float x, float y, float yaw, bool col = true)
        {
            if (!Clear(room, x, y)) return null;
            return SaltmarshBuilder.Kitted(name, SaltmarshBuilder.U(x, y, room.Floor), yaw, collider: col);
        }

        /// <summary>A kit model raised off the floor (a mattress on a bed frame); never blocks anything.</summary>
        private static void KU(Room room, string name, float x, float y, float yaw, float up)
        {
            var go = SaltmarshBuilder.Kitted(name, SaltmarshBuilder.U(x, y, room.Floor, up), yaw, collider: false);
            go.name = name;
        }

        private static float Top(string name) => PropKit.Size(name).y;

        /// <summary>
        /// The golden hand lantern (research/27 Day 45): burnt out, or lit with its flame glowing (emissive) and a small
        /// baked light (no realtime cost: the tier light budgets are unchanged). No collider: it never blocks a walker.
        /// </summary>
        private static void Lantern(Room room, float x, float y, float yaw, float up, bool lit)
        {
            var pos = SaltmarshBuilder.U(x, y, room.Floor, up);
            var go = SaltmarshBuilder.Kitted(lit ? "SM_HandLanternLit" : "SM_HandLantern", pos, yaw, collider: false);
            go.name = lit ? "HandLanternLit" : "HandLantern";
            if (!lit) return;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;   // its flame lights the room through it
            SaltmarshBuilder.LanternLight(pos + Vector3.up * 0.14f);
        }

        /// <summary>Small things scattered on the floor along the walls (papers, cans, bottles, boots).</summary>
        private static void Scatter(Room room, int count, params string[] names)
        {
            for (int i = 0; i < count; i++)
            {
                string n = names[_rng.Next(names.Length)];
                float side = _rng.Next(4);
                float x = side < 2 ? R(room.X + 0.6f, room.X + room.W - 0.6f) : side == 2 ? room.X + R(0.35f, 0.8f) : room.X + room.W - R(0.35f, 0.8f);
                float y = side >= 2 ? R(room.Y + 0.6f, room.Y + room.D - 0.6f) : side == 0 ? room.Y + R(0.35f, 0.8f) : room.Y + room.D - R(0.35f, 0.8f);
                P(room, n, x, y, R(0, 360), 0.002f, col: false);
            }
        }

        // ---------------------------------------------------------------- rooms

        private static void Layout(Room room)
        {
            float x0 = room.X, y0 = room.Y, x1 = room.X + room.W, y1 = room.Y + room.D, cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;
            switch (room.Id)
            {
                case "room.ambulance_bay":
                    K(room, "SM_Gurney", x0 + 2.2f, y0 + 2.5f, 80f); K(room, "SM_Gurney", x0 + 2.0f, y1 - 2.0f, 100f);
                    P(room, "SM_Wheelchair", x1 - 2.5f, y0 + 1.6f, 200f);
                    P(room, "SM_Crate", x1 - 0.7f, y1 - 0.7f, 8f); P(room, "SM_Crate", x1 - 1.5f, y1 - 0.65f, -12f);
                    var box = P(room, "SM_CardboardBox", x1 - 0.75f, y1 - 0.7f, 30f, Top("SM_Crate"), col: false);
                    P(room, "SM_PropaneTank", x0 + 0.5f, y0 + 0.6f, 0f); P(room, "SM_Toolbox", x0 + 1.2f, y0 + 0.5f, 70f, col: false);
                    P(room, "SM_TrashBag", x0 + 0.7f, y1 - 0.6f, 40f, col: false); P(room, "SM_TrashBag", x0 + 1.3f, y1 - 0.5f, 110f, col: false);
                    P(room, "SM_RubberBoots", x0 + 3.2f, y0 + 0.4f, 15f, col: false);
                    P(room, "SM_FuseBox", x0 + 0.33f, cy + 1.8f, -90f);
                    Scatter(room, 5, "SM_RustedCan", "SM_OfficePapers", "SM_BleachBottle");
                    break;
                case "room.rotunda":
                    P(room, "SM_OfficeDesk", 17f, 3.0f, 0f, force: true).name = "Hide_rotunda_desk_prop"; P(room, "SM_SchoolChair", 17f, 1.7f, 0f);
                    P(room, "SM_BinderClosed", 17.5f, 3.0f, 10f, Top("SM_OfficeDesk"), false, true); P(room, "SM_Clipboard", 16.3f, 2.9f, -20f, Top("SM_OfficeDesk"), false, true);
                    P(room, "SM_OilLamp", 18.2f, 3.1f, 0f, Top("SM_OfficeDesk"), false, true);
                    for (int i = 0; i < 4; i++) P(room, "SM_WoodBench", x0 + 0.45f, y0 + 4f + i * 2.2f, -90f);
                    P(room, "SM_GrandfatherClock", x1 - 0.33f, y1 - 2f, 90f);
                    P(room, "SM_Mirror", cx + 2f, y1 - 0.113f, 0f, 1.25f, col: false, force: true);
                    P(room, "SM_SchoolChair", x1 - 2f, y1 - 1.2f, 200f); P(room, "SM_SchoolChair", cx + 1.5f, cy + 2.4f, 140f);
                    P(room, "SM_TrashCan", x1 - 0.8f, y0 + 0.8f, 0f); P(room, "SM_Chalkboard", x1 - 1.6f, y0 + 1.2f, 210f);
                    P(room, "SM_CagedSconce", x0 + 0.203f, cy, -90f, 2.1f, col: false, force: true); P(room, "SM_CagedSconce", x1 - 0.203f, cy, 90f, 2.1f, col: false, force: true);
                    Prop(room, "SM_WallClock", cx, y1 - 0.12f, 180f, 2.5f);
                    Fallen(room, "SM_SchoolChair", cx - 2.5f, cy - 2f, 70f); Fallen(room, "SM_TrashCan", x1 - 3f, y0 + 1.6f, 200f, 90f, 0.3f);
                    Scatter(room, 6, "SM_OfficePapers", "SM_BinderOpen", "SM_Spectacles", "SM_RustedCan");
                    break;
                case "room.ward_lower":
                case "room.ward_upper":
                    for (int i = 0; i < 6; i++)
                    {
                        float bx = x0 + 1.4f + i * 2.6f, tilt = R(-6f, 6f);
                        bool pulled = i == 2 || (i == 4 && room.Floor == 1);
                        float by = y1 - (pulled ? 2.6f : 1.1f);
                        var bed = P(room, "SM_BedFrame", bx, by, 180f + tilt + (pulled ? 25f : 0f));
                        if (bed != null && i != 3) KU(room, "SM_Mattress", bx, by, 180f + tilt + (pulled ? 25f : 0f) + R(-4f, 4f), 0.43f);
                        if (i < 5) P(room, "SM_Nightstand", bx + 1.15f, y1 - 0.36f, 0f);
                    }
                    P(room, "SM_Spectacles", x0 + 2.55f, y1 - 0.36f, 30f, Top("SM_Nightstand"), false, true);
                    P(room, "SM_OilLamp", x0 + 7.75f, y1 - 0.36f, 0f, Top("SM_Nightstand"), false, true);
                    P(room, "SM_CassettePlayer", x0 + 12.95f, y1 - 0.36f, 200f, Top("SM_Nightstand"), false, true);
                    P(room, "SM_Wheelchair", x1 - 2.6f, y0 + 1.4f, room.Floor == 0 ? 250f : 30f);
                    P(room, "SM_WoodChair", x0 + 4.2f, y0 + 2.4f, 160f); P(room, "SM_MetalStool", x0 + 9f, y0 + 1.6f, 0f);
                    P(room, "SM_Chalkboard", x0 + 1.4f, y0 + 1.1f, 160f);
                    P(room, "SM_MedicalBox", x0 + 6.3f, y1 - 3.2f, 15f, col: false); P(room, "SM_Bucket", x1 - 1f, y1 - 2.4f, 0f, col: false);
                    if (room.Floor == 1) P(room, "SM_Clipboard", x0 + 11f, y1 - 3f, 60f, col: false);
                    P(room, "SM_WoodTable", cx, y0 + 3.2f, 3f);
                    P(room, "SM_MetalJug", cx - 0.6f, y0 + 3.2f, 0f, Top("SM_WoodTable"), false, true);
                    P(room, "SM_BleachBottle", cx + 0.3f, y0 + 3.0f, 40f, Top("SM_WoodTable"), false, true);
                    P(room, "SM_BinderOpen", cx + 0.8f, y0 + 3.3f, -15f, Top("SM_WoodTable"), false, true);
                    Fallen(room, "SM_WoodChair", cx + 1.6f, y0 + 2.1f, R(0, 360));
                    Fallen(room, "SM_Bucket", x1 - 1.6f, y1 - 3.1f, R(0, 360), 90f, 0.18f);
                    for (int i = 0; i < 3; i++) P(room, "SM_CagedSconce", x0 + 3f + i * 5f, y0 + 0.203f, 180f, 2.1f, col: false, force: true);
                    Scatter(room, 5, "SM_OfficePapers", "SM_RustedCan", "SM_BleachBottle", "SM_Spectacles");
                    break;
                case "room.linen_store":
                    P(room, "SM_SteelShelves", x0 + 1.2f, y0 + 0.36f, 180f); P(room, "SM_SteelShelves", x0 + 3.4f, y0 + 0.36f, 180f);
                    P(room, "SM_SteelShelves", x1 - 0.36f, cy, 90f);
                    foreach (var (sx, h) in new[] { (x0 + 1.0f, 0.02f), (x0 + 1.4f, 0.55f), (x0 + 3.2f, 1.05f), (x0 + 3.6f, 0.02f) })
                        P(room, "SM_CardboardBox", sx, y0 + 0.36f, R(-10f, 10f), h, false, true);
                    foreach (var (sx, h) in new[] { (x0 + 0.9f, 1.05f), (x0 + 1.1f, 1.05f), (x0 + 3.0f, 0.55f), (x0 + 3.3f, 0.55f), (x0 + 3.6f, 0.55f) })
                        P(room, _rng.Next(2) == 0 ? "SM_BleachBottle" : "SM_CleanerBottle", sx, y0 + 0.3f, R(0, 360), h, false, true);
                    P(room, "SM_PaintedCabinet", x1 - 1.0f, y1 - 0.42f, 0f);
                    KU(room, "SM_Mattress", x0 + 2.5f, y1 - 0.6f, 12f, 0.002f);
                    P(room, "SM_Bucket", x0 + 5.2f, y0 + 0.5f, 0f, col: false); P(room, "SM_BleachBottle", x0 + 5.6f, y0 + 0.6f, 120f, col: false);
                    P(room, "SM_TrashBag", x1 - 0.8f, y0 + 0.6f, 20f, col: false);
                    Scatter(room, 3, "SM_CleanerBottle", "SM_RustedCan");
                    break;
                case "room.annexe_hall":
                    K(room, "SM_Gurney", x0 + 4f, y1 - 1.2f, 2f); P(room, "SM_Wheelchair", x1 - 4f, y0 + 1.2f, 160f);
                    for (int i = 0; i < 2; i++) P(room, "SM_WoodBench", x0 + 7f + i * 2.4f, y1 - 0.36f, 0f);
                    P(room, "SM_FuseBox", x0 + 9.5f, y0 + 0.33f, 180f);
                    Lantern(room, x0 + 6.1f, y1 - 0.5f, -15f, 0f, lit: true);                     // someone's light, left where the lamps fail
                    Scatter(room, 4, "SM_OfficePapers", "SM_RustedCan", "SM_TrashBag");
                    break;
                case "room.hydro_baths":
                    for (int i = 0; i < 3; i++) K(room, "SM_Bathtub", x0 + 2.6f + (i % 2) * 4f, y0 + 3f + i * 4f, 90f + R(-4f, 4f));
                    P(room, "SM_MetalStool", x1 - 1.5f, y0 + 6f, 0f); P(room, "SM_Bucket", x0 + 1f, y1 - 1.5f, 0f, col: false);
                    P(room, "SM_MetalJug", x0 + 4.3f, y0 + 1f, 30f, col: false); P(room, "SM_CleanerBottle", x1 - 0.6f, y1 - 0.8f, 60f, col: false);
                    P(room, "SM_MetalRack", x1 - 0.42f, y1 - 3f, 90f);
                    for (int i = 0; i < 3; i++) K(room, "SM_Radiator", x1 - 0.3f, y0 + 3f + i * 4f, -90f);
                    Scatter(room, 3, "SM_RustedCan", "SM_BleachBottle");
                    break;
                case "room.boiler":
                    Boiler(room, cx, cy);
                    for (int i = 0; i < 6; i++) SaltmarshBuilder.Kitted("SM_Pipe2m", SaltmarshBuilder.U(x0 + 1f + i * 2f, y1 - 0.4f, room.Floor, SaltmarshGeometry.WallH - 0.5f), 0f, collider: false);
                    P(room, "SM_PropaneTank", x0 + 0.6f, y0 + 0.6f, 0f); P(room, "SM_PropaneTank", x0 + 1.2f, y0 + 0.5f, 30f);
                    P(room, "SM_MetalRack", x1 - 0.42f, y0 + 2.5f, 90f); P(room, "SM_Toolbox", x1 - 0.5f, y0 + 2.5f, 90f, 0.9f, false, true);
                    P(room, "SM_Crate", x0 + 0.6f, y1 - 0.7f, 10f); P(room, "SM_MetalStool", x0 + 3f, y0 + 1.5f, 30f);
                    P(room, "SM_TrashCanRusty", x1 - 1f, y1 - 1f, 0f); P(room, "SM_FuseBox", x0 + 0.33f, cy + 2f, -90f);
                    Scatter(room, 5, "SM_RustedCan", "SM_RubberBoots", "SM_MetalJug");
                    break;
                case "room.morgue":
                    K(room, "SM_Gurney", x0 + 2.5f, cy - 1.2f, 90f); K(room, "SM_Gurney", x0 + 2.5f, cy + 1.4f, 92f);
                    P(room, "SM_PaintedCabinet", x1 - 0.42f, cy, 90f); P(room, "SM_MetalRack", x1 - 0.42f, y0 + 1.2f, 90f);
                    P(room, "SM_Bucket", x0 + 4.6f, cy, 0f, col: false); P(room, "SM_MedicalBox", x1 - 2.2f, y0 + 1f, 0f, col: false);
                    KU(room, "SM_Mattress", x0 + 2.5f, cy - 1.2f, 92f, 0.9f);
                    Lantern(room, x0 + 4.2f, cy - 0.6f, 35f, 0f, lit: false);                     // burnt out on the tiles
                    Scatter(room, 3, "SM_BleachBottle", "SM_CleanerBottle");
                    break;
                case "room.matron_office":
                    P(room, "SM_OfficeDesk", 45f, 3.0f, 180f); P(room, "SM_SchoolChair", 45f, 4.3f, 180f);
                    P(room, "SM_Bookshelf", x1 - 0.4f, 6.2f, 90f); P(room, "SM_PaintedCabinet", x1 - 0.42f, 1.4f, 90f);
                    P(room, "SM_Clipboard", 44.4f, 3.0f, 0f, Top("SM_OfficeDesk"), false); P(room, "SM_BinderOpen", 45.6f, 2.9f, 0f, Top("SM_OfficeDesk"), false);
                    P(room, "SM_OilLamp", 46.2f, 3.2f, 0f, Top("SM_OfficeDesk"), false); P(room, "SM_Spectacles", 44.9f, 2.8f, 60f, Top("SM_OfficeDesk"), false);
                    P(room, "SM_Mirror", 46.5f, y1 - 0.113f, 0f, 1.25f, col: false, force: true);
                    Prop(room, "SM_WallClock", 45f, y0 + 0.12f, 0f, 2.5f);
                    Lantern(room, x1 - 0.42f, 1.4f, 20f, Top("SM_PaintedCabinet"), lit: true);     // still burning on the cabinet
                    Scatter(room, 3, "SM_OfficePapers", "SM_BinderClosed");
                    break;
                case "room.solarium":
                    for (int i = 0; i < 3; i++) P(room, "SM_Wheelchair", x0 + 3f + i * 4f, y1 - 1.6f, 180f + i * 12f);
                    P(room, "SM_DayBed", x0 + 1.4f, cy, 90f); P(room, "SM_WoodTable", cx, cy, 15f);
                    P(room, "SM_WoodChair", cx - 1f, cy - 0.8f, 40f); P(room, "SM_WoodChair", cx + 1.1f, cy + 0.6f, 220f);
                    P(room, "SM_Suitcase01", x1 - 1.2f, y0 + 1f, 100f); P(room, "SM_RubberBoots", x1 - 2f, y0 + 0.6f, 200f, col: false);
                    Fallen(room, "SM_WoodChair", x1 - 3f, cy + 1f, 120f);
                    Scatter(room, 4, "SM_OfficePapers", "SM_Spectacles", "SM_RustedCan");
                    break;
            }
        }

        /// <summary>The hiding places in the map data, made real: a bed to lie under, a wardrobe or locker to stand in, a
        /// tub, a ward screen (the rotunda's is the reception desk, placed over its spot in Layout).</summary>
        private static void Hides(Room room)
        {
            foreach (var h in room.Def.Hides)
            {
                float x = h.Pos[0], y = h.Pos[1];
                var toCentre = new Vector3(room.X + room.W / 2f - x, 0f, room.Y + room.D / 2f - y);
                float face = Mathf.Atan2(toCentre.x, toCentre.z) * Mathf.Rad2Deg;      // kit front (+Z) toward the room
                GameObject go = null;
                switch (h.Type)
                {
                    case "bed":
                        go = PropKit.Has("SM_BedFrame") ? PropKit.Place("SM_BedFrame", SaltmarshBuilder.U(x, y, room.Floor), Mathf.Abs(toCentre.x) > Mathf.Abs(toCentre.z) ? 0f : 90f, _root, true) : null;
                        if (go != null) { _static.Add(go); KU(room, "SM_Mattress", x, y, go.transform.eulerAngles.y, 0.43f); }
                        break;
                    case "closet":
                    case "cabinet":
                        if (h.Id.Contains("desk")) continue;
                        go = SaltmarshBuilder.Kitted("SM_Wardrobe", SaltmarshBuilder.U(x, y, room.Floor), face, collider: true);
                        break;
                    case "tub":
                        go = SaltmarshBuilder.Kitted("SM_Bathtub", SaltmarshBuilder.U(x, y, room.Floor), Mathf.Abs(toCentre.x) > Mathf.Abs(toCentre.z) ? 0f : 90f, collider: true);
                        break;
                    case "curtain":
                        go = SaltmarshBuilder.Kitted("SM_Screen", SaltmarshBuilder.U(x, y, room.Floor) + toCentre.normalized * 0.45f, face, collider: true);
                        break;
                }
                if (go != null) go.name = "Hide_" + h.Id.Replace("hide.", "");
            }
        }

        /// <summary>A cast-iron radiator under every window of a room people lived in.</summary>
        private static void UnderWindows(Room room)
        {
            if (room.Def.Kind != "room" && room.Def.Kind != "hub" && room.Id != "room.solarium") return;
            foreach (var w in _shell.Windows.Where(w => w.RoomId == room.Id))
            {
                var into = Quaternion.Euler(0, w.Yaw, 0) * Vector3.back;
                var go = SaltmarshBuilder.Kitted("SM_Radiator", w.Pos + into * 0.3f, w.Yaw + 180f, collider: true);
                go.name = "Radiator";
            }
        }

        private static void Prop(Room room, string name, float x, float y, float yaw, float up)
        {
            if (!PropKit.Has(name)) return;
            _static.Add(PropKit.Place(name, SaltmarshBuilder.U(x, y, room.Floor, up), yaw, _root, false));
        }

        /// <summary>The boiler: a riveted tank on legs, rust over green enamel (no CC0 boiler exists).</summary>
        private static void Boiler(Room room, float cx, float cy)
        {
            var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tank.name = "Boiler";
            tank.transform.SetParent(_root, false);
            tank.transform.position = SaltmarshBuilder.U(cx, cy + 1f, room.Floor, 1.5f);
            tank.transform.localScale = new Vector3(2.2f, 1.5f, 2.2f);
            tank.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(KitMaterials.MaterialFolder + "/M_Rust.mat");
            _static.Add(tank);
        }

        // ---------------------------------------------------------------- grime (decal quads)

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        internal static Material DecalMat(string name, float smoothness)
        {
            if (Mats.TryGetValue(name, out var m) && m != null) return m;
            string path = $"{KitMaterials.MaterialFolder}/M_Decal_{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Environment/Textures/Decals/T_{name}_A.png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_ReceiveShadows", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent - 50;       // before glass and the veil
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        private static void Decal(string tex, Vector3 pos, Quaternion rot, Vector2 size, float smoothness)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Grime_" + tex;
            q.transform.SetParent(_root, false);
            q.transform.SetPositionAndRotation(pos, rot);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = DecalMat(tex, smoothness);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;          // lit by probes: decals stay out of the lightmap
        }

        private static void Grime(Room room)
        {
            float x0 = room.X, y0 = room.Y, x1 = room.X + room.W, y1 = room.Y + room.D;
            float floorY = room.Floor * SaltmarshGeometry.FloorH;
            int area = Mathf.RoundToInt(room.W * room.D);
            // floors: dirt gathers at the wall bases; old water pools lie in the open
            for (int i = 0; i < area / 7; i++)
            {
                bool wallSide = _rng.NextDouble() < 0.6;
                float x = R(x0 + 0.5f, x1 - 0.5f), y = R(y0 + 0.5f, y1 - 0.5f);
                if (wallSide) { if (_rng.Next(2) == 0) y = _rng.Next(2) == 0 ? y0 + 0.45f : y1 - 0.45f; else x = _rng.Next(2) == 0 ? x0 + 0.45f : x1 - 0.45f; }
                if (!Clear(room, x, y, 1.0f)) continue;
                string tex = wallSide ? "StainGrime" : (_rng.NextDouble() < 0.5 ? "StainPool" : "StainGrime");
                float s = tex == "StainPool" ? R(1.2f, 2.4f) : R(0.9f, 1.8f);
                Decal(tex, new Vector3(x, floorY + 0.006f + i * 0.0004f, y), Quaternion.Euler(90f, R(0, 360), 0f), new Vector2(s, s * R(0.7f, 1.2f)), tex == "StainPool" ? 0.65f : 0.1f);
            }
            // walls: water blooms from the ceiling, rust running from under every window
            var windows = _shell.Windows.Where(w => w.RoomId == room.Id).ToList();
            foreach (var w in windows)
            {
                var into = Quaternion.Euler(0, w.Yaw, 0) * Vector3.back;             // from the window into the room
                Decal("StainRust", w.Pos + Vector3.up * 0.55f + into * 0.115f, Quaternion.LookRotation(-into), new Vector2(0.9f, 1.1f), 0.2f);
            }
            var walls = new[] { (new Vector3(x0, 0, 0), Vector3.right, y0, y1, false), (new Vector3(x1, 0, 0), Vector3.left, y0, y1, false),
                                (new Vector3(0, 0, y0), Vector3.forward, x0, x1, true), (new Vector3(0, 0, y1), Vector3.back, x0, x1, true) };
            foreach (var (line, into, a, b, alongX) in walls)
            {
                for (float t = a + 1.5f; t < b - 1.5f; t += 3.2f)
                {
                    if (_rng.NextDouble() > 0.45) continue;
                    float x = alongX ? t : line.x, y = alongX ? line.z : t;
                    if (!Clear(room, x, y, 1.4f) || windows.Any(w => Vector2.Distance(new Vector2(w.Pos.x, w.Pos.z), new Vector2(x, y)) < 1.4f)) continue;
                    float w2 = R(1.4f, 2.6f), h = R(1.4f, 2.2f);
                    var pos = new Vector3(x, floorY + SaltmarshGeometry.WallH - h / 2f - 0.02f, y) + into * (SaltmarshGeometry.Thick / 2f + 0.012f);
                    Decal("StainWallWater", pos, Quaternion.LookRotation(-into), new Vector2(w2, h), 0.25f);
                }
            }
        }
    }
}
