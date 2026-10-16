using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The Warden (players and AI teammates) in Unity (blender/scripts/warden -> SK_Warden.fbx): import settings and
    /// clips, materials, the animator controller (Speed blend idle/walk/run, Crouch, Downed), LODs and the prefab that
    /// TeammateView instantiates. Editor-script only (CLAUDE.md rule 1).
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.WardenSetup.RunFromCommandLine
    /// </summary>
    public static class WardenSetup
    {
        public const string Folder = "Assets/Art/Characters";
        public const string ModelPath = Folder + "/SK_Warden.fbx";
        public const string ControllerPath = Folder + "/Warden.controller";
        public const string PrefabPath = Folder + "/Warden.prefab";
        /// <summary>The night shift's bodies (no clones): each a prefab sharing the rig and the animator.</summary>
        public static readonly string[] Variants = { "SK_Warden", "SK_WardenF", "SK_WardenB" };
        public static string PrefabFor(string variant) => Folder + "/" + variant.Replace("SK_", "") + ".prefab";
        public const string ArmsPath = Folder + "/SK_FPArms.fbx";
        public const string ArmsPrefabPath = Folder + "/FPArms.prefab";
        private const string Tex = Folder + "/Textures/";
        private static readonly string[] Looping = { "Warden_Idle", "Warden_Walk", "Warden_Run", "Warden_Crouch", "Warden_Downed", "Warden_Revive", "Warden_LookAround" };
        /// <summary>The clips' measurements written by the Blender build (blender/warden/out/SK_&lt;Tag&gt;.json).</summary>
        private static string InfoPath(string variant) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "blender", "warden", "out", variant + ".json"));
        private static System.Collections.Generic.Dictionary<string, object> Clips(string variant)
        {
            string path = InfoPath(variant);
            if (!File.Exists(path)) return new System.Collections.Generic.Dictionary<string, object>();
            var root = MiniJson.Parse(File.ReadAllText(path)) as System.Collections.Generic.Dictionary<string, object>;
            return root != null && root.TryGetValue("clips", out var c) && c is System.Collections.Generic.Dictionary<string, object> d ? d : new System.Collections.Generic.Dictionary<string, object>();
        }
        private static bool IsLoop(System.Collections.Generic.Dictionary<string, object> clips, string name) =>
            clips.TryGetValue(name, out var c) && c is System.Collections.Generic.Dictionary<string, object> d && d.TryGetValue("loop", out var l) ? l is bool b && b : Looping.Contains(name);

        [MenuItem("Hollow Laws/Characters/Set Up The Warden")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            foreach (var v in Variants)
            {
                string path = Folder + "/" + v + ".fbx";
                if (!File.Exists(path)) continue;
                ConfigureImport(path);
                MakeMaterials(v, path);
            }
            var controller = BuildController();
            foreach (var v in Variants)
            {
                string fbx = Folder + "/" + v + ".fbx";
                if (!File.Exists(fbx)) continue;
                // each body plays the clips baked on its own skeleton (the warden's would impose his bone lengths)
                RuntimeAnimatorController ctl = controller;
                if (v != "SK_Warden") ctl = Override(controller, fbx, Folder + "/" + v.Replace("SK_", "") + ".overrideController");
                BuildPrefab(ctl, fbx, PrefabFor(v), v);
            }
            if (File.Exists(ArmsPath)) BuildArms();
            AssetDatabase.SaveAssets();
            Debug.Log("[WardenSetup] done: " + PrefabPath);
        }

        private static void ConfigureImport(string modelPath)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath) ?? throw new FileNotFoundException(modelPath);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            var info = Clips(Path.GetFileNameWithoutExtension(modelPath));
            foreach (var c in clips)
            {
                string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = name;
                c.loopTime = IsLoop(info, name);                   // the cycles and idles loop; stops and turns play once
                c.loopPose = false;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Debug.Log("[WardenSetup] clips: " + string.Join(", ", clips.Select(c => c.name + (c.loopTime ? " (loop)" : ""))));
        }

        private static Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + name + ".png");

        private static Material Mat(string name, string albedo, string normal, float smooth, bool twoSided, string ms = null)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", T(albedo));
            m.SetColor("_BaseColor", Color.white);
            var n = T(normal);
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", smooth);
            var msMap = ms != null ? T(ms) : null;
            if (msMap != null)
            {
                // metallic (R) / smoothness (A): glossier nails and finger pads, matt cloth
                m.SetTexture("_MetallicGlossMap", msMap);
                m.SetFloat("_Smoothness", 1f);
                m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            m.SetFloat("_Cull", twoSided ? 0f : 2f);                   // turned-in hems and cuffs show their inside
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Hair cards (blender/scripts/warden/hair.py): the strand atlas, cut out with alpha-to-coverage (soft
        /// strand edges on the MSAA tiers), both faces, a strand-cylinder normal map, smoothness from the MS map (the
        /// scalp shell's strip is matt), no sky reflections in a dark building. The same recipe as the Matron's hair.</summary>
        private static void HairMat(string n)
        {
            var m = Mat($"M_{n}_Hair", $"T_{n}_Hair_A", $"T_{n}_Hair_N", 0.4f, true, $"T_{n}_Hair_MS");
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.32f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_AlphaToMask", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.doubleSidedGI = true;
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);

            // the scalp/beard shell under the cards: the same atlas alpha-blended (no depth write, after the cards, so it
            // shows only between them and in the hairline's fading band; a cut-out turned that band into ragged blotches
            // without MSAA, as on Low)
            var sh = Mat($"M_{n}_HairShell", $"T_{n}_Hair_A", $"T_{n}_Hair_N", 0.3f, false, $"T_{n}_Hair_MS");
            sh.SetFloat("_Surface", 1f);
            sh.SetFloat("_Blend", 0f);
            sh.SetFloat("_AlphaClip", 0f);
            sh.DisableKeyword("_ALPHATEST_ON");
            sh.SetFloat("_AlphaToMask", 0f);
            sh.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            sh.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            sh.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            sh.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            sh.SetFloat("_ZWrite", 0f);
            sh.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            sh.SetOverrideTag("RenderType", "Transparent");
            sh.SetShaderPassEnabled("ShadowCaster", false);
            sh.SetShaderPassEnabled("DepthOnly", false);
            sh.SetFloat("_EnvironmentReflections", 0f);
            sh.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            sh.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(sh);
        }

        private static void MakeMaterials(string variant, string modelPath)
        {
            string n = variant.Replace("SK_", "");                                            // Warden, WardenF, WardenB
            Mat($"M_{n}_Body", $"T_{n}_Body_A", $"T_{n}_Body_N", 0.32f, false);
            Mat($"M_{n}_Outfit", $"T_{n}_Outfit_A", $"T_{n}_Outfit_N", 0.12f, true);
            if (T($"T_{n}_Hair_A") != null) HairMat(n);
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new Exception("clip missing in SK_Warden.fbx: " + name);

        private static AnimationClip ClipOrNull(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        /// <summary>The thresholds of a blend tree: each clip's measured ground speed on the first Warden.</summary>
        private static float Speed(System.Collections.Generic.Dictionary<string, object> info, string clip, float fallback) =>
            info.TryGetValue(clip, out var c) && c is System.Collections.Generic.Dictionary<string, object> d && d.TryGetValue("speed_m_s", out var v) ? Convert.ToSingle(v) : fallback;

        /// <summary>
        /// The Warden's animator. TeammateLocomotion picks the state (it knows where the body is going); the controller
        /// only holds them: Idle / Idle2 / LookAround (standing), Move (a 1D blend of the captured careful walk, walk,
        /// jog and run at their own measured speeds, played at PlayRate), CrouchIdle and CrouchMove, the one-shots
        /// WalkStop, TurnL, TurnR, Turn180L, Turn180R, and Downed / Revive (still entered from any state by the bools,
        /// for any other user of the controller). Idle is the default (the office's Warden stage shows it).
        /// </summary>
        private static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var info = Clips("SK_Warden");
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("PlayRate", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Downed", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Reviving", AnimatorControllerParameterType.Bool);
            var ps = ac.parameters;
            foreach (var p in ps) if (p.name == "PlayRate") p.defaultFloat = 1f;
            ac.parameters = ps;
            var sm = ac.layers[0].stateMachine;

            AnimatorState One(string state, string clip)
            {
                var c = ClipOrNull(clip);
                if (c == null) return null;
                var st = sm.AddState(state);
                st.motion = c;
                return st;
            }
            AnimatorState Tree(string state, string[] clips, float[] fallback)
            {
                var st = sm.AddState(state);
                var tree = new BlendTree { name = state, blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(tree, ac);
                for (int i = 0; i < clips.Length; i++) tree.AddChild(Clip(clips[i]), Speed(info, clips[i], fallback[i]));
                st.motion = tree;
                st.speedParameter = "PlayRate";
                st.speedParameterActive = true;                 // below / above the slowest / fastest clip: played slower / faster
                return st;
            }

            var idle = One("Idle", "Warden_Idle");
            sm.defaultState = idle;
            One("Idle2", "Warden_Idle2");
            One("LookAround", "Warden_LookAround");
            Tree("Move", HollowLaws.Game.Presentation.WardenGait.MoveClips, new[] { 0.57f, 1.27f, 2.86f, 3.42f });
            One("CrouchIdle", "Warden_CrouchIdle");
            Tree("CrouchMove", HollowLaws.Game.Presentation.WardenGait.CrouchClips, new[] { 0.52f, 1.11f });
            foreach (var (state, clip) in new[] { ("WalkStop", "Warden_WalkStop"), ("TurnL", "Warden_TurnL"), ("TurnR", "Warden_TurnR"),
                                                  ("Turn180L", "Warden_Turn180L"), ("Turn180R", "Warden_Turn180R") })
            {
                var st = One(state, clip);
                if (st == null) continue;
                st.speedParameter = "PlayRate";                 // a quicker turn (a player spinning round) plays the steps quicker
                st.speedParameterActive = true;
            }
            var downed = sm.AddState("Downed");
            downed.motion = Clip("Warden_Downed");
            var reviveClip = ClipOrNull("Warden_Revive");
            if (reviveClip != null)
            {
                // kneeling beside someone who is down, pulling them up
                var revive = sm.AddState("Revive");
                revive.motion = reviveClip;
                var toRevive = sm.AddAnyStateTransition(revive);
                toRevive.AddCondition(AnimatorConditionMode.If, 0, "Reviving");
                toRevive.AddCondition(AnimatorConditionMode.IfNot, 0, "Downed");
                toRevive.duration = 0.3f; toRevive.canTransitionToSelf = false;
                var standUp = revive.AddTransition(idle);
                standUp.AddCondition(AnimatorConditionMode.IfNot, 0, "Reviving");
                standUp.duration = 0.4f;
            }
            var toDown = sm.AddAnyStateTransition(downed);
            toDown.AddCondition(AnimatorConditionMode.If, 0, "Downed");
            toDown.duration = 0.25f; toDown.canTransitionToSelf = false;
            var up = downed.AddTransition(idle);
            up.AddCondition(AnimatorConditionMode.IfNot, 0, "Downed");
            up.duration = 0.6f;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        /// <summary>Each body's own clip measurements onto its prefab (WardenGait), for TeammateLocomotion.</summary>
        private static void Gait(GameObject inst, string variant)
        {
            var g = inst.GetComponent<HollowLaws.Game.Presentation.WardenGait>();
            if (g == null) g = inst.AddComponent<HollowLaws.Game.Presentation.WardenGait>();
            var own = Clips(variant);
            var first = Clips("SK_Warden");
            g.moveSpeeds = HollowLaws.Game.Presentation.WardenGait.MoveClips.Select((c, i) => Speed(own, c, g.moveSpeeds[i])).ToArray();
            g.crouchSpeeds = HollowLaws.Game.Presentation.WardenGait.CrouchClips.Select((c, i) => Speed(own, c, g.crouchSpeeds[i])).ToArray();
            g.moveThresholds = HollowLaws.Game.Presentation.WardenGait.MoveClips.Select((c, i) => Speed(first, c, g.moveThresholds[i])).ToArray();
            g.crouchThresholds = HollowLaws.Game.Presentation.WardenGait.CrouchClips.Select((c, i) => Speed(first, c, g.crouchThresholds[i])).ToArray();
            HollowLaws.Game.Presentation.WardenGait.OneShot Shot(string clip)
            {
                var o = new HollowLaws.Game.Presentation.WardenGait.OneShot { clip = clip };
                if (!own.TryGetValue(clip, out var c) || !(c is System.Collections.Generic.Dictionary<string, object> d)) return o;
                o.seconds = d.TryGetValue("seconds", out var sec) ? Convert.ToSingle(sec) : 0f;
                if (d.TryGetValue("root_profile", out var rp) && rp is System.Collections.Generic.List<object> rows)
                    o.profile = rows.Select(r => (System.Collections.Generic.List<object>)r)
                                    .Select(r => new Vector3(Convert.ToSingle(r[0]), Convert.ToSingle(r[1]), Convert.ToSingle(r[2]))).ToArray();
                return o;
            }
            g.walkStop = Shot("Warden_WalkStop");
            g.turnLeft = Shot("Warden_TurnL");
            g.turnRight = Shot("Warden_TurnR");
            g.turn180Left = Shot("Warden_Turn180L");
            g.turn180Right = Shot("Warden_Turn180R");
            Debug.Log($"[WardenSetup] {variant} gait: move {string.Join("/", g.moveSpeeds.Select(v => v.ToString("0.00")))} m/s, " +
                      $"crouch {string.Join("/", g.crouchSpeeds.Select(v => v.ToString("0.00")))} m/s, stop {g.walkStop.End.y:0.00} m, " +
                      $"turns {g.turnLeft.End.z:0}/{g.turnRight.End.z:0}/{g.turn180Left.End.z:0}/{g.turn180Right.End.z:0} deg");
        }

        private static AnimatorOverrideController Override(AnimatorController baseController, string fbx, string path)
        {
            AssetDatabase.DeleteAsset(path);
            var ov = new AnimatorOverrideController(baseController) { name = Path.GetFileNameWithoutExtension(path) };
            var own = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            ov.GetOverrides(pairs);
            for (int i = 0; i < pairs.Count; i++)
                if (own.TryGetValue(pairs[i].Key.name, out var mine)) pairs[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, mine);
            ov.ApplyOverrides(pairs);
            AssetDatabase.CreateAsset(ov, path);
            Debug.Log($"[WardenSetup] {ov.name}: {pairs.Count(p => p.Value != null)} of {pairs.Count} clips from its own skeleton");
            return ov;
        }

        /// <summary>The player's arms: clips, material, a speed/crouch controller and the prefab FirstPersonArms uses.</summary>
        private static void BuildArms()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ArmsPath);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.loopTime = true;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Mat("M_FPArms", "T_FPArms_A", "T_FPArms_N", 0.36f, true, "T_FPArms_MS");
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
            AnimationClip C(string n) => AssetDatabase.LoadAllAssetsAtPath(ArmsPath).OfType<AnimationClip>().First(c => c.name == n);
            string ctlPath = Folder + "/FPArms.controller";
            AssetDatabase.DeleteAsset(ctlPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ctlPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;
            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(C("FP_Idle"), 0f);
            tree.AddChild(C("FP_Walk"), 3.0f);           // the player's walk (data/controller)
            tree.AddChild(C("FP_Run"), 4.0f);
            loco.motion = tree;
            sm.defaultState = loco;
            var crouch = sm.AddState("Crouch");
            crouch.motion = C("FP_Crouch");
            var tc = loco.AddTransition(crouch); tc.AddCondition(AnimatorConditionMode.If, 0, "Crouch"); tc.duration = 0.2f;
            var ts = crouch.AddTransition(loco); ts.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch"); ts.duration = 0.2f;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArmsPath);
            var root = new GameObject("FPArms");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(root, ArmsPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log("[WardenSetup] first-person arms: " + ArmsPrefabPath);
        }

        private static void BuildPrefab(RuntimeAnimatorController controller, string modelPath, string prefabPath, string variant)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.transform.localPosition = Vector3.zero;
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            // LODs by mesh name (_LOD0/1/2): full detail close, then lighter at a distance
            var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in smrs) { smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; smr.updateWhenOffscreen = false; }
            CullingBox(smrs);
            var lods = new[] { 0.35f, 0.12f, 0.02f }.Select((h, i) => new LOD(h, smrs.Where(r => r.name.EndsWith("_LOD" + i)).Cast<Renderer>().ToArray())).ToArray();
            if (lods.All(l => l.renderers.Length > 0))
            {
                var group = inst.GetComponent<LODGroup>();       // the importer makes one from the _LODn names
                if (group == null) group = inst.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
            }
            else Debug.LogWarning("[WardenSetup] LOD meshes not found by name; no LODGroup");
            // face +Z: his nose is ahead of his head bone, his toes ahead of his heels
            var foot = inst.GetComponentsInChildren<Transform>().First(t => t.name == "foot.L");
            var toe = inst.GetComponentsInChildren<Transform>().First(t => t.name == "toe.L");
            var fwd = Vector3.ProjectOnPlane(toe.position - foot.position, Vector3.up);
            float yaw = Mathf.Round(-Vector3.SignedAngle(Vector3.forward, fwd, Vector3.up) / 90f) * 90f;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * inst.transform.localRotation;
            float height = smrs.Length > 0 ? smrs.Max(r => r.bounds.max.y) : 0f;
            Debug.Log($"[WardenSetup] forward {fwd}, yaw fix {yaw:0}, height {height:0.00} m, {smrs.Length} skinned meshes");
            Gait(root, variant);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        /// <summary>
        /// One culling box for every renderer of a body: the importer's boxes missed the head (the hair cards' box sat
        /// too low, so a close-up in the Warden Room culled all the hair). A 2.2 m cube round where the body stands, big
        /// enough for any of the night shift standing, kneeling or lying down (the clips are in place; the root bone
        /// stays put), expressed in each renderer's root-bone space.
        /// </summary>
        private static void CullingBox(SkinnedMeshRenderer[] smrs)
        {
            if (smrs.Length == 0) return;
            var origin = smrs[0].transform.root.position;
            var cube = new Bounds(origin + Vector3.up * 0.95f, Vector3.one * 2.2f);
            foreach (var smr in smrs)
            {
                var rb = smr.rootBone != null ? smr.rootBone : smr.transform;
                var local = new Bounds(rb.InverseTransformPoint(cube.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    local.Encapsulate(rb.InverseTransformPoint(cube.center + Vector3.Scale(cube.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                smr.localBounds = local;
            }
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
