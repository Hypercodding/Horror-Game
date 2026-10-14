using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using UnityEditor;
using System.Linq;
using UnityEngine;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>Wires the scare director's incidents (IncidentView) into the scene: what moves, the sounds, the sparks.</summary>
    public static class SaltmarshIncidents
    {
        private static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + n + ".wav");

        public static void Wire(SimRunner runner, GameObject warden, Transform root)
        {
            var view = new GameObject("Incidents").AddComponent<IncidentView>();
            view.transform.SetParent(root, false);
            view.runner = runner;
            view.player = warden.transform;
            view.cameraRig = warden.GetComponentInChildren<Camera>().transform;
            view.gurney = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_Gurney.fbx");
            view.papers = new[] { "SM_OfficePapers", "SM_BinderOpen", "SM_BinderClosed", "SM_Clipboard" }
                .Where(PropKit.Has).Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{PropMaterials.Folder}/{n}.fbx")).ToArray();
            view.gurneyCrash = Clip("sfx_inc_gurney_crash"); view.doorSlam = Clip("sfx_inc_door_slam"); view.drawerBurst = Clip("sfx_inc_drawer_burst");
            view.paShriek = Clip("sfx_inc_pa_shriek"); view.bulbBurst = Clip("sfx_inc_bulb_burst"); view.fuseBlows = Clip("sfx_inc_fuse_blows");
            view.radioStatic = Clip("sfx_inc_radio_static"); view.farDoor = Clip("sfx_omen_door_far"); view.farWhisper = Clip("sfx_matron_whisper_2");
            string path = KitMaterials.MaterialFolder + "/M_Sparks.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            view.sparkMaterial = m;
        }
    }
}
