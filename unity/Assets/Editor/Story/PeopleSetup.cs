using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.People;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Tomorrow's Files people in Unity (blender/scripts/people -> blender/people/out/SK_&lt;Tag&gt;.fbx + .json + textures):
    /// copies them into Assets/Art/Characters/People, sets the import (generic rig, the clips' loop flags from the
    /// build's json, the face's blend shapes), the URP materials (skin and outfit with metallic/smoothness maps, hair
    /// cards and their scalp shell as the Wardens', a glass lens), an animator per person (the states
    /// TeammateLocomotion plays: Idle, Idle2, LookAround, Talk, Sit, Move as a 1D blend of the person's own captured
    /// walks at their measured speeds, WalkStop, the turns), the LOD group, and a prefab with PersonView + WardenGait.
    /// Then Resources/PeopleCatalog (person id -> prefab) and the "People" texture mip-limit group (2048 face atlases on
    /// High/Ultra, 1024 on Mid/Low). Editor-script only (CLAUDE.md rule 1).
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.PeopleSetup.RunFromCommandLine
    /// </summary>
    public static class PeopleSetup
    {
        public const string Folder = "Assets/Art/Characters/People";
        public const string TexFolder = Folder + "/Textures";
        public const string MatFolder = Folder + "/Materials";
        public const string CatalogPath = "Assets/Resources/PeopleCatalog.asset";
        public const string MipGroup = "People";
        public static readonly string[] MoveOrder = { "WalkCareful", "Walk", "Jog", "Run" };
        private static readonly string[] Shots = { "WalkStop", "TurnL", "TurnR", "Turn180L", "Turn180R" };

        public static string Staged => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "blender", "people", "out"));
        public static string PrefabFor(string tag) => Folder + "/" + tag + ".prefab";

        [MenuItem("Hollow Laws/Characters/Set Up The People (Tomorrow's Files)")]
        public static void Run()
        {
            Directory.CreateDirectory(TexFolder);
            Directory.CreateDirectory(MatFolder);
            EnsureMipGroup();
            var entries = new List<PeopleCatalog.Entry>();
            foreach (var json in Directory.GetFiles(Staged, "SK_*.json").OrderBy(p => p))
            {
                var info = MiniJson.Parse(File.ReadAllText(json)) as Dictionary<string, object>;
                if (info == null || !info.ContainsKey("person") || !info.ContainsKey("clips")) continue;   // not a finished person
                string tag = Convert.ToString(info["character"]);
                string person = Convert.ToString(info["person"]);
                if (!Copy(tag)) continue;
                var prefab = Build(tag, info);
                entries.Add(new PeopleCatalog.Entry { person = person, tag = tag, prefab = prefab });
                Debug.Log($"[PeopleSetup] {tag} ({person}) -> {PrefabFor(tag)}");
            }
            WriteCatalog(entries);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PeopleSetup] done: {entries.Count} people");
        }

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------ files
        private static bool Copy(string tag)
        {
            string fbx = Path.Combine(Staged, $"SK_{tag}.fbx");
            if (!File.Exists(fbx)) { Debug.LogWarning("[PeopleSetup] missing " + fbx); return false; }
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            File.Copy(fbx, Path.Combine(root, Folder, $"SK_{tag}.fbx"), true);
            foreach (var png in Directory.GetFiles(Path.Combine(Staged, "textures"), $"T_{tag}_*.png"))
                File.Copy(png, Path.Combine(root, TexFolder, Path.GetFileName(png)), true);
            foreach (var png in Directory.GetFiles(Path.Combine(Staged, "textures"), "T_People_*.png"))   // shared (skin detail)
                File.Copy(png, Path.Combine(root, TexFolder, Path.GetFileName(png)), true);
            AssetDatabase.Refresh();
            foreach (var png in Directory.GetFiles(Path.Combine(root, TexFolder), $"T_{tag}_*.png"))
            {
                string a = TexFolder + "/" + Path.GetFileName(png);
                var imp = (TextureImporter)AssetImporter.GetAtPath(a);
                if (imp == null) continue;
                string name = Path.GetFileNameWithoutExtension(a);
                string want = name.Contains("_Body_") ? MipGroup : "";
                if (imp.mipmapLimitGroupName != want || (want != "" && imp.ignoreMipmapLimit))
                {
                    imp.ignoreMipmapLimit = false;
                    imp.mipmapLimitGroupName = want;
                    imp.SaveAndReimport();
                }
            }
            return true;
        }

        /// <summary>The People mip-limit group: High/Ultra read the 2048 face atlases whole, Mid and Low one mip down.</summary>
        private static void EnsureMipGroup()
        {
            if (!TextureMipmapLimitGroups.HasGroup(MipGroup)) TextureMipmapLimitGroups.CreateGroup(MipGroup);
            int keep = QualitySettings.GetQualityLevel();
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                bool hero = names[i] == "High" || names[i] == "Ultra";
                QualitySettings.SetTextureMipmapLimitSettings(MipGroup, new TextureMipmapLimitSettings
                {
                    limitBiasMode = TextureMipmapLimitBiasMode.OverrideGlobalLimit,
                    limitBias = hero ? 0 : 1,
                });
            }
            QualitySettings.SetQualityLevel(keep, false);
        }

        // ------------------------------------------------------------------ import, materials, controller, prefab
        private static Dictionary<string, object> ClipInfo(Dictionary<string, object> info) =>
            info.TryGetValue("clips", out var c) && c is Dictionary<string, object> d ? d : new Dictionary<string, object>();

        private static GameObject Build(string tag, Dictionary<string, object> info)
        {
            string fbx = $"{Folder}/SK_{tag}.fbx";
            var clipsInfo = ClipInfo(info);
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx) ?? throw new FileNotFoundException(fbx);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.importBlendShapes = true;
            imp.importBlendShapeNormals = ModelImporterNormals.None;            // small expressions: the rest normals do
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = name;
                c.loopTime = clipsInfo.TryGetValue(name, out var ci) && ci is Dictionary<string, object> cd && cd.TryGetValue("loop", out var l) && l is bool b && b;
                c.loopPose = false;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            Materials(tag);
            imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
            imp.SaveAndReimport();
            var own = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var ctl = Controller(tag, own, clipsInfo);
            return Prefab(tag, fbx, ctl, clipsInfo);
        }

        private static Texture2D T(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{name}.png");

        private static Material Mat(string name)
        {
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        private static void Lit(Material m, string a, string n, string ms, bool twoSided)
        {
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", T(a));
            m.SetColor("_BaseColor", Color.white);
            var nt = T(n);
            if (nt != null) { m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            var mst = T(ms);
            if (mst != null)
            {
                m.SetTexture("_MetallicGlossMap", mst);
                m.SetFloat("_Smoothness", 1f);
                m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else m.SetFloat("_Smoothness", 0.35f);
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            m.SetFloat("_EnvironmentReflections", 0f);                        // a dark building: no sky in the eyes
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(m);
        }

        private static void Materials(string tag)
        {
            var body = Mat($"M_{tag}_Body");
            Lit(body, $"T_{tag}_Body_A", $"T_{tag}_Body_N", $"T_{tag}_Body_MS", false);
            SkinDetail(body, tag);
            Lit(Mat($"M_{tag}_Outfit"), $"T_{tag}_Outfit_A", $"T_{tag}_Outfit_N", $"T_{tag}_Outfit_MS", true);
            if (T($"T_{tag}_Hair_A") != null)
            {
                // hair cards: alpha-to-coverage cut-out, both faces (the Wardens' recipe)
                var h = Mat($"M_{tag}_Hair");
                Lit(h, $"T_{tag}_Hair_A", $"T_{tag}_Hair_N", $"T_{tag}_Hair_MS", true);
                h.SetFloat("_AlphaClip", 1f);
                h.SetFloat("_Cutoff", 0.32f);
                h.EnableKeyword("_ALPHATEST_ON");
                h.SetFloat("_AlphaToMask", 1f);
                h.doubleSidedGI = true;
                h.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                EditorUtility.SetDirty(h);
                // the scalp shell under the cards: the same atlas alpha-blended after them (no depth write)
                var sh = Mat($"M_{tag}_HairShell");
                Lit(sh, $"T_{tag}_Hair_A", $"T_{tag}_Hair_N", $"T_{tag}_Hair_MS", false);
                Transparent(sh);
                sh.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
                EditorUtility.SetDirty(sh);
            }
            // glasses (round 3): nearly invisible clear glass. Round 2's smoothness 0.96 with environment reflections on
            // and "preserve specular" mirrored the room like chrome; now a soft highlight scaled by the alpha, no
            // reflections, so the eyes read through it
            var lens = Mat($"M_{tag}_Lens");
            lens.shader = Shader.Find("Universal Render Pipeline/Lit");
            lens.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.86f, 0.06f));
            lens.SetFloat("_Smoothness", 0.55f);
            lens.SetFloat("_Metallic", 0f);
            lens.SetFloat("_EnvironmentReflections", 0f);
            lens.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            lens.SetFloat("_SpecularHighlights", 1f);
            Transparent(lens);
            lens.SetFloat("_BlendModePreserveSpecular", 0f);                   // the highlight fades with the alpha too
            lens.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            lens.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(lens);
        }

        /// <summary>Round 2: pores up close. The shared tiling detail normal (T_People_SkinDetail_N, one tile ~2 cm of
        /// face) masked by the person's T_&lt;Tag&gt;_Body_Mask (alpha: skin 1, lips half, eyes and mouth 0).</summary>
        private static void SkinDetail(Material m, string tag)
        {
            var dn = T("T_People_SkinDetail_N");
            var mask = T($"T_{tag}_Body_Mask");
            if (dn == null || mask == null)
            {
                m.SetTexture("_DetailNormalMap", null);
                m.DisableKeyword("_DETAIL_MULX2");
                return;
            }
            m.SetTexture("_DetailMask", mask);
            m.SetTexture("_DetailNormalMap", dn);
            m.SetFloat("_DetailNormalMapScale", 0.45f);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(26f, 26f));   // URP Lit tiles the detail maps by _DetailAlbedoMap_ST
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(m);
        }

        private static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetFloat("_AlphaToMask", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
        }

        private static float Speed(Dictionary<string, object> clips, string clip, float fallback) =>
            clips.TryGetValue(clip, out var c) && c is Dictionary<string, object> d && d.TryGetValue("speed_m_s", out var v) ? Convert.ToSingle(v) : fallback;

        /// <summary>The Move clips this person has, slowest first, with their measured speeds (strictly increasing).</summary>
        public static List<(string clip, float speed)> MoveClips(Dictionary<string, AnimationClip> own, Dictionary<string, object> info)
        {
            var list = new List<(string, float)>();
            float last = 0f;
            foreach (var m in MoveOrder)
            {
                string c = "Person_" + m;
                if (!own.ContainsKey(c)) continue;
                float v = Speed(info, c, 0f);
                if (v <= last + 0.02f) continue;                                // a blend tree needs rising speeds
                list.Add((c, v));
                last = v;
            }
            return list;
        }

        private static AnimatorController Controller(string tag, Dictionary<string, AnimationClip> own, Dictionary<string, object> info)
        {
            string path = $"{Folder}/{tag}.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("PlayRate", AnimatorControllerParameterType.Float);
            var ps = ac.parameters;
            foreach (var p in ps) if (p.name == "PlayRate") p.defaultFloat = 1f;
            ac.parameters = ps;
            var sm = ac.layers[0].stateMachine;
            AnimatorState One(string state, string clip, bool rate = false)
            {
                if (!own.TryGetValue(clip, out var c)) return null;
                var st = sm.AddState(state);
                st.motion = c;
                if (rate) { st.speedParameter = "PlayRate"; st.speedParameterActive = true; }
                return st;
            }
            sm.defaultState = One("Idle", "Person_Idle");
            One("Idle2", own.ContainsKey("Person_Idle2") ? "Person_Idle2" : "Person_Idle");
            One("LookAround", own.ContainsKey("Person_LookAround") ? "Person_LookAround" : "Person_Idle");
            One("Talk", own.ContainsKey("Person_Talk") ? "Person_Talk" : "Person_Idle");
            One("Sit", "Person_Sit");
            var moves = MoveClips(own, info);
            var mst = sm.AddState("Move");
            var tree = new BlendTree { name = "Move", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            foreach (var (clip, v) in moves) tree.AddChild(own[clip], v);
            mst.motion = tree;
            mst.speedParameter = "PlayRate";
            mst.speedParameterActive = true;
            foreach (var s in Shots) One(s, "Person_" + s, true);
            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static GameObject Prefab(string tag, string fbx, AnimatorController ctl, Dictionary<string, object> info)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = new GameObject(tag);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            inst.transform.localPosition = Vector3.zero;
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctl;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in smrs)
            {
                bool hair = smr.name.Contains("_Hair");
                smr.shadowCastingMode = hair && smr.name.EndsWith("_LOD2") ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                smr.updateWhenOffscreen = false;
                smr.skinnedMotionVectors = false;
            }
            CullingBox(smrs);
            // dialogue happens at arm's length: full detail until the body is small on screen
            var lods = new[] { 0.28f, 0.09f, 0.012f }.Select((h, i) => new LOD(h, smrs.Where(r => r.name.EndsWith("_LOD" + i)).Cast<Renderer>().ToArray())).ToArray();
            if (lods.All(l => l.renderers.Length > 0))
            {
                var group = inst.GetComponent<LODGroup>();
                if (group == null) group = inst.AddComponent<LODGroup>();
                group.SetLODs(lods);
                group.RecalculateBounds();
            }
            var foot = inst.GetComponentsInChildren<Transform>().First(t => t.name == "foot.L");
            var toe = inst.GetComponentsInChildren<Transform>().First(t => t.name == "toe.L");
            var fwd = Vector3.ProjectOnPlane(toe.position - foot.position, Vector3.up);
            float yaw = Mathf.Round(-Vector3.SignedAngle(Vector3.forward, fwd, Vector3.up) / 90f) * 90f;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * inst.transform.localRotation;
            // gait: this person's own measured speeds (the blend tree's thresholds are the same numbers)
            var gait = root.AddComponent<WardenGait>();
            var own = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var moves = MoveClips(own, info);
            gait.moveSpeeds = moves.Select(m => m.speed).ToArray();
            gait.moveThresholds = moves.Select(m => m.speed).ToArray();
            WardenGait.OneShot Shot(string clip)
            {
                var o = new WardenGait.OneShot { clip = clip };
                if (!info.TryGetValue(clip, out var c) || !(c is Dictionary<string, object> d)) return o;
                o.seconds = d.TryGetValue("seconds", out var sec) ? Convert.ToSingle(sec) : 0f;
                if (d.TryGetValue("root_profile", out var rp) && rp is List<object> rows)
                    o.profile = rows.Select(r => (List<object>)r).Select(r => new Vector3(Convert.ToSingle(r[0]), Convert.ToSingle(r[1]), Convert.ToSingle(r[2]))).ToArray();
                return o;
            }
            gait.walkStop = Shot("Person_WalkStop");
            gait.turnLeft = Shot("Person_TurnL");
            gait.turnRight = Shot("Person_TurnR");
            gait.turn180Left = Shot("Person_Turn180L");
            gait.turn180Right = Shot("Person_Turn180R");
            var view = root.AddComponent<PersonView>();
            view.visual = inst.transform;
            float height = smrs.Length > 0 ? smrs.Max(r => r.bounds.max.y) : 0f;
            Debug.Log($"[PeopleSetup] {tag}: yaw fix {yaw:0}, height {height:0.00} m, {smrs.Length} skinned meshes, move " +
                      string.Join("/", moves.Select(m => $"{m.clip.Replace("Person_", "")} {m.speed:0.00}")) + " m/s");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabFor(tag));
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>One culling box round the whole body for every renderer (as WardenSetup: the hair's own box sat low).</summary>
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

        private static void WriteCatalog(List<PeopleCatalog.Entry> entries)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Path.Combine(Application.dataPath, "..", CatalogPath))));
            var cat = AssetDatabase.LoadAssetAtPath<PeopleCatalog>(CatalogPath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<PeopleCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            cat.people = entries.ToArray();
            EditorUtility.SetDirty(cat);
        }
    }
}
