using System.Collections.Generic;
using System.Linq;
using System.IO;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Look test 02: the first playable scene built from the Blender kit (blender/scripts/kit), graded per D-12
    /// (realism with a light film touch). A 24 m ward corridor, a lit ward behind an ajar door, an end window with cold
    /// moonlight, and the entity stand-in at the far end. Presentation only: no game rules here.
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.SanatoriumBuilder.BuildFromCommandLine
    /// Kit facts (reports/kit_import.md): modules arrive rotated 180 deg about Y from Blender, so a wall's corridor face
    /// is its local -Z and a door leaf extends along local -X from its hinge. Walls are 3.5 m, floor slabs 0.1 m thick.
    /// </summary>
    public static class SanatoriumBuilder
    {
        public const string Folder = "Assets/Maps/Saltmarsh";
        public const string ScenePath = Folder + "/LookTest_Corridor.unity";
        private const string Art = "Assets/Art/Environment/";
        private const float Length = 24f, HalfWidth = 1.6f, Height = 3.5f;

        private static readonly List<GameObject> Static = new List<GameObject>();
        private static readonly List<Vector3> ProbePoints = new List<Vector3>();
        /// <summary>Doors move, so the baker ignores them: shut doorways get a temporary shadow-only blocker during the
        /// bake so room light doesn't leak onto the corridor through a closed door. Removed after baking.</summary>
        private static readonly List<GameObject> BakeBlockers = new List<GameObject>();
        private static Transform _root;

        [MenuItem("Hollow Laws/Maps/Build Look Test Corridor")]
        public static void Build()
        {
            KitMaterials.Ensure();
            Static.Clear();
            BakeBlockers.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Saltmarsh_Corridor").transform;

            Corridor();
            ProbePoints.Clear();
            Room(+1, 9f, RoomKind.Ward);
            Room(+1, 19f, RoomKind.Storage);
            Room(-1, 5f, RoomKind.Dark);
            Room(-1, 15f, RoomKind.Wrong);
            Dressing();
            var runner = new GameObject("Sim").AddComponent<HollowLaws.Game.Sim.SimRunner>();
            // the corridor as the sim sees it (data/maps/looktest_corridor.yaml); one human, no bots; a fair Law set
            runner.Configure("map.looktest_corridor",
                new[] { "law.drawn_to_loudest", "law.bolder_in_darkness", "law.counts_before_striking" }, 1, 0, 1UL, "director.looktest");
            var entity = Matron(runner);
            Lighting();
            var fogCards = FogCards();
            Atmosphere();

            var (warden, playerLight) = DarkCorridorBuilder.BuildPlayer();
            var feed = warden.AddComponent<HollowLaws.Game.Sim.LocalPlayerFeed>();
            feed.runner = runner;
            feed.warden = warden.GetComponent<HollowLaws.Game.Player.WardenController>();
            feed.view = warden.GetComponentInChildren<Camera>().transform;
            var caught = new GameObject("Caught").AddComponent<HollowLaws.Game.Player.CaughtView>();
            caught.runner = runner;
            caught.player = feed;
            caught.input = Object.FindAnyObjectByType<HollowLaws.Game.Player.WardenInput>();
            caught.shake = warden.GetComponentInChildren<Camera>().transform;
            // what to do + the map (owner: "add map and list of what to do in the game like most games do")
            var objectives = new GameObject("Objectives").AddComponent<HollowLaws.Game.Player.LookTestObjectives>();
            objectives.runner = runner;
            objectives.player = warden.transform;
            caught.objectives = objectives;
            caught.matron = entity.transform;
            caught.playerCamera = warden.GetComponentInChildren<Camera>();
            var panels = new GameObject("HudPanels").AddComponent<HollowLaws.Game.Player.HudPanels>();
            panels.hud = Object.FindAnyObjectByType<HollowLaws.Game.Player.WardenHud>();
            panels.runner = runner;
            panels.player = warden.transform;
            panels.objectivesSource = objectives;
            Sprite Icon(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/Icons/ic_{n}.png");
            panels.icMap = Icon("map"); panels.icPlayer = Icon("player"); panels.icCheck = Icon("check"); panels.icClose = Icon("close");
            Sound(warden, entity, runner);
            caught.torch = playerLight;
            caught.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/BarlowSemiCondensed-Medium.ttf");
            caught.inhale = Clip("sfx_matron_inhale"); caught.grab = Clip("sfx_capture_grab"); caught.breath = Clip("sfx_capture_breath");
            caught.quiet = Clip("sfx_capture_quiet"); caught.hiss = Clip("sfx_matron_hiss"); caught.slam = Clip("sfx_matron_slam");
            caught.tinnitus = Clip("sfx_tinnitus");
            caught.screams = Clips("sfx_capture_scream_", 4);
            warden.transform.position = new Vector3(-0.3f, 0.05f, 1.6f);
            // the hero light: brighter and longer than the benchmark's, with the sharpest shadow tier (no stair-stepped edges)
            playerLight.intensity = 20f;
            playerLight.range = 24f;
            playerLight.spotAngle = 52f;
            playerLight.innerSpotAngle = 24f;
            var lightData = playerLight.GetUniversalAdditionalLightData();
            var so = new SerializedObject(lightData);
            so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            so.ApplyModifiedPropertiesWithoutUndo();
            playerLight.shadowNearPlane = 0.1f;
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = new[] { playerLight };
            budget.fogCards = fogCards;
            budget.beams = new GameObject[0];
            budget.Apply(TierBudget.CurrentTier);

            foreach (var go in Static)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.Lightmaps;
            }

            Directory.CreateDirectory(Folder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Sanatorium] built {ScenePath}: {Static.Count} static pieces, entity at {entity.transform.position}");
        }

        // ---------------------------------------------------------------- geometry

        private static GameObject Place(string model, Vector3 pos, float yaw, Transform parent = null, bool isStatic = true, bool collider = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Monsters/" + model + ".fbx");
            if (prefab == null) throw new FileNotFoundException("kit model missing (run scripts/kit_pipeline.sh): " + model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent ?? _root);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.name.EndsWith("_LOD0") || !mf.name.Contains("_LOD"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (isStatic) Static.Add(go);
            return go;
        }

        /// <summary>Wall run along Z at x, corridor face towards the centre line; modules picks the piece per 2 m slot.</summary>
        private static void WallRunZ(float x, float z0, int slots, System.Func<int, string> module, bool faceNegX)
        {
            float yaw = faceNegX ? 90f : -90f;
            for (int i = 0; i < slots; i++) Place(module(i), new Vector3(x, 0, z0 + 1f + 2f * i), yaw);
        }

        private static void Corridor()
        {
            // floor and ceiling: 2 x 2 m slabs, two across (covers the wall footprint too)
            for (int i = 0; i < 12; i++)
                foreach (float x in new[] { -1f, 1f })
                {
                    Place("SM_Floor2m", new Vector3(x, -0.1f, 1f + 2f * i), 0f);
                    Place("SM_Ceiling2m", new Vector3(x, Height, 1f + 2f * i), 0f, collider: false);
                }
            // left wall: doors at slots 2 and 7 (closed); right wall: the ward door at slot 4, a closed door at slot 9
            WallRunZ(-HalfWidth, 0, 12, i => i == 2 || i == 7 ? "SM_WallDoor2m" : "SM_WallStraight2m", faceNegX: false);
            WallRunZ(HalfWidth, 0, 12, i => i == 4 || i == 9 ? "SM_WallDoor2m" : "SM_WallStraight2m", faceNegX: true);
            foreach (var (x, z, open) in new[] { (-HalfWidth, 5f, 0f), (-HalfWidth, 15f, 0f), (HalfWidth, 9f, 32f), (HalfWidth, 19f, 0f) })
                Door(x, z, open);
            // end wall: the tall window, bars, a radiator under it; the start wall behind the player
            Place("SM_WallWindow2m", new Vector3(0, 0, Length), 0f);
            Place("SM_WindowBars", new Vector3(0, 0, Length), 0f, collider: false);
            foreach (float x in new[] { -2f, 2f }) Place("SM_WallStraight2m", new Vector3(x, 0, Length), 0f);
            foreach (float x in new[] { -2f, 0f, 2f }) Place("SM_WallStraight2m", new Vector3(x, 0, 0f), 180f);
            Place("SM_Radiator", new Vector3(0, 0, Length - 0.25f), 0f);
            // pipes along the ceiling, two runs
            for (int i = 0; i < 12; i++)
            {
                Place("SM_Pipe2m", new Vector3(-1.2f, Height - 0.25f, 1f + 2f * i), 90f, collider: false);
                Place("SM_Pipe2m", new Vector3(-0.95f, Height - 0.35f, 1f + 2f * i), 90f, collider: false);
            }
            foreach (float z in new[] { 6f, 12f, 18f }) Place("SM_LampPendant", new Vector3(0, Height - 0.95f, z), 0f, collider: false);
        }

        private static void Door(float x, float z, float openDeg)
        {
            float yaw = x > 0 ? 90f : -90f;
            var frame = Place("SM_DoorFrame", new Vector3(x, 0, z), yaw, collider: true);
            // hinge on the module's local +X edge of the 1.0 m opening; positive yaw swings it into the room (local +Z)
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(frame.transform, false);
            hinge.localPosition = new Vector3(0.49f, 0, 0.0f);
            var door = hinge.gameObject.AddComponent<DoorView>();
            door.startAngle = openDeg;
            door.openAngle = 100f;
            hinge.localRotation = Quaternion.Euler(0, openDeg, 0);
            // the leaf moves: dynamic, lit by probes, with a box collider that swings with it
            var leaf = Place("SM_DoorLeaf", Vector3.zero, 0f, hinge, isStatic: false, collider: false);
            leaf.transform.localPosition = Vector3.zero;
            leaf.transform.localRotation = Quaternion.identity;
            var box = leaf.AddComponent<BoxCollider>();
            box.center = new Vector3(-0.49f, 1.09f, 0f);
            box.size = new Vector3(0.98f, 2.18f, 0.07f);
            foreach (var r in leaf.GetComponentsInChildren<MeshRenderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            if (openDeg < 1f)
            {
                var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(blocker.GetComponent<Collider>());
                blocker.name = "BakeBlocker";
                blocker.transform.SetParent(frame.transform, false);
                blocker.transform.localPosition = new Vector3(0, 1.1f, 0);
                blocker.transform.localScale = new Vector3(1.0f, 2.2f, 0.05f);
                blocker.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                GameObjectUtility.SetStaticEditorFlags(blocker, StaticEditorFlags.ContributeGI);
                BakeBlockers.Add(blocker);
            }
        }

        private enum RoomKind { Ward, Storage, Dark, Wrong }

        /// <summary>A 4.2 x 4.2 m room behind the door at z on the given side (+1 right, -1 left).
        /// Ward: warm lamp, bed, radiator. Storage: moonlight only, two beds pushed together. Dark: nothing but your torch.
        /// Wrong: an empty room lit sea-glass cyan, the colour of the Hollow (docs/art-bible.md section 2).</summary>
        private static void Room(int side, float z, RoomKind kind)
        {
            float x0 = side * HalfWidth, x1 = side * (HalfWidth + 4.2f), cx = (x0 + x1) / 2f;
            float inward = side > 0 ? 90f : -90f;   // a wall facing back towards the corridor
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                {
                    // the corridor's slabs already reach the wall centre +-0.4 m: room slabs start beyond them so no
                    // two floors share a plane in the doorway (that flickered on phones)
                    var p = new Vector3(side * (HalfWidth + 0.4f + 1f + 2f * i), 0, z - 1f + 2f * j);
                    Place("SM_Floor2m", p + Vector3.down * 0.1f, 0f);
                    Place("SM_Ceiling2m", p + Vector3.up * Height, 0f, collider: false);
                }
            Place("SM_WallStraight4m", new Vector3(cx, 0, z - 2.1f), 180f);
            Place("SM_WallStraight4m", new Vector3(cx, 0, z + 2.1f), 0f);
            Place("SM_WallWindow2m", new Vector3(x1, 0, z), inward);
            Place("SM_WindowBars", new Vector3(x1, 0, z), inward, collider: false);
            foreach (float dz in new[] { -2f, 2f }) Place("SM_WallStraight2m", new Vector3(x1, 0, z + dz), inward);
            Place("SM_Radiator", new Vector3(x1 - side * 0.25f, 0, z), inward);
            Place("SM_LampPendant", new Vector3(cx, Height - 0.95f, z), 0f, collider: false);
            Window(new Vector3(x1 + side * 0.6f, 1.75f, z), side > 0 ? -90f : 90f, kind == RoomKind.Storage ? 6f : 1.5f);

            // scanned props (Poly Haven, CC0): iron bed frames where the gurneys were, and what was left behind
            GameObject Prop(string n, Vector3 pos, float yaw, bool col = true) { var g = PropKit.Place(n, pos, yaw, _root, col); Static.Add(g); return g; }
            switch (kind)
            {
                case RoomKind.Ward:
                    Prop("SM_BedFrame", new Vector3(cx + side * 0.9f, 0, z + 0.9f), 90f);
                    Prop("SM_SchoolChair", new Vector3(cx - side * 0.4f, 0, z + 1.4f), side > 0 ? 200f : 20f);
                    Prop("SM_MedicalBox", new Vector3(cx + side * 0.2f, 0, z - 1.4f), 33f, col: false);
                    Lamp(new Vector3(cx, Height - 0.85f, z), new Color(0.91f, 0.64f, 0.24f), 2.2f, 6f);
                    break;
                case RoomKind.Storage:
                    Prop("SM_BedFrame", new Vector3(cx - side * 0.3f, 0, z - 1.0f), 90f);
                    Prop("SM_BedFrame", new Vector3(cx - side * 0.2f, 0, z + 0.05f), 84f);
                    Prop("SM_Suitcase01", new Vector3(cx + side * 1.3f, 0, z + 1.5f), 75f);
                    Prop("SM_Suitcase02", new Vector3(cx + side * 1.0f, 0, z + 1.6f), 110f, col: false);
                    Prop("SM_TrashCan", new Vector3(cx + side * 1.5f, 0, z - 1.6f), 12f);
                    break;
                case RoomKind.Dark:
                    Prop("SM_BedFrame", new Vector3(cx, 0, z + 1.1f), 168f);
                    Prop("SM_Wheelchair", new Vector3(cx + side * 0.6f, 0, z - 0.8f), side > 0 ? -90f : 90f);   // faces the door
                    break;
                case RoomKind.Wrong:
                    Prop("SM_SchoolChair", new Vector3(cx, 0, z), side > 0 ? 270f : 90f);                        // alone, facing the wall
                    Lamp(new Vector3(cx, Height - 0.85f, z), new Color(0.5f, 0.72f, 0.69f), 1.6f, 5f);
                    break;
            }
            // probes for the room
            for (float dx = 0.8f; dx <= 3.6f; dx += 1.4f)
                for (float dz = -1.6f; dz <= 1.6f; dz += 1.6f)
                    foreach (float y in new[] { 0.4f, 1.8f, 3.0f }) ProbePoints.Add(new Vector3(x0 + side * dx, y, z + dz));
        }

        private static void Lamp(Vector3 pos, Color color, float intensity, float bulbStrength)
        {
            var l = Light("Lamp", pos, LightType.Point, color, intensity, 7f);
            l.lightmapBakeType = LightmapBakeType.Baked;
            Bulb(pos + Vector3.up * 0.03f, color, bulbStrength);
        }

        /// <summary>Night beyond a window: a glowing quad outside and a cold baked area light shining in.</summary>
        private static void Window(Vector3 outside, float yaw, float intensity)
        {
            var moon = Light("Moonlight", outside, LightType.Rectangle, new Color(0.5f, 0.72f, 0.69f), intensity, 30f);
            moon.transform.rotation = Quaternion.Euler(0, yaw, 0);
            moon.areaSize = new Vector2(1.0f, 1.7f);
            moon.lightmapBakeType = LightmapBakeType.Baked;
            var night = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(night.GetComponent<Collider>());
            night.name = "NightBeyondWindow";
            night.transform.SetParent(_root, false);
            night.transform.SetPositionAndRotation(outside + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.3f, Quaternion.Euler(0, yaw + 180f, 0));
            night.transform.localScale = new Vector3(2.2f, 2.4f, 1f);
            night.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_NightSky", new Color(0.3f, 0.55f, 0.53f), 1.4f);
            Static.Add(night);
        }

        private static void Dressing()
        {
            Place("SM_Gurney", new Vector3(-0.95f, 0, 17.4f), 4f);
            // left behind in the corridor (scanned props)
            foreach (var (n, pos, yaw, col) in new[] {
                ("SM_Wheelchair", new Vector3(-0.85f, 0, 11.6f), 35f, true),
                ("SM_TrashCanRusty", new Vector3(1.2f, 0, 3.3f), 12f, true),
                ("SM_OfficePapers", new Vector3(0.25f, 0.003f, 9.6f), 22f, false),
                ("SM_Clipboard", new Vector3(0.7f, 0.003f, 15.2f), 70f, false),
                ("SM_MetalStool", new Vector3(1.15f, 0, 21.2f), 40f, true),
                ("SM_MedicalBox", new Vector3(-1.2f, 0, 6.6f), -15f, false) })
                Static.Add(PropKit.Place(n, pos, yaw, _root, col));
        }

        /// <summary>The Matron (MatronSetup prefab), driven by the sim through MatronView: she has no logic of her own.</summary>
        private static GameObject Matron(HollowLaws.Game.Sim.SimRunner runner)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatronSetup.PrefabPath);
            if (prefab == null) { MatronSetup.Run(); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatronSetup.PrefabPath); }
            var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _root);
            m.transform.position = new Vector3(0.35f, 0f, 20.6f);
            m.GetComponent<MatronView>().runner = runner;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return m;
        }

        // ---------------------------------------------------------------- sound (tools/hl/sfx_pick.py: licensed recordings; a few tones still from tools/hl/sfx.py)

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + name + ".wav");
        private static AudioClip[] Clips(string prefix, int n) => Enumerable.Range(0, n).Select(i => Clip(prefix + i)).Where(c => c != null).ToArray();

        private static AudioSource Loop(string name, Vector3 pos, AudioClip clip, float volume, float min, float max, bool spatial = true)
        {
            var go = new GameObject("Sound_" + name);
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.volume = volume; s.playOnAwake = true;
            if (spatial) HollowLaws.Game.Audio.MatronAudio.Spatial(s, min, max); else s.spatialBlend = 0f;
            s.playOnAwake = true;
            go.AddComponent<HollowLaws.Game.Audio.DuckedAudio>();
            return s;
        }

        private static void Sound(GameObject warden, GameObject matron, HollowLaws.Game.Sim.SimRunner runner)
        {
            // the player: footsteps and heartbeat
            var feet = warden.AddComponent<HollowLaws.Game.Audio.FootstepAudio>();
            feet.warden = warden.GetComponent<HollowLaws.Game.Player.WardenController>();
            feet.steps = Clips("sfx_step_tile_", 6);
            warden.AddComponent<HollowLaws.Game.Audio.DuckedAudio>();
            var heart = new GameObject("Heartbeat");
            heart.transform.SetParent(warden.transform, false);
            heart.AddComponent<AudioSource>().clip = Clip("sfx_heartbeat");
            heart.AddComponent<HollowLaws.Game.Audio.HeartbeatAudio>().matron = matron.transform;

            // her
            AudioSource Src(string n, bool spatial)
            {
                var go = new GameObject(n);
                go.transform.SetParent(matron.transform, false);
                go.transform.localPosition = Vector3.up * 1.6f;
                var s = go.AddComponent<AudioSource>();
                if (spatial) HollowLaws.Game.Audio.MatronAudio.Spatial(s, 2.5f, 40f); else { s.spatialBlend = 0f; s.playOnAwake = false; }
                return s;
            }
            var ma = matron.AddComponent<HollowLaws.Game.Audio.MatronAudio>();
            ma.runner = runner;
            ma.voice = Src("Voice", true);
            ma.steps = Src("Heels", true);
            ma.steps.transform.localPosition = Vector3.zero;
            ma.loops = Src("Breath", true);
            ma.sting = Src("Sting", false);
            ma.music = Src("ChaseMusic", false);
            ma.chase = Clip("amb_chase_layer");
            ma.heels = Clips("sfx_matron_heel_", 4);
            ma.whispers = Clips("sfx_matron_whisper_", 3);
            ma.rustle = Clip("sfx_matron_rustle"); ma.breath = Clip("sfx_matron_breath"); ma.gurney = Clip("sfx_matron_gurney");
            ma.spotted = Clip("sfx_sting_spotted"); ma.windup = Clip("sfx_matron_windup"); ma.hit = Clip("sfx_matron_hit");

            // doors
            foreach (var door in Object.FindObjectsByType<DoorView>(FindObjectsSortMode.None))
            {
                var s = door.gameObject.AddComponent<AudioSource>();
                HollowLaws.Game.Audio.MatronAudio.Spatial(s, 2f, 24f);
                door.audioSource = s;
                door.gameObject.AddComponent<HollowLaws.Game.Audio.DuckedAudio>();
                door.creakOpen = Clip("sfx_door_creak_open"); door.creakClose = Clip("sfx_door_creak_close");
                door.shut = Clip("sfx_door_shut"); door.rattle = Clip("sfx_door_locked_rattle");
            }

            // the building: drone and far groans everywhere, drips along the pipes, the lamp's buzz, wind and rain at the windows
            Loop("Drone", Vector3.zero, Clip("amb_building_drone"), 0.85f, 0, 0, spatial: false);
            foreach (float z in new[] { 4f, 13f, 21f }) Loop("Drips", new Vector3(-1.1f, Height - 0.3f, z), Clip("amb_pipe_drips"), 0.6f, 1.5f, 14f);
            Loop("Lamp", new Vector3(0, Height - 0.8f, 12f), Clip("amb_sodium_buzz"), 0.5f, 0.8f, 8f);
            foreach (var w in new[] { new Vector3(0, 1.75f, Length - 0.2f), new Vector3(5.6f, 1.75f, 9f), new Vector3(5.6f, 1.75f, 19f), new Vector3(-5.6f, 1.75f, 5f), new Vector3(-5.6f, 1.75f, 15f) })
                Loop("Wind", w, Clip("amb_window_wind"), 0.75f, 1.5f, 12f);
            foreach (var w in new[] { new Vector3(5.6f, 1.75f, 9f), new Vector3(-5.6f, 1.75f, 15f) })
                Loop("Rain", w, Clip("amb_rain_window"), 0.7f, 1.5f, 10f);
            Loop("Groans", Vector3.zero, Clip("amb_distant_groans"), 0.6f, 0, 0, spatial: false);   // the building itself, far below

            // the tiled corridor rings; the rooms are smaller
            var hall = new GameObject("Reverb_Corridor").AddComponent<AudioReverbZone>();
            hall.transform.SetParent(_root, false);
            hall.transform.position = new Vector3(0, 1.7f, Length / 2f);
            hall.reverbPreset = AudioReverbPreset.Hallway;
            hall.minDistance = 10f; hall.maxDistance = 14f;
            foreach (var c in new[] { new Vector3(3.7f, 1.7f, 9f), new Vector3(3.7f, 1.7f, 19f), new Vector3(-3.7f, 1.7f, 5f), new Vector3(-3.7f, 1.7f, 15f) })
            {
                var room = new GameObject("Reverb_Room").AddComponent<AudioReverbZone>();
                room.transform.SetParent(_root, false);
                room.transform.position = c;
                room.reverbPreset = AudioReverbPreset.Room;
                room.minDistance = 1.8f; room.maxDistance = 2.6f;
            }
        }

        // ---------------------------------------------------------------- light and air

        private static Light Light(string name, Vector3 pos, LightType type, Color color, float intensity, float range)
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

        private static void Bulb(Vector3 pos, Color color, float strength)
        {
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "Bulb";
            bulb.transform.SetParent(_root, false);
            bulb.transform.position = pos;
            bulb.transform.localScale = Vector3.one * 0.09f;
            var mat = Emissive("M_Bulb_" + ColorUtility.ToHtmlStringRGB(color), color, strength);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Static.Add(bulb);
        }

        private static Material Emissive(string name, Color color, float strength)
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

        private static void Lighting()
        {
            // cold moonlight through the end window: a baked area light outside, plus the bright night beyond the glass
            var moon = Light("Moonlight", new Vector3(0, 1.75f, Length + 0.6f), LightType.Rectangle, new Color(0.5f, 0.72f, 0.69f), 9f, 30f);
            moon.transform.rotation = Quaternion.Euler(0, 180f, 0);
            moon.areaSize = new Vector2(1.0f, 1.7f);
            moon.lightmapBakeType = LightmapBakeType.Baked;
            var night = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(night.GetComponent<Collider>());
            night.name = "NightBeyondWindow";
            night.transform.SetParent(_root, false);
            night.transform.SetPositionAndRotation(new Vector3(0, 1.75f, Length + 0.9f), Quaternion.identity);
            night.transform.localScale = new Vector3(2.2f, 2.4f, 1f);
            night.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_NightSky", new Color(0.3f, 0.55f, 0.53f), 1.4f);
            Static.Add(night);
            // the one working lamp: dim sodium, mid-corridor
            var sodium = Light("SodiumLamp", new Vector3(0, Height - 0.85f, 12f), LightType.Point, new Color(0.79f, 0.5f, 0.17f), 1.4f, 6f);
            sodium.lightmapBakeType = LightmapBakeType.Baked;
            Bulb(new Vector3(0, Height - 0.82f, 12f), new Color(0.79f, 0.5f, 0.17f), 5f);
            // the far pendant still works, badly: a realtime, unshadowed lamp that stutters and sometimes dies (cheap on
            // every tier). It lights the ceiling and walls around it, so the corridor has real pools of light, not one tone.
            var failing = Light("FailingLamp", new Vector3(0, Height - 1.05f, 18f), LightType.Point, new Color(1f, 0.82f, 0.6f), 1.6f, 7f);
            failing.shadows = LightShadows.None;
            failing.lightmapBakeType = LightmapBakeType.Realtime;
            Bulb(new Vector3(0, Height - 1.02f, 18f), new Color(1f, 0.85f, 0.65f), 6f);
            var flicker = failing.gameObject.AddComponent<FlickerLight>();
            flicker.lamp = failing;
            flicker.bulb = _root.GetComponentsInChildren<MeshRenderer>().Last(r => r.name == "Bulb");
            flicker.buzz = failing.gameObject.AddComponent<AudioSource>();
            HollowLaws.Game.Audio.MatronAudio.Spatial(flicker.buzz, 1f, 10f);
            flicker.buzzClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/amb_sodium_buzz.wav");
            // a soft baked fill under the pendants so the ceiling and upper walls read (they were pure black)
            foreach (float z in new[] { 6f, 18f })
            {
                var fill = Light("CeilingBounce", new Vector3(0, Height - 0.3f, z), LightType.Point, new Color(0.55f, 0.62f, 0.66f), 0.35f, 6f);
                fill.lightmapBakeType = LightmapBakeType.Baked;
                fill.shadows = LightShadows.Soft;
            }

            // probes: a grid down the corridor and in the ward, two heights
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(_root, false);
            var pts = new List<Vector3>();
            for (float z = 0.5f; z <= Length - 0.5f; z += 2f)
                foreach (float x in new[] { -1.1f, 1.1f })
                    foreach (float y in new[] { 0.4f, 1.8f, 3.0f }) pts.Add(new Vector3(x, y, z));
            pts.AddRange(ProbePoints);
            probes.probePositions = pts.ToArray();

            // a baked box-projected reflection probe: the wet floor reflects the window and the lamps
            var rp = new GameObject("ReflectionProbe").AddComponent<ReflectionProbe>();
            rp.transform.SetParent(_root, false);
            rp.transform.position = new Vector3(0, 1.6f, Length / 2f);
            rp.mode = ReflectionProbeMode.Baked;
            rp.boxProjection = true;
            rp.size = new Vector3(3.2f, Height, Length);
            rp.resolution = 128;
            rp.hdr = false;   // HDR bakes came out at half-float max and washed the scene white on phones (as in the office)
        }

        private static GameObject[] FogCards()
        {
            string fogPath = KitMaterials.MaterialFolder + "/M_FogCard.mat";
            var fogMat = AssetDatabase.LoadAssetAtPath<Material>(fogPath);
            if (fogMat == null) { fogMat = new Material(Shader.Find("HollowLaws/FogCard")); AssetDatabase.CreateAsset(fogMat, fogPath); }
            fogMat.SetColor("_BaseColor", new Color(0.42f, 0.5f, 0.52f, 0.1f));
            if (fogMat.HasProperty("_Color")) fogMat.SetColor("_Color", new Color(0.42f, 0.5f, 0.52f, 0.1f));
            var root = new GameObject("FogCards").transform;
            root.SetParent(_root, false);
            var cards = new List<GameObject>();
            var spots = new[] { (new Vector3(0, 0.5f, 8f), new Vector2(3.2f, 1.0f)), (new Vector3(0, 0.6f, 15f), new Vector2(3.2f, 1.2f)),
                                (new Vector3(0, 1.0f, 21.5f), new Vector2(3.2f, 2.0f)), (new Vector3(0, 0.5f, 18f), new Vector2(3.2f, 1.0f)),
                                (new Vector3(3.6f, 0.6f, 9f), new Vector2(4f, 1.2f)), (new Vector3(0, 1.4f, 23.2f), new Vector2(3.2f, 2.6f)) };
            for (int i = 0; i < spots.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "FogCard_" + i;
                q.transform.SetParent(root, false);
                q.transform.position = spots[i].Item1;
                q.transform.localScale = new Vector3(spots[i].Item2.x, spots[i].Item2.y, 1);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = fogMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                cards.Add(q);
            }
            return cards.ToArray();
        }

        /// <summary>D-12 grade: realism with a light film touch (docs/art-bible.md section 7, reports/lookdev/corridor_AC_chosen.png).</summary>
        private static void Atmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.024f, 0.026f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.035f, 0.045f, 0.047f);
            RenderSettings.fogDensity = 0.045f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            string profilePath = Folder + "/LookTestVolume.asset";
            Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var adj = profile.Add<ColorAdjustments>(true); adj.postExposure.Override(1.3f); adj.saturation.Override(-10f); adj.contrast.Override(8f);
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.42f, 0.62f, 0.6f));   // sea-glass into the shadows
            split.highlights.Override(new Color(0.9f, 0.68f, 0.42f)); // amber into the highlights
            split.balance.Override(-15f);
            var lgg = profile.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(1f, 1f, 1f, 0.02f)); // a small black lift
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.18f); grain.response.Override(0.8f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f); bloom.highQualityFiltering.Override(false);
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
                lightmapResolution = 30f,
                lightmapMaxSize = 2048,
                directionalityMode = LightmapsMode.NonDirectional,
                maxBounces = 4,
                ao = true,                    // contact shadows in every corner and under every bed: realism (owner 2026-10-13)
                aoMaxDistance = 0.8f,
                aoExponentIndirect = 1.2f,
                aoExponentDirect = 0.3f,
                directSampleCount = 32,
                indirectSampleCount = 256,
                filteringMode = LightingSettings.FilterMode.Auto,
            };
            AssetDatabase.DeleteAsset(Folder + "/LookTest_Corridor/ReflectionProbe-0.exr");   // a stale HDR bake must not linger
            string path = Folder + "/LookTestLighting.lighting";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(settings, path);
            Lightmapping.lightingSettings = settings;
            if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed");
            foreach (var b in BakeBlockers) if (b != null) Object.DestroyImmediate(b);
            BakeBlockers.Clear();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[Sanatorium] lighting baked");
        }

        /// <summary>Player's-eye screenshots at three spots for each tier to reports/screens/looktest_*.png (needs a GPU).</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                var cam = Camera.main;
                var warden = GameObject.Find("Warden").transform;
                var budget = Object.FindAnyObjectByType<TierLightBudget>();
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens"));
                Directory.CreateDirectory(dir);
                var shots = new[] { (new Vector3(-0.3f, 0.05f, 1.6f), 2f, 2f), (new Vector3(0.4f, 0.05f, 7.2f), 38f, 4f), (new Vector3(0.1f, 0.05f, 14.5f), 2f, 0f) };
                for (int tier = 0; tier < 3; tier++)
                {
                    QualitySettings.SetQualityLevel(tier, true);
                    budget.Apply(tier);
                    for (int i = 0; i < shots.Length; i++)
                    {
                        warden.SetPositionAndRotation(shots[i].Item1, Quaternion.Euler(0, shots[i].Item2, 0));
                        cam.transform.localRotation = Quaternion.Euler(shots[i].Item3, 0, 0);
                        var rt = new RenderTexture(1280, 720, 24);
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                        tex.Apply();
                        File.WriteAllBytes(Path.Combine(dir, $"looktest_{QualitySettings.names[tier].ToLower()}_{i + 1}.png"), tex.EncodeToPNG());
                        cam.targetTexture = null;
                        RenderTexture.active = null;
                        Object.DestroyImmediate(rt);
                        Object.DestroyImmediate(tex);
                    }
                }
                Debug.Log("[Sanatorium] captured to " + dir);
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
                MapContent.Register();
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
