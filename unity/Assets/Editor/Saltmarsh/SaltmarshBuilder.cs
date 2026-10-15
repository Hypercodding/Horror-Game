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
            _roomLights.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Saltmarsh").transform;
            var content = SimContent.Load();
            _map = new WorldMap(content.Maps[MapId]);

            var shell = SaltmarshGeometry.Build(_map, _root);
            Static.AddRange(shell.Static);
            SaltmarshTrim.Build(_map, shell, _root, Static);
            foreach (var d in shell.Doors) Door(d);
            foreach (var w in shell.Windows) Window(w);
            foreach (var v in shell.Vents) Vent(v.pos, v.yaw);
            SaltmarshDressing.BeginBuild();
            foreach (var room in _map.Rooms) { Lights(room); SaltmarshDressing.Dress(room, _map, shell, _root, Static); ProbesFor(room); }
            int cleared = SaltmarshDressing.KeepDoorwaysClear(_map, _root, Static);
            Debug.Log($"[Saltmarsh] settled {SaltmarshDressing.Settle()} props onto what they stand on");
            Debug.Log($"[Saltmarsh] doorways kept clear: {cleared} props removed");

            var runner = new GameObject("Sim").AddComponent<SimRunner>();
            runner.Configure(MapId, new string[0], 1, 0, 0UL, "director.default");     // seed 0: a new case every match
            var entity = Matron(runner);
            var (warden, torch) = DarkCorridorBuilder.BuildPlayer();
            var entry = _map.Entry;
            warden.transform.SetPositionAndRotation(new Vector3(entry.X + 2f, 0.05f, entry.Y + entry.D / 2f), Quaternion.Euler(0, 90f, 0));
            SaltmarshCase.Wire(runner, warden, entity, torch, _map, _root);
            foreach (var rl in _roomLights) rl.runner = runner;
            SaltmarshIncidents.Wire(runner, warden, _root);
            SaltmarshCounters.Build(_map, _root, runner, warden.transform);
            ExportObstacles();
            torch.intensity = 20f; torch.range = 24f; torch.spotAngle = 52f; torch.innerSpotAngle = 24f;   // the ward's hero torch
            var nearDim = torch.GetComponent<HollowLaws.Game.Presentation.TorchNearDim>();
            if (nearDim == null) nearDim = torch.gameObject.AddComponent<HollowLaws.Game.Presentation.TorchNearDim>();
            nearDim.fullAtM = 4f;
            var budget = new GameObject("TierLightBudget").AddComponent<TierLightBudget>();
            budget.flashlights = new[] { torch };
            var team = new GameObject("Teammates").AddComponent<TeammateView>();    // the night shift (AI wardens), when any come
            team.transform.SetParent(_root, false);
            team.runner = runner; team.lightBudget = budget;
            team.standInMaterial = Mat("M_WardenStandIn", new Color(0.16f, 0.18f, 0.16f), 0.2f);
            team.model = AssetDatabase.LoadAssetAtPath<GameObject>(HollowLaws.EditorTools.WardenSetup.PrefabPath);   // null: stand-ins
            // no clones: the warden, the woman and the older man, each their own body (where the models exist)
            team.models = HollowLaws.EditorTools.WardenSetup.Variants.Select(v => AssetDatabase.LoadAssetAtPath<GameObject>(HollowLaws.EditorTools.WardenSetup.PrefabFor(v)))
                .Where(g => g != null).ToArray();
            team.torchModel = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "SM_HandTorch.fbx");
            team.steps = Enumerable.Range(0, 6).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Art/Audio/sfx_step_tile_{i}.wav")).Where(c => c != null).ToArray();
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

        private static Material Mat(string name, Color color, float smooth)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// The furniture's footprints for the sim (data/obstacles/saltmarsh_slice.yaml): everything solid standing on a
        /// floor between ankle and chest height, one box per placed thing. Walkers (teammates, the Matron) steer round
        /// them (RoomNav). Walls, floors, doors and the stair are the room graph's business and are left out.
        /// </summary>
        private static void ExportObstacles()
        {
            Physics.SyncTransforms();
            var skip = new[] { "Walls_", "Shell_", "WardStair", "Door_", "SM_Wall", "SM_Floor", "SM_Ceiling", "SM_DoorFrame", "Grime_", "Window", "Vent" };
            var boxes = new List<string>();
            foreach (Transform child in _root)
            {
                var parts = child.name == "Counters" ? child.Cast<Transform>().ToArray() : new[] { child };
                foreach (var t in parts)
                {
                    if (skip.Any(k => t.name.StartsWith(k, System.StringComparison.Ordinal))) continue;
                    var cols = t.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
                    if (cols.Length == 0) continue;
                    var b = cols[0].bounds;
                    foreach (var c in cols) b.Encapsulate(c.bounds);
                    int floor = Mathf.RoundToInt(b.min.y / SaltmarshGeometry.FloorH);
                    float y0 = floor * SaltmarshGeometry.FloorH;
                    if (b.max.y < y0 + 0.12f || b.min.y > y0 + 1.4f) continue;              // overhead or flat on the floor
                    if (b.size.x < 0.12f || b.size.z < 0.12f) continue;                      // a bottle, a cup
                    if (Mathf.Max(b.size.x, b.size.z) > 5f && Mathf.Min(b.size.x, b.size.z) < 0.4f) continue;   // wall-like
                    boxes.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  - [{0}, {1:0.00}, {2:0.00}, {3:0.00}, {4:0.00}]   # {5}",
                        floor, b.min.x, b.min.z, b.max.x, b.max.z, t.name));
                }
            }
            // the hub's piers are part of the wall mesh (skipped above): add them, or walkers pass through pillars
            foreach (var hub in _map.Rooms.Where(r => r.Def.Kind == "hub"))
                foreach (var (fx, fy) in new[] { (0.25f, 0.25f), (0.75f, 0.25f), (0.25f, 0.75f), (0.75f, 0.75f) })
                {
                    float x = hub.X + hub.W * fx, y = hub.Y + hub.D * fy;
                    boxes.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  - [{0}, {1:0.00}, {2:0.00}, {3:0.00}, {4:0.00}]   # pier ({5})",
                        hub.Floor, x - 0.3f, y - 0.3f, x + 0.3f, y + 0.3f, hub.Id));
                }
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data", "obstacles", "saltmarsh_slice.yaml"));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "# Generated by the Saltmarsh scene builder (SaltmarshBuilder.ExportObstacles). Do not edit by hand:\n"
                + "# rebuild the scene. Footprints [floor, x0, y0, x1, y1] in sim metres of everything standing in the rooms.\n"
                + "id: obstacles.saltmarsh_slice\nmap: " + MapId + "\nboxes:\n" + string.Join("\n", boxes) + "\n");
            Debug.Log($"[Saltmarsh] obstacles: {boxes.Count} footprints -> {path}");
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
            bulb.transform.localScale = new Vector3(0.062f, 0.088f, 0.062f);      // a pear of glass, not a ball
            bulb.GetComponent<MeshRenderer>().sharedMaterial = Emissive("M_Bulb_" + ColorUtility.ToHtmlStringRGB(color), color, strength);
            Static.Add(bulb);
            return bulb;
        }

        /// <summary>A lit lantern's flame: a small warm baked light (lightmaps and probes only, never realtime) and its glow card.</summary>
        internal static void LanternLight(Vector3 flame)
        {
            var amber = new Color(0.91f, 0.64f, 0.24f);
            var l = MakeLight("LanternLight", flame, LightType.Point, amber, 0.4f, 2.5f);      // a small oil flame: a warm pool, the room stays dark
            l.lightmapBakeType = LightmapBakeType.Baked;
            Halo(flame, amber, 0.22f);
        }

        /// <summary>The soft glow round a bare bulb (an additive card that faces you). Presentation; no light, no cost.</summary>
        private static Renderer Halo(Vector3 pos, Color color, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "BulbHalo";
            q.transform.SetParent(_root, false);
            q.transform.position = pos;
            q.transform.localScale = Vector3.one * size;
            q.AddComponent<Billboard>();
            var r = q.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            string key = "M_BulbHalo_" + ColorUtility.ToHtmlStringRGB(color);
            string path = KitMaterials.MaterialFolder + "/" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/T_BulbHalo_A.png"));
            m.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.55f));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);                         // transparent, additive
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(m);
            r.sharedMaterial = m;
            return r;
        }

        private static Material NightView(string tex)
        {
            string path = KitMaterials.MaterialFolder + "/M_" + tex.Replace("T_", "").Replace("_A", "") + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Textures/" + tex + ".png"));
            m.SetColor("_BaseColor", new Color(1.7f, 1.8f, 2.0f));        // the night outside reads through the glass, faint, never a black panel
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GlassGrime(string tex)
        {
            string path = KitMaterials.MaterialFolder + "/M_" + tex.Replace("T_", "").Replace("_A", "") + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Textures/" + tex + ".png"));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.85f);                             // the glass still catches your torch
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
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
            // the real night outside (CC0 Poly Haven sky over dark fields, tools/hl/night_window.py), each window its own slice
            // of it, the first floor looking down over more ground; dirty glass in front (owner: flat blue panels looked fake)
            var nr = night.GetComponent<MeshRenderer>();
            nr.sharedMaterial = NightView(w.Floor > 0 ? "T_NightMarsh_Upper_A" : "T_NightMarsh_A");
            var mpb = new MaterialPropertyBlock();
            float slice = Mathf.Repeat(w.Pos.x * 0.137f + w.Pos.z * 0.071f, 1f) * 0.6f;
            mpb.SetVector("_BaseMap_ST", new Vector4(0.37f, 0.9f, slice, 0.05f));
            nr.SetPropertyBlock(mpb);
            nr.shadowCastingMode = ShadowCastingMode.Off;
            Static.Add(night);
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(glass.GetComponent<Collider>());
            glass.name = "WindowGlass";
            glass.transform.SetParent(_root, false);
            glass.transform.SetPositionAndRotation(w.Pos + Vector3.up * 1.8f + rot * Vector3.forward * 0.02f, Quaternion.Euler(0, w.Yaw, 0));
            glass.transform.localScale = new Vector3(1.0f, 1.6f, 1f);
            var gr = glass.GetComponent<MeshRenderer>();
            gr.sharedMaterial = GlassGrime(Mathf.Repeat(w.Pos.x * 0.31f + w.Pos.z * 0.17f, 1f) < 0.2f ? "T_WindowGrime_Cracked_A" : "T_WindowGrime_A");
            gr.shadowCastingMode = ShadowCastingMode.Off;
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
            var view = new GameObject("RoomLights_" + room.Id.Replace("room.", "")).AddComponent<RoomLights>();
            view.transform.SetParent(_root, false);
            view.roomId = room.Id;
            view.bounds = new Bounds(U(room.X + room.W / 2f, room.Y + room.D / 2f, room.Floor, SaltmarshGeometry.WallH / 2f), new Vector3(room.W, SaltmarshGeometry.WallH, room.D));
            _roomLights.Add(view);
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : (i + 1f) / (count + 1f);
                float x = along ? room.X + room.W * t : cx, y = along ? cy : room.Y + room.D * t;
                var pos = U(x, y, room.Floor, SaltmarshGeometry.WallH - 0.95f);
                Kitted("SM_LampPendant", pos, 0f, collider: false);
                var color = room.Id == "room.solarium" ? HollowCyan : room.Def.Kind == "corridor" || room.Def.Kind == "stairs" ? Sodium : Tungsten;
                bool failing = room.Id == "room.annexe_hall" || (room.Id == "room.ward_upper" && i == 0);   // 2 + the torch: within Low's 3 realtime lights
                var l = MakeLight(failing ? "FailingLamp" : "Lamp", pos + Vector3.down * 0.1f, LightType.Point, color, count == 2 ? 1.6f : 1.1f, 7f);
                // a pear-shaped bulb up inside the shade's mouth, and the glow it throws into the dusty air round it
                var bulb = Bulb(pos + Vector3.up * 0.035f, color, 6f);
                view.bulbs.Add(bulb.GetComponent<MeshRenderer>());
                var halo = Halo(pos + Vector3.down * 0.02f, color, count == 2 ? 0.75f : 0.6f);
                view.halos.Add(halo);
                if (failing)
                {
                    l.shadows = LightShadows.None;
                    l.lightmapBakeType = LightmapBakeType.Realtime;
                    var f = l.gameObject.AddComponent<FlickerLight>();
                    f.lamp = l;
                    f.bulb = bulb.GetComponent<MeshRenderer>();
                    f.halo = halo;
                    f.buzz = l.gameObject.AddComponent<AudioSource>();
                    HollowLaws.Game.Audio.MatronAudio.Spatial(f.buzz, 1f, 10f);
                    f.buzzClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/amb_sodium_buzz.wav");
                }
                else l.lightmapBakeType = LightmapBakeType.Baked;
                if (failing) view.lamps.Add(l);
            }
            // the dark when its lights die: a local volume over the room that drops the exposure while you are inside
            var vol = new GameObject("Darkness").AddComponent<Volume>();
            vol.transform.SetParent(view.transform, false);
            vol.transform.position = U(room.X + room.W / 2f, room.Y + room.D / 2f, room.Floor, SaltmarshGeometry.WallH / 2f);
            vol.isGlobal = false;
            vol.priority = 10f;
            vol.blendDistance = 0.8f;
            vol.sharedProfile = DarkProfile();
            vol.weight = 0f;
            var box = vol.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(room.W, SaltmarshGeometry.WallH, room.D);
            view.darkness = vol;
            // a faint baked bounce under every ceiling, so upper walls and ceilings read as surfaces (never pure black)
            var fill = MakeLight("CeilingBounce", U(cx, cy, room.Floor, SaltmarshGeometry.WallH - 0.3f), LightType.Point, new Color(0.55f, 0.62f, 0.66f),
                room.Def.Light == "dark" ? 0.12f : 0.3f, Mathf.Max(room.W, room.D) * 0.7f);
            fill.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static readonly List<RoomLights> _roomLights = new List<RoomLights>();

        private static VolumeProfile DarkProfile()
        {
            string path = Folder + "/RoomDarkVolume.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var adj = p.Add<ColorAdjustments>(true); adj.postExposure.Override(-1.9f); adj.saturation.Override(-25f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            return p;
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
                    ("stair", new Vector3(43.5f, 1.6f, 2.5f), new Vector3(41f, 2.5f, 9f)),
                    ("wardbeds", new Vector3(27f, 1.6f, 5f), new Vector3(30f, 0.6f, 9f)),
                    ("baths", new Vector3(8.5f, 1.6f, 15f), new Vector3(3f, 0.6f, 22f)),
                    ("linen", new Vector3(31f, 1.6f, 15f), new Vector3(25f, 1f, 11f)) })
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
