using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court's golden surfaces (Tomorrow's Files P6): the URP Lit materials of the Harrow kit
    /// (tools/hl/harrow_scans.py -> Assets/Art/Environment/Harrow/T_Harrow*_A/_N/_MS), and which surface each room's
    /// walls and floor take. Wall sets tile once per storey in V (3 m), so their dado, damp and stains sit at the same
    /// height on every level (HarrowMesh projects walls with V = world height / tile size).
    /// </summary>
    public static class HarrowArt
    {
        public const string TextureFolder = "Assets/Art/Environment/Harrow";
        public const string MaterialFolder = "Assets/Art/Materials/Harrow";

        /// <summary>Real tile size (metres) of each set: tools/hl/harrow_scans.py SETS.</summary>
        public static readonly Dictionary<string, float> TileSize = new Dictionary<string, float>
        {
            ["HarrowWallHall"] = 3f, ["HarrowWallFlat"] = 3f, ["HarrowWallWet"] = 3f, ["HarrowWallBare"] = 3f,
            ["HarrowLino"] = 2f, ["HarrowTerrazzo"] = 2f, ["HarrowParquet"] = 3.4f, ["HarrowKitchenLino"] = 1.99f,
            ["HarrowStair"] = 3f, ["HarrowRail"] = 1f, ["HarrowGloss"] = 0.762f, ["HarrowBrick"] = 1f,
            ["HarrowWallPaperB"] = 3f, ["HarrowWallPaint"] = 3f, ["HarrowCeiling"] = 3f,
            ["HarrowWallTiled"] = 3f, ["HarrowWallStripped"] = 3f,
            // owner audit 2026-10-17 (M1): smaller, softer papers, and more of them (tools/hl/harrow_papers.py)
            ["HarrowWallFloral"] = 3f, ["HarrowWallGeo"] = 3f, ["HarrowWallAnaglypta"] = 3f, ["HarrowWallRetro"] = 3f,
        };

        /// <summary>Each room's own paper (owner audit 2026-10-17, M1: one loud paper ran through a whole flat, and G1 / 1A /
        /// 2A and 1C / 2D / 3D were the same flat). Papers (tools/hl/harrow_papers.py): HarrowWallFlat the soft orange and
        /// brown geometric, HarrowWallPaperB the sage regency stripe, HarrowWallFloral a muted sprig, HarrowWallGeo a small
        /// trellis, HarrowWallAnaglypta embossed paper painted white, HarrowWallPaint magnolia emulsion, HarrowWallRetro the
        /// bold brown-and-orange 1970s print (one room only: the Pryces' living room). No flat has one paper throughout;
        /// no two flats that share a plan match room for room.</summary>
        private static readonly Dictionary<string, string> RoomPaper = new Dictionary<string, string>
        {
            // G1, Ade
            ["g1_hall"] = "HarrowWallAnaglypta", ["g1_living"] = "HarrowWallGeo", ["g1_bedroom"] = "HarrowWallPaint", ["g1_box"] = "HarrowWallPaint",
            // 1A, Mrs Rook
            ["1a_hall"] = "HarrowWallPaint", ["1a_living"] = "HarrowWallFloral", ["1a_bedroom"] = "HarrowWallPaperB", ["1a_box"] = "HarrowWallAnaglypta",
            // 1C, the Pryces
            ["1c_hall"] = "HarrowWallPaint", ["1c_living"] = "HarrowWallRetro", ["1c_bedroom"] = "HarrowWallGeo", ["1c_box"] = "HarrowWallAnaglypta",
            // 2A, Mr Hurst
            ["2a_hall"] = "HarrowWallAnaglypta", ["2a_living"] = "HarrowWallPaperB", ["2a_bedroom"] = "HarrowWallFloral", ["2a_box"] = "HarrowWallPaint",
            // 2B, the Vales (the case's flat)
            ["2b_hall"] = "HarrowWallPaint", ["2b_living"] = "HarrowWallFlat", ["2b_bedroom"] = "HarrowWallFloral", ["2b_box"] = "HarrowWallAnaglypta",
            // 2D, the nurse
            ["2d_hall"] = "HarrowWallAnaglypta", ["2d_living"] = "HarrowWallFloral", ["2d_bedroom"] = "HarrowWallPaint", ["2d_box"] = "HarrowWallGeo",
            // 3D, Harker
            ["3d_hall"] = "HarrowWallPaint", ["3d_living"] = "HarrowWallGeo", ["3d_bedroom"] = "HarrowWallPaint", ["3d_box"] = "HarrowWallAnaglypta",
            // the residents' lounge
            ["g2_lounge"] = "HarrowWallAnaglypta",
        };

        /// <summary>A flat room not in RoomPaper (none today): the flat's fallback.</summary>
        private static readonly Dictionary<string, string> FlatPaper = new Dictionary<string, string>
        {
            ["2b"] = "HarrowWallFlat", ["2a"] = "HarrowWallPaperB", ["1a"] = "HarrowWallFloral", ["g1"] = "HarrowWallGeo",
        };

        public static bool IsHarrow(string name) => name.StartsWith("Harrow");

        public static Material Mat(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/M_{name}.mat") ?? throw new FileNotFoundException("Harrow material M_" + name + " (run HarrowArt.EnsureMaterials)");

        /// <summary>Makes (or refreshes) M_Harrow* for every texture set: opaque URP Lit, normal and metallic/smoothness maps.</summary>
        /// <summary>
        /// Scale on each set's smoothness map (URP Lit multiplies the map by _Smoothness). The hard floors' maps run
        /// 0.75-0.81: near a mirror, and on a phone the 64 px probes smeared bright streaks over them that slid as you walked
        /// (owner QA 2026-10-20, "glitches on the floor"). A worn 1970s lobby or kitchen floor is about half-gloss.
        /// </summary>
        private static readonly Dictionary<string, float> Gloss = new Dictionary<string, float>
        {
            ["HarrowTerrazzo"] = 0.6f, ["HarrowLino"] = 0.6f, ["HarrowKitchenLino"] = 0.62f, ["HarrowParquet"] = 0.85f,
        };

        public static void EnsureMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new System.Exception("URP Lit shader not found");
            foreach (var set in TileSize.Keys)
            {
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_A.png");
                if (albedo == null) throw new FileNotFoundException($"{TextureFolder}/T_{set}_A.png (run tools/hl/harrow_scans.py)");
                string path = $"{MaterialFolder}/M_{set}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(lit) { name = "M_" + set }; AssetDatabase.CreateAsset(m, path); }
                m.shader = lit;
                m.SetTexture("_BaseMap", albedo);
                m.SetColor("_BaseColor", Color.white);
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_N.png");
                if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
                var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_MS.png");
                if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_Smoothness", Gloss.TryGetValue(set, out var g) ? g : 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                m.SetFloat("_EnvironmentReflections", 1f);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
            PropSets(lit);
            AssetDatabase.SaveAssets();
        }

        public const string PropTextures = TextureFolder + "/Props";
        public const string ModelFolder = TextureFolder + "/Models";

        /// <summary>The hero props' atlases (blender/scripts/harrow/props.py): M_Hw* (lit fixtures also get an _Off twin
        /// without emission), M_HarrowGlass (transparent); then every Harrow model's slots are pointed at them by name.</summary>
        private static void PropSets(Shader lit)
        {
            foreach (var albedoPath in Directory.GetFiles(PropTextures, "T_*_A.png"))
            {
                string set = Path.GetFileNameWithoutExtension(albedoPath);
                set = set.Substring(2, set.Length - 4);
                if (set.StartsWith("Ph")) continue;            // the Poly Haven pieces: ScannedSets, from their manifest
                var e = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropTextures}/T_{set}_E.png");
                Make("M_" + set, set, lit, e, set == "HarrowGlass" || Blended.Contains(set), set == "HarrowNumbers" || CutOut.Contains(set));
                if (e != null) Make("M_" + set + "_Off", set, lit, null, false);
            }
            ScannedSets(lit);
            AssetDatabase.SaveAssets();
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool changed = false;
                foreach (var r in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Renderer>())
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        var mine = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{m.name}.mat");
                        if (mine == null || m == mine) continue;
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mine);
                        changed = true;
                    }
                if (changed) importer.SaveAndReimport();
            }
        }

        /// <summary>Round-3 props whose atlas carries alpha (blender/scripts/harrow/fx_*.py, baked ALPHA): the fingerprint
        /// powder is blended over the worktop (a decal), the crochet doily is cut out.</summary>
        private static readonly HashSet<string> Blended = new HashSet<string> { "HwPowderDecal" };
        private static readonly HashSet<string> CutOut = new HashSet<string> { "HwDoily" };

        /// <summary>Manifest of the Poly Haven CC0 pieces (blender/scripts/props/import_polyhaven.py --manifest, driven by
        /// scripts/harrow_ph_props.sh): every material slot of every SM_Ph* model with its maps.</summary>
        public const string ScannedManifest = PropTextures + "/ph_props.json";

