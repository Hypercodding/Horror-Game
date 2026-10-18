using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court's real furniture (Tomorrow's Files P6): each greybox furniture block becomes the props it stands for
    /// (the 1960s kitchen run, the iron bed, the sofa...), fitted into the SAME footprint against the same wall, so the
    /// sim's obstacles (data/obstacles/harrow_court.yaml) do not change. Colliders stay the footprint boxes. A block with
    /// no model yet stays a block. Models: Assets/Art/Environment/Harrow/Models (own work), Assets/Art/Props (Poly Haven
    /// CC0), Assets/Art/Environment (the golden kit). Front of every model is local -Z, origin anywhere (fitted by bounds).
    /// </summary>
    public static class HarrowProps
    {
        private static readonly string[] Folders = { HarrowArt.ModelFolder, "Assets/Art/Props", "Assets/Art/Environment" };
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Bounds> BoundsCache = new Dictionary<string, Bounds>();

        public static Transform Parent;
        public static List<GameObject> Statics;

        /// <summary>Are the homes' lamps on in the state being built (MapStateDef.Lights == "on": Today's evening)? Set by the
        /// builder before HarrowDressing.Furniture. On: the standard and table lamps glow and bring a baked warm point light;
        /// off: their shades take the _Off material (no emission) and no light.</summary>
        public static bool LightsOn = true;

        public static void BeginBuild() { Cache.Clear(); BoundsCache.Clear(); Placed.Clear(); PlacedIn.Clear(); PutLog.Clear(); CurrentRoom = null; }

        /// <summary>Every model put, in order (HarrowDressing.Place takes the ones its Dress call put).</summary>
        public static readonly List<GameObject> PutLog = new List<GameObject>();

        /// <summary>The room the builder is furnishing (set round Dress): each piece put meanwhile belongs to it, so the
        /// builder can keep it inside that room's walls (HarrowBuilder.KeepInside).</summary>
        public static Room CurrentRoom;
        public static readonly Dictionary<GameObject, Room> PlacedIn = new Dictionary<GameObject, Room>();

        /// <summary>Every furniture model put this build: lit by the rooms' light probes, not lightmaps (owner QA 2026-10-17:
        /// curtains, bookcases and wardrobes baked near-black against their walls and windows at the scenes' 8 texels/m).</summary>
        public static readonly HashSet<GameObject> Placed = new HashSet<GameObject>();

        public static GameObject Load(string name)
        {
            if (Cache.TryGetValue(name, out var go)) return go;
            go = Folders.Select(f => AssetDatabase.LoadAssetAtPath<GameObject>($"{f}/{name}.fbx")).FirstOrDefault(g => g != null);
            Cache[name] = go;
            return go;
        }

        /// <summary>LOD0 bounds of a model in its own space.</summary>
        public static Bounds LocalBounds(string name)
        {
            if (BoundsCache.TryGetValue(name, out var b)) return b;
            var prefab = Load(name);
            bool first = true;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.Contains("_LOD") && !mf.name.EndsWith("_LOD0")) continue;
                var mb = mf.sharedMesh.bounds;
                var m = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var c in Corners(mb))
                {
                    var p = m.MultiplyPoint3x4(c);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            BoundsCache[name] = b;
            return b;
        }

        private static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (int i = 0; i < 8; i++)
                yield return b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        }

        /// <summary>Puts a model so its LOD0 bounds' footprint centre is at (x, z), its bottom at y, turned by yaw.</summary>
        public static GameObject Put(string name, float x, float z, float y, float yaw, float scale = 1f, string objName = null)
        {
            var prefab = Load(name);
            if (prefab == null) return null;
            var b = LocalBounds(name);
            if (FacesPlusZ(name)) yaw += 180f;
            var rot = Quaternion.Euler(0, yaw, 0);
            var c = rot * (b.center * scale);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Parent);
            go.transform.SetPositionAndRotation(new Vector3(x - c.x, y - (b.center.y - b.extents.y) * scale, z - c.z), rot);
            go.transform.localScale = Vector3.one * scale;
            if (objName != null) go.name = objName;
            Statics?.Add(go);
            Placed.Add(go);
            PutLog.Add(go);
            if (CurrentRoom != null) PlacedIn[go] = CurrentRoom;
            return go;
        }

        /// <summary>The own-work Harrow models are modelled front toward Blender -Y, which the FBX export brings out as Unity
        /// +Z (the scanned props face -Z): they are turned round when placed.</summary>
        public static bool FacesPlusZ(string name) => name.StartsWith("SM_Hw");

        /// <summary>The direction into the room from the wall a footprint stands against (Unity x/z).</summary>
        public static Vector3 Inward(Room r, Rect rect)
        {
            float dN = r.Y + r.D - rect.yMax, dS = rect.yMin - r.Y, dE = r.X + r.W - rect.xMax, dW = rect.xMin - r.X;
            float m = Mathf.Min(Mathf.Min(dN, dS), Mathf.Min(dE, dW));
            return m == dN ? Vector3.back : m == dS ? Vector3.forward : m == dE ? Vector3.left : Vector3.right;
        }

        /// <summary>Yaw that turns a model's front (local -Z) toward <paramref name="inward"/>.</summary>
        public static float Yaw(Vector3 inward) => Mathf.Atan2(-inward.x, -inward.z) * Mathf.Rad2Deg;

        // ---------------------------------------------------------------- the blocks

        /// <summary>Dresses one furniture footprint. False when there is no model for it (the caller keeps the block).</summary>
        public static bool Dress(string item, Room r, Rect rect, float y0)
        {
            if (HarrowFixtures.Dress(item, r, rect, y0)) return true;    // round 3: bath, basin, plant, laundry, 1B, piano
            string kind = r.Id.Substring(5);
            kind = kind.Contains('_') ? kind.Substring(kind.LastIndexOf('_') + 1) : kind;
            var inward = Inward(r, rect);
            switch (item)
            {
                case "Counter": return Run(rect, y0, inward, new[] { "SM_HwCooker", "SM_HwSinkUnit", "SM_HwBaseUnit" }, wallUnits: true, kitchen: kind == "kitchen");
                case "Fridge": return Run(rect, y0, inward, new[] { "SM_HwBaseUnit", "SM_HwBaseUnit" }, wallUnits: false, kitchen: kind == "kitchen");
                case "Bench" when kind == "darkroom": return Run(rect, y0, inward, new[] { "SM_HwBaseUnit", "SM_HwBaseUnit", "SM_HwBaseUnit" }, wallUnits: false);
                case "Table" when kind == "kitchen": return KitchenTable(rect, y0, inward);
                case "Wardrobe": return Fit(Load("SM_HwWardrobe") != null ? "SM_HwWardrobe" : "SM_Wardrobe", rect, y0, inward);
                case "Bath": return Fit("SM_Bathtub", rect, y0, inward);
                case "Bed": return Bed(rect, y0, inward);
                // the 1970s set (Today: homes people keep). Each falls back to the kit model while its FBX is missing.
                case "SofaSet": return SofaSet(r, rect, y0, inward);
                case "Sofa": return Fit(Or("SM_PhSofa", "SM_HwSofa", "SM_Sofa"), rect, y0, inward);
                case "Armchair": return Fit(Or("SM_PhArmchair", "SM_HwArmchair", "SM_Armchair"), rect, y0, inward);
                case "Sideboard": return Sideboard(rect, y0, inward);
                case "TV": return Television(rect, y0, inward);
                case "CoffeeTable": return Fit(Or("SM_PhCoffeeTable", "SM_HwCoffeeTable", "SM_SideTable"), rect, y0, inward);
                case "StandardLamp": return Lamp(FitGo("SM_HwStandardLamp", rect, y0, inward), "SM_HwStandardLamp", StandardBulb);
                case "Plant": return Fit("SM_HwPlant", rect, y0, inward);
                case "GasFire": return GasFire(r, rect, y0, inward);
                case "Bookcase": return Fit(Tall("SM_HwBookcase", r, rect, inward) ?? Or("SM_HwBookcase", "SM_WoodShelves"), rect, y0, inward);
                case "Shelves": return Fit(Tall("SM_HwBookcase", r, rect, inward) ?? Or("SM_HwBookcase", "SM_WoodShelves"), rect, y0, inward);
                case "DressingTable": return Fit(Or("SM_HwDressingTable", "SM_HwChest"), rect, y0, inward);
                case "TableLamp": return BedsideLamp(rect, y0, inward);
                case "Chest": return ChestWithThings(Or("SM_PhChest", "SM_HwChest", "SM_Nightstand"), rect, y0, inward);
                case "Console": case "HallTable": return Fit(Or("SM_HwHallTable", "SM_SideTable"), rect, y0, inward);
                case "PortersDesk": return Fit("SM_OfficeDesk", rect, y0, inward);
                case "Mailboxes": return Fit("SM_HwMailboxes", rect, y0, inward);
                case "Basin": return Fit("SM_HwBasin", rect, y0, inward);
                case "Bench": return Fit("SM_WoodBench", rect, y0, inward);
                case "MilkCrates": case "Crates": return Fit("SM_Crate", rect, y0, inward);
                case "Bin": return Fit("SM_TrashCanRusty", rect, y0, inward);
                case "CardTable": return Fit("SM_SideTable", rect, y0, inward);
                default: return false;
            }
        }

        /// <summary>The own-work model when its FBX is there, else the kit's stand-in.</summary>
        private static string Or(string model, string fallback) => Load(model) != null ? model : fallback;

        /// <summary>The first of the models whose FBX is there (Poly Haven scan, own work, kit), else the last.</summary>
        private static string Or(params string[] models) => models.FirstOrDefault(m => Load(m) != null) ?? models[models.Length - 1];

        /// <summary>The low chest the house puts where a tall piece cannot stand (under a window): scanned when there is one.</summary>
        private static string LowChest => Or("SM_PhChest", "SM_HwChest", "SM_Nightstand");

        /// <summary>A chest of drawers with a few things on its top (HarrowClutter.Chest).</summary>
        private static bool ChestWithThings(string model, Rect rect, float y0, Vector3 inward)
        {
            var go = FitGo(model, rect, y0, inward);
            if (go == null) return false;
            HarrowClutter.On(go, inward, HarrowClutter.Chest, 3);
            return true;
        }

        /// <summary>The television: the scanned wood-cased set on the small side table (Poly Haven), else the own-work
        /// 1970s console set, else the kit's table.</summary>
        private static bool Television(Rect rect, float y0, Vector3 inward)
        {
            if (Load("SM_PhTV") != null && Load("SM_SideTable") != null)
            {
                var stand = FitGo("SM_SideTable", rect, y0, inward);
                if (stand == null) return false;
                var b = HarrowClutter.WorldBounds(stand);
                var p = new Vector3(b.center.x, 0f, b.center.z) - inward * 0.02f;
                var tv = Put("SM_PhTV", p.x, p.z, b.max.y, Yaw(inward) + 4f);
                if (tv != null) { tv.transform.SetParent(stand.transform, true); PlacedIn.Remove(tv); }
                return true;
            }
            return Fit(Or("SM_HwTV", "SM_SideTable"), rect, y0, inward);
        }

        /// <summary>A tall piece (bookcase, gas fire) never stands across a window: there the low teak chest takes its place.
        /// Null when the tall one is fine.</summary>
        private static string Tall(string model, Room r, Rect rect, Vector3 inward) =>
            Load(model) != null && UnderWindow(r, rect, inward) && Load(LowChest) != null ? LowChest : null;

        /// <summary>Does the footprint stand in front of one of the room's windows? HarrowGeometry puts them in the outside
        /// walls of the rooms people live in on floors 1-4, one per ~3.2 m of the room's wall, evenly spaced.</summary>
        public static bool UnderWindow(Room r, Rect rect, Vector3 inward)
        {
            if (r.Floor < 1 || r.Floor > 4) return false;
            const float o = HarrowGeometry.Outer, eps = 0.05f, half = HarrowGeometry.WindowW / 2f + 0.05f;
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            float wall = inward == Vector3.back ? r.Y + r.D : inward == Vector3.forward ? r.Y : inward == Vector3.left ? r.X + r.W : r.X;
            float far = alongX ? HarrowGeometry.D - o : HarrowGeometry.W - o;
            if (Mathf.Abs(wall - o) > eps && Mathf.Abs(wall - far) > eps) return false;
            float a0 = alongX ? r.X : r.Y, len = alongX ? r.W : r.D;
            float lo = alongX ? rect.xMin : rect.yMin, hi = alongX ? rect.xMax : rect.yMax;
            int n = len < 2f ? 1 : Mathf.Max(1, Mathf.FloorToInt(len / 3.2f));
            for (int i = 0; i < n; i++)
            {
                float m = a0 + len * (i + 0.5f) / n;
                if (hi > m - half && lo < m + half) return true;
            }
            return false;
        }

        /// <summary>The point on the room's wall face behind a footprint (partitions 0.14 m; the outside walls are built
        /// outward, so every face is half a partition in), at the footprint's centre along the wall.</summary>
        private static Vector3 WallPoint(Room r, Rect rect, Vector3 inward)
        {
            float t = HarrowGeometry.Partition / 2f;
            float x = rect.center.x, z = rect.center.y;
            if (inward == Vector3.back) z = r.Y + r.D - t;
            else if (inward == Vector3.forward) z = r.Y + t;
            else if (inward == Vector3.left) x = r.X + r.W - t;
            else x = r.X + t;
            return new Vector3(x, 0f, z);
        }

        /// <summary>A wall-hung model (picture, mirror) on the wall behind a footprint, its bottom at height h.</summary>
        private static GameObject OnWall(string model, Room r, Rect rect, Vector3 inward, float y0, float h)
        {
            if (Load(model) == null) return null;
            var p = WallPoint(r, rect, inward) + inward * (LocalBounds(model).size.z / 2f + 0.004f);
            // never across a door or a window (owner play test 2026-10-17): slide along the wall, or leave it off
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            var clear = HarrowWalls.Clear(r, inward, alongX ? p.x : p.z, LocalBounds(model).size.x / 2f);
            if (clear == null) return null;
            if (alongX) p.x = clear.Value; else p.z = clear.Value;
            // the scanned frame (fancy_picture_frame_01) was imported with its canvas on +Z, the other scans face -Z: turn it
            // round, or the room sees the frame's dark back board (audit: "1A picture is a black rectangle")
            return Put(model, p.x, p.z, y0 + h, Yaw(inward) + (model == "SM_PhPicture" ? 180f : 0f));
        }

        /// <summary>The living room's three-piece group: the sofa against the wall, the coffee table 0.28 m in front of it, a
        /// framed print over it. Footprint about 2.0 x 1.65 m (the walking gap between them belongs to the group).</summary>
        private static bool SofaSet(Room r, Rect rect, float y0, Vector3 inward)
        {
            string sofaModel = Or("SM_PhSofa", "SM_HwSofa", "SM_Sofa");
            var sofa = FitGo(sofaModel, rect, y0, inward);
            if (sofa == null) return false;
            // the scanned Chesterfield (sofa_02, measured): seat 0.40 of 0.71 m, back from 0.15 m behind the centre, arms 0.18 m
            if (sofaModel == "SM_PhSofa") HarrowClutter.Cushions(sofa, inward, SofaSeat, 0.1f, 0.1f);
            string table = Or("SM_PhCoffeeTable", "SM_HwCoffeeTable");
            float deep = Mathf.Abs(inward.x) > 0.5f ? rect.width : rect.height;
            var c = new Vector3(rect.center.x, 0f, rect.center.y);
            var back = c - inward * (deep / 2f);
            if (Load(table) != null)
            {
                float sofaDepth = LocalBounds(sofaModel).size.z * sofa.transform.localScale.x;
                var tb = LocalBounds(table);
                var p = back + inward * Mathf.Min(sofaDepth + 0.28f + tb.size.z / 2f, deep - tb.size.z / 2f);
                var t = Put(table, p.x, p.z, y0, Yaw(inward) + 180f);
                HarrowClutter.On(t, -inward, HarrowClutter.CoffeeTable, 2);
            }
            OnWall(Or("SM_PhPicture", "SM_HwPicture"), r, rect, inward, y0, 1.32f);
            return true;
        }

        /// <summary>The sideboard, a table lamp at its right-hand end.</summary>
        private static bool Sideboard(Rect rect, float y0, Vector3 inward)
        {
            string model = Or("SM_PhSideboard", "SM_HwSideboard", "SM_PaintedCabinet");
            if (model == "SM_PaintedCabinet") return Fit(model, rect, y0, inward);
            var sb = FitGo(model, rect, y0, inward);
            if (sb == null) return false;
            OnTop(sb, model, inward, 0.24f);
            HarrowClutter.On(sb, inward, HarrowClutter.Sideboard, 3, reserveRight: 0.45f);     // clear of the lamp
            return true;
        }

        /// <summary>The bedside cabinet with the table lamp on it.</summary>
        private static bool BedsideLamp(Rect rect, float y0, Vector3 inward)
        {
            string model = Or("SM_HwBedside", "SM_Nightstand");
            var bs = FitGo(model, rect, y0, inward);
            if (bs == null) return false;
            bool clock = Load("SM_PhAlarmClock") != null && LocalBounds(model).size.x * bs.transform.localScale.x > 0.38f;
            OnTop(bs, model, inward, clock ? 0.14f : 0f);                  // the lamp to the right, the clock by it
            if (clock) HarrowClutter.On(bs, inward, HarrowClutter.Bedside, 1, reserveRight: 0.2f);
            return true;
        }

        /// <summary>A table lamp standing on a placed piece: `fromEnd` metres in from its right-hand end (0: centred), a
        /// little back toward the wall.</summary>
        private static void OnTop(GameObject under, string underModel, Vector3 inward, float fromEnd)
        {
            const string lamp = "SM_HwTableLamp";
            if (Load(lamp) == null) return;
            var b = under.GetComponentsInChildren<Renderer>().Select(rr => rr.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
            float half = LocalBounds(underModel).size.x * under.transform.localScale.x / 2f;
            var along = Quaternion.Euler(0, Yaw(inward), 0) * Vector3.right;
            var p = new Vector3(b.center.x, 0f, b.center.z) + (fromEnd > 0f ? along * (half - fromEnd) : Vector3.zero) - inward * 0.04f;
            var go = Put(lamp, p.x, p.z, b.max.y, Yaw(inward) + 25f);
            Lamp(go, lamp, TableBulb);
            if (go == null) return;
            // rides its furniture (with its light): HarrowBuilder.KeepInside may move the piece back inside the walls
            go.transform.SetParent(under.transform, true);
            PlacedIn.Remove(go);
        }

        /// <summary>Seat height of the scanned sofa as a fraction of its height (measured on sofa_02's mesh).</summary>
        private const float SofaSeat = 0.56f;

        /// <summary>Bulb heights above each lamp's foot (blender/scripts/harrow/props.py).</summary>
        private const float StandardBulb = 1.42f, TableBulb = 0.37f;

        private static readonly Color Tungsten = new Color(1f, 0.78f, 0.55f);

        /// <summary>A placed lamp, lit or not (LightsOn): lit, a warm baked point light at the bulb (soft shadows) and the shade
        /// glowing (M_Hw*, emissive, baked); off, the shade takes M_Hw*_Off. The lamp itself casts no shadow (its light is
        /// inside the shade, as the ceiling fittings).</summary>
        private static bool Lamp(GameObject go, string model, float bulbHeight)
        {
            if (go == null) return false;
            string mat = "M_" + model.Substring(3);
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
            if (!LightsOn)
            {
                var off = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{mat}_Off.mat");
                if (off != null)
                    foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
                        rr.sharedMaterials = rr.sharedMaterials.Select(m => m != null && m.name == mat ? off : m).ToArray();
                return true;
            }
            var b = go.GetComponentsInChildren<Renderer>().Select(rr => rr.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
            var l = new GameObject("LampLight_" + model.Substring(5)).AddComponent<Light>();
            l.transform.SetParent(Parent, false);
            l.transform.position = new Vector3(b.center.x, b.min.y + bulbHeight * go.transform.localScale.y, b.center.z);
            l.transform.SetParent(go.transform, true);          // the light rides the lamp (and the lamp its furniture)
            l.type = LightType.Point;
            l.color = Tungsten;
            l.intensity = 3.2f;          // the key light of a room at night (audit H1)
            l.range = 5f;
            l.shadows = LightShadows.Soft;
            l.lightmapBakeType = LightmapBakeType.Baked;
            return true;
        }

        /// <summary>The gas fire and its surround flat on the wall (not the furniture's 0.1 m off it), the over-mantel mirror
        /// above. A window behind it: the low chest instead.</summary>
        private static bool GasFire(Room r, Rect rect, float y0, Vector3 inward)
        {
            const string fire = "SM_HwGasFire";
            if (Load(fire) == null) return false;
            if (UnderWindow(r, rect, inward)) return Fit(LowChest, rect, y0, inward);
            var p = WallPoint(r, rect, inward) + inward * (LocalBounds(fire).size.z / 2f + 0.004f);
            Put(fire, p.x, p.z, y0, Yaw(inward));
            OnWall("SM_HwMirror", r, rect, inward, y0, 1.2f);
            return true;
        }

        /// <summary>One model fitted into a footprint: back to the wall, never scaled up, scaled down to fit (not below 80 %);
        /// allowTurn tries it a quarter turn round too (a bed along the wall).</summary>
        private static bool Fit(string model, Rect rect, float y0, Vector3 inward, bool allowTurn = false) => FitGo(model, rect, y0, inward, allowTurn) != null;

        /// <summary>The iron bedstead along the wall, made up: mattress, sheet, blanket, pillow at its head.</summary>
        private static bool Bed(Rect rect, float y0, Vector3 inward)
        {
            // SM_HwBed: the 1970s divan, the iron bed's footprint and spring height (BedSpringHeight), so the bedding lies the same
            var bed = FitGo(Or("SM_HwBed", "SM_IronBed"), rect, y0, inward, allowTurn: true);
            if (bed == null) return false;
            if (Load("SM_HwBedding") != null)
            {
                var c = bed.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).center;
                Put("SM_HwBedding", c.x, c.z, y0 + BedSpringHeight, bed.transform.eulerAngles.y + 180f);
            }
            return true;
        }

        /// <summary>Height of the old_bed_frame's wire spring above the floor (measured on its mesh).</summary>
        public const float BedSpringHeight = 0.5f;

        private static GameObject FitGo(string model, Rect rect, float y0, Vector3 inward, bool allowTurn = false)
        {
            if (Load(model) == null) return null;
            var b = LocalBounds(model);
            float yaw = Yaw(inward);
            float along = rect.width, deep = rect.height;
            if (Mathf.Abs(inward.x) > 0.5f) { along = rect.height; deep = rect.width; }
            float s0 = Mathf.Min(1f, Mathf.Min(along / b.size.x, deep / b.size.z));
            float s1 = allowTurn ? Mathf.Min(1f, Mathf.Min(along / b.size.z, deep / b.size.x)) : 0f;
            bool turn = s1 > s0 + 0.01f;
            float s = Mathf.Max(0.8f, turn ? s1 : s0);
            float depth = (turn ? b.size.x : b.size.z) * s;
            var c = rect.center;
            var back = -inward * Mathf.Max(0f, (deep - depth) / 2f);
            return Put(model, c.x + back.x, c.y + back.z, y0, yaw + (turn ? 90f : 0f), s);
        }

        /// <summary>Kitchen units side by side along a footprint (backs to the wall, centred on it), wall cupboards above
        /// the run's last two metres when asked.</summary>
        private static bool Run(Rect rect, float y0, Vector3 inward, string[] models, bool wallUnits, bool kitchen = false)
        {
            if (models.Any(m => Load(m) == null)) return false;
            float yaw = Yaw(inward);
            var along = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            float deep = Mathf.Abs(inward.x) > 0.5f ? rect.width : rect.height;
            float total = models.Sum(m => LocalBounds(m).size.x);
            var c = new Vector3(rect.center.x, 0, rect.center.y);
            var wallLine = c - inward * (deep / 2f);
            float acc = -total / 2f;
            foreach (var m in models)
            {
                var b = LocalBounds(m);
                var p = wallLine + along * (acc + b.size.x / 2f) + inward * (b.size.z / 2f);
                var unit = Put(m, p.x, p.z, y0, yaw);
                acc += b.size.x;
                // a kitchen's worktops: the kettle, a board, a jug... (HarrowClutter.Worktop), one or two per base unit
                if (kitchen && m == "SM_HwBaseUnit" && unit != null) HarrowClutter.On(unit, inward, HarrowClutter.Worktop, 2);
            }
            if (kitchen && !wallUnits)
            {
                var trap = wallLine + along * (total / 2f + 0.14f) + inward * 0.12f;
                HarrowClutter.Mousetrap(trap, y0, yaw, "trap");
            }
            if (wallUnits && Load("SM_HwWallUnit") != null)
            {
                var wb = LocalBounds("SM_HwWallUnit");
                for (int k = 0; k < 2; k++)
                {
                    var p = wallLine + along * (total / 2f - wb.size.x * (k + 0.5f)) + inward * (wb.size.z / 2f);
                    Put("SM_HwWallUnit", p.x, p.z, y0 + 1.42f, yaw);
                }
            }
            return true;
        }

        private static bool KitchenTable(Rect rect, float y0, Vector3 inward)
        {
            if (Load("SM_HwKitchenTable") == null) return false;
            var c = rect.center;
            var table = Put("SM_HwKitchenTable", c.x, c.y, y0, Yaw(inward) + 90f);
            if (table != null) HarrowClutter.On(table, Quaternion.Euler(0, Yaw(inward) + 90f, 0) * Vector3.back, HarrowClutter.KitchenTable, 2);
            if (Load("SM_KitchenChair") != null)
            {
                var side = Quaternion.Euler(0, Yaw(inward), 0) * Vector3.right;
                foreach (int k in new[] { -1, 1 })
                {
                    var p = new Vector3(c.x, 0, c.y) + side * (0.62f * k);
                    Put("SM_KitchenChair", p.x, p.z, y0, Yaw(-side * k) + (k > 0 ? 6f : -9f));
                }
            }
            return true;
        }

        // ---------------------------------------------------------------- light fittings

        /// <summary>A ceiling fitting round a lamp: the block's opal flush light (the council fitted the same one
        /// everywhere). Lit or dark (no emission). It never casts shadows (the lamp is inside it).</summary>
        public static GameObject Fitting(Room r, Vector3 lampPos, float ceilingY, bool lit)
        {
            string k = r.Id.Substring(5);
            k = k.Contains('_') ? k.Substring(k.LastIndexOf('_') + 1) : k;
            if (Load("SM_HwCeilingLight") == null) return null;
            var go = Put("SM_HwCeilingLight", lampPos.x, lampPos.z, ceilingY - LocalBounds("SM_HwCeilingLight").size.y, 0f);
            if (!lit && go != null)
            {
                var off = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HwCeilingLight_Off.mat");
                if (off != null)
                    foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
                        rr.sharedMaterials = rr.sharedMaterials.Select(m => m != null && m.name == "M_HwCeilingLight" ? off : m).ToArray();
            }
            if (go == null) return null;
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
            {
                rr.shadowCastingMode = ShadowCastingMode.Off;
                if (lit) rr.gameObject.name = "Bulb";       // EchoView flickers renderers named Bulb near the Echo
            }
            return go;
        }
    }
}
