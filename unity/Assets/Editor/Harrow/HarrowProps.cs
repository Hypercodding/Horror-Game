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

        public static void BeginBuild() { Cache.Clear(); BoundsCache.Clear(); }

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
            string kind = r.Id.Substring(5);
            kind = kind.Contains('_') ? kind.Substring(kind.LastIndexOf('_') + 1) : kind;
            var inward = Inward(r, rect);
            switch (item)
            {
                case "Counter": return Run(rect, y0, inward, new[] { "SM_HwCooker", "SM_HwSinkUnit", "SM_HwBaseUnit" }, wallUnits: true);
                case "Fridge": return Run(rect, y0, inward, new[] { "SM_HwBaseUnit", "SM_HwBaseUnit" }, wallUnits: false);
                case "Bench" when kind == "darkroom": return Run(rect, y0, inward, new[] { "SM_HwBaseUnit", "SM_HwBaseUnit", "SM_HwBaseUnit" }, wallUnits: false);
                case "Table" when kind == "kitchen": return KitchenTable(rect, y0, inward);
                case "Wardrobe": return Fit(Load("SM_HwWardrobe") != null ? "SM_HwWardrobe" : "SM_Wardrobe", rect, y0, inward);
                case "Bath": return Fit("SM_Bathtub", rect, y0, inward);
                case "Bed": return Bed(rect, y0, inward);
                case "Sofa": return Fit("SM_Sofa", rect, y0, inward);
                case "Armchair": return Fit("SM_Armchair", rect, y0, inward);
                case "Sideboard": return Fit("SM_PaintedCabinet", rect, y0, inward);
                case "TV": return Fit("SM_SideTable", rect, y0, inward);
                case "Chest": return Fit(Load("SM_HwChest") != null ? "SM_HwChest" : "SM_Nightstand", rect, y0, inward);
                case "Console": return Fit("SM_SideTable", rect, y0, inward);
                case "Shelves": return Fit("SM_WoodShelves", rect, y0, inward);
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

        /// <summary>One model fitted into a footprint: back to the wall, never scaled up, scaled down to fit (not below 80 %);
        /// allowTurn tries it a quarter turn round too (a bed along the wall).</summary>
        private static bool Fit(string model, Rect rect, float y0, Vector3 inward, bool allowTurn = false) => FitGo(model, rect, y0, inward, allowTurn) != null;

        /// <summary>The iron bedstead along the wall, made up: mattress, sheet, blanket, pillow at its head.</summary>
        private static bool Bed(Rect rect, float y0, Vector3 inward)
        {
            var bed = FitGo("SM_IronBed", rect, y0, inward, allowTurn: true);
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
        private static bool Run(Rect rect, float y0, Vector3 inward, string[] models, bool wallUnits)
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
                Put(m, p.x, p.z, y0, yaw);
                acc += b.size.x;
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
            Put("SM_HwKitchenTable", c.x, c.y, y0, Yaw(inward) + 90f);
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
        public static void Fitting(Room r, Vector3 lampPos, float ceilingY, bool lit)
        {
            string k = r.Id.Substring(5);
            k = k.Contains('_') ? k.Substring(k.LastIndexOf('_') + 1) : k;
            if (Load("SM_HwCeilingLight") == null) return;
            var go = Put("SM_HwCeilingLight", lampPos.x, lampPos.z, ceilingY - LocalBounds("SM_HwCeilingLight").size.y, 0f);
            if (!lit && go != null)
            {
                var off = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HwCeilingLight_Off.mat");
                if (off != null)
                    foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
                        rr.sharedMaterials = rr.sharedMaterials.Select(m => m != null && m.name == "M_HwCeilingLight" ? off : m).ToArray();
            }
            if (go == null) return;
            foreach (var rr in go.GetComponentsInChildren<MeshRenderer>())
            {
                rr.shadowCastingMode = ShadowCastingMode.Off;
                if (lit) rr.gameObject.name = "Bulb";       // EchoView flickers renderers named Bulb near the Echo
            }
        }
    }
}
