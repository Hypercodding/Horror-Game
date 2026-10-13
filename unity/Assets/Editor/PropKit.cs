using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>Places a scanned prop (Assets/Art/Props, props.json): origin at floor contact, front facing -Z.</summary>
    public static class PropKit
    {
        public static GameObject Place(string name, Vector3 pos, float yaw, Transform parent, bool collider = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropMaterials.Folder}/{name}.fbx")
                ?? throw new FileNotFoundException("prop missing (run scripts/props_pipeline.sh): " + name);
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
