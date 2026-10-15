using System;
using System.Collections.Generic;
using HollowLaws.Game.Case;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Clues lying where CaseView puts them (on the floor against a wall) in two Saltmarsh rooms, seen through the
    /// player's camera at 2 m and 6 m, torch on and off, quality High and Low; "before" without the glow, "after" with
    /// ClueGlow at the level its rules give for that view (mid-breath). Needs the GPU:
    ///   scripts/unity_graphics.sh HollowLaws.EditorTools.ClueGlowCapture.RunFromCommandLine  (-tag before|after)
    /// Writes reports/screens/clue_glow/&lt;tag&gt;_&lt;tier&gt;_&lt;spot&gt;_&lt;distance&gt;_&lt;torch&gt;.jpg.
    /// </summary>
    public static class ClueGlowCapture
    {
        private static GameObject Model(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PropMaterials.Folder}/{n}.fbx");

        // spot, the clues (model, floor position, yaw), the direction from them toward the camera
        private static readonly (string name, (string model, Vector3 pos, float yaw)[] clues, Vector3 away)[] Spots =
        {
            ("ward", new[] { ("SM_BinderOpen", new Vector3(35.0f, 0.002f, 0.6f), 20f), ("SM_CassettePlayer", new Vector3(35.7f, 0.002f, 0.62f), 200f) },
                new Vector3(-1f, 0f, 0.15f)),
            ("rotunda", new[] { ("SM_Clipboard", new Vector3(16.6f, 0.002f, 13.42f), 75f), ("SM_MedicalBox", new Vector3(17.3f, 0.002f, 13.35f), 160f) },
                new Vector3(0.35f, 0f, -1f)),
        };
        private static readonly float[] Distances = { 2f, 6f };

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(SaltmarshShots.Arg("-tag", Environment.GetEnvironmentVariable("HL_TAG") ?? "after")); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void Run(string tag)
        {
            var rig = new SaltmarshShots("clue_glow");
            bool glow = tag != "before";
            var settings = glow ? (AssetDatabase.LoadAssetAtPath<ClueGlowSettings>(ClueGlowSetup.SettingsPath) ?? ClueGlowSetup.Run()) : null;
            var placed = new List<(string spot, GameObject go, ClueGlow g)>();
            foreach (var (spot, clues, _) in Spots)
                foreach (var (model, pos, yaw) in clues)
                {
                    var prefab = Model(model);
                    if (prefab == null) { Debug.LogWarning("[ClueGlowCapture] missing " + model); continue; }
                    var go = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.Euler(0, yaw, 0));
                    go.name = "clue:" + model;
                    placed.Add((spot, go, glow ? ClueGlow.Attach(go, settings, rig.Cam) : null));
                }
            foreach (var tier in new[] { "High", "Low" })
            {
                SaltmarshShots.Tier(tier);
                foreach (var (spot, clues, away) in Spots)
                {
                    var target = Vector3.zero;
                    foreach (var c in clues) target += c.pos;
                    target /= clues.Length;
                    foreach (var d in Distances)
                        foreach (bool torch in new[] { true, false })
                        {
                            var from = new Vector3(target.x, 1.62f, target.z) + away.normalized * d;
                            rig.Aim(from, target, torch);
                            foreach (var p in placed)
                                if (p.g != null) p.g.Evaluate(from, torch ? rig.Torch : null, 0f, true);
                            string levels = string.Join(", ", placed.FindAll(p => p.spot == spot && p.g != null).ConvertAll(p => p.g.Level.ToString("0.000")));
                            string file = $"{tag}_{tier.ToLowerInvariant()}_{spot}_{d:0}m_torch{(torch ? "on" : "off")}";
                            rig.Shot(file);
                            Debug.Log($"[ClueGlowCapture] {file} glow {levels}");
                        }
                }
            }
            foreach (var p in placed) UnityEngine.Object.DestroyImmediate(p.go);
            Debug.Log("[ClueGlowCapture] wrote " + tag + "_*.jpg to " + rig.Dir);
        }
    }
}
