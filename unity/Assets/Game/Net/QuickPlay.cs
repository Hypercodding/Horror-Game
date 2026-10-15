#nullable enable
using System;
using System.Collections.Generic;

namespace HollowLaws.Net
{
    /// <summary>A region and the round trip to it (Fusion: the region ping list from the name server).</summary>
    public struct RegionPing
    {
        public string Region;
        public int RttMs;
        public RegionPing(string region, int rttMs) { Region = region; RttMs = rttMs; }
    }

    /// <summary>A room seen in matchmaking (Fusion: SessionInfo with its properties).</summary>
    public struct RoomListing
    {
        public string Key;
        public string Region;
        public string BuildKey;
        public bool QuickPlay;
        public bool Open;
        public int Players;
        public int MaxPlayers;
    }

    /// <summary>
    /// Quick play (research/12 §4 rule 5): fill from the best region; if nobody is found within ~5 s, the match starts
    /// with AI companions; humans who arrive later take an AI's place (Match.ClaimSlot).
    /// </summary>
    public static class QuickPlay
    {
        public const float SearchSeconds = 5f;
        /// <summary>Wardens in a quick-play team (humans + AI); the case is balanced for four.</summary>
        public const int TeamSize = 4;
        public const int MaxPlayers = 5;

        /// <summary>The lowest-ping region (ties: the order given). Null if there are none.</summary>
        public static string? BestRegion(IReadOnlyList<RegionPing> pings)
        {
            string? best = null;
            int rtt = int.MaxValue;
            foreach (var p in pings)
                if (p.RttMs >= 0 && p.RttMs < rtt) { rtt = p.RttMs; best = p.Region; }
            return best;
        }

        /// <summary>Index of the room to join, or -1 to create one: same build, quick play, open, not full; fullest first.</summary>
        public static int PickRoom(IReadOnlyList<RoomListing> rooms, string buildKey, string region)
        {
            int best = -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (!r.QuickPlay || !r.Open || r.BuildKey != buildKey || r.Region != region) continue;
                if (r.Players >= Math.Min(r.MaxPlayers, MaxPlayers)) continue;
                if (best < 0 || r.Players > rooms[best].Players) best = i;
            }
            return best;
        }

        /// <summary>The room's creator starts the match after the search window, or at once when the room is full.</summary>
        public static bool ShouldStart(float waitedSeconds, int humans) => humans >= MaxPlayers || waitedSeconds >= SearchSeconds;

        /// <summary>AI companions to add so the team is <see cref="TeamSize"/> strong.</summary>
        public static int AiFill(int humans) => Math.Max(0, TeamSize - humans);
    }
}
