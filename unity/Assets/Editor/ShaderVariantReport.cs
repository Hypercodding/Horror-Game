using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Counts the shader variants that survive stripping in every player build (research/07 section 3.3 and the
    /// "no growth above 10%" gate in section 5). Runs last, after URP's own strippers, so the counts are what ships.
    /// Writes reports/shader_variants.json after the build; tools/shader_variants compares it with the committed
    /// baseline (reports/shader_variants_baseline.json) and fails on growth above 10%.
    /// </summary>
    public sealed class ShaderVariantReport : IPreprocessShaders, IPreprocessComputeShaders, IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => int.MaxValue;

        private static readonly Dictionary<string, long> Shaders = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly Dictionary<string, long> Compute = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly object Gate = new object();

        public void OnPreprocessBuild(BuildReport report)
        {
            lock (Gate) { Shaders.Clear(); Compute.Clear(); }
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            lock (Gate) Shaders[shader.name] = (Shaders.TryGetValue(shader.name, out var n) ? n : 0) + data.Count;
        }

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            lock (Gate) Compute[shader.name] = (Compute.TryGetValue(shader.name, out var n) ? n : 0) + data.Count;
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "shader_variants.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            lock (Gate) File.WriteAllText(path, Json(report.summary.platform.ToString()));
            Debug.Log($"[ShaderVariants] {Shaders.Values.Sum()} shader + {Compute.Values.Sum()} compute variants -> {path}");
        }

        private static string Json(string platform)
        {
            var sb = new StringBuilder();
            sb.Append("{\n  \"platform\": \"").Append(platform).Append("\",\n");
            sb.Append("  \"total\": ").Append(Shaders.Values.Sum() + Compute.Values.Sum()).Append(",\n");
            Section(sb, "shaders", Shaders);
            sb.Append(",\n");
            Section(sb, "compute", Compute);
            sb.Append("\n}\n");
            return sb.ToString();
        }

        private static void Section(StringBuilder sb, string name, Dictionary<string, long> counts)
        {
            sb.Append("  \"").Append(name).Append("\": {");
            bool first = true;
            foreach (var kv in counts.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                sb.Append(first ? "\n" : ",\n").Append("    \"").Append(kv.Key.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append("\": ").Append(kv.Value);
                first = false;
            }
            sb.Append(first ? "}" : "\n  }");
        }
    }
}
