using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>Imports the kit, builds its materials, and writes reports/kit_import.md: per model its bounds, LODs,
    /// submesh materials and triangle count, so the scene builder's assumptions (axes, pivots) are checked, not guessed.</summary>
    public static class KitInspect
    {
        public static void RunFromCommandLine()
        {
            int code = 1;
            try
            {
                AssetDatabase.Refresh();
                KitMaterials.Ensure();
                KitMaterials.RemapModels();
                var sb = new StringBuilder("# Kit import\n\n| Model | Bounds centre | Bounds size | LODs | Materials | Triangles (LOD0) |\n|---|---|---|---|---|---|\n");
                foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var lod = go.GetComponent<LODGroup>();
                    var renderers = go.GetComponentsInChildren<MeshRenderer>();
                    var r0 = renderers.FirstOrDefault(r => r.name.EndsWith("_LOD0")) ?? renderers.FirstOrDefault();
                    if (r0 == null) continue;
                    var mesh = r0.GetComponent<MeshFilter>().sharedMesh;
                    var b = new Bounds(r0.transform.TransformPoint(mesh.bounds.center), Vector3.zero);
                    foreach (var c in new[] { -1, 1 }.SelectMany(x => new[] { -1, 1 }.SelectMany(y => new[] { -1, 1 }.Select(z => new Vector3(x, y, z)))))
                        b.Encapsulate(r0.transform.TransformPoint(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, c)));
                    string mats = string.Join(", ", r0.sharedMaterials.Select(m => m == null ? "null" : m.name + (AssetDatabase.GetAssetPath(m).StartsWith(KitMaterials.MaterialFolder) ? "" : " (embedded!)")));
                    sb.AppendLine($"| {Path.GetFileNameWithoutExtension(path)} | {b.center:F3} | {b.size:F3} | {(lod == null ? 1 : lod.GetLODs().Length)} | {mats} | {mesh.triangles.Length / 3} |");
                }
                string report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "kit_import.md"));
                File.WriteAllText(report, sb.ToString());
                Debug.Log("[KitInspect] wrote " + report);
                code = 0;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }
    }
}
