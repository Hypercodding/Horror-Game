using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Brings the golden assets (research/27 Days 44-45: ward door and frame, iron ward bed, hand lantern, wall trim;
    /// blender/scripts/kit/golden) into the project after their FBX and textures are exported: imports them, builds their
    /// materials (KitMaterials: glass, cut-out and emissive rules), points the models' slots at them, and removes the
    /// Poly Haven bed scan the golden SM_BedFrame supersedes (PropKit finds the new one in Assets/Art/Environment).
    ///   scripts/unity.sh HollowLaws.EditorTools.GoldenKit.ApplyFromCommandLine
    /// </summary>
    public static class GoldenKit
    {
        public static readonly string[] Models =
        {
            "SM_DoorFrame", "SM_DoorLeaf", "SM_BedFrame", "SM_HandLantern", "SM_HandLanternLit",
            "SM_TrimSkirting2m", "SM_TrimSkirting05m", "SM_TrimCapRail2m", "SM_TrimCapRail05m", "SM_TrimCornerGuard",
        };

        private static readonly string[] Superseded =
        {
            "Assets/Art/Props/SM_BedFrame.fbx", "Assets/Art/Props/Textures/T_BedFrame_A.png", "Assets/Art/Props/Textures/T_BedFrame_N.png",
            "Assets/Art/Props/Textures/T_BedFrame_MS.png", "Assets/Art/Props/Materials/M_BedFrame.mat",
        };

        public static void ApplyFromCommandLine()
        {
            int code = 0;
            try { Apply(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Hollow Laws/Art/Apply Golden Assets")]
        public static void Apply()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Superseded.Where(p => AssetDatabase.LoadMainAssetAtPath(p) != null))
            {
                AssetDatabase.DeleteAsset(path);
                Debug.Log("[GoldenKit] removed superseded " + path);
            }
            KitMaterials.Ensure();
            foreach (var name in Models)
            {
                string path = $"Assets/Art/Environment/{name}.fbx";
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) { Debug.LogWarning("[GoldenKit] missing " + path); continue; }
                importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
                importer.SaveAndReimport();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mats = model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct();
                Debug.Log($"[GoldenKit] {name}: {string.Join(", ", mats)}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
