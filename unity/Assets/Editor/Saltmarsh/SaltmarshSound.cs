using System.Linq;
using HollowLaws.Game.Audio;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// Saltmarsh's sound: the player's steps and heartbeat, the Matron's voice and heels (MatronAudio), every door, and
    /// the building itself: the drone and the far groans everywhere, rain and wind at the windows, drips in the baths, the
    /// boiler's breath, the clock in the office; reverb by room size. World sources duck under the capture (DuckedAudio).
    /// </summary>
    public static class SaltmarshSound
    {
        private static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + n + ".wav");

        private static AudioSource Loop(Transform root, string name, Vector3 pos, string clip, float volume, float min, float max, bool spatial = true)
        {
            var go = new GameObject("Sound_" + name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = Clip(clip); s.loop = true; s.volume = volume;
            if (spatial) MatronAudio.Spatial(s, min, max); else s.spatialBlend = 0f;
            s.playOnAwake = true;
            go.AddComponent<DuckedAudio>();
            return s;
        }

        public static void Wire(WorldMap map, Transform root, GameObject warden, GameObject matron, SimRunner runner)
        {
            var feet = warden.AddComponent<FootstepAudio>();
            feet.warden = warden.GetComponent<HollowLaws.Game.Player.WardenController>();
            feet.steps = Enumerable.Range(0, 6).Select(i => Clip("sfx_step_tile_" + i)).ToArray();
            warden.AddComponent<DuckedAudio>();
            var heart = new GameObject("Heartbeat");
            heart.transform.SetParent(warden.transform, false);
            heart.AddComponent<AudioSource>().clip = Clip("sfx_heartbeat");
            heart.AddComponent<HeartbeatAudio>().matron = matron.transform;

            AudioSource Src(string n, bool spatial)
            {
                var go = new GameObject(n);
                go.transform.SetParent(matron.transform, false);
                go.transform.localPosition = Vector3.up * 1.6f;
                var s = go.AddComponent<AudioSource>();
                if (spatial) MatronAudio.Spatial(s, 2.5f, 40f); else { s.spatialBlend = 0f; s.playOnAwake = false; }
                return s;
            }
            var ma = matron.AddComponent<MatronAudio>();
            ma.runner = runner;
            ma.voice = Src("Voice", true);
            ma.steps = Src("Heels", true);
            ma.steps.transform.localPosition = Vector3.zero;
            ma.loops = Src("Breath", true);
            ma.sting = Src("Sting", false);
            ma.music = Src("ChaseMusic", false);
            ma.chase = Clip("amb_chase_layer");
            ma.heels = Enumerable.Range(0, 4).Select(i => Clip("sfx_matron_heel_" + i)).ToArray();
            ma.whispers = Enumerable.Range(0, 3).Select(i => Clip("sfx_matron_whisper_" + i)).ToArray();
            ma.rustle = Clip("sfx_matron_rustle"); ma.breath = Clip("sfx_matron_breath"); ma.gurney = Clip("sfx_matron_gurney");
            ma.spotted = Clip("sfx_sting_spotted"); ma.windup = Clip("sfx_matron_windup"); ma.hit = Clip("sfx_matron_hit");

            foreach (var door in Object.FindObjectsByType<DoorView>(FindObjectsSortMode.None))
            {
                var s = door.gameObject.AddComponent<AudioSource>();
                MatronAudio.Spatial(s, 2f, 26f);
                door.audioSource = s;
                door.gameObject.AddComponent<DuckedAudio>();
                door.creakOpen = Clip("sfx_door_creak_open"); door.creakClose = Clip("sfx_door_creak_close");
                door.shut = Clip("sfx_door_shut"); door.rattle = Clip("sfx_door_locked_rattle");
            }

            Loop(root, "Drone", Vector3.zero, "amb_building_drone", 0.8f, 0, 0, spatial: false);
            Loop(root, "Groans", Vector3.zero, "amb_distant_groans", 0.55f, 0, 0, spatial: false);
            int windows = 0;
            foreach (var bars in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "WindowBars"))
                if (windows++ % 2 == 0) Loop(root, windows % 4 == 1 ? "Rain" : "Wind", bars.position + Vector3.up * 1.8f, windows % 4 == 1 ? "amb_rain_window" : "amb_window_wind", 0.7f, 1.5f, 10f);
            foreach (var room in map.Rooms)
            {
                var c = SaltmarshBuilder.U(room.X + room.W / 2f, room.Y + room.D / 2f, room.Floor, 1.7f);
                if (room.Id == "room.hydro_baths" || room.Id == "room.morgue") Loop(root, "Drips", c + Vector3.up * 1.2f, "amb_pipe_drips", 0.7f, 1.5f, 12f);
                if (room.Id == "room.boiler") Loop(root, "Boiler", c, "amb_building_drone", 0.9f, 2f, 14f).pitch = 0.6f;
                if (room.Id == "room.matron_office") Loop(root, "Clock", c + Vector3.up * 0.8f, "amb_office_clock", 0.7f, 1f, 7f);
                var zone = new GameObject("Reverb_" + room.Id.Replace("room.", "")).AddComponent<AudioReverbZone>();
                zone.transform.SetParent(root, false);
                zone.transform.position = c;
                bool big = room.W * room.D > 100f || room.Def.Kind == "corridor" || room.Def.Kind == "hub";
                zone.reverbPreset = room.Def.Kind == "stairs" ? AudioReverbPreset.StoneCorridor : big ? AudioReverbPreset.Hallway : AudioReverbPreset.Room;
                zone.minDistance = Mathf.Min(room.W, room.D) * 0.45f;
                zone.maxDistance = Mathf.Max(room.W, room.D) * 0.6f;
            }
        }
    }
}
