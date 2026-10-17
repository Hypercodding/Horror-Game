using System.Linq;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// Puts a light switch (LightSwitch) in a room whose lamp is off in this look: a small plate on the wall beside the
    /// room's first door, inside, at 1.3 m, and a realtime lamp at the ceiling fitting that the switch turns on.
    /// </summary>
    public static class HarrowSwitches
    {
        public static void Add(Room r, GameObject fitting, Vector3 lampAt, Transform parent)
        {
            if (fitting == null || r.Doors.Count == 0) return;
            var door = r.Doors[0];
            float dx = door.Def.Pos[0], dz = door.Def.Pos[1];
            var inward = HarrowWalls.InwardAt(r, dx, dz);
            bool alongX = Mathf.Abs(inward.z) > 0.5f;
            float along = alongX ? dx : dz;
            var spot = HarrowWalls.Clear(r, inward, along + 0.75f, 0.05f) ?? HarrowWalls.Clear(r, inward, along - 0.75f, 0.05f);
            if (spot == null) return;
            float line = inward == Vector3.back ? r.Y + r.D : inward == Vector3.forward ? r.Y : inward == Vector3.left ? r.X + r.W : r.X;
            float y0 = HarrowGeometry.Base(r.Floor);
            var plate = alongX ? new Vector3(spot.Value, y0 + 1.3f, line) : new Vector3(line, y0 + 1.3f, spot.Value);
            plate += inward * (HarrowGeometry.Partition / 2f + 0.012f);

            var root = new GameObject("LightSwitch_" + r.Id.Substring(5)).transform;
            root.SetParent(parent, false);
            var sw = root.gameObject.AddComponent<LightSwitch>();
            // the button: a DoorView that does not swing (its centre is 0.49 m left of and 1.1 m above its hinge)
            var hinge = new GameObject("SwitchButton").transform;
            hinge.SetParent(root, false);
            hinge.position = plate - new Vector3(-0.49f, 1.1f, 0f);
            var button = hinge.gameObject.AddComponent<DoorView>();
            button.openAngle = 0f;
            button.useLabel = "LIGHT ON";
            sw.button = button;
            var mb = new HarrowMesh();
            var size = alongX ? new Vector3(0.08f, 0.12f, 0.02f) : new Vector3(0.02f, 0.12f, 0.08f);
            mb.Box("HarrowGloss", plate - size / 2f, plate + size / 2f);
            mb.Emit("SwitchPlate", root, false, null);

            var lamp = new GameObject("SwitchLamp").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.position = lampAt;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.62f);
            lamp.intensity = 2.2f;
            lamp.range = Mathf.Clamp(Mathf.Max(r.W, r.D) * 1.3f, 3.5f, 7f);
            lamp.shadows = LightShadows.None;
            lamp.lightmapBakeType = LightmapBakeType.Realtime;
            lamp.enabled = false;
            sw.lamp = lamp;
            sw.fitting = fitting.GetComponentsInChildren<Renderer>();
            sw.litMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HwCeilingLight.mat");
            sw.offMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{HarrowArt.MaterialFolder}/M_HwCeilingLight_Off.mat");
        }
    }
}
