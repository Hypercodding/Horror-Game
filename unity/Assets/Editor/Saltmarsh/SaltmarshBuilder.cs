using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// Saltmarsh Sanatorium, the first full map (owner: one great map first), built from data/maps/saltmarsh_slice.yaml:
    /// the shell (SaltmarshGeometry), doors, barred windows on the marsh at night, lamps by each room's light level, the
    /// scanned props dressing each room for what it was, the player, the Matron driven by the sim, sound, and the bake.
    /// The case itself (clues, the case board, binding, escape) is presentation over the sim (SaltmarshCase).
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.Saltmarsh.SaltmarshBuilder.BuildFromCommandLine
    /// </summary>
    public static class SaltmarshBuilder
    {
        public const string MapId = "map.saltmarsh_slice";
        public const string Folder = "Assets/Maps/Saltmarsh";
        public const string ScenePath = Folder + "/Saltmarsh.unity";
        private const string Kit = "Assets/Art/Environment/";

        private static Transform _root;
        private static readonly List<GameObject> Static = new List<GameObject>();
        private static readonly List<Vector3> Probes = new List<Vector3>();
        private static WorldMap _map;

        [MenuItem("Hollow Laws/Maps/Build Saltmarsh Sanatorium")]
        public static void Build()
        {
            KitMaterials.Ensure();
            Static.Clear();
            Probes.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Saltmarsh").transform;
            var content = SimContent.Load();
            _map = new WorldMap(content.Maps[MapId]);

            var shell = SaltmarshGeometry.Build(_map, _root);
            Static.AddRange(shell.Static);
            foreach (var d in shell.Doors) Door(d);
            foreach (var w in shell.Windows) Window(w);
            foreach (var v in shell.Vents) Vent(v.pos, v.yaw);
            foreach (var room in _map.Rooms) { Lights(room); Dress(room); ProbesFor(room); }

            var runner = new GameObject("Sim").AddComponent<SimRunner>();
            runner.Configure(MapId, new string[0], 1, 0, 0UL, "director.default");     // seed 0: a new case every match
            var entity = Matron(runner);
            var (warden, torch) = DarkCorridorBuilder.BuildPlayer();
            var entry = _map.Entry;
            warden.transform.SetPositionAndRotation(new Vector3(entry.X + 2f, 0.05f, entry.Y + entry.D / 2f), Quaternion.Euler(0, 90f, 0));
            SaltmarshCase.Wire(runner, warden, entity, torch, _map, _root);
            torch.intensity = 20f; torch.range = 24f; torch.spotAngle = 52f; torch.innerSpotAngle = 24f;   // the ward's hero torch
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = new[] { torch };
            budget.fogCards = new GameObject[0];
            budget.beams = new GameObject[0];
            SaltmarshSound.Wire(_map, _root, warden, entity, runner);
            Atmosphere();
            Bake.Probes(_root, Probes);

            foreach (var go in Static)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.Lightmaps;
            }
            Directory.CreateDirectory(Folder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Saltmarsh] built {ScenePath}: {_map.Rooms.Count} rooms, {shell.Doors.Count} doors, {shell.Windows.Count} windows, {Static.Count} static pieces");
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Sim (x east, y north, floor) to Unity.</summary>
        internal static Vector3 U(float x, float y, int floor, float up = 0f) => new Vector3(x, floor * SaltmarshGeometry.FloorH + up, y);

        internal static GameObject Kitted(string model, Vector3 pos, float yaw, Transform parent = null, bool isStatic = true, bool collider = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + model + ".fbx") ?? throw new FileNotFoundException("kit model missing: " + model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent ?? _root);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (collider)
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.name.EndsWith("_LOD0") || !mf.name.Contains("_LOD"))
                        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (isStatic) Static.Add(go);
            return go;
        }

        internal static GameObject Prop(string name, Room room, float x, float y, float yaw, bool collider = true, float up = 0f)
        {
            var go = PropKit.Place(name, U(x, y, room.Floor, up), yaw, _root, collider);
            Static.Add(go);
            return go;
        }

        internal static Light MakeLight(string name, Vector3 pos, LightType type, Color color, float intensity, float range)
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

        private static GameObject Bulb(Vector3 pos, Color color, float strength)
        {
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "Bulb";
            bulb.transform.SetParent(_root, false);
            bulb.transform.position = pos;
            bulb.transform.localScale = Vector3.one * 0.09f;
            bulb.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_Bulb_" + ColorUtility.ToHtmlStringRGB(color), color, strength);
            Static.Add(bulb);
            return bulb;
        }

        // ---------------------------------------------------------------- doors, windows, vents

        private static readonly HashSet<string> AjarDoors = new HashSet<string> { "door.bay_rotunda", "door.upper_solarium" };

        private static void Door(SaltmarshGeometry.DoorSpot d)
        {
            var frame = Kitted("SM_DoorFrame", d.Pos, d.Yaw);
            frame.name = "Door_" + d.Id.Replace("door.", "");
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(frame.transform, false);
            hinge.localPosition = new Vector3(0.49f, 0, 0);
            var door = hinge.gameObject.AddComponent<DoorView>();
            float open = AjarDoors.Contains(d.Id) ? 28f : 0f;
            door.startAngle = open;
            door.openAngle = 100f;
            hinge.localRotation = Quaternion.Euler(0, open, 0);
            var leaf = Kitted("SM_DoorLeaf", Vector3.zero, 0f, hinge, isStatic: false, collider: false);
            leaf.transform.localPosition = Vector3.zero;
            leaf.transform.localRotation = Quaternion.identity;
            var box = leaf.AddComponent<BoxCollider>();
            box.center = new Vector3(-0.49f, 1.09f, 0f);
            box.size = new Vector3(0.98f, 2.18f, 0.07f);
            foreach (var r in leaf.GetComponentsInChildren<MeshRenderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            var doorTag = hinge.gameObject.AddComponent<SimDoorTag>();
            doorTag.doorId = d.Id;
        }

        private static void Window(SaltmarshGeometry.WindowSpot w)
        {
            var rot = Quaternion.Euler(0, w.Yaw, 0);
            // the kit's bars are made for its 2 m window module: centred in our 1 m opening, sill at 1 m
            var bars = Kitted("SM_WindowBars", w.Pos, w.Yaw + 180f, collider: false);
            bars.name = "WindowBars";
            Vector3 outside = w.Pos + Vector3.up * 1.8f + rot * Vector3.forward * 0.9f;
            var night = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(night.GetComponent<Collider>());
            night.name = "NightBeyondWindow";
            night.transform.SetParent(_root, false);
            night.transform.SetPositionAndRotation(outside, Quaternion.Euler(0, w.Yaw, 0));
            night.transform.localScale = new Vector3(1.4f, 1.9f, 1f);
            night.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_NightSky_Marsh", new Color(0.16f, 0.27f, 0.3f), 0.8f);
            Static.Add(night);
            var moon = MakeLight("Moonlight", outside - rot * Vector3.forward * 0.3f, LightType.Rectangle, new Color(0.5f, 0.72f, 0.69f), 1.4f, 14f);
            moon.transform.rotation = Quaternion.Euler(0, w.Yaw + 180f, 0);
            moon.areaSize = new Vector2(0.9f, 1.5f);
            moon.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void Vent(Vector3 pos, float yaw)
        {
            var grate = Kitted("SM_WindowBars", pos + Vector3.down * 0.8f, yaw, collider: false);
            grate.name = "ShaftGrate";
            grate.transform.localScale = new Vector3(0.8f, 0.55f, 1f);
            var dark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(dark.GetComponent<Collider>());
            dark.name = "ShaftDark";
            dark.transform.SetParent(_root, false);
            dark.transform.SetPositionAndRotation(pos + Vector3.up * 0.45f, Quaternion.Euler(0, yaw, 0));
            dark.transform.localScale = new Vector3(0.8f, 0.9f, 1f);
            dark.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_ShaftDark", Color.black, 0f);
            Static.Add(dark);
        }

        // ---------------------------------------------------------------- light

        private static readonly Color Sodium = new Color(0.79f, 0.5f, 0.17f), Tungsten = new Color(1f, 0.78f, 0.55f), HollowCyan = new Color(0.5f, 0.72f, 0.69f);

        /// <summary>Lamps by the room's light level: lit rooms two pendants, dim rooms one weak one, dark rooms none (your
        /// torch and the moon). A few lamps are failing (realtime, unshadowed, cheap) so light itself feels unsafe.</summary>
        private static void Lights(Room room)
        {
            float cx = room.X + room.W / 2f, cy = room.Y + room.D / 2f;
            int count = room.Def.Light == "lit" ? 2 : room.Def.Light == "dim" ? 1 : 0;
            bool along = room.W >= room.D;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (i + 1f) / (count + 1f);
                float x = along ? room.X + room.W * t : cx, y = along ? cy : room.Y + room.D * t;
                var pos = U(x, y, room.Floor, SaltmarshGeometry.WallH - 0.95f);
                Kitted("SM_LampPendant", pos, 0f, collider: false);
                var color = room.Id == "room.solarium" ? HollowCyan : room.Def.Kind == "corridor" || room.Def.Kind == "stairs" ? Sodium : Tungsten;
                bool failing = room.Id == "room.annexe_hall" || (room.Id == "room.ward_upper" && i == 0);   // 2 + the torch: within Low's 3 realtime lights
                var l = MakeLight(failing ? "FailingLamp" : "Lamp", pos + Vector3.down * 0.1f, LightType.Point, color, count == 2 ? 1.6f : 1.1f, 7f);
                var bulb = Bulb(pos + Vector3.down * 0.07f, color, 5f);
                if (failing)
                {
                    l.shadows = LightShadows.None;
                    l.lightmapBakeType = LightmapBakeType.Realtime;
                    var f = l.gameObject.AddComponent<FlickerLight>();
                    f.lamp = l;
                    f.bulb = bulb.GetComponent<MeshRenderer>();
                    f.buzz = l.gameObject.AddComponent<AudioSource>();
                    HollowLaws.Game.Audio.MatronAudio.Spatial(f.buzz, 1f, 10f);
                    f.buzzClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/amb_sodium_buzz.wav");
                }
                else l.lightmapBakeType = LightmapBakeType.Baked;
            }
            // a faint baked bounce under every ceiling, so upper walls and ceilings read as surfaces (never pure black)
            var fill = MakeLight("CeilingBounce", U(cx, cy, room.Floor, SaltmarshGeometry.WallH - 0.3f), LightType.Point, new Color(0.55f, 0.62f, 0.66f),
                room.Def.Light == "dark" ? 0.12f : 0.3f, Mathf.Max(room.W, room.D) * 0.7f);
            fill.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void ProbesFor(Room room)
        {
            for (float x = room.X + 1f; x < room.X + room.W; x += 2.5f)
                for (float y = room.Y + 1f; y < room.Y + room.D; y += 2.5f)
                    foreach (float h in new[] { 0.4f, 1.7f, 3.0f }) Probes.Add(U(x, y, room.Floor, h));
            var rp = new GameObject("Reflections_" + room.Id.Replace("room.", "")).AddComponent<ReflectionProbe>();
            rp.transform.SetParent(_root, false);
            rp.transform.position = U(room.X + room.W / 2f, room.Y + room.D / 2f, room.Floor, 1.7f);
            rp.mode = ReflectionProbeMode.Baked;
            rp.boxProjection = true;
            rp.size = new Vector3(room.W, SaltmarshGeometry.WallH, room.D);
            rp.resolution = 64;
            rp.hdr = false;                   // HDR bakes blew out to half-float max and washed rooms white on phones
        }

        // ---------------------------------------------------------------- dressing

        /// <summary>What each room was for, with the scanned props (Poly Haven CC0) and the kit. Props keep clear of doors.</summary>
        private static void Dress(Room room)
        {
            float x0 = room.X, y0 = room.Y, x1 = room.X + room.W, y1 = room.Y + room.D, cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f;
            void P(string n, float x, float y, float yaw, bool col = true) { if (ClearOfDoors(room, x, y)) Prop(n, room, x, y, yaw, col); }
            void K(string n, float x, float y, float yaw, bool col = true) { if (ClearOfDoors(room, x, y)) Kitted(n, U(x, y, room.Floor), yaw, collider: col); }
            switch (room.Id)
            {
                case "room.ambulance_bay":
                    K("SM_Gurney", x0 + 2.2f, y0 + 2.5f, 80f); K("SM_Gurney", x0 + 2.0f, y1 - 2.0f, 100f);
                    P("SM_Wheelchair", x1 - 2.5f, y0 + 1.6f, 200f); P("SM_TrashCanRusty", x0 + 0.8f, y1 - 0.7f, 10f);
                    P("SM_Suitcase01", x1 - 1.5f, y1 - 1.0f, 30f); P("SM_MedicalBox", x0 + 4.5f, y0 + 1.0f, -20f, false);
                    break;
                case "room.rotunda":
                    P("SM_OfficeDesk", 17f, 4.2f, 180f); P("SM_SchoolChair", 17f, 2.9f, 0f); P("SM_BinderClosed", 17.5f, 4.2f, 10f, false);
                    P("SM_SchoolChair", x0 + 1.2f, y1 - 1.5f, 120f); P("SM_SchoolChair", x0 + 1.4f, y1 - 2.6f, 75f); P("SM_SchoolChair", x1 - 2f, y1 - 1.2f, 200f);
                    P("SM_OfficePapers", cx + 1.5f, cy + 1.0f, 40f, false); P("SM_TrashCan", x1 - 0.8f, y0 + 0.8f, 0f);
                    Prop("SM_WallClock", room, cx, y1 - 0.12f, 180f, false, 2.5f);
                    break;
                case "room.ward_lower":
                case "room.ward_upper":
                    for (int i = 0; i < 4; i++) P("SM_BedFrame", x0 + 2.2f + i * 3.6f, y1 - 1.2f, 180f + (i % 2 == 0 ? 0f : 4f));
                    P("SM_SchoolChair", x0 + 4f, y1 - 2.8f, 160f); P("SM_MedicalBox", x0 + 9.5f, y1 - 2.6f, 15f, false);
                    P("SM_Wheelchair", x1 - 3f, y0 + 1.6f, room.Floor == 0 ? 250f : 30f); P("SM_MetalStool", x0 + 6.5f, y0 + 2f, 0f);
                    if (room.Floor == 1) P("SM_Clipboard", x0 + 11f, y1 - 2.6f, 60f, false);
                    break;
                case "room.linen_store":
                    P("SM_PaintedCabinet", x0 + 1.0f, y0 + 0.5f, 0f); P("SM_PaintedCabinet", x1 - 1.0f, y1 - 0.5f, 180f);
                    P("SM_Suitcase02", x0 + 3f, y1 - 0.8f, 70f); P("SM_TrashCan", x1 - 0.7f, y0 + 0.7f, 20f);
                    break;
                case "room.annexe_hall":
                    K("SM_Gurney", x0 + 4f, y1 - 1.2f, 2f); P("SM_Wheelchair", x1 - 4f, y0 + 1.2f, 160f); P("SM_OfficePapers", cx, cy, 15f, false);
                    break;
                case "room.hydro_baths":
                    K("SM_Gurney", x0 + 2.5f, y0 + 4f, 90f); P("SM_MetalStool", x1 - 1.5f, y0 + 6f, 0f); P("SM_MedicalBox", x0 + 1.2f, y1 - 1.2f, 40f, false);
                    for (int i = 0; i < 3; i++) K("SM_Radiator", x1 - 0.3f, y0 + 3f + i * 4f, -90f);
                    break;
                case "room.boiler":
                    Boiler(room, cx, cy);
                    for (int i = 0; i < 4; i++) Kitted("SM_Pipe2m", U(x0 + 1f + i * 2f, y1 - 0.4f, room.Floor, SaltmarshGeometry.WallH - 0.5f), 0f, collider: false);
                    P("SM_MetalStool", x0 + 1.5f, y0 + 2f, 30f); P("SM_TrashCanRusty", x1 - 1f, y0 + 1f, 0f);
                    break;
                case "room.morgue":
                    K("SM_Gurney", x0 + 2.5f, cy - 1.2f, 90f); K("SM_Gurney", x0 + 2.5f, cy + 1.4f, 92f);
                    P("SM_PaintedCabinet", x1 - 0.5f, cy, -90f); P("SM_MedicalBox", x1 - 2.2f, y0 + 1f, 0f, false);
                    break;
                case "room.matron_office":
                    P("SM_OfficeDesk", 45f, 3.0f, 180f); P("SM_SchoolChair", 45f, 4.3f, 180f); P("SM_PaintedCabinet", x1 - 0.5f, 6.2f, -90f);
                    P("SM_Clipboard", 44.4f, 3.0f, 0f, false); P("SM_BinderOpen", 45.6f, 2.9f, 0f, false);
                    Prop("SM_WallClock", room, 45f, y0 + 0.12f, 0f, false, 2.5f);
                    break;
                case "room.solarium":
                    for (int i = 0; i < 3; i++) P("SM_Wheelchair", x0 + 3f + i * 4f, y1 - 1.6f, 180f + i * 12f);
                    P("SM_SchoolChair", cx - 1f, cy, 45f); P("SM_Suitcase01", x1 - 1.2f, y0 + 1f, 100f);
                    break;
            }
        }

        private static bool ClearOfDoors(Room room, float x, float y) =>
            _map.Doors.Where(d => d.A == room || d.B == room).All(d => Vector2.Distance(new Vector2(d.Def.Pos[0], d.Def.Pos[1]), new Vector2(x, y)) > 1.8f);

        /// <summary>The boiler: a riveted tank on legs, rust over green enamel (built here; no CC0 boiler exists).</summary>
        private static void Boiler(Room room, float cx, float cy)
        {
            var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tank.name = "Boiler";
            tank.transform.SetParent(_root, false);
            tank.transform.position = U(cx, cy + 1f, room.Floor, 1.5f);
            tank.transform.localScale = new Vector3(2.2f, 1.5f, 2.2f);
            tank.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(KitMaterials.MaterialFolder + "/M_Rust.mat");
            Static.Add(tank);
        }

        // ---------------------------------------------------------------- the Matron and the air

        private static GameObject Matron(SimRunner runner)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatronSetup.PrefabPath);
            var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _root);
            var lair = _map.Rooms.First(r => r.Def.LairCandidate);
            m.transform.position = U(lair.X + lair.W / 2f, lair.Y + lair.D / 2f, lair.Floor);
            m.GetComponent<MatronView>().runner = runner;
            m.AddComponent<MatronDoors>();
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return m;
        }

        /// <summary>The ward's D-12 grade (SanatoriumBuilder), with chromatic aberration ready for the capture.</summary>
        private static void Atmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.024f, 0.026f);
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.042f);
            RenderSettings.fogDensity = 0.05f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            string profilePath = Folder + "/SaltmarshVolume.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var adj = profile.Add<ColorAdjustments>(true); adj.postExposure.Override(1.3f); adj.saturation.Override(-10f); adj.contrast.Override(8f);
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.42f, 0.62f, 0.6f));
            split.highlights.Override(new Color(0.9f, 0.68f, 0.42f));
            split.balance.Override(-15f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.18f); grain.response.Override(0.8f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f); bloom.highQualityFiltering.Override(false);
            var ca = profile.Add<ChromaticAberration>(true); ca.intensity.Override(0f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("PostVolume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---------------------------------------------------------------- bake

        private static class Bake
        {
            public static void Probes(Transform root, List<Vector3> points)
            {
                var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
                g.transform.SetParent(root, false);
                g.probePositions = points.ToArray();
            }

            public static void Run()
            {
                var settings = new LightingSettings
                {
                    lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                    bakedGI = true,
                    realtimeGI = false,
                    lightmapResolution = 14f,
                    lightmapMaxSize = 2048,
                    directionalityMode = LightmapsMode.NonDirectional,
                    maxBounces = 3,
                    directSampleCount = 24,
                    indirectSampleCount = 160,
                    filteringMode = LightingSettings.FilterMode.Auto,
                    ao = true,
                    aoMaxDistance = 0.8f,
                    aoExponentIndirect = 1.2f,
                    aoExponentDirect = 0.3f,
                };
                string path = Folder + "/SaltmarshLighting.lighting";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(settings, path);
                Lightmapping.lightingSettings = settings;
                if (!Lightmapping.Bake()) throw new System.InvalidOperationException("lightmap bake failed");
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                Debug.Log("[Saltmarsh] lighting baked");
            }
        }

        /// <summary>Plan views of both floors and a few eye-level views to reports/screens/saltmarsh_*.png (GPU needed).</summary>
        public static void CaptureFromCommandLine()
        {
            int code = 0;
            try
            {
                EditorSceneManager.OpenScene(ScenePath);
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "screens"));
                var cam = new GameObject("CaptureCam").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
                RenderSettings.fog = false;
                RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);       // plan views: flat light, geometry only
                void Shot(string name, int w, int h)
                {
                    var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, $"saltmarsh_{name}.png"), tex.EncodeToPNG());
                    cam.targetTexture = null; RenderTexture.active = null;
                }
                cam.orthographic = true;
                cam.orthographicSize = 20f;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 6f;
                foreach (int f in new[] { 0, 1 })
                {
                    cam.transform.SetPositionAndRotation(new Vector3(24f, f * 4f + 3.45f, 18f), Quaternion.Euler(90, 0, 0));
                    Shot("plan_f" + f, 1600, 1600);
                }
                cam.orthographic = false;
                cam.fieldOfView = 70f;
                cam.farClipPlane = 60f;
                foreach (var (name, pos, look) in new[] {
                    ("bay", new Vector3(2f, 1.6f, 5f), new Vector3(12f, 1.5f, 5f)),
                    ("rotunda", new Vector3(11.5f, 1.6f, 2f), new Vector3(20f, 1.4f, 10f)),
                    ("ward", new Vector3(25f, 1.6f, 1.5f), new Vector3(38f, 1.2f, 8f)),
                    ("stair", new Vector3(43.5f, 1.6f, 2.5f), new Vector3(41f, 2.5f, 9f)) })
                {
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    Shot(name, 1280, 720);
                }
                Debug.Log("[Saltmarsh] captured to " + dir);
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
                if (!System.Environment.GetCommandLineArgs().Contains("-nobake")) Bake.Run();
                MapContent.Register();
            }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
