using System;
using System.IO;
using HollowLaws.Game.Case;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The clue glow's material and tunable settings (Resources/ClueGlowSettings.asset, loaded by CaseView). The numbers
    /// below are the source of truth: change them here and re-run, or dial the asset in the inspector while testing.
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.ClueGlowSetup.RunFromCommandLine
    /// </summary>
    public static class ClueGlowSetup
    {
        public const string SettingsPath = "Assets/Resources/" + ClueGlowSettings.ResourcePath + ".asset";
        public const string MaterialPath = KitMaterials.MaterialFolder + "/M_ClueGlow.mat";

        [MenuItem("Hollow Laws/Case/Set Up Clue Glow")]
        public static ClueGlowSettings Run()
        {
            var shader = Shader.Find("HollowLaws/ClueGlow") ?? throw new Exception("shader HollowLaws/ClueGlow missing");
            Directory.CreateDirectory(KitMaterials.MaterialFolder);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MaterialPath); }
            mat.shader = shader;
            mat.SetFloat("_Intensity", 0f);
            mat.SetFloat("_Push", 0.0015f);
            EditorUtility.SetDirty(mat);

            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            var s = AssetDatabase.LoadAssetAtPath<ClueGlowSettings>(SettingsPath);
            if (s == null) { s = ScriptableObject.CreateInstance<ClueGlowSettings>(); AssetDatabase.CreateAsset(s, SettingsPath); }
            s.material = mat;
            s.color = new Color(1f, 0.74f, 0.46f);        // warm paper under a lamp, never a game-pickup yellow or blue
            s.idle = 0.045f;                              // far and unlit: a hint of an edge, seen only when you look
            s.near = 0.10f;                               // within 4 m: clearly something there
            s.beam = 0.08f;                               // the torch on it: it catches the light
            s.max = 0.18f;                                // far below bloom (0.9) even on a torch-lit page
            s.nearDistance = 4f;
            s.farDistance = 14f;
            s.breathePeriod = 3f;
            s.breatheDepth = 0.35f;
            s.ease = 0.5f;
            s.rimPower = 2.2f;
            s.faceShare = 0.3f;
            s.items = false;
            mat.SetColor("_Color", s.color);
            mat.SetFloat("_RimPower", s.rimPower);
            mat.SetFloat("_Face", s.faceShare);
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ClueGlowSetup] {SettingsPath}: idle {s.idle}, near {s.near}, beam {s.beam}, max {s.max}");
            return s;
        }

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
