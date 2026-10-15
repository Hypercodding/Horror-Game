using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// URP Lit materials for the Blender kit (blender/scripts/kit): one per baked texture set in
    /// Assets/Art/Environment/Textures (T_&lt;Name&gt;_A / _N / _MS), named M_&lt;Name&gt; like the Blender slots, then every FBX
    /// under Assets/Art is remapped onto them by name. Editor-script only (CLAUDE.md rule 1).
    /// </summary>
    public static class KitMaterials
    {
        public const string TextureFolder = "Assets/Art/Environment/Textures";
        public const string MaterialFolder = "Assets/Art/Materials";

        public static void Ensure()
        {
            Directory.CreateDirectory(MaterialFolder);
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new Exception("URP Lit shader not found");
            foreach (var albedoPath in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder })
                         .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith("_A.png", StringComparison.Ordinal)))
            {
                string name = Path.GetFileNameWithoutExtension(albedoPath);           // T_TileWall_A
                string set = name.Substring(2, name.Length - 4);                       // TileWall
                var mat = LoadOrCreate($"M_{set}", lit);
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
                mat.SetColor("_BaseColor", Color.white);
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_N.png");
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
                var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_MS.png");
                if (ms != null)
                {
                    mat.SetTexture("_MetallicGlossMap", ms);
                    mat.SetFloat("_Smoothness", 1f);          // smoothness comes from the map's alpha
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                var emission = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/T_{set}_E.png");
                if (emission != null)
                {
                    // a lit part (the torch's lens): glows without lighting itself
                    mat.SetTexture("_EmissionMap", emission);
                    mat.SetColor("_EmissionColor", Color.white * 1.5f);
                    mat.EnableKeyword("_EMISSION");
                    // BakedEmissive, as the bulbs use: with no flag Unity's material validation marks the emission
                    // black and strips _EMISSION on re-import (the torch lens went dark on device)
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                mat.SetFloat("_EnvironmentReflections", 1f);
                if (set.EndsWith("Glass", StringComparison.Ordinal)) Glass(mat, ms != null);
                else if (set.EndsWith("Cutout", StringComparison.Ordinal)) Cutout(mat);
                else Opaque(mat);
                if (emission != null && set == "HandLantern") mat.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.62f) * 4f);   // the lantern's flame blooms
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
            // the entity stand-in has no textures: plain materials matching its Blender colours
            Plain("M_Skin", lit, new Color(0.55f, 0.57f, 0.55f), 0.55f);
            Plain("M_Shroud", lit, new Color(0.14f, 0.15f, 0.145f), 0.05f);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Glass (*Glass sets: the ward door's wired glass, the lantern's globe): alpha-blended, both faces lit by
        /// its own two shells, smoothness from the map (or high without one).</summary>
        private static void Glass(Material m, bool hasMap)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            if (!hasMap) m.SetFloat("_Smoothness", 0.88f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        /// <summary>Cut-outs (*Cutout sets: the bed's wire link spring): alpha-tested, drawn from both sides (you see it
        /// from under the bed).</summary>
        private static void Cutout(Material m)
        {
            Opaque(m);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }

        private static void Opaque(Material m)
        {
            if (m.GetFloat("_Surface") < 0.5f && m.GetFloat("_AlphaClip") < 0.5f) return;      // already opaque: leave it untouched
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            return mat;
        }

        private static void Plain(string name, Shader lit, Color color, float smoothness)
        {
            var m = LoadOrCreate(name, lit);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
        }

        /// <summary>After scripts/kit_pipeline.sh: import the new FBX and textures, build materials, remap slots.</summary>
        public static void RefreshFromCommandLine()
        {
            int code = 0;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Ensure();
                RemapModels();
                AssetDatabase.SaveAssets();
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>Points every model's material slots at the authored materials with the same name.</summary>
        public static void RemapModels()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                importer.SaveAndReimport();
            }
        }
    }
}
