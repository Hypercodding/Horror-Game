using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Two URP Lit materials in Resources (plain and emissive) that runtime-built materials (props, markers, stand-ins)
    /// copy, so their shader lives in the player itself rather than in a scene bundle that can unload (that left them
    /// magenta on the emulator, 2026-10-20). Also pins the variants those materials use into the build.
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.RuntimeLitMaterials.Create -quit
    /// </summary>
    public static class RuntimeLitMaterials
    {
        public const string Dir = "Assets/Resources/RuntimeLit";

        [MenuItem("Hollow Laws/Rendering/Create Runtime Lit Materials")]
        public static void Create()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit not found");
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources", "RuntimeLit");
            Make("M_RuntimeLit", shader, false);
            Make("M_RuntimeLitEmissive", shader, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[RuntimeLit] materials in " + Dir);
        }

        private static void Make(string name, Shader shader, bool emissive)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.2f);
            if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
        }
    }
}
