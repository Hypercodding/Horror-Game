using System.Collections.Generic;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Data;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// Harrow Court's clips (tools/hl/sfx_harrow.py: Sonniss GDC 2023 recordings, Kenney CC0 and own synthesis, provenance
    /// logged), loaded by name from Resources/HarrowAudio the first time they are needed and kept; "Echo/x" loads from
    /// another Resources folder. A missing clip is null, never an error: sound is a layer, not the rules. The map's
    /// soundscape (data/audio) comes with the content (SimContent).
    /// </summary>
    public static class HarrowSounds
    {
        public const string Folder = "HarrowAudio";
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, AudioClip[]> Lists = new Dictionary<string, AudioClip[]>();

        public static AudioClip Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>(name.IndexOf('/') >= 0 ? name : Folder + "/" + name);
            Clips[name] = c;
            return c;
        }

        /// <summary>A list of clips (footsteps, one-shot variants) as one cached array, missing ones left out.</summary>
        public static AudioClip[] All(List<string> names)
        {
            if (names == null || names.Count == 0) return new AudioClip[0];
            string key = string.Join("|", names);
            if (Lists.TryGetValue(key, out var a)) return a;
            var found = new List<AudioClip>(names.Count);
            foreach (var n in names) { var c = Get(n); if (c != null) found.Add(c); }
            a = found.ToArray();
            Lists[key] = a;
            return a;
        }

        /// <summary>The soundscape of a map (data/audio), or null when it has none.</summary>
        public static SoundscapeDef For(string mapId)
        {
            try { return Soundscape.ForMap(SimContent.Load(), mapId); }
            catch (System.Exception e) { Debug.LogWarning("[HarrowAudio] no soundscape: " + e.Message); return null; }
        }

        /// <summary>The map state a stage is in: Tomorrow's own (state.tomorrow), else the building alive (state.today).</summary>
        public static string StateOf(HollowLaws.Sim.Story.StoryMatch m)
        {
            if (m.Stage == HollowLaws.Sim.Story.Stage.Tomorrow)
                return m.Scenario.Def.Stages.Tomorrow.MapState ?? "state.tomorrow";
            return "state.today";
        }

        public static string StageName(HollowLaws.Sim.Story.Stage s) =>
            s == HollowLaws.Sim.Story.Stage.Tomorrow ? "tomorrow" : s == HollowLaws.Sim.Story.Stage.Deadline ? "deadline" : "today";
    }
}
