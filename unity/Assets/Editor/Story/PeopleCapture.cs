using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.EditorTools.Harrow;
using HollowLaws.Game.People;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Captures of the Tomorrow's Files people (PeopleSetup prefabs) for judging them against real people:
    ///   portrait_*   head and shoulders at 0.8 m (a 85 mm look) under a warm key, a fill and a rim: neutral, talk, worried,
    ///                afraid, mid-blink, three-quarter and profile
    ///   dialogue_*   what the player sees in a conversation: eye height 1.62 m, 1.1 m away, the game's 68 deg lens,
    ///                the person in the talking idle
    ///   turn_*       full body from 8 sides at 3.4 m
    ///   harrow_*     walking and standing in Harrow Court's greybox (today), the first-floor corridor, at eye height
    /// at High and Low. Writes reports/screens/people/&lt;tag&gt;/*.jpg.
    ///   scripts/unity_graphics.sh HollowLaws.EditorTools.PeopleCapture.RunFromCommandLine
    /// </summary>
    public static class PeopleCapture
    {
        private static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "people"));

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(Environment.GetEnvironmentVariable("HL_PEOPLE") ?? ""); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void Run(string only)
        {
            var cat = AssetDatabase.LoadAssetAtPath<PeopleCatalog>(PeopleSetup.CatalogPath) ?? throw new Exception("no catalog: run PeopleSetup");
            var people = cat.people.Where(e => e.prefab != null && (only == "" || only.Split(',').Contains(e.tag))).ToList();
            foreach (var tier in new[] { "High", "Low" })
            {
                SaltmarshShots.Tier(tier);
                Studio(people, tier.ToLowerInvariant());
            }
            foreach (var tier in new[] { "High", "Low" })
            {
                SaltmarshShots.Tier(tier);
                Harrow(people, tier.ToLowerInvariant());
            }
            Debug.Log("[PeopleCapture] wrote " + Dir);
        }

        // ------------------------------------------------------------------ helpers
        private static Dictionary<string, AnimationClip> Clips(string tag) =>
            AssetDatabase.LoadAllAssetsAtPath($"{PeopleSetup.Folder}/SK_{tag}.fbx").OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);

        private static void Pose(GameObject who, Dictionary<string, AnimationClip> clips, string clip, float t)
        {
            var anim = who.GetComponentInChildren<Animator>();
            if (clips.TryGetValue(clip, out var c) || clips.TryGetValue("Person_Idle", out c)) c.SampleAnimation(anim.gameObject, t);
            foreach (var smr in who.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
        }

        private static void Face(GameObject who, float blink, float worried, float afraid, float talk = 0f)
        {
            foreach (var smr in who.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = smr.sharedMesh;
                if (m == null) continue;
                int b = m.GetBlendShapeIndex("Blink"), w = m.GetBlendShapeIndex("Worried"), a = m.GetBlendShapeIndex("Afraid"), t = m.GetBlendShapeIndex("Talk");
                if (t >= 0) smr.SetBlendShapeWeight(t, talk);
                if (b >= 0) smr.SetBlendShapeWeight(b, blink);
                if (w >= 0) smr.SetBlendShapeWeight(w, worried);
                if (a >= 0) smr.SetBlendShapeWeight(a, afraid);
            }
        }

        private static void ForceLod0(GameObject who)
        {
            foreach (var g in who.GetComponentsInChildren<LODGroup>()) g.ForceLOD(0);
        }

        private static Transform Bone(GameObject who, string name) => who.GetComponentsInChildren<Transform>().First(t => t.name == name);

        private static Camera MakeCamera(out Volume vol)
        {
            var cam = new GameObject("PeopleCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.034f, 0.036f);
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 80f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            vol = null;
            return cam;
        }

        private static void Shot(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = QualitySettings.antiAliasing > 1 ? QualitySettings.antiAliasing : 1 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, tex.EncodeToJPG(93));
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Light L(string name, LightType type, Color c, float intensity, Vector3 at, Vector3 look, float range = 10f, float angle = 60f, bool shadows = false)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
            return l;
        }

        // ------------------------------------------------------------------ the studio
        private static void Studio(List<PeopleCatalog.Entry> people, string tier)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.055f);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Maps/Office/OfficeVolume.asset");
            if (profile != null)
            {
                var v = new GameObject("Post").AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = profile;
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 2f;
            var fm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            fm.SetColor("_BaseColor", new Color(0.09f, 0.085f, 0.08f));
            floor.GetComponent<Renderer>().sharedMaterial = fm;
            var cam = MakeCamera(out _);
            // a warm key (a tungsten lamp, high and to the side), a cool dim fill, a rim from behind
            L("Key", LightType.Spot, new Color(1f, 0.82f, 0.64f), 9f, new Vector3(-1.1f, 2.4f, 1.3f), new Vector3(0f, 1.45f, 0f), 8f, 50f, true);
            L("Fill", LightType.Point, new Color(0.62f, 0.7f, 0.82f), 0.9f, new Vector3(1.6f, 1.6f, 1.4f), new Vector3(0f, 1.4f, 0f), 6f);
            L("Rim", LightType.Spot, new Color(0.9f, 0.86f, 0.8f), 5f, new Vector3(0.7f, 2.2f, -1.4f), new Vector3(0f, 1.5f, 0f), 8f, 45f);
            foreach (var e in people)
            {
                var who = (GameObject)PrefabUtility.InstantiatePrefab(e.prefab);
                who.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));   // facing the camera (-Z)
                var clips = Clips(e.tag);
                ForceLod0(who);
                string dir = Path.Combine(Dir, e.tag.ToLowerInvariant());
                Pose(who, clips, "Person_Idle", 0.4f);
                var head = Bone(who, "head");
                var eye = head.position + Vector3.up * 0.075f;
                cam.fieldOfView = 26f;
                foreach (var (name, b, w, a, t) in new[] { ("neutral", 0f, 0f, 0f, 0f), ("talk", 0f, 0f, 0f, 80f), ("worried", 0f, 100f, 0f, 0f), ("afraid", 0f, 0f, 100f, 0f), ("blink", 70f, 0f, 0f, 0f) })
                {
                    Face(who, b, w, a, t);
                    cam.transform.SetPositionAndRotation(eye + new Vector3(0f, 0.0f, -0.85f), Quaternion.LookRotation(new Vector3(0f, -0.06f, 1f)));
                    Shot(cam, Path.Combine(dir, $"portrait_{name}_{tier}.jpg"), 900, 1100);
                }
                Face(who, 0f, 0f, 0f);
                var tq = eye + Quaternion.Euler(0f, 35f, 0f) * new Vector3(0f, 0f, -0.85f);
                cam.transform.SetPositionAndRotation(tq, Quaternion.LookRotation(eye - Vector3.up * 0.05f - tq));
                Shot(cam, Path.Combine(dir, $"portrait_threequarter_{tier}.jpg"), 900, 1100);
                var side = eye + new Vector3(-0.85f, 0f, 0f);
                cam.transform.SetPositionAndRotation(side, Quaternion.LookRotation(eye - Vector3.up * 0.05f - side));
                Shot(cam, Path.Combine(dir, $"portrait_profile_{tier}.jpg"), 900, 1100);
                // the player's view in a conversation
                Pose(who, clips, "Person_Talk", 1.3f);
                Face(who, 0f, 60f, 0f);
                cam.fieldOfView = 68f;
                var me = new Vector3(0.15f, 1.62f, -1.1f);
                cam.transform.SetPositionAndRotation(me, Quaternion.LookRotation(Bone(who, "head").position + Vector3.down * 0.15f - me));
                Shot(cam, Path.Combine(dir, $"dialogue_{tier}.jpg"), 1600, 720);
                Face(who, 0f, 0f, 0f);
                // turntable
                Pose(who, clips, "Person_Idle", 0.4f);
                cam.fieldOfView = 34f;
                for (int k = 0; k < 8; k++)
                {
                    var p = Quaternion.Euler(0f, k * 45f, 0f) * new Vector3(0f, 1.05f, -3.4f);
                    cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(0f, 0.9f, 0f) - p));
                    Shot(cam, Path.Combine(dir, $"turn_{k * 45:000}_{tier}.jpg"), 720, 1100);
                }
                UnityEngine.Object.DestroyImmediate(who);
            }
        }

        // ------------------------------------------------------------------ Harrow Court greybox
        private static void Harrow(List<PeopleCatalog.Entry> people, string tier)
        {
            string core = HarrowBuilder.ScenePath("today", "Core");
            if (!File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..", core))))
            {
                Debug.LogWarning("[PeopleCapture] no Harrow greybox; skipping the in-building shots");
                return;
            }
            EditorSceneManager.OpenScene(core, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("today", "L2"), OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("today", "L3"), OpenSceneMode.Additive);
            var cam = MakeCamera(out _);
            foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
            cam.fieldOfView = 68f;
            float y = 2 * 3.0f;                                    // floor 2: the first-floor corridor
            // the corridor runs along x at z ~7.5 (HarrowBuilder's corridor1 view)
            var eye = new Vector3(24.5f, y + 1.62f, 7.5f);
            int i = 0;
            foreach (var e in people)
            {
                var who = (GameObject)PrefabUtility.InstantiatePrefab(e.prefab);
                var clips = Clips(e.tag);
                string dir = Path.Combine(Dir, e.tag.ToLowerInvariant());
                // walking toward the player, 3.5 m away, mid-stride
                var at = new Vector3(21.0f, y, 7.5f + 0.15f * ((i % 3) - 1));
                who.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 90f, 0f));
                Pose(who, clips, clips.ContainsKey("Person_Walk") ? "Person_Walk" : "Person_WalkCareful", 0.35f);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at + Vector3.up * 1.2f - eye));
                Shot(cam, Path.Combine(dir, $"harrow_walk_{tier}.jpg"), 1600, 720);
                // standing, turned to the player, 1.4 m away (a conversation in the corridor)
                at = new Vector3(23.1f, y, 7.6f);
                who.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 90f, 0f));
                Pose(who, clips, "Person_Talk", 2.0f);
                Face(who, 0f, 40f, 0f);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(Bone(who, "head").position + Vector3.down * 0.2f - eye));
                Shot(cam, Path.Combine(dir, $"harrow_talk_{tier}.jpg"), 1600, 720);
                UnityEngine.Object.DestroyImmediate(who);
                i++;
            }
        }
    }
}
