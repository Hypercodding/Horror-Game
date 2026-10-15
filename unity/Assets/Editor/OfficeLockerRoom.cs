using System.Linq;
using HollowLaws.Game.Office;
using HollowLaws.Game.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// The staff locker room next to the office (the Warden Room screen and the lobby portraits): a 6 x 6 m room from the
    /// same Blender kit, steel lockers and a bench along the back wall, shelves, boots, a caged sconce, a door ajar to a
    /// lit corridor on the right, and a failing fluorescent tube over the spot where the Warden stands. Built 30 m from the
    /// office (walls all round: no light leaks either way), baked with the office. Editor script only (CLAUDE.md rule 1).
    /// </summary>
    public static class OfficeLockerRoom
    {
        public delegate AudioSource SourceMaker(string name, Vector3 pos, string clip, float volume, bool loop, bool spatial, float min, float max);

        public static readonly Vector3 Origin = new Vector3(30f, 0f, 0f);
        private const float H = OfficeBuilder.Height;

        private static Vector3 At(float x, float y, float z) => Origin + new Vector3(x, y, z);

        private static GameObject Kit(string model, float x, float y, float z, float yaw, bool collider = false, bool isStatic = true) =>
            OfficeBuilder.Place(model, At(x, y, z), yaw, null, isStatic, collider);

        private static GameObject Prop(string model, float x, float y, float z, float yaw)
        {
            var go = PropKit.Place(model, At(x, y, z), yaw, OfficeBuilder._root, collider: false);
            OfficeBuilder.Static.Add(go);
            return go;
        }

        /// <summary>Slide a piece along Z so its back touches the back wall's face.</summary>
        private static void AgainstBack(GameObject go, float faceZ)
        {
            var b = OfficeBuilder.Bounds(go);
            go.transform.position += new Vector3(0f, 0f, faceZ - 0.015f - b.max.z);
        }

        public static WardenStage Build(SourceMaker src)
        {
            var room = new GameObject("LockerRoom").transform;
            room.SetParent(OfficeBuilder._root, false);

            // shell: x -3..3, z 0..6; a door to the corridor at the back right
            foreach (float x in new[] { -2f, 0f, 2f })
                foreach (float z in new[] { 1f, 3f, 5f })
                {
                    Kit("SM_Floor2m", x, -0.1f, z, 0f, collider: true);
                    Kit("SM_Ceiling2m", x, H, z, 0f);
                }
            GameObject back = null;
            foreach (float x in new[] { -2f, 0f, 2f })
            {
                var w = Kit("SM_WallStraight2m", x, 0, 6, 0f, collider: true);
                if (x == 0f) back = w;
                Kit("SM_WallStraight2m", x, 0, 0, 180f, collider: true);
            }
            foreach (float z in new[] { 1f, 3f, 5f }) Kit("SM_WallStraight2m", -3, 0, z, -90f, collider: true);
            Kit("SM_WallStraight2m", 3, 0, 1, 90f, collider: true);
            Kit("SM_WallStraight2m", 3, 0, 3, 90f, collider: true);
            Kit("SM_WallDoor2m", 3, 0, 5, 90f, collider: true);
            float face = OfficeBuilder.Bounds(back).min.z;

            // the door, ajar, and a stub of corridor behind it with its own lamp
            var frame = Kit("SM_DoorFrame", 3, 0, 5, 90f, collider: true);
            var hinge = new GameObject("DoorHinge").transform;
            hinge.SetParent(frame.transform, false);
            hinge.localPosition = new Vector3(0.49f, 0, 0f);
            hinge.localRotation = Quaternion.Euler(0, 58f, 0);
            var leaf = OfficeBuilder.Place("SM_DoorLeaf", Vector3.zero, 0f, hinge, isStatic: true, collider: false);
            leaf.transform.localPosition = Vector3.zero;
            leaf.transform.localRotation = Quaternion.identity;
            Kit("SM_Floor2m", 4, -0.1f, 5, 0f);
            Kit("SM_Ceiling2m", 4, H, 5, 0f);
            Kit("SM_WallStraight2m", 5, 0, 5, 90f);
            Kit("SM_WallStraight2m", 4, 0, 4, 180f);
            Kit("SM_WallStraight2m", 4, 0, 6, 0f);
            var corridor = OfficeBuilder.Light("CorridorLamp", At(4.3f, 3.0f, 5f), LightType.Point, new Color(1f, 0.7f, 0.42f), 1.6f, 4.5f);
            corridor.shadows = LightShadows.None;
            corridor.lightmapBakeType = LightmapBakeType.Baked;

            // lockers and a bench along the back wall, shelves on the left, odds and ends
            var l1 = Kit("SM_Wardrobe", -2.15f, 0, 5.6f, 0f, collider: true);
            AgainstBack(l1, face);
            var l1b = OfficeBuilder.Bounds(l1);
            var l2 = Kit("SM_Wardrobe", 0, 0, 5.6f, 0f, collider: true);
            var l2b = OfficeBuilder.Bounds(l2);
            l2.transform.position += new Vector3(l1b.max.x + 0.04f - l2b.min.x, 0f, 0f);
            AgainstBack(l2, face);
            Debug.Log($"[Office] lockers {l1b.size} at {l1b.center - Origin}");
            var shelves = Prop("SM_SteelShelves", 1.7f, 0, 5.6f, 0f);
            AgainstBack(shelves, face);
            var bench = Prop("SM_WoodBench", -1.2f, 0, 4.75f, 0f);
            Prop("SM_RubberBoots", -0.35f, 0, 4.95f, 18f);
            Prop("SM_Bucket", 2.35f, 0, 3.9f, 0f);
            Prop("SM_CardboardBox", -2.55f, 0, 2.4f, 12f);
            Prop("SM_MetalStool", 1.9f, 0, 2.2f, 30f);
            Kit("SM_Radiator", -2.75f, 0, 3.2f, -90f);
            foreach (float z in new[] { 1f, 3f, 5f }) Kit("SM_Pipe2m", -2.6f, H - 0.25f, z, 90f);
            Debug.Log($"[Office] bench {OfficeBuilder.Bounds(bench).size}, shelves {OfficeBuilder.Bounds(shelves).size}");

            // light: the caged sconce over the bench (warm, baked), the tube over the Warden (cold, the shadow), the corridor's rim
            var sconce = Prop("SM_CagedSconce", 0.8f, 2.25f, face - 0.203f, 0f);
            var sconceLight = OfficeBuilder.Light("Sconce", At(0.8f, 2.15f, face - 0.35f), LightType.Point, new Color(1f, 0.66f, 0.36f), 1.6f, 4.5f);
            sconceLight.shadows = LightShadows.None;
            sconceLight.lightmapBakeType = LightmapBakeType.Baked;
            // (the tube itself hangs above the camera, out of frame: only its light is seen)
            var key = OfficeBuilder.Light("Tube", At(0f, H - 0.3f, 3.15f), LightType.Spot, new Color(0.82f, 0.93f, 0.9f), 8f, 7f);
            key.transform.rotation = Quaternion.LookRotation(At(0f, 1.2f, 4.0f) - key.transform.position);   // from just in front: the face lit, the feet darker
            key.spotAngle = 120f;
            key.innerSpotAngle = 35f;
            key.lightmapBakeType = LightmapBakeType.Mixed;
            key.shadowNearPlane = 0.1f;
            var so = new SerializedObject(key.GetUniversalAdditionalLightData());
            so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            so.ApplyModifiedPropertiesWithoutUndo();
            var rim = OfficeBuilder.Light("CorridorRim", At(2.7f, 2.3f, 5.3f), LightType.Spot, new Color(1f, 0.74f, 0.48f), 6f, 6.5f);
            rim.transform.rotation = Quaternion.LookRotation(At(0f, 1.25f, 4.0f) - rim.transform.position);
            // a soft warm fill from the room (baked: reaches the Warden through the light probes, free on every tier)
            var fill = OfficeBuilder.Light("Fill", At(0.6f, 1.7f, 1.4f), LightType.Point, new Color(1f, 0.8f, 0.6f), 0.9f, 5f);
            fill.shadows = LightShadows.None;
            fill.lightmapBakeType = LightmapBakeType.Baked;
            rim.spotAngle = 44f; rim.innerSpotAngle = 18f;
            rim.shadows = LightShadows.None;
            rim.lightmapBakeType = LightmapBakeType.Realtime;               // only the Warden needs it: the corridor lamp bakes the room

            // the stand: the turntable faces the camera (the bodies face +Z)
            var stand = new GameObject("WardenStand").transform;
            stand.SetParent(room, false);
            stand.position = At(0f, 0f, 4.0f);
            stand.rotation = Quaternion.Euler(0f, 180f, 0f);
            var turntable = new GameObject("Turntable").transform;
            turntable.SetParent(stand, false);
            var blob = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(blob.GetComponent<Collider>());
            blob.name = "ContactShadow";
            blob.transform.SetParent(stand, false);
            blob.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            blob.transform.localScale = new Vector3(1.1f, 0.8f, 1f);
            var blobRenderer = blob.GetComponent<MeshRenderer>();
            blobRenderer.sharedMaterial = ShadowMaterial();
            blobRenderer.shadowCastingMode = ShadowCastingMode.Off;
            blobRenderer.receiveShadows = false;

            var view = new GameObject("View_WardenRoom").transform;
            view.SetParent(room, false);
            view.position = At(0.3f, 1.22f, 0.45f);
            view.rotation = Quaternion.LookRotation(At(0f, 0.95f, 4.0f) - view.position);
            var portrait = new GameObject("PortraitCamera").AddComponent<Camera>();
            portrait.transform.SetParent(room, false);
            portrait.transform.position = At(0.12f, 1.52f, 2.4f);
            portrait.transform.rotation = Quaternion.LookRotation(At(0f, 1.47f, 4.0f) - portrait.transform.position);
            WardenStage.SetUpPortraitCamera(portrait);

            var stage = room.gameObject.AddComponent<WardenStage>();
            stage.models = WardenSetup.Variants.Select(v => AssetDatabase.LoadAssetAtPath<GameObject>(WardenSetup.PrefabFor(v))).ToArray();
            stage.turntable = turntable;
            stage.view = view;
            stage.portraitCamera = portrait;
            stage.key = key;
            stage.rim = rim;
            stage.contactShadow = blobRenderer;
            var flicker = room.gameObject.AddComponent<FlickerLight>();
            flicker.lamp = key;
            flicker.deadChance = 0.04f;
            flicker.gap = new Vector2(9f, 22f);
            flicker.buzz = src("TubeBuzz", At(0f, H - 0.3f, 3.3f), null, 0.7f, false, true, 0.8f, 7f);
            flicker.buzzClip = OfficeBuilder.Clip("amb_sodium_buzz");
            stage.flicker = flicker;
            stage.lockerSound = src("Lockers", At(-1.2f, 1.2f, 5.5f), null, 1f, false, true, 1f, 9f);
            stage.lockerOpen = OfficeBuilder.Clip("sfx_door_creak_open");
            stage.tubeBuzz = flicker.buzzClip;
            src("LockerHum", At(0f, H - 0.3f, 3.3f), "amb_sodium_buzz", 0.12f, true, true, 0.8f, 6f);
            src("LockerDrips", At(-2.4f, 2.8f, 4.5f), "amb_pipe_drips", 0.35f, true, true, 1f, 7f);
            src("LockerRain", At(2.5f, 2.6f, 0.3f), "amb_rain_window", 0.35f, true, true, 1.5f, 9f);

            // (the stage switches the tube and the rim on only while the room is seen: LightsOffUntilNeeded after the bake)

            // probes for the Warden (dynamic, lit by probes) and a reflection probe of its own
            var probes = new GameObject("LockerProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(room, false);
            var pts = new System.Collections.Generic.List<Vector3>();
            for (float x = -2.4f; x <= 2.41f; x += 1.2f)
                for (float z = 0.6f; z <= 5.41f; z += 1.2f)
                    foreach (float y in new[] { 0.3f, 1.1f, 1.9f, 3.0f }) pts.Add(Origin + new Vector3(x, y, z));
            probes.probePositions = pts.ToArray();
            probes.transform.position = Vector3.zero;
            var rp = new GameObject("LockerReflections").AddComponent<ReflectionProbe>();
            rp.transform.SetParent(room, false);
            rp.transform.position = At(0f, 1.6f, 3f);
            rp.mode = ReflectionProbeMode.Baked;
            rp.boxProjection = true;
            rp.size = new Vector3(6f, H, 6f);
            rp.resolution = 64;
            rp.hdr = false;
            _ = sconce;
            return stage;
        }

        /// <summary>After the bake (the tube is Mixed: its bounce stays in the lightmaps): the stage's realtime lights start
        /// off, so the office scene keeps the per-tier light budget (LightBudgetCheck) and nothing is lit that nobody sees.</summary>
        public static void LightsOffUntilNeeded()
        {
            var stage = Object.FindAnyObjectByType<WardenStage>();
            if (stage == null) return;
            if (stage.key != null) stage.key.enabled = false;
            if (stage.rim != null) stage.rim.enabled = false;
            if (stage.flicker != null) stage.flicker.enabled = false;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stage.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(stage.gameObject.scene);
        }

        /// <summary>URP Unlit, transparent, black: the stage gives it a soft disc texture at runtime.</summary>
        private static Material ShadowMaterial()
        {
            string path = KitMaterials.MaterialFolder + "/M_ContactShadow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
