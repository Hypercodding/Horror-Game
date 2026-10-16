using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// The Echo's sounds (tools/hl/sfx_echo.py: own synthesis, provenance logged), loaded by name from Resources/Echo the
    /// first time they are needed and kept. A missing clip is null, never an error (the sounds are a layer, not the rules).
    /// </summary>
    public static class EchoSounds
    {
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        public static AudioClip Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Echo/" + name);
            Clips[name] = c;
            return c;
        }

        /// <summary>The case's presentation keys (echoes, "understood too much") to clips.</summary>
        public static string ForCue(string key)
        {
            switch (key)
            {
                case "echo.chair_scrape": return "echo_chair_scrape";
                case "echo.tap_runs": return "echo_tap_runs";
                case "echo.dumbwaiter_rope": return "echo_rope_squeal";
                case "echo.kettle_click": return "echo_kettle_click";
                case "echo.spoon_on_china": return "echo_spoon_on_china";
                case "echo.cup_rolls": return "echo_cup_rolls";
                case "echo.chair_falls": return "echo_chair_falls";
                case "echo.hatch_slides": return "echo_hatch_open";
                case "echo.plate_breaks": return "echo_plate_breaks";
                case "echo.knife_block": return "echo_knife_block";
                case "echo.hatch_knock": return "echo_hatch_knock";
                case "echo.key_in_door": return "echo_key_in_door";
                case "echo.hall_phone": return "echo_hall_phone";
                case "sound.buzzer_long": return "und_buzzer";
                case "sound.street_door": return "und_street_door";
                case "sound.footsteps_terrazzo": return "und_steps_wet";
                case "sound.stair_timer_on":
                case "sound.stair_timer_off": return "und_timer_click";
                case "sound.footsteps_stairs": return "und_steps_stairs";
                case "sound.steps_stop": return "und_step_last";
            }
            return null;
        }

        /// <summary>The sound of travelling one kind of shaft.</summary>
        public static string ForShaft(string kind)
        {
            switch (kind)
            {
                case "lift": return "echo_cable_creak";
                case "dumbwaiter": return "echo_rope_squeal";
                case "chute": return "echo_chute_rattle";
                default: return "echo_cavity_scrape";
            }
        }
    }
}
