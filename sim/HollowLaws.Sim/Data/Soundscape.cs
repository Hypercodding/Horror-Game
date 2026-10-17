using System;
using System.Collections.Generic;

namespace HollowLaws.Sim.Data
{
    /// <summary>
    /// Lookups over a <see cref="SoundscapeDef"/> (data/audio): which bed plays on a floor in a state and stage, which zone
    /// a room is in, what is underfoot, a cue's clip, a tier's voice budget. Pure functions over data, used by the Unity
    /// presentation (Game/Audio/Harrow) once per change of floor or room, never per frame; no rules.
    /// </summary>
    public static class Soundscape
    {
        /// <summary>The soundscape of a map, or null.</summary>
        public static SoundscapeDef? ForMap(Content c, string mapId)
        {
            foreach (var s in c.Soundscapes.Values) if (s.Map == mapId) return s;
            return null;
        }

        /// <summary>The first bed for this floor, state and stage ("tomorrow", "today", "deadline").</summary>
        public static BedDef? Bed(SoundscapeDef s, int floor, string state, string stage)
        {
            foreach (var b in s.Beds)
                if (b.Floors.Contains(floor) && b.States.Contains(state) && (b.Stages.Count == 0 || b.Stages.Contains(stage)))
                    return b;
            return null;
        }

        /// <summary>Whether a positional loop sounds in this state and stage ("tomorrow", "today", "deadline"): the TVs
        /// through the walls are the night's (the Deadline), not the afternoon's.</summary>
        public static bool EmitterPlays(EmitterDef e, string state, string stage) =>
            (e.States.Count == 0 || e.States.Contains(state)) && (e.Stages.Count == 0 || e.Stages.Contains(stage));

        /// <summary>The first zone a room is in for this state, or null.</summary>
        public static ZoneDef? Zone(SoundscapeDef s, string roomId, string state)
        {
            if (string.IsNullOrEmpty(roomId)) return null;
            foreach (var z in s.Zones)
                if (z.Rooms.Contains(roomId) && (z.States.Count == 0 || z.States.Contains(state)))
                    return z;
            return null;
        }

        /// <summary>The surface underfoot in a room (the first rule matching its id or floor; the default else).</summary>
        public static string Surface(SoundscapeDef s, string roomId, int floor)
        {
            foreach (var r in s.Surfaces.Rules)
            {
                if (r.Floors.Contains(floor)) return r.Surface;
                foreach (var p in r.Rooms) if (Matches(p, roomId)) return r.Surface;
            }
            return s.Surfaces.Default;
        }

        /// <summary>A room id against an id or a pattern with one * ("room.*_stair").</summary>
        public static bool Matches(string pattern, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            int star = pattern.IndexOf('*');
            if (star < 0) return pattern == id;
            string pre = pattern.Substring(0, star), post = pattern.Substring(star + 1);
            return id.Length >= pre.Length + post.Length && id.StartsWith(pre, StringComparison.Ordinal) && id.EndsWith(post, StringComparison.Ordinal);
        }

        /// <summary>The budget for a quality tier (the nearest lower tier listed; the smallest if none).</summary>
        public static AudioBudgetDef Budget(SoundscapeDef s, int tier)
        {
            AudioBudgetDef? best = null, smallest = null;
            foreach (var b in s.Budgets)
            {
                if (b.Tier <= tier && (best == null || b.Tier > best.Tier)) best = b;
                if (smallest == null || b.Tier < smallest.Tier) smallest = b;
            }
            return best ?? smallest ?? new AudioBudgetDef();
        }

        public static SoundCueDef? Cue(SoundscapeDef s, string key)
        {
            foreach (var c in s.Cues) if (c.Key == key) return c;
            return null;
        }

        public static StingerDef? Stinger(SoundscapeDef s, string stage)
        {
            foreach (var st in s.Stingers) if (st.Stage == stage) return st;
            return null;
        }

        /// <summary>The phone's clip for an office line's sound cue, or null.</summary>
        public static string? PhoneCue(SoundscapeDef s, string key)
        {
            if (s.Phone == null || string.IsNullOrEmpty(key)) return null;
            foreach (var c in s.Phone.Cues) if (c.Key == key) return c.Clip;
            return null;
        }

        /// <summary>The line sounds of a speaker (by subtitle name), else the default's.</summary>
        public static List<string> PhoneVoice(SoundscapeDef s, string who)
        {
            if (s.Phone == null) return new List<string>();
            PhoneVoiceDef? fallback = null;
            foreach (var v in s.Phone.Voices)
            {
                if (v.Who == who) return v.Clips;
                if (v.Who == "default") fallback = v;
            }
            return fallback?.Clips ?? new List<string>();
        }
    }
}
