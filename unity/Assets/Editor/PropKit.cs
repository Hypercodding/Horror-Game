using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Places a prop: a scanned one (Assets/Art/Props, props.json) or a golden kit piece that superseded a scan
    /// (Assets/Art/Environment, e.g. SM_BedFrame, research/27 Day 45). Origin at floor contact, front facing -Z.
    /// </summary>
    public static class PropKit
    {
        private const string GoldenFolder = "Assets/Art/Environment";

        private static GameObject Load(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PropMaterials.Folder}/{name}.fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{GoldenFolder}/{name}.fbx");

        /// <summary>Is the prop converted yet (scripts/props_pipeline.sh)? Room dressing skips the ones that are not.</summary>
        public static bool Has(string name) => Load(name) != null;

        /// <summary>The prop's size (metres) from its LOD0 mesh: for stacking things on tables and shelves.</summary>
        public static Vector3 Size(string name)
        {
            var prefab = Load(name);
            if (prefab == null) return Vector3.zero;
            var b = new Bounds();
            bool first = true;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.Contains("_LOD") && !mf.name.EndsWith("_LOD0")) continue;
                var mb = mf.sharedMesh.bounds;
                var wb = new Bounds(mf.transform.TransformPoint(mb.center), Vector3.Scale(mb.size, mf.transform.lossyScale));
                if (first) { b = wb; first = false; } else b.Encapsulate(wb);
            }
            return b.size;
        }

        public static GameObject Place(string name, Vector3 pos, float yaw, Transform parent, bool collider = true)
        {
            var prefab = Load(name) ?? throw new FileNotFoundException("prop missing (run scripts/props_pipeline.sh): " + name);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.name.EndsWith("_LOD0") || !mf.name.Contains("_LOD"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            return go;
        }
    }
}
