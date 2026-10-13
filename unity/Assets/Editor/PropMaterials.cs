using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// URP materials for the scanned Poly Haven props (unity/Assets/Art/Props/props.json, blender/scripts/props):
    /// M_&lt;Name&gt; uses T_&lt;Name&gt;_A (base), _N (normal), _MS (metallic R, smoothness A). Two specials: the clock's glass
    /// (transparent, untextured) and the fluorescent tube's glow (emission map).
    /// </summary>
    public static class PropMaterials
    {
        public const string Folder = "Assets/Art/Props";
        private const string Tex = Folder + "/Textures/";

        public static void Ensure()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new Exception("URP Lit not found");
            Directory.CreateDirectory(Folder + "/Materials");
            foreach (var albedo in Directory.GetFiles(Folder + "/Textures", "T_*_A.png"))
            {
                string set = Path.GetFileNameWithoutExtension(albedo);
                set = set.Substring(2, set.Length - 4);                 // T_BedFrame_A -> BedFrame
                var m = Mat("M_" + set, lit);
                Textures(m, set);
                EditorUtility.SetDirty(m);
            }
            var glass = Mat("M_WallClock_Glass", lit);
            glass.SetFloat("_Surface", 1f);                              // transparent
            glass.SetFloat("_Blend", 0f);
            glass.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 0.4f));
            glass.SetFloat("_Smoothness", 0.92f);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(glass);
            var tube = Mat("M_FluorescentTwin_Emissive", lit);
            Textures(tube, "FluorescentTwin");
            tube.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_FluorescentTwinEmissive_E.png"));
            tube.SetColor("_EmissionColor", new Color(0.9f, 1f, 0.95f) * 2.2f);
            tube.EnableKeyword("_EMISSION");
            tube.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(tube);
            AssetDatabase.SaveAssets();
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                importer.SaveAndReimport();
            }
        }

        private static Material Mat(string name, Shader shader)
        {
            string path = $"{Folder}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            return m;
        }

        private static void Textures(Material m, string set)
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}T_{set}_A.png"));
            m.SetColor("_BaseColor", Color.white);
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}T_{set}_N.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}T_{set}_MS.png");
            if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            m.enableInstancing = true;
        }

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); Ensure(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
