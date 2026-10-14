using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Headless player builds (research/27 Day 22). Called by scripts/build_android.sh (and build_ios.sh later).
    ///   Unity -batchmode -nographics -projectPath unity -executeMethod HollowLaws.EditorTools.BuildScript.BuildAndroid -buildOutput builds/hollowlaws.apk
    /// </summary>
    public static class BuildScript
    {
        public static void BuildAndroid()
        {
            string output = Arg("-buildOutput") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "builds", "hollowlaws.apk"));
            bool development = Environment.GetCommandLineArgs().Contains("-development");
            bool release = Environment.GetCommandLineArgs().Contains("-release");
            bool aab = Environment.GetCommandLineArgs().Contains("-aab");
            // release: what players download. No test maps, unused code stripped hard, IL2CPP sized for download
            // (link.xml keeps the rules engine and the YAML loader whole). Test builds keep everything.
            MapContent.Release = release || aab;
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetManagedStrippingLevel(android, release ? ManagedStrippingLevel.High : ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(android, release ? UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize : UnityEditor.Build.Il2CppCodeGeneration.OptimizeSpeed);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            // an APK we can sideload; store builds (-aab) are an Android App Bundle with the maps in asset packs
            EditorUserBuildSettings.buildAppBundle = aab;
            PlayerSettings.Android.splitApplicationBinary = aab;
            MapContent.AppBundle = aab;
            MapContent.BuildContent(); // each map scene as its own bundle (Day 30)
            PlayerSettings.SplashScreen.show = false;   // our own splash (Boot) is the first thing you see; Unity 6 allows this on every plan
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            Finish(BuildPipeline.BuildPlayer(options), output);
        }

        private static void Finish(BuildReport report, string output)
        {
            var s = report.summary;
            Debug.Log($"[Build] {s.result}: {output} size={s.totalSize} bytes time={s.totalTime.TotalSeconds:0}s errors={s.totalErrors} warnings={s.totalWarnings}");
            EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
