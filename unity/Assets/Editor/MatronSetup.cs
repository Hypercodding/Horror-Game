using System;
using System.IO;
using System.Linq;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The Matron in Unity (blender/scripts/matron -> SK_Matron.fbx): import settings and clips, materials, the animator
    /// controller and the Matron prefab. Editor-script only (CLAUDE.md rule 1).
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.MatronSetup.RunFromCommandLine
    /// </summary>
    public static class MatronSetup
    {
        public const string Folder = "Assets/Art/Monsters";
        public const string ModelPath = Folder + "/SK_Matron.fbx";
        public const string ControllerPath = Folder + "/Matron.controller";
        public const string PrefabPath = Folder + "/Matron.prefab";
        private const string Tex = Folder + "/Textures/";
        private static readonly string[] Looping = { "Matron_Idle", "Matron_Walk", "Matron_Chase" };

        [MenuItem("Hollow Laws/Monsters/Set Up The Matron")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            ConfigureImport();
            MakeMaterials();
            var controller = BuildController();
            BuildPrefab(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[MatronSetup] done: " + PrefabPath);
        }

        private static void ConfigureImport()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath) ?? throw new FileNotFoundException(ModelPath);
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
            Debug.Log("[MatronSetup] clips: " + string.Join(", ", clips.Select(c => c.name + (c.loopTime ? " (loop)" : ""))));
        }

        private static Material Lit(string name)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        private static Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + name + ".png");

        private static void Normal(Material m, string tex)
        {
            var n = T(tex);
            if (n == null) return;
            m.SetTexture("_BumpMap", n);
            m.EnableKeyword("_NORMALMAP");
        }

        private static void Cutout(Material m, float threshold)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", threshold);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);                 // both faces: cloth and hair have no thickness
            m.SetFloat("_AlphaToMask", 1f);          // alpha-to-coverage: soft strand edges on MSAA tiers (Mid 2x, High 4x)
            m.doubleSidedGI = true;
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }

        private static void MakeMaterials()
        {
            var skin = Lit("M_MatronSkin");
            skin.SetTexture("_BaseMap", T("T_MatronSkin_A"));
            skin.SetColor("_BaseColor", Color.white);
            skin.SetFloat("_Smoothness", 0.42f);
            Normal(skin, "T_MatronSkin_N");

            var gown = Lit("M_MatronGown");
            gown.SetTexture("_BaseMap", T("T_MatronGown_A"));
            gown.SetFloat("_Smoothness", 0.12f);
            gown.SetFloat("_Cull", 0f);
            Normal(gown, "T_MatronGown_N");
            // a uniform that reads as cloth, not skin, under warm torchlight (owner screenshots): apron, straps, belt and
            // grime are painted by blender/scripts/matron/gown_details.py; a scanned weave (ambientCG Fabric019, CC0) as URP detail maps, tiled small
            gown.SetColor("_BaseColor", Color.white);   // the colours live in the texture now (gown_details.py)
            var weave = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Textures/T_Fabric_A.png");
            var weaveN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Textures/T_Fabric_N.png");
            if (weave != null)
            {
                gown.SetTexture("_DetailAlbedoMap", weave);
                gown.SetTexture("_DetailNormalMap", weaveN);
                gown.SetFloat("_DetailAlbedoMapScale", 1f);
                gown.SetFloat("_DetailNormalMapScale", 1f);
                gown.SetTextureScale("_DetailAlbedoMap", new Vector2(14f, 14f));
                gown.EnableKeyword("_DETAIL_MULX2");
            }

            var veil = Lit("M_MatronVeil");
            veil.SetTexture("_BaseMap", CombineAlpha("T_MatronVeil_A", "T_MatronVeil_Mask", "T_MatronVeil_AM"));
            veil.SetFloat("_Smoothness", 0.2f);
            // old gauze soaked and grimed to a dark grey: a pale veil on her crown read as a painted cap from above
            veil.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.31f));
            Cutout(veil, 0.35f);

            // hair cards (blender/scripts/matron/hair_build.py): strand atlas with tapered, anti-aliased strands; colour
            // (root-darkened) lives in the texture; a strand-cylinder normal map runs the highlights along the hair; the
            // smoothness map makes wet clumps shine and dry ends dull (no flat 0.62 sheen: it striped every card)
            var hair = Lit("M_MatronHair");
            hair.SetTexture("_BaseMap", T("T_MatronHair_A"));
            hair.SetColor("_BaseColor", Color.white);
            Normal(hair, "T_MatronHair_N");
            hair.SetFloat("_BumpScale", 1f);
            var hairMS = T("T_MatronHair_MS");
            if (hairMS != null)
            {
                hair.SetTexture("_MetallicGlossMap", hairMS);
                hair.SetFloat("_Smoothness", 1f);
                hair.SetFloat("_SmoothnessTextureChannel", 0f);
                hair.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else hair.SetFloat("_Smoothness", 0.4f);
            hair.SetFloat("_SpecularHighlights", 1f);
            hair.SetFloat("_EnvironmentReflections", 0f);  // no sky glints on wet hair in a dark building
            hair.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            Cutout(hair, 0.32f);

            foreach (var m in new[] { skin, gown, veil, hair }) EditorUtility.SetDirty(m);
            var imp = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Everywhere);
            imp.SaveAndReimport();
        }

        /// <summary>The veil's colour with the generated weave/tear mask as alpha, written once as a new PNG.</summary>
        private static Texture2D CombineAlpha(string colorName, string maskName, string outName)
        {
            string outPath = Tex + outName + ".png";
            var color = new Texture2D(2, 2); color.LoadImage(File.ReadAllBytes(Tex + colorName + ".png"));
            var mask = new Texture2D(2, 2); mask.LoadImage(File.ReadAllBytes(Tex + maskName + ".png"));
            // at the larger of the two sizes, the colour sampled bilinearly (the tear mask is finer than the gauze
            // colour; nearest sampling turned its frayed edges into stair steps)
            var a = mask.GetPixels();
            int mw = mask.width, mh = mask.height;
            int w = Mathf.Max(color.width, mw), h = Mathf.Max(color.height, mh);
            var c = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var px = color.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                    px.a = mask.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r;
                    c[y * w + x] = px;
                }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.SetPixels(c);
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new Exception("clip missing in SK_Matron.fbx: " + name);

        private static AnimatorController BuildController()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Windup", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Strike", AnimatorControllerParameterType.Trigger);
            ac.AddParameter(new AnimatorControllerParameter { name = "WindupRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = ac.layers[0].stateMachine;

            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(Clip("Matron_Idle"), 0f);
            tree.AddChild(Clip("Matron_Walk"), 1.4f);      // patrol speed (data/bodies/matron.yaml)
            tree.AddChild(Clip("Matron_Chase"), 2.9f);     // chase speed
            loco.motion = tree;
            sm.defaultState = loco;

            var windup = sm.AddState("Windup");
            windup.motion = Clip("Matron_Windup");
            windup.speedParameterActive = true;
            windup.speedParameter = "WindupRate";
            var strike = sm.AddState("Strike");
            strike.motion = Clip("Matron_Strike");
            var recover = sm.AddState("Recover");
            recover.motion = Clip("Matron_Recover");

            var toWindup = sm.AddAnyStateTransition(windup);
            toWindup.AddCondition(AnimatorConditionMode.If, 0, "Windup");
            toWindup.duration = 0.05f;
            toWindup.canTransitionToSelf = false;
            var toStrike = sm.AddAnyStateTransition(strike);
            toStrike.AddCondition(AnimatorConditionMode.If, 0, "Strike");
            toStrike.duration = 0.03f;
            toStrike.canTransitionToSelf = false;
            var back = strike.AddTransition(recover);
            back.hasExitTime = true; back.exitTime = 1f; back.duration = 0.05f;
            var home = recover.AddTransition(loco);
            home.hasExitTime = true; home.exitTime = 0.9f; home.duration = 0.2f;
            var stale = windup.AddTransition(loco);          // a windup the sim cancelled: ease back out
            stale.hasExitTime = true; stale.exitTime = 2.5f; stale.duration = 0.3f;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static void BuildPrefab(AnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var root = new GameObject("Matron");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.transform.localPosition = Vector3.zero;
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();     // (Unity's fake null: no ?? here)
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                smr.updateWhenOffscreen = false;
            }
            var view = root.AddComponent<MatronView>();
            view.animator = animator;
            // which way does the model face? her peering head sits in front of her hips
            var head = inst.GetComponentsInChildren<Transform>().First(t => t.name == "head");
            var hips = inst.GetComponentsInChildren<Transform>().First(t => t.name == "hips");
            var fwd = Vector3.ProjectOnPlane(head.position - hips.position, Vector3.up);
            // her head leans to one side, so round to the nearest quarter turn: the model's axes are what matter
            view.modelYawOffset = Mathf.Round(-Vector3.SignedAngle(Vector3.forward, fwd, Vector3.up) / 90f) * 90f;
            Debug.Log($"[MatronSetup] model forward {fwd}, yaw offset {view.modelYawOffset:0}");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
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
