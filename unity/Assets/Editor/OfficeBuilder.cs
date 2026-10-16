using System.Collections.Generic;
using System.IO;
using HollowLaws.Game.Office;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The home screen: the Warden's office at night (owner decision 2026-10-13). A 4 x 4 m room from the Blender kit:
    /// the desk with its goose-neck lamp (the one warm light), the case board on the back wall, a steel archive cabinet,
    /// a barred window with rain and moonlight. You sit at the desk; OfficeMenu is the menu. Presentation only.
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.OfficeBuilder.BuildFromCommandLine
    /// Kit facts: props face local +Z (Blender -Y, checked in the first office render), walls show their main face on local -Z.
    /// </summary>
    public static class OfficeBuilder
    {
        public const string Folder = "Assets/Maps/Office";
        public const string ScenePath = Folder + "/Office.unity";
        private const string Art = "Assets/Art/Environment/";
        internal const float Height = 3.5f;

        internal static readonly List<GameObject> Static = new List<GameObject>();
        internal static Transform _root;

        [MenuItem("Hollow Laws/Maps/Build Office (home screen)")]
        public static void Build()
        {
            KitMaterials.Ensure();
            Static.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Office").transform;

            // floor, ceiling, walls: x -2..2, z 0..4; the window on the left, the door behind you
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { 1f, 3f })
                {
                    Place("SM_Floor2m", new Vector3(x, -0.1f, z), 0f);
                    Place("SM_Ceiling2m", new Vector3(x, Height, z), 0f, collider: false);
                }
            var back = Place("SM_WallStraight2m", new Vector3(-1, 0, 4), 0f);
            Place("SM_WallStraight2m", new Vector3(1, 0, 4), 0f);
            foreach (float x in new[] { -1f, 1f }) Place("SM_WallStraight2m", new Vector3(x, 0, 0), 180f);
            Place("SM_WallStraight2m", new Vector3(-2, 0, 1), -90f);
            Place("SM_WallWindow2m", new Vector3(-2, 0, 3), -90f);
            Place("SM_WindowBars", new Vector3(-2, 0, 3), -90f, collider: false);
            Place("SM_Radiator", new Vector3(-1.75f, 0, 3), -90f);
            foreach (float z in new[] { 1f, 3f }) Place("SM_WallStraight2m", new Vector3(2, 0, z), 90f);
            // the dead ceiling lamp: no shadow, or its shade throws the desk lamp's light into a black band round the walls
            foreach (var r in Place("SM_LampPendant", new Vector3(0, Height - 0.95f, 2f), 0f, collider: false).GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;
            Place("SM_Pipe2m", new Vector3(1.0f, Height - 0.25f, 3.75f), 0f, collider: false);
            Place("SM_Pipe2m", new Vector3(-1.0f, Height - 0.25f, 3.75f), 0f, collider: false);
            float wallZ = Bounds(back).min.z;   // the back wall's room face

            // the case board on the back wall
            var board = new GameObject("CaseBoard").transform;
            board.SetParent(_root, false);
            board.position = new Vector3(0, 1.15f, wallZ);
            Place("SM_CaseBoardFrame", new Vector3(0, 0, -0.04f), 180f, board, collider: false);
            var cork = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(cork.GetComponent<Collider>());
            cork.name = "Cork";
            cork.transform.SetParent(board, false);
            cork.transform.localPosition = new Vector3(0, 0.51f, -0.02f);
            cork.transform.localScale = new Vector3(1.54f, 0.92f, 1f);
            var corkMat = AssetDatabase.LoadAssetAtPath<Material>(KitMaterials.MaterialFolder + "/M_CaseBoard.mat");
            corkMat.SetFloat("_Smoothness", 0.12f);
            cork.GetComponent<MeshRenderer>().sharedMaterial = corkMat;
            Static.Add(cork);
            var boardHit = board.gameObject.AddComponent<BoxCollider>();
            boardHit.center = new Vector3(0, 0.51f, -0.05f);
            boardHit.size = new Vector3(1.66f, 1.04f, 0.1f);
            board.gameObject.AddComponent<OfficeHotspot>().kind = OfficeHotspot.Kind.Board;

            // the desk, the lamp, a case folder; the cabinet in the corner
            Static.Add(PropKit.Place("SM_OfficeDesk", new Vector3(0, 0, 2.6f), 0f, _root));   // scanned 1970s metal desk (Poly Haven, CC0)
            var lamp = Place("SM_DeskLamp", new Vector3(-0.62f, 0.79f, 2.85f), 120f, isStatic: false, collider: false);
            var lampHit = lamp.AddComponent<BoxCollider>();
            lampHit.center = new Vector3(0, 0.2f, 0.1f);
            lampHit.size = new Vector3(0.35f, 0.5f, 0.4f);
            lamp.AddComponent<OfficeHotspot>().kind = OfficeHotspot.Kind.Lamp;
            Folder3D(new Vector3(0.12f, 0.795f, 2.45f), 8f);
            Folder3D(new Vector3(0.18f, 0.805f, 2.47f), -4f);
            foreach (var (n, pos, yaw) in new[] {
                ("SM_Clipboard", new Vector3(-0.25f, 0.79f, 2.5f), -12f), ("SM_BinderClosed", new Vector3(0.62f, 0.79f, 2.82f), 6f),
                ("SM_SchoolChair", new Vector3(-0.85f, 0f, 3.35f), 15f), ("SM_TrashCanRusty", new Vector3(1.05f, 0f, 1.75f), 30f) })
                Static.Add(PropKit.Place(n, pos, yaw, _root));
            Static.Add(PropKit.Place("SM_WallClock", new Vector3(1.25f, 2.3f, wallZ - 0.01f), 0f, _root, collider: false));
            var cabinet = Place("SM_Cabinet", new Vector3(1.66f, 0, 3.45f), -90f);
            cabinet.AddComponent<OfficeHotspot>().kind = OfficeHotspot.Kind.Cabinet;
            var steel = new Material(AssetDatabase.LoadAssetAtPath<Material>(KitMaterials.MaterialFolder + "/M_Rust.mat"));
            steel.SetColor("_BaseColor", new Color(0.42f, 0.47f, 0.43f));   // old green-grey enamel over the rust
            string steelPath = KitMaterials.MaterialFolder + "/M_CabinetSteel.mat";
            AssetDatabase.DeleteAsset(steelPath);
            AssetDatabase.CreateAsset(steel, steelPath);
            foreach (var r in cabinet.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = steel;

            // light: the lamp (warm, the only shadow), its glow on the board, cold moonlight through the window
            var shade = lamp.transform.TransformPoint(new Vector3(0, 0.31f, 0.2f));
            var aim = (new Vector3(-0.15f, 0.76f, 2.5f) - shade).normalized;   // down onto the folders, as a goose-neck lamp does
            var spot = Light("DeskLamp", shade + aim * 0.04f, LightType.Spot, new Color(1f, 0.72f, 0.38f), 3.0f, 5f);
            spot.transform.rotation = Quaternion.LookRotation(aim);
            spot.spotAngle = 130f;
            spot.innerSpotAngle = 20f;    // a long soft falloff: no hard rim of the cone on the walls
            var so = new SerializedObject(spot.GetUniversalAdditionalLightData());
            so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            so.ApplyModifiedPropertiesWithoutUndo();
            spot.lightmapBakeType = LightmapBakeType.Mixed;
            spot.shadowNearPlane = 0.05f;
            var glow = Light("LampGlow", shade + new Vector3(0.3f, 0.45f, 0.2f), LightType.Point, new Color(1f, 0.64f, 0.3f), 0.5f, 4f);   // the lamp's light bouncing round the room
            glow.shadows = LightShadows.None;
            glow.lightmapBakeType = LightmapBakeType.Realtime;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "LampBulb";
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.position = shade + aim * 0.015f;
            bulb.transform.localScale = Vector3.one * 0.035f;
            foreach (var r in lamp.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;   // the shade must not shadow its own bulb
            bulb.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_Bulb_Lamp", new Color(1f, 0.75f, 0.45f), 6f);
            Window(new Vector3(-2.6f, 1.75f, 3f), 90f, 1.6f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.022f, 0.025f);
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;   // no custom cubemap: black, not Unity's bright default sky (washed the room out on phones)
            RenderSettings.customReflectionTexture = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.04f);
            RenderSettings.fogDensity = 0.05f;
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(_root, false);
            var pts = new List<Vector3>();
            for (float x = -1.6f; x <= 1.61f; x += 0.8f)
                for (float z = 0.4f; z <= 3.61f; z += 0.8f)
                    foreach (float y in new[] { 0.3f, 1.0f, 1.8f, 3.0f }) pts.Add(new Vector3(x, y, z));
            probes.probePositions = pts.ToArray();
            var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>();
            rp.transform.SetParent(_root, false);
            rp.transform.position = new Vector3(0, 1.6f, 2f);
            rp.mode = ReflectionProbeMode.Baked;
            rp.boxProjection = true;
            rp.size = new Vector3(4f, Height, 4f);
            rp.resolution = 64;
            rp.hdr = false;   // an HDR bake here came out at 65504 (half-float max) and turned every surface white on phones
            Grade();

            // the Warden's eyes and the views the menu moves between
            var camGo = new GameObject("OfficeCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.dithering = true;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<OfficeCamera>();
            rig.home = View("View_Home", new Vector3(0.05f, 1.24f, 1.05f), new Vector3(0.0f, 1.3f, wallZ));
            rig.board = View("View_Board", new Vector3(0f, 1.62f, wallZ - 1.25f), new Vector3(0f, 1.62f, wallZ));
            rig.cabinet = View("View_Cabinet", new Vector3(0.55f, 1.35f, 2.2f), new Vector3(1.5f, 0.85f, 3.45f));
            camGo.transform.SetPositionAndRotation(rig.home.position, rig.home.rotation);
            // Tomorrow's Files: the desk phone, the evening paper, the drawer's label, the desk view (research/31 §8)
            HollowLaws.EditorTools.Story.OfficeStoryProps.Build(_root, rig, cabinet);

            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = new[] { spot };
            budget.fogCards = new GameObject[0];
            budget.beams = new GameObject[0];

            // sound: rain and a clock, a low mystery bed, the incidents, menu taps
            AudioSource Src(string name, Vector3 pos, string clip, float volume, bool loop, bool spatial, float min = 1f, float max = 10f)
            {
                var go = new GameObject("Sound_" + name);
                go.transform.SetParent(_root, false);
                go.transform.position = pos;
                var s = go.AddComponent<AudioSource>();
                s.clip = clip != null ? Clip(clip) : null;
                s.volume = volume;
                s.loop = loop;
                if (spatial) HollowLaws.Game.Audio.MatronAudio.Spatial(s, min, max); else s.spatialBlend = 0f;
                s.playOnAwake = loop;
                return s;
            }
            Src("Music", Vector3.zero, "amb_office_music", 0.55f, true, false);
            Src("Drone", Vector3.zero, "amb_building_drone", 0.3f, true, false);
            Src("Rain", new Vector3(-2.1f, 1.75f, 3f), "amb_rain_window", 0.9f, true, true, 1.5f, 8f);
            Src("Wind", new Vector3(-2.1f, 2.2f, 3f), "amb_window_wind", 0.45f, true, true, 1.5f, 8f);
            Src("Clock", new Vector3(1.2f, 2.4f, wallZ - 0.05f), "amb_office_clock", 0.8f, true, true, 1f, 6f);
            var incidents = new GameObject("Incidents").AddComponent<OfficeIncidents>();
            incidents.transform.SetParent(_root, false);
            incidents.lamp = spot;
            incidents.lampBulb = bulb.GetComponent<MeshRenderer>();
            incidents.buzz = Src("LampBuzz", shade, null, 0.9f, false, true, 0.5f, 5f);
            incidents.buzzClip = Clip("amb_sodium_buzz");
            incidents.knock = Src("Knock", new Vector3(0.4f, 1.4f, 0.1f), null, 1f, false, true, 1f, 8f);
            incidents.knockClip = Clip("sfx_office_knock");

            var stage = OfficeLockerRoom.Build(Src);

            var menu = new GameObject("OfficeMenu").AddComponent<OfficeMenu>();
            menu.stage = stage;
            menu.officeCamera = cam;
            menu.views = rig;
            menu.incidents = incidents;
            menu.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-Medium.ttf");
            menu.fontBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf");
            Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Icons/ic_{n}.png");
            menu.icSettings = Icon("settings"); menu.icBack = Icon("back"); menu.icLock = Icon("lock");
            menu.icHeadphones = Icon("headphones"); menu.icClose = Icon("close");
            menu.ui = Src("UI", Vector3.zero, null, 1f, false, false);
            menu.paper = Clip("sfx_ui_paper");
            menu.click = Clip("sfx_lamp_click");

            foreach (var go in Static)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.Lightmaps;
            }
            foreach (var r in lamp.GetComponentsInChildren<MeshRenderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;

            Directory.CreateDirectory(Folder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Office] built {ScenePath}: {Static.Count} static pieces, back wall face z={wallZ:0.000}");
        }

        // ---------------------------------------------------------------- pieces

        internal static GameObject Place(string model, Vector3 pos, float yaw, Transform parent = null, bool isStatic = true, bool collider = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx");
            if (prefab == null) throw new FileNotFoundException("kit model missing (run scripts/kit_pipeline.sh): " + model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent ?? _root);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (parent != null) go.transform.localPosition = pos;
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.name.EndsWith("_LOD0") || !mf.name.Contains("_LOD"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (isStatic) Static.Add(go);
            return go;
        }

        internal static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<MeshRenderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>A manila case folder lying on the desk.</summary>
        private static void Folder3D(Vector3 pos, float yaw)
        {
            var f = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(f.GetComponent<Collider>());
            f.name = "CaseFolder";
            f.transform.SetParent(_root, false);
            f.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            f.transform.localScale = new Vector3(0.24f, 0.012f, 0.32f);
            string path = KitMaterials.MaterialFolder + "/M_Manila.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", new Color(0.5f, 0.4f, 0.26f));
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            f.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Static.Add(f);
        }

        private static Transform View(string name, Vector3 pos, Vector3 lookAt)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_root, false);
            t.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos));
            return t;
        }

        internal static Light Light(string name, Vector3 pos, LightType type, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(_root, false);
            l.transform.position = pos;
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.Soft;
            return l;
        }

        private static void Window(Vector3 outside, float yaw, float intensity)
        {
            var moon = Light("Moonlight", outside, LightType.Rectangle, new Color(0.5f, 0.72f, 0.69f), intensity, 20f);
            moon.transform.rotation = Quaternion.Euler(0, yaw, 0);
            moon.areaSize = new Vector2(1.0f, 1.7f);
            moon.lightmapBakeType = LightmapBakeType.Baked;
            var night = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(night.GetComponent<Collider>());
            night.name = "NightBeyondWindow";
            night.transform.SetParent(_root, false);
            night.transform.SetPositionAndRotation(outside + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.3f, Quaternion.Euler(0, yaw + 180f, 0));
            night.transform.localScale = new Vector3(2.2f, 2.4f, 1f);
            night.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_NightSky_Office", new Color(0.12f, 0.2f, 0.24f), 0.5f);
            Static.Add(night);
        }

        internal static Material Emissive(string name, Color color, float strength)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * strength);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + name + ".wav");

        /// <summary>The ward's D-12 grade, a touch warmer and darker: the office is the calm before.</summary>
        private static void Grade()
        {
            string profilePath = Folder + "/OfficeVolume.asset";
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var adj = profile.Add<ColorAdjustments>(true); adj.postExposure.Override(0.9f); adj.saturation.Override(-8f); adj.contrast.Override(10f);
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.42f, 0.62f, 0.6f));
            split.highlights.Override(new Color(0.9f, 0.68f, 0.42f));
            split.balance.Override(-10f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.2f); grain.response.Override(0.8f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.38f); vig.smoothness.Override(0.5f);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.65f); bloom.highQualityFiltering.Override(false);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("PostVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void Bake()
        {
            var settings = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                bakedGI = true,
                realtimeGI = false,
                mixedBakeMode = MixedLightingMode.IndirectOnly,
                lightmapResolution = 24f,
                lightmapMaxSize = 1024,
                directionalityMode = LightmapsMode.NonDirectional,
                maxBounces = 3,
                directSampleCount = 32,
                indirectSampleCount = 256,
                filteringMode = LightingSettings.FilterMode.Auto,
            };
            AssetDatabase.DeleteAsset(Folder + "/Office/ReflectionProbe-0.exr");   // a stale HDR bake must not linger
            string path = Folder + "/OfficeLighting.lighting";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(settings, path);
            Lightmapping.lightingSettings = settings;
            if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[Office] lighting baked");
        }

        /// <summary>Renders the three views to reports/screens/office_*.png (3D only; the UI is checked on the device).</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                var cam = Camera.main;
                var rig = cam.GetComponent<OfficeCamera>();
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens"));
                Directory.CreateDirectory(dir);
                QualitySettings.SetQualityLevel(2, true);
                foreach (var v in new[] { rig.home, rig.board, rig.cabinet, rig.desk })
                {
                    cam.transform.SetPositionAndRotation(v.position, v.rotation);
                    var rt = new RenderTexture(1920, 1080, 24);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"office_{v.name.Substring(5).ToLower()}.png"), tex.EncodeToPNG());
                    cam.targetTexture = null;
                    RenderTexture.active = null;
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(tex);
                }
                Debug.Log("[Office] captured to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void BuildFromCommandLine()
        {
            int code = 0;
            try
            {
                Build();
                Bake();
                OfficeLockerRoom.LightsOffUntilNeeded();
                MapContent.Register();
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
