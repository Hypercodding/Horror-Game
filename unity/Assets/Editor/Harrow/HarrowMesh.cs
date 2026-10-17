using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Collects boxes and quads per material into one mesh (world-projected UVs at each material's real texture size,
    /// lightmap UVs generated), saved as an asset under Assets/Maps/Harrow/Generated. A mesh asset is overwritten in place
    /// (its GUID kept), so both states' scenes can share the same geometry.
    /// </summary>
    internal sealed class HarrowMesh
    {
        public const string MeshFolder = "Assets/Maps/Harrow/Generated";
        public const string KitFolder = KitMaterials.MaterialFolder;
        public const string OwnFolder = "Assets/Maps/Harrow/Materials";

        // texture sizes in metres of the kit's photoscan materials (as SaltmarshGeometry.TexSize)
        private static readonly Dictionary<string, float> TexSize = new Dictionary<string, float>
        {
            ["Plaster"] = 1.8f, ["FloorTerrazzo"] = 3f, ["Ceiling"] = 2f, ["PaintedWood"] = 0.76f, ["Rust"] = 1f, ["FloorLino"] = 1.99f,
            ["FloorSmallTile"] = 2f, ["FloorConcrete"] = 2f, ["FloorWood"] = 2.03f, ["WallTileSmall"] = 1.27f, ["TileWall"] = 1f,
        };

        private sealed class Part
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        private readonly Dictionary<string, Part> _parts = new Dictionary<string, Part>();
        public bool Empty => _parts.Count == 0;

        /// <summary>One face, a-b-c-d round its edge, facing <paramref name="n"/> (winding chosen from the normal).</summary>
        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            if (!_parts.TryGetValue(mat, out var p)) _parts[mat] = p = new Part();
            float s = TexSize.TryGetValue(mat, out var ts) ? ts : HarrowArt.TileSize.TryGetValue(mat, out var hs) ? hs : 1f;
            int i = p.V.Count;
            var an = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            foreach (var v in new[] { a, b, c, d })
            {
                p.V.Add(v); p.N.Add(n);
                var uv = an.y >= an.x && an.y >= an.z ? new Vector2(v.x, v.z) : an.x >= an.z ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y);
                p.UV.Add(uv / s);
            }
            bool asGiven = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f;
            if (asGiven) p.T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else p.T.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }

        /// <summary>One face with its own UVs (printed things: the tape, the door numbers).</summary>
        public void QuadUV(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (!_parts.TryGetValue(mat, out var p)) _parts[mat] = p = new Part();
            int i = p.V.Count;
            p.V.AddRange(new[] { a, b, c, d }); p.N.AddRange(new[] { n, n, n, n }); p.UV.AddRange(new[] { ua, ub, uc, ud });
            bool asGiven = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f;
            if (asGiven) p.T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else p.T.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }

        /// <summary>An axis-aligned box (all six faces unless told otherwise).</summary>
        public void Box(string mat, Vector3 min, Vector3 max, bool bottom = true, bool top = true)
        {
            if (max.x - min.x < 0.001f || max.y - min.y < 0.001f || max.z - min.z < 0.001f) return;
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            if (top) Quad(mat, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
            if (bottom) Quad(mat, new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down);
            Quad(mat, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back);
            Quad(mat, new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), Vector3.forward);
            Quad(mat, new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), Vector3.left);
            Quad(mat, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right);
        }

        /// <summary>An axis-aligned box whose faces take materials by side: lowX/highX/lowZ/highZ (the walls' faces), rest
        /// (top, bottom). A null side is left open.</summary>
        public void BoxSides(Vector3 min, Vector3 max, string lowX, string highX, string lowZ, string highZ, string rest, bool bottom = true)
        {
            if (max.x - min.x < 0.001f || max.y - min.y < 0.001f || max.z - min.z < 0.001f) return;
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            if (rest != null) Quad(rest, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up);
            if (rest != null && bottom) Quad(rest, new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down);
            if (lowZ != null) Quad(lowZ, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back);
            if (highZ != null) Quad(highZ, new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), Vector3.forward);
            if (lowX != null) Quad(lowX, new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), Vector3.left);
            if (highX != null) Quad(highX, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right);
        }

        private static readonly Dictionary<string, Mesh> Saved = new Dictionary<string, Mesh>();

        /// <summary>Forget the meshes saved by an earlier build (each build regenerates them once).</summary>
        public static void BeginBuild() => Saved.Clear();

        /// <summary>The mesh as an asset (made once per build, reused by the other state's scene) on a new object.</summary>
        public GameObject Emit(string name, Transform parent, bool collider, List<GameObject> statics)
        {
            if (Empty) return null;
            if (!Saved.TryGetValue(name, out var mesh))
            {
                var fresh = ToMesh(name);
                string path = $"{MeshFolder}/{name}.asset";
                System.IO.Directory.CreateDirectory(MeshFolder);
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { EditorUtility.CopySerialized(fresh, existing); mesh = existing; EditorUtility.SetDirty(existing); }
                else { AssetDatabase.CreateAsset(fresh, path); mesh = fresh; }
                Saved[name] = mesh;
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = _parts.Keys.Select(Mat).ToArray();
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            statics?.Add(go);
            return go;
        }

        private Mesh ToMesh(string name)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var subs = new List<List<int>>();
            foreach (var p in _parts.Values)
            {
                int o = v.Count;
                v.AddRange(p.V); n.AddRange(p.N); uv.AddRange(p.UV);
                subs.Add(p.T.Select(t => t + o).ToList());
            }
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds();
            m.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(m);
            return m;
        }

        /// <summary>A kit material (M_Plaster...) or one of Harrow's own greybox colours (HW_...).</summary>
        public static Material Mat(string name)
        {
            if (HarrowArt.IsHarrow(name)) return HarrowArt.Mat(name);
            if (!name.StartsWith("HW_"))
                return AssetDatabase.LoadAssetAtPath<Material>($"{KitFolder}/M_{name}.mat") ?? throw new System.IO.FileNotFoundException("kit material M_" + name);
            return AssetDatabase.LoadAssetAtPath<Material>($"{OwnFolder}/{name}.mat") ?? throw new System.IO.FileNotFoundException("greybox material " + name);
        }

        /// <summary>Harrow's own greybox materials: plain colours (lit) and unlit glows (the sky in the windows).</summary>
        public static void EnsureOwnMaterials()
        {
            System.IO.Directory.CreateDirectory(OwnFolder);
            Lit("HW_Tape", new Color(0.95f, 0.78f, 0.1f), 0.3f);
            Lit("HW_HatchDark", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            Lit("HW_HatchShut", new Color(0.32f, 0.36f, 0.3f), 0.35f);
            Lit("HW_Cage", new Color(0.12f, 0.12f, 0.11f), 0.55f);
            Lit("HW_DustSheet", new Color(0.78f, 0.76f, 0.7f), 0.1f);
            Lit("HW_Brick", new Color(0.36f, 0.2f, 0.15f), 0.15f);
            Emissive("HW_BulbLit", new Color(1f, 0.78f, 0.55f), 6f);
            Emissive("HW_BulbDim", new Color(1f, 0.78f, 0.55f), 3f);
            Unlit("HW_SkyToday", new Color(0.13f, 0.15f, 0.2f));      // P6: a wet dusk, not a blue card
            // D-24: Today is an afternoon. The window sky is a bright overcast-to-clear March sky that LIGHTS the rooms in
            // the bake (baked emissive), so each flat is lit from its windows as a real flat is by day
            Emissive("HW_SkyDay", new Color(0.80f, 0.86f, 0.95f), 3.0f);
            Emissive("HW_DoorGap", new Color(1f, 0.74f, 0.48f), 1.6f);     // lamplight under a door (Tomorrow)
            Emissive("HW_DoorSpill", new Color(1f, 0.74f, 0.48f), 0.22f);
            Unlit("HW_SkyTomorrow", new Color(0.022f, 0.026f, 0.036f));
            AssetDatabase.SaveAssets();
        }

        private static void Lit(string name, Color c, float smooth)
        {
            string path = $"{OwnFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
        }

        private static void Emissive(string name, Color c, float strength)
        {
            string path = $"{OwnFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", Color.black);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * strength);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(m);
        }

        private static void Unlit(string name, Color c)
        {
            string path = $"{OwnFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
        }
    }
}
