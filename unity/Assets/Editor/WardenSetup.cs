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
        private const string Tex = Folder + "/Textures/";
        private static readonly string[] Looping = { "Warden_Idle", "Warden_Walk", "Warden_Run", "Warden_Crouch", "Warden_Downed", "Warden_Revive", "Warden_LookAround" };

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
                if (File.Exists(Folder + "/" + v + ".fbx")) BuildPrefab(controller, Folder + "/" + v + ".fbx", PrefabFor(v));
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
            foreach (var c in clips)
            {
                string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = name;
                c.loopTime = Looping.Contains(name);
                c.loopPose = false;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Debug.Log("[WardenSetup] clips: " + string.Join(", ", clips.Select(c => c.name + (c.loopTime ? " (loop)" : ""))));
        }

        private static Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + name + ".png");

        private static Material Mat(string name, string albedo, string normal, float smooth, bool twoSided)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", T(albedo));
            m.SetColor("_BaseColor", Color.white);
            var n = T(normal);
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);                   // turned-in hems and cuffs show their inside
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void MakeMaterials(string variant, string modelPath)
        {
            string n = variant.Replace("SK_", "");                                            // Warden, WardenF, WardenB
            Mat($"M_{n}_Body", $"T_{n}_Body_A", $"T_{n}_Body_N", 0.32f, false);
            Mat($"M_{n}_Outfit", $"T_{n}_Outfit_A", $"T_{n}_Outfit_N", 0.12f, true);
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new Exception("clip missing in SK_Warden.fbx: " + name);

        private static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Downed", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Reviving", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;

            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(Clip("Warden_Idle"), 0f);
            tree.AddChild(Clip("Warden_Walk"), 1.4f);       // the clip's own pace: teammates search at 1.4 m/s (data/controller)
            tree.AddChild(Clip("Warden_Run"), 4.0f);
            loco.motion = tree;
            sm.defaultState = loco;

            var crouch = sm.AddState("Crouch");
            var ctree = new BlendTree { name = "Crouch", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(ctree, ac);
            ctree.AddChild(Clip("Warden_Crouch"), 0f);
            ctree.AddChild(Clip("Warden_Crouch"), 1.5f);
            var kids = ctree.children;
            kids[0].timeScale = 0.12f;                          // crouched and still: the crouch-walk almost frozen
            ctree.children = kids;
            crouch.motion = ctree;
            var downed = sm.AddState("Downed");
            downed.motion = Clip("Warden_Downed");

            var reviveClip = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == "Warden_Revive");
            if (reviveClip != null)
            {
                // kneeling beside someone who is down, pulling them up
                var revive = sm.AddState("Revive");
                revive.motion = reviveClip;
                var toRevive = sm.AddAnyStateTransition(revive);
                toRevive.AddCondition(AnimatorConditionMode.If, 0, "Reviving");
                toRevive.AddCondition(AnimatorConditionMode.IfNot, 0, "Downed");
                toRevive.duration = 0.3f; toRevive.canTransitionToSelf = false;
                var standUp = revive.AddTransition(loco);
                standUp.AddCondition(AnimatorConditionMode.IfNot, 0, "Reviving");
                standUp.duration = 0.4f;
            }
            var toDown = sm.AddAnyStateTransition(downed);
            toDown.AddCondition(AnimatorConditionMode.If, 0, "Downed");
            toDown.duration = 0.25f; toDown.canTransitionToSelf = false;
            var up = downed.AddTransition(loco);
            up.AddCondition(AnimatorConditionMode.IfNot, 0, "Downed");
            up.duration = 0.6f;
            var toCrouch = loco.AddTransition(crouch);
            toCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouch");
            toCrouch.duration = 0.25f;
            var stand = crouch.AddTransition(loco);
            stand.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouch");
            stand.duration = 0.25f;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static void BuildPrefab(AnimatorController controller, string modelPath, string prefabPath)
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
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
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
