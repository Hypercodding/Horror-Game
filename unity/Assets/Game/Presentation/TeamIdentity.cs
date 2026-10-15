using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using HollowLaws.Sim;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// Who each Warden in the match is to look at: a name, a body (WardenLooks order) and a uniform tint. Online, the
    /// seats carry each person's choice (a seat an AI holds for someone away keeps their name and body); alone or with
    /// the night shift, the local player is their saved profile. AI fill-ins take the bodies nobody chose and a name
    /// that fits (TeamLooks), fixed for the whole match so nobody changes face when a friend joins late.
    /// Presentation only: the sim never knows.
    /// </summary>
    public static class TeamIdentity
    {
        public struct Who
        {
            public string Name;
            public int Character;
            public int Tint;
            /// <summary>A person (online seat or the local player), not an AI fill-in.</summary>
            public bool Human;
            /// <summary>Index into TeamLooks.BotNames for AI fill-ins (-1 for people): the radio voice.</summary>
            public int BotName;
        }

        private static Match _match;
        private static int _version = -1, _count = -1;
        private static readonly Dictionary<string, Who> _who = new Dictionary<string, Who>();
        private static readonly Dictionary<string, Who> _botsFixed = new Dictionary<string, Who>();
        private static readonly List<int> _humanBodies = new List<int>();
        private static readonly List<TeamLooks.Bot> _bots = new List<TeamLooks.Bot>();
        private static readonly List<string> _botIds = new List<string>();

        /// <summary>The local player's saved profile (read once per match; the Warden Room updates it).</summary>
        public static PlayerProfile LocalProfile { get; private set; }

        private static NetMatchDriver Net => Online.NetService.Instance != null ? Online.NetService.Instance.Driver : null;

        public static Who Of(Match m, string playerId, string localPlayerId)
        {
            Refresh(m, localPlayerId);
            return playerId != null && _who.TryGetValue(playerId, out var w) ? w : new Who { Name = "Someone", BotName = -1 };
        }

        /// <summary>Forget the cache (tests; the profile changed).</summary>
        public static void Invalidate()
        {
            _match = null;
            _version = -1;
            LocalProfile = null;
        }

        private static bool NameTaken(int name)
        {
            foreach (var b in _botsFixed.Values) if (b.BotName == name) return true;
            return false;
        }

        private static void Refresh(Match m, string localId)
        {
            var net = Net;
            bool online = net != null && net.Match == m && m != null;
            int version = online ? net.SlotsVersion : 0;
            int count = m != null ? m.Players.Count : 0;
            if (m == _match && version == _version && count == _count) return;
            if (m != _match) { _botsFixed.Clear(); LocalProfile = PlayerProfile.Load(); }
            if (LocalProfile == null) LocalProfile = PlayerProfile.Load();
            _match = m; _version = version; _count = count;
            _who.Clear();
            if (m == null) return;

            _humanBodies.Clear();
            _botIds.Clear();
            foreach (var p in m.Players)
            {
                NetSlot slot = null;
                if (online) foreach (var s in net.Slots) if (s.PlayerId == p.Id) slot = s;
                if (slot != null)
                {
                    int c = WardenLooks.ClampCharacter(slot.Look.Character);
                    _who[p.Id] = new Who { Name = slot.Name, Character = c, Tint = WardenLooks.ClampTint(slot.Look.Tint), Human = true, BotName = -1 };
                    _humanBodies.Add(c);
                }
                else if (!p.IsBot && (p.Id == localId || !online))
                {
                    _who[p.Id] = new Who { Name = LocalProfile.name, Character = LocalProfile.character, Tint = LocalProfile.tint, Human = true, BotName = -1 };
                    _humanBodies.Add(LocalProfile.character);
                }
                else if (!p.IsBot)
                {
                    _who[p.Id] = new Who { Name = NetCodec.FallbackName(p.Id), Character = 0, Human = true, BotName = -1 };
                    _humanBodies.Add(0);
                }
                else if (_botsFixed.TryGetValue(p.Id, out var fixedBot)) _who[p.Id] = fixedBot;
                else _botIds.Add(p.Id);
            }
            if (_botIds.Count == 0) return;
            // AI fill-ins avoid the bodies already in the room (people, and AI fixed earlier in this match)
            foreach (var b in _botsFixed.Values) _humanBodies.Add(b.Character);
            TeamLooks.AssignBots(_humanBodies, _botIds.Count, _bots);
            for (int i = 0; i < _botIds.Count; i++)
            {
                int name = _bots[i].Name;
                if (NameTaken(name)) for (int n = 0; n < TeamLooks.BotNames.Length; n++) if (!NameTaken(n)) { name = n; break; }
                var who = new Who { Name = TeamLooks.BotNames[name], Character = _bots[i].Character, Tint = 0, BotName = name };
                _botsFixed[_botIds[i]] = who;
                _who[_botIds[i]] = who;
            }
        }
    }
}