#pragma warning disable 0649     // filled by JsonUtility
        [System.Serializable] private class PhTex { public string A, N, MS, E; }
        [System.Serializable] private class PhSlot { public string material; public PhTex textures; public string surface; public float[] base_color_rgba; }
        [System.Serializable] private class PhProp { public string name; public PhSlot[] materials; }
        [System.Serializable] private class PhManifest { public PhProp[] props; }
#pragma warning restore 0649

        /// <summary>The SM_Ph* models' materials, as tools/hl/scans.py converts Poly Haven maps: _A albedo (AO multiplied in),
        /// _N OpenGL normal, _MS metallic in R and smoothness (1 - roughness) in A, _E emission. A slot with no albedo is
        /// the source's glass: a flat transparent colour. Named as the FBX's slots, so the remap below finds them.</summary>
        private static void ScannedSets(Shader lit)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ScannedManifest);
            if (json == null && File.Exists(ScannedManifest)) { AssetDatabase.ImportAsset(ScannedManifest); json = AssetDatabase.LoadAssetAtPath<TextAsset>(ScannedManifest); }
            if (json == null) return;
            var manifest = JsonUtility.FromJson<PhManifest>(json.text);
            foreach (var prop in manifest.props ?? new PhProp[0])
                foreach (var slot in prop.materials ?? new PhSlot[0])
                {
                    string path = $"{MaterialFolder}/{slot.material}.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(lit) { name = slot.material }; AssetDatabase.CreateAsset(m, path); }
                    m.shader = lit;
                    Texture2D T(string p) => string.IsNullOrEmpty(p) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                    var t = slot.textures ?? new PhTex();
                    var a = T(t.A);
                    m.SetTexture("_BaseMap", a);
                    var rgba = slot.base_color_rgba != null && slot.base_color_rgba.Length == 4 ? slot.base_color_rgba : null;
                    m.SetColor("_BaseColor", a == null && rgba != null ? new Color(rgba[0], rgba[1], rgba[2], rgba[3]) : Color.white);
                    var n = T(t.N);
                    m.SetTexture("_BumpMap", n);
                    if (n != null) { m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); } else m.DisableKeyword("_NORMALMAP");
                    var ms = T(t.MS);
                    m.SetTexture("_MetallicGlossMap", ms);
                    if (ms != null) { m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                    else { m.SetFloat("_Smoothness", a == null ? 0.9f : 0.3f); m.SetFloat("_Metallic", 0f); m.DisableKeyword("_METALLICSPECGLOSSMAP"); }
                    var e = T(t.E);
                    if (e != null)
                    {
                        m.SetTexture("_EmissionMap", e);
                        m.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.66f) * 1.6f);
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    }
                    else
                    {
                        m.DisableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", Color.black);
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                    }
                    bool glass = slot.surface == "transparent";
                    m.SetFloat("_Surface", glass ? 1f : 0f);
                    m.SetFloat("_Blend", 0f);
                    m.SetFloat("_SrcBlend", glass ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.One);
                    m.SetFloat("_DstBlend", glass ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : (float)UnityEngine.Rendering.BlendMode.Zero);
                    m.SetFloat("_ZWrite", glass ? 0f : 1f);
                    m.SetOverrideTag("RenderType", glass ? "Transparent" : "Opaque");
                    if (glass) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = glass ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
                    m.SetFloat("_EnvironmentReflections", 1f);
                    m.enableInstancing = true;
                    EditorUtility.SetDirty(m);
                }
        }

        private static void Make(string matName, string set, Shader lit, Texture2D emission, bool glass, bool cutout = false)
        {
            string path = $"{MaterialFolder}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit) { name = matName }; AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropTextures}/T_{set}_A.png"));
            m.SetColor("_BaseColor", Color.white);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropTextures}/T_{set}_N.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropTextures}/T_{set}_MS.png");
            if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            if (emission != null)
            {
                m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", set.Contains("Safelight") ? new Color(1f, 0.1f, 0.05f) * 3f : new Color(1f, 0.86f, 0.66f) * 2.2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            if (glass)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            if (set == "HarrowTape" || set.StartsWith("HwDustSheet")) m.SetFloat("_Cull", 0f);    // cloth seen from both sides
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        // ---------------------------------------------------------------- what each room is made of

        private static string Kind(Room r)
        {
            string id = r.Id.Substring(5);
            return id.Contains('_') ? id.Substring(id.LastIndexOf('_') + 1) : id;
        }

        /// <summary>The face of a wall seen from this room (null room: an outside face).</summary>
        public static string WallMat(Room r)
        {
            if (r == null) return "HarrowBrick";
            if (r.Def.Outdoor || r.Floor == 0 || r.Id.EndsWith("_riser") || r.Def.Kind == "lift" || r.Id == "room.lift_pit") return "HarrowWallBare";
            if (r.Floor == 5 && r.Def.Kind != "stairs") return "HarrowWallBare";
            if (r.Def.Kind == "corridor" || r.Def.Kind == "stairs" || r.Def.Kind == "entry" || r.Id == "room.lobby" || r.Id == "room.g_hall") return "HarrowWallHall";
            string k = Kind(r);
            if (k == "bath") return "HarrowWallTiled";                       // white tiles to 1.2 m, gloss above
            if (r.Id.StartsWith("room.1b_") && k != "kitchen") return "HarrowWallStripped";   // 1B, being redecorated
            if (k == "kitchen" || k == "darkroom") return "HarrowWallWet";
            string id = r.Id.Substring(5);
            if (RoomPaper.TryGetValue(id, out var own)) return own;
            string flat = id.Contains('_') ? id.Substring(0, id.IndexOf('_')) : id;
            return FlatPaper.TryGetValue(flat, out var paper) ? paper : "HarrowWallPaint";
        }

        /// <summary>The floor finish of a room (replaces HarrowGeometry's greybox choice).</summary>
        public static string FloorMat(Room r)
        {
            string id = r.Id;
            if (r.Floor == 0 || r.Floor == 5 || id == "room.lift_pit") return "FloorConcrete";
            if (id == "room.lobby" || id == "room.g_hall" || r.Def.Kind == "stairs") return "HarrowTerrazzo";
            string k = Kind(r);
            if (k == "kitchen") return "HarrowKitchenLino";
            if (k == "bath" || k == "darkroom") return "FloorSmallTile";
            if (k == "living" || k == "bedroom" || k == "box" || k == "lounge") return "HarrowParquet";
            return "HarrowLino";
        }

        /// <summary>Skirting along this room's walls: indoor rooms above the basement (not the lift or shafts).</summary>
        public static bool Skirted(Room r) => r != null && !r.Def.Outdoor && r.Floor >= 1 && r.Floor <= 4 && r.Def.Kind != "lift"
                                              && !r.Id.EndsWith("_riser") && Kind(r) != "bath" && Kind(r) != "darkroom";

        public const float SkirtH = 0.14f, SkirtT = 0.018f;
    }
}
