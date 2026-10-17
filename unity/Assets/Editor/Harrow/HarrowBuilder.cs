using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Maps;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Harrow Court greybox (Tomorrow's Files P2, research/31 §3 and §11), built from data/maps/harrow_court.yaml:
    /// for each state (tomorrow, today) a CORE scene (stairwell, lift, the player, the streamer, the sim adapter) and six
    /// LEVEL scenes (basement..roof: rooms, doors, furniture blocks, windows, lamps), each its own Addressables bundle
    /// (MapContent), lightmaps baked per scene. Writes data/obstacles/harrow_court.yaml.
    ///   scripts/unity.sh HollowLaws.EditorTools.Harrow.HarrowBuilder.BuildFromCommandLine   (add -nobake to skip the bake)
    /// </summary>
    public static class HarrowBuilder
    {
        public const string MapId = "map.harrow_court";
        public const string Root = "Assets/Maps/Harrow";
        public static readonly string[] States = { "tomorrow", "today" };

        /// <summary>The states this run builds and captures: both, or the one named by -harrowState (look iterations).</summary>
        private static string[] Selected()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-harrowState");
            return i >= 0 && i + 1 < args.Length ? States.Where(s => s == args[i + 1]).ToArray() : States;
        }

        public static string ScenePath(string state, string section) => $"{Root}/{state}/Harrow_{state}_{section}.unity";

        [MenuItem("Hollow Laws/Maps/Build Harrow Court greybox")]
        public static void BuildMenu() => Build(true);

        public static void Build(bool bake)
        {
            HarrowMesh.EnsureOwnMaterials();
            HarrowArt.EnsureMaterials();        // P6: the golden surfaces and hero props
            HarrowFixtures.EnsureMaterials();   // round 3: fixtures, tiles, the street, the skies
            TuneMaterials();
            HarrowProps.BeginBuild();
            HarrowFurnish.BeginBuild();
            HarrowScene.Forget();
            HarrowMesh.BeginBuild();
            HarrowDressing.BeginBuild();
            var content = SimContent.Load();
            var map = new WorldMap(content.Maps[MapId]);
            HarrowGeometry.Storey = map.Def.StoreyHeightM;
            HarrowWalls.Map = map;
            var scenes = new List<string>();
            foreach (var state in Selected())
            {
                var st = map.Def.States.First(s => s.Id == "state." + state);
                Directory.CreateDirectory($"{Root}/{state}");
                scenes.Add(BuildCore(map, st, state));
                for (int f = 0; f < 6; f++) scenes.Add(BuildLevel(map, st, state, f, collectObstacles: state == States[0]));
                if (state == "today")
                {
                    // D-24: the Deadline's night in the same block: today's map state, lit as homes at 23:10; levels only (the
                    // core has no windows: its corridors, stairs and lift look the same, and only its grade changes)
                    Directory.CreateDirectory($"{Root}/tonight");
                    for (int f = 0; f < 6; f++) scenes.Add(BuildLevel(map, st, "tonight", f, collectObstacles: false));
                }
            }
            if (Selected().Contains(States[0])) HarrowDressing.ExportObstacles();   // obstacles come from the first state's build
            AssetDatabase.SaveAssets();
            if (bake)
                foreach (var path in scenes) Bake(path);
            MapContent.Register();
            Debug.Log($"[Harrow] built {scenes.Count} scenes ({(bake ? "baked" : "not baked")})");
        }

        // ---------------------------------------------------------------- the core (always loaded)

        private static string BuildCore(WorldMap map, MapStateDef st, string state)
        {
            HarrowDressing.Daylight = state == "today";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Harrow_Core").transform;
            var statics = new List<GameObject>();
            for (int f = 0; f < 6; f++)
            {
                HarrowGeometry.Build(map, f, true, root, statics);
                HarrowDressing.Hatches(map, f, true, root, statics);
                HarrowDressing.Lights(map, f, true, root, st, statics);
                HarrowDressing.Lights(map, f, false, root, st, statics, lightsOnly: true);   // the flats' lamps on the shared walls
                HarrowScene.Probes(map, f, true, root);
            }
            var runtime = new GameObject("HarrowRuntime").AddComponent<HarrowRuntime>();
            runtime.stateId = st.Id;
            var (warden, torch) = DarkCorridorBuilder.BuildPlayer();
            // the lobby, by the street door, looking in
            var lobby = map.Room("room.lobby");
            warden.transform.SetPositionAndRotation(new Vector3(lobby.X + lobby.W / 2f, lobby.Floor * map.Def.StoreyHeightM + 0.05f, lobby.Y + 1.2f), Quaternion.identity);
            warden.GetComponentInChildren<Camera>().farClipPlane = 60f;
            // owner review 2026-10-17: Today is an ordinary lit evening at home; nobody carries a torch round their own block
            bool today = state == "today";
            // softer and wider than Saltmarsh's corridor torch: rooms here are small, a 16 burnt walls white at 1 m (C1)
            torch.intensity = 9f; torch.range = 18f; torch.spotAngle = 62f; torch.innerSpotAngle = 24f;
            // a real torch's pool: soft core, the reflector's ring, slightly uneven (audit C1: "a hard white disc")
            torch.cookie = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Environment/Harrow/Light/T_HarrowTorch_Cookie.png");
            // D-24: by day the torch rides in your hand, switched off (intensity 0, see the budget below)
            // your arms, exactly as Saltmarsh has them (owner 2026-10-17: "player walk is perfect in Saltmarsh... get the
            // benchmark from Saltmarsh"): the motion-captured walk / run / crouch arms and the torch in your fist
            var cam = warden.GetComponentInChildren<Camera>();
            var arms = cam.gameObject.AddComponent<HollowLaws.Game.Player.FirstPersonArms>();
            arms.playerCamera = cam;
            arms.warden = warden.GetComponent<HollowLaws.Game.Player.WardenController>();
            arms.body = warden.GetComponent<CharacterController>();
            arms.armsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowLaws.EditorTools.WardenSetup.ArmsPrefabPath);
            arms.torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_HandTorch.fbx");
            arms.torchLight = torch;
            // the torch button, Today and the Deadline only: in Tomorrow the sim's Laws read your torch (the Echo, the
            // mirror), so there it stays always on as in Saltmarsh until the switch is a sim input (QA H3)
            var hud = Object.FindAnyObjectByType<HollowLaws.Game.Player.WardenHud>();
            if (hud != null && today)
            {
                hud.torch = torch;
                hud.icTorchOn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/ic_torch_on.png");
                hud.icTorchOff = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/ic_torch_off.png");
            }
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = new[] { torch };          // QA H4: always under the tier's budget (off = intensity 0)
            if (today) torch.intensity = 0f;
            budget.fogCards = new GameObject[0];
            budget.beams = new GameObject[0];
            HarrowLift.OutOfOrder = state == "tomorrow";
            var lift = HarrowLift.Build(map, root, warden.transform);
            // round 3: the world outside every window and over the roof (owner: "windows are very fake, it should be a
            // view of outside"). Today's core carries the afternoon and the night street; the jump swaps them
            warden.GetComponentInChildren<Camera>().clearFlags = CameraClearFlags.Skybox;
            var outside = HarrowFixtures.Outside(root, night: state != "today");
            if (state == "today")
            {
                var outsideNight = HarrowFixtures.Outside(root, night: true);
                outsideNight.SetActive(false);
                runtime.outsideDay = outside;
                runtime.outsideNight = outsideNight;
                runtime.nightSky = HarrowFixtures.SkyMaterial(true);
            }
            var streamer = new GameObject("HarrowStreamer").AddComponent<HarrowStreamer>();
            streamer.player = warden.transform;
            var test = new GameObject("HarrowWalkTest").AddComponent<HarrowWalkTest>();
            test.player = warden.transform;
            test.lift = lift;
            var vol = Atmosphere(state, true);
            if (state == "today") { runtime.volume = vol; runtime.nightProfile = Profile("tonight"); }   // the Deadline's grade
            MarkStatic(statics);
            string path = ScenePath(state, "Core");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Harrow] {path}: {statics.Count} static pieces");
            return path;
        }

        // ---------------------------------------------------------------- one level (streamed)

        private static string BuildLevel(WorldMap map, MapStateDef st, string state, int f, bool collectObstacles)
        {
            HarrowDressing.Daylight = state == "today";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject($"Harrow_L{f}").transform;
            var statics = new List<GameObject>();
            var shell = HarrowGeometry.Build(map, f, false, root, statics);
            HarrowDressing.Doors(map, f, root, st, statics);
            HarrowDressing.Hatches(map, f, false, root, statics);
            HarrowDressing.Exits(map, f, root, statics);
            HarrowDressing.Windows(shell, f, state, root, statics);
            HarrowProps.LightsOn = state == "tonight";      // D-24: the table and standard lamps burn at night at home only
            HarrowDressing.Furniture(map, f, root, statics);
            Fixtures(map, f, state, root, statics);
            HarrowDressing.Lights(map, f, false, root, st, statics);
            // the corridor's and stair's lamps copied into this floor's bake too, so floors and walls lit from both sides of
            // a doorway match where the two scenes meet (owner play test: a lighter patch of carpet by the lift)
            HarrowDressing.Lights(map, f, true, root, st, statics, lightsOnly: true);
            HarrowScene.Dress(map, f, state, root, statics, shell);
            HarrowFixtures.Identity(map, f, root, statics);    // each flat's own curtains, rugs, leather and belongings
            if (state == "tomorrow" && f == map.Room("room.2b_kitchen").Floor)
                HarrowFixtures.CrimeScene(map.Room("room.2b_kitchen"), HarrowGeometry.Base(f), root, statics);   // audit C2
            KeepInside(f);
            // final footprints: clear blocked doorways, then collision and the sim's obstacles from where pieces stand
            var obstacles = HarrowFurnish.Finish(map, f, root);
            if (collectObstacles) HarrowDressing.Obstacles.AddRange(obstacles);
            ReportClipping(map, f);
            HarrowScene.Probes(map, f, false, root);
            Reflections(map, f, root);
            Atmosphere(state, false);
            MarkStatic(statics);
            string path = ScenePath(state, "L" + f);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Harrow] {path}: {statics.Count} static pieces, {shell.Windows.Count} windows");
            return path;
        }

        /// <summary>Pushes every piece back inside the walls of the room it was placed for: a model's real mesh is often
        /// bigger than its planned footprint (chairs round a table, a gas fire's hearth, a bath). Partitions are ~0.1 m
        /// thick round the room rects, so the inside face is 0.06 m in.</summary>
        private static void KeepInside(int floor)
        {
            const float wall = 0.06f;
            foreach (var kv in HarrowProps.PlacedIn.Where(k => k.Key != null && k.Value.Floor == floor))
            {
                var go = kv.Key; var r = kv.Value;
                var rs = go.GetComponentsInChildren<Renderer>().Where(x => !x.name.Contains("_LOD1") && !x.name.Contains("_LOD2")).ToList();
                if (rs.Count == 0) continue;
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                float x0 = r.X + wall, x1 = r.X + r.W - wall, z0 = r.Y + wall, z1 = r.Y + r.D - wall;
                float dx = b.size.x > x1 - x0 ? 0f : b.min.x < x0 ? x0 - b.min.x : b.max.x > x1 ? x1 - b.max.x : 0f;
                float dz = b.size.z > z1 - z0 ? 0f : b.min.z < z0 ? z0 - b.min.z : b.max.z > z1 ? z1 - b.max.z : 0f;
                if (dx != 0f || dz != 0f) go.transform.position += new Vector3(dx, 0f, dz);
            }
        }

        /// <summary>Every placed piece must stay inside the room it stands in (owner QA 2026-10-17: "bench coming out of the
        /// wall"). Logs "[Harrow] CLIP" for any piece whose mesh bounds cross its room's walls by more than 3 cm.</summary>
        private static void ReportClipping(WorldMap map, int floor)
        {
            float y0 = HarrowGeometry.Base(floor);
            foreach (var go in HarrowProps.Placed.Where(g => g != null))
            {
                var rs = go.GetComponentsInChildren<Renderer>().Where(x => !x.name.Contains("_LOD1") && !x.name.Contains("_LOD2")).ToList();
                if (rs.Count == 0) continue;
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                if (b.center.y < y0 - 0.5f || b.center.y > y0 + HarrowGeometry.Storey) continue;
                var room = HarrowProps.PlacedIn.TryGetValue(go, out var mine) ? mine : map.Rooms.FirstOrDefault(r => r.Floor == floor && b.center.x >= r.X && b.center.x <= r.X + r.W && b.center.z >= r.Y && b.center.z <= r.Y + r.D);
                if (room == null) { Debug.Log($"[Harrow] CLIP {go.name} at ({b.center.x:0.00},{b.center.z:0.00}) L{floor} is in no room"); continue; }
                const float tol = 0.03f;
                float over = Mathf.Max(Mathf.Max(room.X - b.min.x, b.max.x - (room.X + room.W)), Mathf.Max(room.Y - b.min.z, b.max.z - (room.Y + room.D)));
                if (over > tol) Debug.Log($"[Harrow] CLIP {go.name} in {room.Id} pokes {over:0.00} m through a wall (bounds x {b.min.x:0.00}..{b.max.x:0.00}, z {b.min.z:0.00}..{b.max.z:0.00}; room x {room.X:0.00}..{room.X + room.W:0.00}, z {room.Y:0.00}..{room.Y + room.D:0.00})");
            }
        }

        /// <summary>Owner audit C6: near-black scanned pieces read as holes under game light. The Chesterfield's black
        /// leather (albedo 0.035) becomes oxblood (period-typical), the armchair's leather and the sideboard a little lighter.</summary>
        /// <summary>A small baked reflection probe per lived-in room (owner audit: mirrors and glass rendered black, there
        /// was nothing to reflect). 64 px cubemaps, box-projected to the room.</summary>
        private static void Reflections(WorldMap map, int f, Transform root)
        {
            foreach (var r in map.Rooms.Where(r => r.Floor == f && !HarrowGeometry.IsCore(r) && !HarrowGeometry.IsShut(r) && !r.Def.Outdoor && r.Def.Kind == "room"))
            {
                var probe = new GameObject("Reflections_" + r.Id.Substring(5)).AddComponent<ReflectionProbe>();
                probe.transform.SetParent(root, false);
                float h = HarrowGeometry.Clear(r);
                probe.transform.position = new Vector3(r.X + r.W / 2f, HarrowGeometry.Base(f) + 1.5f, r.Y + r.D / 2f);
                probe.mode = ReflectionProbeMode.Baked;
                probe.size = new Vector3(r.W, h, r.D);
                probe.center = new Vector3(0f, h / 2f - 1.5f, 0f);
                probe.boxProjection = true;
                probe.resolution = 64;
                // LDR cubemaps: HDR ones are compressed to formats the emulator (and many cheap phones) cannot decode, which
                // rendered as a magenta tint over every surface (owner, emulator 2026-10-17: "why is it pink")
                probe.hdr = false;
                probe.importance = 1;
            }
        }

        /// <summary>Round 3 (owner audit C4, C5, H3, H4, P8): what each room is for, in it. Called after the catalogue
        /// furniture and before the walk-safe pass (HarrowFurnish), which also clears doorways of these.</summary>
        private static void Fixtures(WorldMap map, int f, string state, Transform root, List<GameObject> statics)
        {
            bool lit = state != "tomorrow";
            float y0 = HarrowGeometry.Base(f);
            HarrowProps.Parent = root; HarrowProps.Statics = statics;
            foreach (var r in map.Rooms.Where(r => r.Floor == f && !HarrowGeometry.IsCore(r) && !HarrowGeometry.IsShut(r)))
            {
                string id = r.Id.Substring(5);
                string k = id.Contains('_') ? id.Substring(id.LastIndexOf('_') + 1) : id;
                HarrowProps.CurrentRoom = r;
                if (k == "bath") HarrowFixtures.Bathroom(r, y0, root, statics);
                if (k == "kitchen" && !id.StartsWith("1b_")) HarrowFixtures.KitchenSink(r, y0, root, statics);
                if (r.Id == "room.laundry") HarrowFixtures.Laundry(r, y0, root, statics, lit);
                if (r.Id == "room.boiler" || r.Id == "room.b_pumps" || r.Id == "room.storage_cages" || r.Id == "room.bin_store" || r.Id == "room.b_passage")
                    HarrowFixtures.Plant(r, y0, root, statics, lit);
                if (r.Id == "room.3d_darkroom") HarrowFixtures.Darkroom(r, y0, root, statics);
                if (id.StartsWith("1b_")) HarrowFixtures.Renovation(r, y0, root, statics);
                if (id.StartsWith("1a_") || id.StartsWith("2b_") || id.StartsWith("3d_") || r.Id == "room.lobby")
                    HarrowFixtures.Household(r, y0, root, statics);
                HarrowProps.CurrentRoom = null;
            }
        }

        private static void TuneMaterials()
        {
            void Tint(string name, Color c)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/{name}.mat");
                if (m == null) return;
                m.SetColor("_BaseColor", c);
                EditorUtility.SetDirty(m);
            }
            Tint("M_PhSofa", new Color(3.6f, 1.9f, 1.3f));
            Tint("M_PhArmchair", new Color(1.7f, 1.25f, 1.0f));
            Tint("M_PhArmchair_1", new Color(1.7f, 1.25f, 1.0f));
            Tint("M_PhSideboard", new Color(1.6f, 1.45f, 1.3f));
            AssetDatabase.SaveAssets();
        }

        private static void MarkStatic(List<GameObject> statics)
        {
            foreach (var go in statics.Where(g => g != null))
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                var gi = HarrowProps.Placed.Contains(go) ? ReceiveGI.LightProbes : ReceiveGI.Lightmaps;   // furniture: probes
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = gi;
            }
        }

        /// <summary>Three looks (D-24). "today": a March afternoon, rooms lit by their windows and a low sun. "tonight": the
        /// same block at 23:10 (the Deadline, after the time jump), every home's lamps on, a dark sky. "tomorrow": the scene,
        /// almost black but for the torch and the few lamps left on. Every scene of a look carries the same ambient so each
        /// bakes the same; the core's volume grades it (and switches to the tonight grade at the jump, HarrowRuntime.GoNight).</summary>
        private static Volume Atmosphere(string state, bool withVolume)
        {
            bool day = state == "today", tonight = state == "tonight";
            if (day)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.58f, 0.58f, 0.56f);      // no lavender ceilings (audit H2)
                RenderSettings.ambientEquatorColor = new Color(0.48f, 0.46f, 0.42f);
                RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.17f);
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = new Color(1f, 0.93f, 0.82f);
                sun.intensity = 4.0f;
                sun.shadows = LightShadows.Soft;
                sun.lightmapBakeType = LightmapBakeType.Baked;
                // a March afternoon sun in the south-west (z is north): it travels north-east and lands through the south
                // windows (1C, 2D, 3D...); it came from the north before, so no patches showed (audit H2)
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.55f, -0.42f, 0.72f));
            }
            else if (tonight)
            {
                // warm bounce from lit rooms: a soft trilight so no corner of a lit flat goes black
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.30f, 0.28f, 0.25f);
                RenderSettings.ambientEquatorColor = new Color(0.26f, 0.23f, 0.19f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.10f);
            }
            else
            {
                // Tomorrow: a cold night fill, low enough to stay frightening, high enough that a room's shape reads
                // outside the torch (audit C1: "a black screen with a white disc")
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.045f, 0.05f, 0.065f);
                RenderSettings.ambientEquatorColor = new Color(0.035f, 0.038f, 0.045f);
                RenderSettings.ambientGroundColor = new Color(0.015f, 0.015f, 0.018f);
            }
            RenderSettings.skybox = HarrowFixtures.SkyMaterial(night: !day);
            RenderSettings.fog = !day && !tonight;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f, 0.018f, 0.02f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            if (!withVolume) return null;
            var volume = new GameObject("PostVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile(state);
            return volume;
        }

        /// <summary>The grade of a look, saved beside its scenes.</summary>
        private static VolumeProfile Profile(string state)
        {
            bool day = state == "today", tonight = state == "tonight";
            Directory.CreateDirectory($"{Root}/{state}");
            string profilePath = $"{Root}/{state}/HarrowVolume_{state}.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var adj = profile.Add<ColorAdjustments>(true);
            adj.postExposure.Override(day ? 0.8f : tonight ? 0.0f : 0.9f);
            adj.saturation.Override(day ? 5f : tonight ? -5f : -18f);
            adj.contrast.Override(day ? 4f : 8f);
            // a clean picture by day and at home at night (owner QA 2026-10-17: "very grainy"); a little at the scene
            var grain = profile.Add<FilmGrain>(!day && !tonight); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(day || tonight ? 0f : 0.15f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(day ? 0.12f : tonight ? 0.2f : 0.32f); vig.smoothness.Override(0.45f);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.3f); bloom.highQualityFiltering.Override(false);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---------------------------------------------------------------- bake (each scene alone; greybox resolution)

        private static void Bake(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var settings = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                bakedGI = true,
                realtimeGI = false,
                lightmapResolution = 8f,          // P6: 8 texels/m (greybox 5): the skirting and units' contact shadows read
                lightmapMaxSize = 1024,
                directionalityMode = LightmapsMode.NonDirectional,
                maxBounces = 2,
                directSampleCount = 12,
                indirectSampleCount = 48,
                environmentSampleCount = 16,
                filteringMode = LightingSettings.FilterMode.Auto,
                ao = true,
                aoMaxDistance = 0.8f,
                lightmapPadding = 4,              // bright lines along joints were texels bleeding across chart edges
                lightmapCompression = LightmapCompression.NormalQuality,   // LowQuality smudged dark blocks along wall edges on Android (owner QA 2026-10-17)
            };
            string lp = Path.ChangeExtension(path, ".lighting");
            AssetDatabase.DeleteAsset(lp);
            AssetDatabase.CreateAsset(settings, lp);
            Lightmapping.lightingSettings = settings;
            var t0 = System.DateTime.Now;
            if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed: " + path);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Harrow] baked {path} in {(System.DateTime.Now - t0).TotalSeconds:0} s");
        }

        /// <summary>Editor pictures for the report (GPU needed: run without -nographics): a plan of every level and an
        /// eye-level view per level, both states, to reports/screens/harrow_greybox/editor_*.png.</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "harrow_greybox"));
                Directory.CreateDirectory(dir);
                var map = new WorldMap(SimContent.Load().Maps[MapId]);
                float storey = map.Def.StoreyHeightM;
                var views = new (string name, int floor, Vector3 eye, Vector3 look)[]
                {
                    ("passage", 0, new Vector3(2f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("lobby", 1, new Vector3(13f, 1.6f, 1.2f), new Vector3(13f, 1.4f, 8f)),
                    ("corridor1", 2, new Vector3(24.5f, 1.6f, 7.5f), new Vector3(10f, 1.2f, 7.5f)),
                    ("kitchen2b", 3, new Vector3(18.6f, 1.6f, 6.9f), new Vector3(15.8f, 1.0f, 10.6f)),
                    ("darkroom3d", 4, new Vector3(20.4f, 1.6f, 5.0f), new Vector3(20.4f, 1.0f, 2.5f)),
                    ("roof", 5, new Vector3(3f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("stair", 1, new Vector3(12.2f, 1.6f, 7.2f), new Vector3(11.4f, 2.5f, 12f)),
                    ("lift", 2, new Vector3(14.7f, 1.6f, 6.4f), new Vector3(14.7f, 1.6f, 9.5f)),
                };
                foreach (var state in States)
                {
                    for (int f = 0; f < 6; f++)
                    {
                        EditorSceneManager.OpenScene(ScenePath(state, "Core"), OpenSceneMode.Single);
                        EditorSceneManager.OpenScene(ScenePath(state, "L" + f), OpenSceneMode.Additive);
                        if (f < 5) EditorSceneManager.OpenScene(ScenePath(state, "L" + (f + 1)), OpenSceneMode.Additive);
                        var cam = new GameObject("CaptureCam").AddComponent<Camera>();
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
                        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                        // the plan: from above, everything over this level's walls hidden (ceilings, the floors above), flat light
                        var amb = RenderSettings.ambientLight;
                        bool fog = RenderSettings.fog;
                        RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.6f);
                        RenderSettings.fog = false;
                        var hidden = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.min.y > f * storey + 2.5f).ToList();
                        foreach (var r in hidden) r.enabled = false;
                        cam.orthographic = true; cam.orthographicSize = 8.2f;
                        cam.nearClipPlane = 0.05f; cam.farClipPlane = 8f;
                        cam.transform.SetPositionAndRotation(new Vector3(13f, f * storey + 6f, 7.5f), Quaternion.Euler(90, 0, 0));
                        Shot(cam, Path.Combine(dir, $"editor_{state}_plan_L{f}.jpg"), 1600, 940);
                        foreach (var r in hidden) r.enabled = true;
                        RenderSettings.ambientLight = amb;
                        RenderSettings.fog = fog;
                        cam.orthographic = false; cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                        foreach (var v in views.Where(v => v.floor == f))
                        {
                            var off = new Vector3(0, f * storey, 0);
                            cam.transform.SetPositionAndRotation(v.eye + off, Quaternion.LookRotation(v.look - v.eye));
                            Shot(cam, Path.Combine(dir, $"editor_{state}_L{f}_{v.name}.jpg"), 1280, 720);
                        }
                    }
                }
                Debug.Log("[Harrow] captured to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        /// <summary>P6 pictures: the greybox views (before_* in reports/screens/harrow_golden were taken from them) and closer
        /// ones of 2B and the darkroom, both states, through the game's grade (post-processing on), to after_*.jpg.</summary>
        public static void CaptureGoldenFromCommandLine()
        {
            int code = 0;
            try
            {
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens", "harrow_golden"));
                Directory.CreateDirectory(dir);
                var views = new (string name, int floor, Vector3 eye, Vector3 look)[]
                {
                    ("passage", 0, new Vector3(2f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("lobby", 1, new Vector3(13f, 1.6f, 1.2f), new Vector3(13f, 1.4f, 8f)),
                    ("corridor1", 2, new Vector3(24.5f, 1.6f, 7.5f), new Vector3(10f, 1.2f, 7.5f)),
                    ("kitchen2b", 3, new Vector3(18.6f, 1.6f, 6.9f), new Vector3(15.8f, 1.0f, 10.6f)),
                    ("darkroom3d", 4, new Vector3(20.4f, 1.6f, 5.0f), new Vector3(20.4f, 1.0f, 2.5f)),
                    ("roof", 5, new Vector3(3f, 1.6f, 7.5f), new Vector3(20f, 1.2f, 7.5f)),
                    ("stair", 1, new Vector3(12.2f, 1.6f, 7.2f), new Vector3(11.4f, 2.5f, 12f)),
                    ("lift", 2, new Vector3(14.7f, 1.6f, 6.4f), new Vector3(14.7f, 1.6f, 9.5f)),
                    ("kitchen2b_in", 3, new Vector3(18.9f, 1.62f, 8.7f), new Vector3(16.6f, 1.05f, 11.0f)),
                    ("kitchen2b_hatch", 3, new Vector3(18.4f, 1.55f, 9.2f), new Vector3(15.5f, 0.9f, 10.8f)),
                    ("hall2b", 3, new Vector3(20.4f, 1.6f, 8.7f), new Vector3(19.4f, 1.4f, 10.4f)),
                    ("living2b", 3, new Vector3(22.1f, 1.6f, 8.8f), new Vector3(25.2f, 0.9f, 14.0f)),
                    ("corridor2", 3, new Vector3(1.2f, 1.6f, 7.5f), new Vector3(20f, 1.3f, 7.5f)),
                    ("door2b", 3, new Vector3(19.2f, 1.6f, 6.95f), new Vector3(20.45f, 1.2f, 8.4f)),
                    ("door2a", 3, new Vector3(4.3f, 1.6f, 7.0f), new Vector3(5.55f, 1.3f, 8.4f)),
                    ("living2b_win", 3, new Vector3(23.0f, 1.55f, 9.2f), new Vector3(25.0f, 1.2f, 14.6f)),
                    ("darkroom3d_in", 4, new Vector3(21.4f, 1.6f, 2.2f), new Vector3(19.6f, 1.3f, 3.9f)),
                    ("bedroom2b", 3, new Vector3(18.7f, 1.6f, 11.6f), new Vector3(16.0f, 0.8f, 14.2f)),
                };
                foreach (var state in Selected().Concat(Selected().Contains("today") ? new[] { "tonight" } : new string[0]))
                    for (int f = 0; f < 6; f++)
                    {
                        if (!views.Any(v => v.floor == f)) continue;
                        EditorSceneManager.OpenScene(ScenePath(state == "tonight" ? "today" : state, "Core"), OpenSceneMode.Single);
                        if (state == "tonight")
                        {
                            var rt = Object.FindAnyObjectByType<HarrowRuntime>();
                            if (rt != null && rt.volume != null && rt.nightProfile != null) rt.volume.sharedProfile = rt.nightProfile;
                        }
                        EditorSceneManager.OpenScene(ScenePath(state, "L" + f), OpenSceneMode.Additive);
                        if (f < 5) EditorSceneManager.OpenScene(ScenePath(state, "L" + (f + 1)), OpenSceneMode.Additive);
                        // in edit mode only the active scene's probes light things: make it the level (the flats' probes)
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath(state, "L" + f)));
                        LightProbes.Tetrahedralize();               // the levels' probes, as HarrowStreamer merges them in play
                        var cam = new GameObject("CaptureCam").AddComponent<Camera>();
                        cam.clearFlags = CameraClearFlags.Skybox;
                        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                        cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                        // the player's torch, from the eye, as in play (tomorrow is lit by little else)
                        var torch = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Spot);
                        foreach (var v in views.Where(v => v.floor == f))
                        {
                            var off = new Vector3(0, f * HarrowGeometry.Storey, 0);
                            cam.transform.SetPositionAndRotation(v.eye + off, Quaternion.LookRotation(v.look - v.eye));
                            if (torch != null) torch.transform.SetPositionAndRotation(cam.transform.position + cam.transform.right * 0.25f - cam.transform.up * 0.2f, cam.transform.rotation);
                            Shot(cam, Path.Combine(dir, $"after_{state}_L{f}_{v.name}.jpg"), 1280, 720);
                        }
                    }
                Debug.Log("[Harrow] golden captures to " + dir);
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        private static void Shot(Camera cam, string file, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(88));
            cam.targetTexture = null; RenderTexture.active = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        public static void BuildFromCommandLine()
        {
            int code = 0;
            try { Build(!System.Environment.GetCommandLineArgs().Contains("-nobake")); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
