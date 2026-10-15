using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Compiles the player scripts for a platform without building the app: platform defines, every assembly and the
    /// IL post-processors (the Fusion weaver) run exactly as in a build. IL2CPP's C++ conversion itself only runs in a
    /// real build. Headless:  scripts/unity.sh HollowLaws.EditorTools.PlayerScriptsCheck.Android
    /// </summary>
    public static class PlayerScriptsCheck
    {
        public static void Android() => Run(BuildTarget.Android, BuildTargetGroup.Android);
        public static void iOS() => Run(BuildTarget.iOS, BuildTargetGroup.iOS);

        private static void Run(BuildTarget target, BuildTargetGroup group)
        {
            var dir = Path.Combine(Path.GetTempPath(), "hl_player_scripts_" + target);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            var settings = new ScriptCompilationSettings { target = target, group = group, options = ScriptCompilationOptions.None };
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, dir);
            var ours = result.assemblies.Where(a => a.StartsWith("HollowLaws")).OrderBy(a => a).ToArray();
            bool fusion = result.assemblies.Contains("Fusion.Unity.dll") || result.assemblies.Any(a => a.StartsWith("Fusion"));
            Debug.Log($"[PlayerScriptsCheck] {target}: {result.assemblies.Count} assemblies; ours: {string.Join(", ", ours)}; fusion: {fusion}");
            bool ok = ours.Contains("HollowLaws.Game.dll") && ours.Contains("HollowLaws.Net.dll") && ours.Contains("HollowLaws.Net.Fusion.dll");
            Directory.Delete(dir, true);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
