using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Builds Benchmarks/DarkCorridor (research/27 Day 25): the worst-case scene for phones. Greybox corridor and three
    /// rooms, baked low-ambient lighting with light probes, five flashlights with per-tier shadow budgets, fog cards and
    /// beam cones (HollowLaws/FogCard, HollowLaws/LightBeam), a stand-in monster walking a path, a camera flythrough.
    /// Built only by this script (CLAUDE.md rule 1).
    ///
    ///   scripts/unity.sh HollowLaws.EditorTools.DarkCorridorBuilder.BuildFromCommandLine
    ///   scripts/unity_graphics.sh HollowLaws.EditorTools.DarkCorridorBuilder.CaptureFromCommandLine
    /// </summary>
    public static class DarkCorridorBuilder
    {
        public const string Folder = "Assets/Benchmarks/DarkCorridor";
        public const string ScenePath = Folder + "/DarkCorridor.unity";
        /// <summary>The same corridor with a playable Warden and touch HUD (research/27 Day 24).</summary>
        public const string PlayableScenePath = "Assets/Sandbox/TouchCorridor.unity";

        private static Material _wall, _floor, _ceiling, _monster, _fog, _beam;
        private static readonly List<GameObject> StaticGeometry = new List<GameObject>();

        [MenuItem("Hollow Laws/Benchmarks/Build Dark Corridor")]
        public static void Build() => Build(playable: false);

        public static void Build(bool playable)
        {
            Directory.CreateDirectory(Folder + "/Materials");
            StaticGeometry.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeMaterials();
            BuildGeometry();
            BuildAtmosphere();
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            var (cameraGo, playerLight) = playable ? BuildPlayer() : BuildCamera();
            var lights = new List<Light> { playerLight };
            var beams = new List<GameObject>(); // no cone on your own light: you'd be looking at it from inside
            foreach (var (pos, target) in new[]
            {
                (new Vector3(6.5f, 1.4f, 9f), new Vector3(9f, 0.5f, 15f)),
                (new Vector3(-6f, 1.3f, 25f), new Vector3(-9f, 0.4f, 19f)),
                (new Vector3(-3f, 1.5f, 36.5f), new Vector3(3f, 0.6f, 31f)),
                (new Vector3(-1.1f, 1.3f, 17f), new Vector3(1.2f, 0.2f, 25f)),
            })
            {
                var l = Flashlight("Flashlight_teammate", pos, target);
                lights.Add(l);
                beams.Add(Beam(l));
            }
            budget.flashlights = lights.ToArray();
            budget.beams = beams.ToArray();
            budget.fogCards = BuildFogCards();
            BuildMonster();
            BuildBakedFillAndProbes();
            budget.Apply(TierBudget.CurrentTier);

            string path = playable ? PlayableScenePath : ScenePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(scene, path);
            // maps are Addressables in their own bundles; the build itself holds only the Boot scene (Day 30)
            MapContent.Register();
            Debug.Log("[DarkCorridor] scene built");
        }

        public static void BuildFromCommandLine()
        {
            int code = 0;
            try
            {
                Build(playable: false);
                Bake();
                Build(playable: true);
                Bake();
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        // ---------------- materials ----------------

        private static void MakeMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            _wall = Mat("Wall", lit, new Color(0.42f, 0.45f, 0.40f), 0.3f);
            _floor = Mat("FloorTile", lit, new Color(0.22f, 0.21f, 0.19f), 0.45f);
            _ceiling = Mat("Ceiling", lit, new Color(0.16f, 0.16f, 0.15f), 0.1f);
            _monster = Mat("MonsterStandIn", lit, new Color(0.03f, 0.03f, 0.03f), 0.05f);
            _fog = Mat("FogCard", Shader.Find("HollowLaws/FogCard"), new Color(0.5f, 0.55f, 0.5f, 0.12f), -1f);
            _beam = Mat("LightBeam", Shader.Find("HollowLaws/LightBeam"), new Color(1f, 0.93f, 0.8f, 1f), -1f);
        }

        private static Material Mat(string name, Shader shader, Color color, float smoothness)
        {
            if (shader == null) throw new System.InvalidOperationException("shader missing for " + name);
            string path = $"{Folder}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (smoothness >= 0f && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- geometry (metres; corridor runs north along +Z) ----------------

        private static void BuildGeometry()
        {
            var root = new GameObject("Geometry").transform;
            const float h = 3f, t = 0.2f;
            // corridor x -1.5..1.5, z 0..30
            Box(root, "Corridor_Floor", new Vector3(0, -0.1f, 15), new Vector3(3.2f, t, 30), _floor);
            Box(root, "Corridor_Ceiling", new Vector3(0, h + 0.1f, 15), new Vector3(3.2f, t, 30), _ceiling);
            Box(root, "Corridor_South", new Vector3(0, h / 2, -0.1f), new Vector3(3.4f, h, t), _wall);
            WallZ(root, "Corridor_East", 1.6f, 0, 30, h, new[] { (11f, 13f) });
            WallZ(root, "Corridor_West", -1.6f, 0, 30, h, new[] { (21f, 23f) });
            // room A (end) x -4..4, z 30..38
            Room(root, "RoomA", -4f, 4f, 30f, 38f, 3.5f);
            WallX(root, "RoomA_South", 30f, -4f, 4f, 3.5f, new[] { (-1.5f, 1.5f) });
            WallZ(root, "RoomA_West", -4f, 30f, 38f, 3.5f, null);
            WallZ(root, "RoomA_East", 4f, 30f, 38f, 3.5f, null);
            WallX(root, "RoomA_North", 38f, -4f, 4f, 3.5f, null);
            // room B (east) x 1.6..9.6, z 8..16
            Room(root, "RoomB", 1.6f, 9.6f, 8f, 16f, h);
            WallX(root, "RoomB_South", 8f, 1.6f, 9.6f, h, null);
            WallX(root, "RoomB_North", 16f, 1.6f, 9.6f, h, null);
            WallZ(root, "RoomB_East", 9.6f, 8f, 16f, h, null);
            // room C (west) x -9.6..-1.6, z 18..26
            Room(root, "RoomC", -9.6f, -1.6f, 18f, 26f, h);
            WallX(root, "RoomC_South", 18f, -9.6f, -1.6f, h, null);
            WallX(root, "RoomC_North", 26f, -9.6f, -1.6f, h, null);
            WallZ(root, "RoomC_West", -9.6f, 18f, 26f, h, null);
            // a few props to break silhouettes (gurneys/cabinets as boxes)
            Box(root, "Prop_Gurney", new Vector3(5.5f, 0.45f, 13.5f), new Vector3(0.7f, 0.9f, 2f), _ceiling);
            Box(root, "Prop_Cabinet", new Vector3(-8.9f, 1f, 22f), new Vector3(0.6f, 2f, 1.2f), _ceiling);
            Box(root, "Prop_Bench", new Vector3(2.5f, 0.25f, 35.5f), new Vector3(2.5f, 0.5f, 0.5f), _ceiling);
            foreach (var go in StaticGeometry)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                                           StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        private static void Room(Transform root, string name, float x0, float x1, float z0, float z1, float h)
        {
            var c = new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2);
            Box(root, name + "_Floor", c + new Vector3(0, -0.1f, 0), new Vector3(x1 - x0, 0.2f, z1 - z0), _floor);
            Box(root, name + "_Ceiling", c + new Vector3(0, h + 0.1f, 0), new Vector3(x1 - x0, 0.2f, z1 - z0), _ceiling);
        }

        private static void WallZ(Transform root, string name, float x, float z0, float z1, float h, (float, float)[] gaps) =>
            Segments(z0, z1, gaps, (a, b, i) => Box(root, $"{name}_{i}", new Vector3(x, h / 2, (a + b) / 2), new Vector3(0.2f, h, b - a), _wall));

        private static void WallX(Transform root, string name, float z, float x0, float x1, float h, (float, float)[] gaps) =>
            Segments(x0, x1, gaps, (a, b, i) => Box(root, $"{name}_{i}", new Vector3((a + b) / 2, h / 2, z), new Vector3(b - a, h, 0.2f), _wall));

        private static void Segments(float from, float to, (float, float)[] gaps, System.Action<float, float, int> make)
        {
            float cursor = from;
            int i = 0;
            foreach (var (g0, g1) in (gaps ?? new (float, float)[0]).OrderBy(g => g.Item1))
            {
                if (g0 > cursor) make(cursor, g0, i++);
                cursor = g1;
            }
            if (to > cursor) make(cursor, to, i);
        }

        private static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            StaticGeometry.Add(go);
            return go;
        }

        // ---------------- lighting, fog, post ----------------

        private static void BuildAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.035f, 0.04f, 0.038f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.022f);
            RenderSettings.fogDensity = 0.055f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            string profilePath = Folder + "/DarkCorridorVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.42f); vig.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Medium3); grain.intensity.Override(0.45f);
            var grade = profile.Add<ColorAdjustments>(true); grade.postExposure.Override(1.1f); grade.saturation.Override(-30f); grade.contrast.Override(18f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("PostVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static (GameObject, Light) BuildCamera()
        {
            var go = new GameObject("FlythroughCamera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.dithering = true; // dark gradients band badly at low render scale; dithering breaks it up for almost nothing
            go.tag = "MainCamera";
            var mover = go.AddComponent<WaypointMover>();
            mover.speed = 1.2f;
            mover.loop = true; // the benchmark flythrough repeats for as long as the capture runs
            mover.faceAlongPath = false;
            mover.points = new[] { new Vector3(0, 1.6f, 1f), new Vector3(0.3f, 1.6f, 9f), new Vector3(0, 1.6f, 15f), new Vector3(-0.3f, 1.6f, 22f), new Vector3(0, 1.6f, 29f), new Vector3(0.5f, 1.6f, 34f) };
            mover.lookTargets = new[] { new Vector3(0, 1.4f, 20f), new Vector3(6f, 1.2f, 12f), new Vector3(0, 1.2f, 30f), new Vector3(-6f, 1.2f, 22f), new Vector3(0, 1.3f, 38f), new Vector3(-3f, 1f, 37f) };
            mover.Place(0f);
            var light = Flashlight("Flashlight_player", go.transform.position, go.transform.position + go.transform.forward);
            light.transform.SetParent(go.transform, true);
            light.transform.localPosition = new Vector3(0.12f, -0.3f, 0.1f);
            light.transform.localRotation = Quaternion.Euler(3f, -3f, 0f);
            return (go, light);
        }

        internal static (GameObject, Light) BuildPlayer()
        {
            var warden = new GameObject("Warden");
            warden.transform.position = new Vector3(0f, 0.05f, 1.5f);
            var body = warden.AddComponent<CharacterController>();
            body.radius = 0.35f;
            body.height = 1.8f;
            body.center = new Vector3(0f, 0.9f, 0f);
            body.stepOffset = 0.3f;

            var eye = new GameObject("Eye");
            eye.transform.SetParent(warden.transform, false);
            eye.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = eye.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.dithering = true;
            eye.tag = "MainCamera";
            eye.AddComponent<AudioListener>();

            var controller = warden.AddComponent<HollowLaws.Game.Player.WardenController>();
            controller.cameraPivot = eye.transform;

            var light = Flashlight("Flashlight_player", eye.transform.position, eye.transform.position + Vector3.forward);
            light.transform.SetParent(eye.transform, false);
            light.transform.localPosition = new Vector3(0.12f, -0.3f, 0.1f);
            light.transform.localRotation = Quaternion.Euler(3f, -3f, 0f);

            var controls = new GameObject("Controls");
            var input = controls.AddComponent<HollowLaws.Game.Player.WardenInput>();
            var hud = controls.AddComponent<HollowLaws.Game.Player.WardenHud>();
            input.warden = controller;
            input.hud = hud;
            hud.warden = controller;
            hud.input = input;
            hud.playerCamera = cam;
            hud.interactor = eye.AddComponent<HollowLaws.Game.Player.Interactor>();
            // the modern HUD's look: Barlow (OFL) and the drawn icons (tools/hl/icons.py)
            hud.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-SemiBold.ttf");
            Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Icons/ic_{n}.png");
            hud.icDoorOpen = Icon("door_open"); hud.icDoorClosed = Icon("door_closed");
            hud.icCrouch = Icon("crouch"); hud.icStand = Icon("stand");
            hud.icSprint = Icon("sprint"); hud.icLock = Icon("lock"); hud.icSettings = Icon("settings");
            return (warden, light);
        }

        public static void BuildPlayableFromCommandLine()
        {
            int code = 0;
            try { Build(playable: true); Bake(); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        internal static Light Flashlight(string name, Vector3 pos, Vector3 target)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 48f;
            l.innerSpotAngle = 20f;
            l.range = 20f;
            l.intensity = 14f;
            l.color = new Color(1f, 0.93f, 0.8f);
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.95f;
            var urp = l.GetUniversalAdditionalLightData();
            urp.usePipelineSettings = false; // own bias: a grazing flashlight on long floors shows acne stripes otherwise
            l.shadowBias = 1.5f;
            l.shadowNormalBias = 1.2f;
            l.shadowNearPlane = 0.2f;
            return l;
        }

        internal static GameObject Beam(Light light)
        {
            string meshPath = Folder + "/BeamCone48.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = ConeMesh(48, 7f, Mathf.Tan(22f * Mathf.Deg2Rad) * 7f);
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            var go = new GameObject("Beam");
            go.transform.SetParent(light.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _beam;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static Mesh ConeMesh(int sides, float length, float radius)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var n = (dir * length - new Vector3(0, 0, radius)).normalized;
                verts.Add(Vector3.zero); normals.Add(n); uvs.Add(new Vector2(i / (float)sides, 0f));
                verts.Add(dir * radius + new Vector3(0, 0, length)); normals.Add(n); uvs.Add(new Vector2(i / (float)sides, 1f));
            }
            for (int i = 0; i < sides; i++)
            {
                int k = i * 2;
                tris.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            var mesh = new Mesh { name = "BeamCone" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject[] BuildFogCards()
        {
            var root = new GameObject("FogCards").transform;
            var placements = new[]
            {
                (new Vector3(-0.9f, 0.6f, 9f), 90f, new Vector2(7f, 1.2f)),
                (new Vector3(0.9f, 0.7f, 19f), 90f, new Vector2(7f, 1.4f)),
                (new Vector3(0, 0.6f, 34f), 0f, new Vector2(7f, 1.2f)),
                (new Vector3(5.6f, 0.7f, 12f), 90f, new Vector2(7f, 1.4f)),
                (new Vector3(-5.6f, 0.8f, 22f), 90f, new Vector2(7f, 1.6f)),
                (new Vector3(0f, 1.2f, 27f), 90f, new Vector2(6f, 2f)),
            };
            var cards = new List<GameObject>();
            for (int i = 0; i < placements.Length; i++)
            {
                var (pos, yaw, size) = placements[i];
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "FogCard_" + i;
                q.transform.SetParent(root, false);
                q.transform.position = pos;
                q.transform.rotation = Quaternion.Euler(0, yaw, 0);
                q.transform.localScale = new Vector3(size.x, size.y, 1);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = _fog;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                cards.Add(q);
            }
            return cards.ToArray();
        }

        private static void BuildMonster()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Monster_StandIn";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(0.55f, 1.1f, 0.45f);
            go.GetComponent<MeshRenderer>().sharedMaterial = _monster;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var walk = go.AddComponent<WaypointMover>();
            walk.speed = 1.4f; // the Matron's patrol speed (data/bodies/matron.yaml)
            walk.loop = true;
            walk.faceAlongPath = true;
            walk.points = new[] { new Vector3(0.6f, 1.1f, 13f), new Vector3(0.4f, 1.1f, 20f), new Vector3(-0.5f, 1.1f, 26f), new Vector3(0f, 1.1f, 32f), new Vector3(-0.3f, 1.1f, 24f), new Vector3(0.5f, 1.1f, 17f) };
            walk.Place(0f);
        }

        private static void BuildBakedFillAndProbes()
        {
            var fill = new GameObject("BakedFill").transform;
            foreach (var (pos, intensity) in new[] { (new Vector3(5.6f, 2.6f, 12f), 0.9f), (new Vector3(-5.6f, 2.6f, 22f), 0.7f), (new Vector3(0f, 3f, 34f), 1.0f), (new Vector3(0f, 2.6f, 2f), 0.5f) })
            {
                var l = new GameObject("Fill").AddComponent<Light>();
                l.transform.SetParent(fill, false);
                l.transform.position = pos;
                l.type = LightType.Point;
                l.range = 7f;
                l.intensity = intensity;
                l.color = new Color(0.55f, 0.65f, 0.55f);
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
            }
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            for (float z = 1f; z <= 29f; z += 3.5f) foreach (float y in new[] { 0.5f, 2.2f }) points.Add(new Vector3(0, y, z));
            foreach (var (x0, x1, z0, z1) in new[] { (-3.5f, 3.5f, 31f, 37f), (2.5f, 9f, 9f, 15f), (-9f, -2.5f, 19f, 25f) })
                for (float x = x0; x <= x1; x += 3.25f)
                    for (float z = z0; z <= z1; z += 3f)
                        foreach (float y in new[] { 0.5f, 2.2f })
                            points.Add(new Vector3(x, y, z));
            probes.probePositions = points.ToArray();
        }

        private static void Bake()
        {
            var settings = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                bakedGI = true,
                realtimeGI = false,
                lightmapResolution = 8f,
                lightmapMaxSize = 1024,
                directionalityMode = LightmapsMode.NonDirectional,
                maxBounces = 2,
                directSampleCount = 16,
                indirectSampleCount = 128,
            };
            string path = Folder + "/DarkCorridorLighting.lighting";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(settings, path);
            Lightmapping.lightingSettings = settings;
            if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[DarkCorridor] lighting baked");
        }

        // ---------------- screenshots ----------------

        /// <summary>Render the flythrough at three moments for each tier to reports/screens/ (needs a GPU: no -nographics).</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                var cam = Camera.main;
                var mover = cam.GetComponent<WaypointMover>();
                var monster = GameObject.Find("Monster_StandIn").GetComponent<WaypointMover>();
                var budget = Object.FindAnyObjectByType<TierLightBudget>();
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens"));
                Directory.CreateDirectory(dir);
                // (camera time, monster time): the monster ~6-8 m ahead of the camera in each shot
                var moments = new[] { (3f, 0.5f), (8f, 5f), (19f, 13.6f) };
                for (int tier = 0; tier < 3; tier++)
                {
                    QualitySettings.SetQualityLevel(tier, true);
                    budget.Apply(tier);
                    for (int i = 0; i < moments.Length; i++)
                    {
                        mover.Place(moments[i].Item1);
                        monster.Place(moments[i].Item2);
                        var rt = new RenderTexture(1280, 720, 24);
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                        tex.Apply();
                        File.WriteAllBytes(Path.Combine(dir, $"darkcorridor_{QualitySettings.names[tier].ToLower()}_{i + 1}.png"), tex.EncodeToPNG());
                        cam.targetTexture = null;
                        RenderTexture.active = null;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(tex);
                    }
                }
                Debug.Log("[DarkCorridor] captured to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
