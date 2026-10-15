using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The night shift (Warden, WardenF, WardenB prefabs; subfolders warden_m / - / warden_b) as teammates in the Saltmarsh lower ward, through the player's camera with the
    /// torch on her: standing (front and back), turning her head, crouched, running and downed, at 1.2-3 m, quality High
    /// and Low. Judges the hair cards where players see them (and that no pose pushes them through the collar or floor).
    ///   scripts/unity_graphics.sh HollowLaws.EditorTools.WardenHairCapture.RunFromCommandLine  (-tag before|after)
    /// Writes reports/screens/wardenf_hair/&lt;tag&gt;_game_&lt;tier&gt;_&lt;shot&gt;.jpg.
    /// </summary>
    public static class WardenHairCapture
    {
        private static readonly Vector3 Spot = new Vector3(31.5f, 0f, 5f);

        // shot, clip, time (s), her yaw (0 = facing -X, toward the ward's west door), bone to frame, the camera's
        // direction from it (world, flat + up), distance (m); eye height is the player's 1.62 m unless the shot looks down
        private static readonly (string shot, string clip, float t, float yaw, string bone, Vector3 dir, float dist)[] Shots =
        {
            ("idle_front", "Warden_Idle", 0.6f, 0f, "chest", new Vector3(-1f, 0f, -0.25f), 2.2f),
            ("idle_face", "Warden_Idle", 0.6f, 0f, "head", new Vector3(-1f, 0f, -0.3f), 1.2f),
            ("idle_back", "Warden_Idle", 0.6f, 180f, "head", new Vector3(-1f, 0f, 0.3f), 1.3f),
            ("look_side", "Warden_LookAround", 1.2f, 90f, "head", new Vector3(-1f, 0f, 0.1f), 1.2f),
            ("look_turned", "Warden_LookAround", 3.0f, 0f, "head", new Vector3(-1f, 0f, 0.45f), 1.4f),
            ("crouch", "Warden_Crouch", 0.3f, 140f, "head", new Vector3(-1f, 0f, 0.3f), 1.8f),
            ("run", "Warden_Run", 0.2f, 90f, "chest", new Vector3(-1f, 0f, 0.1f), 3.0f),
            ("downed", "Warden_Downed", 1.0f, 0f, "head", new Vector3(-1f, 0f, 0.45f), 1.6f),
        };

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(SaltmarshShots.Arg("-tag", Environment.GetEnvironmentVariable("HL_TAG") ?? "after")); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void Run(string tag)
        {
            var rig = new SaltmarshShots("wardenf_hair");
            string only = Environment.GetEnvironmentVariable("HL_CAPTURE_CHARS") ?? "0,1,2";
            foreach (var (ch, variant, sub) in new[] { (0, "SK_Warden", "warden_m"), (1, "SK_WardenF", ""), (2, "SK_WardenB", "warden_b") })
            {
                if (!only.Split(',').Contains(ch.ToString())) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.PrefabFor(variant)) ?? throw new Exception("no prefab for " + variant);
                string fbx = WardenSetup.Folder + "/" + variant + ".fbx";
                var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
                var her = UnityEngine.Object.Instantiate(prefab);
                var anim = her.GetComponentInChildren<Animator>();
                string dir = System.IO.Path.Combine(rig.Dir, sub);
                System.IO.Directory.CreateDirectory(dir);
                foreach (var tier in new[] { "High", "Low" })
                {
                    SaltmarshShots.Tier(tier);
                    foreach (var (shot, clip, t, yaw, bone, dirn, dist) in Shots)
                    {
                        her.transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, -90f + yaw, 0f));
                        if (clips.TryGetValue(clip, out var c)) c.SampleAnimation(anim.gameObject, t);
                        foreach (var smr in her.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
                        var b = her.GetComponentsInChildren<Transform>().First(x => x.name == bone);
                        var target = b.position + (bone == "head" ? b.up * 0.06f : Vector3.zero);
                        var from = target + dirn.normalized * dist;
                        from.y = Mathf.Max(1.62f, target.y + 0.05f);
                        rig.Aim(from, target, true);
                        rig.Shot(System.IO.Path.Combine(sub, $"{tag}_game_{tier.ToLowerInvariant()}_{shot}"));
                    }
                }
                UnityEngine.Object.DestroyImmediate(her);
            }
            Debug.Log("[WardenHairCapture] wrote " + tag + "_game_*.jpg to " + rig.Dir);
        }
    }
}
