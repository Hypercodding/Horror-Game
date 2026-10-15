using System;
using HollowLaws.Net;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Sim
{
    /// <summary>
    /// Thin adapter between Unity and the rules engine (CLAUDE.md rule 2). It feeds Unity time into fixed 20 Hz sim
    /// steps, passes the local player's input in, and publishes sim events out. It contains no game rules.
    /// Network mode (<see cref="UseNetwork"/>): a <see cref="NetMatchDriver"/> owns the match instead (it runs it on the
    /// master, replicates it elsewhere; NetService updates it every frame); this component then only relays input and
    /// commands and publishes events, so every view works the same online.
    /// </summary>
    public sealed class SimRunner : MonoBehaviour
    {
        [SerializeField] private ulong seed = 1;
        [SerializeField] private int humans = 1;
        [SerializeField] private int bots = 3;
        [Tooltip("Map id from data/maps (empty: the default map).")]
        [SerializeField] private string mapId = "";
        [Tooltip("Laws for this match (empty: drawn from the body's pool by the seed).")]
        [SerializeField] private string[] laws = new string[0];
        [Tooltip("Director config id from data/director (empty: director.default).")]
        [SerializeField] private string directorId = "";
        [Tooltip("Catch-up limit; a longer hitch drops sim time rather than freezing the frame.")]
        [SerializeField] private int maxStepsPerFrame = 4;

        public Match Match => _net != null ? _net.Match : _match;
        public string LocalPlayerId => _net != null ? (_net.LocalPlayerId ?? "p1") : "p1";
        /// <summary>The network driver in an online match (null offline).</summary>
        public NetMatchDriver Net => _net;

        private Match _match;
        private NetMatchDriver _net;
        private Match _published;
        private int _seenTick = -1;
        private float _sinceTick;

        /// <summary>Raised once per new sim event, in order, after the steps of a frame.</summary>
        public event Action<SimEvent> EventRaised;

        private float _accumulator;
        private int _eventCursor;
        private PlayerInput _input;
        private bool _hasInput;
        private readonly System.Collections.Generic.Queue<Action<Match>> _commands = new System.Collections.Generic.Queue<Action<Match>>();

        private void Awake()
        {
            // the office's choice: AI teammates come with you (scenes are built with none; tests configure their own)
            if (humans == 1 && bots == 0 && HollowLaws.Game.Maps.GameSession.Teammates > 0) bots = HollowLaws.Game.Maps.GameSession.Teammates;
            if (humans == 1 && bots == 0 && HollowLaws.Game.Perf.LaunchOptions.Has("-team")) bots = 3;     // device tests
            // the tutorial: the same building, one Law (salt), the Matron asleep until the guide wakes her (TutorialGuide)
            if (mapId == "map.saltmarsh_slice" && (HollowLaws.Game.Maps.GameSession.Mode == HollowLaws.Game.Maps.GameMode.Tutorial || HollowLaws.Game.Perf.LaunchOptions.Has("-tutorial")))
            {
                directorId = "director.tutorial";
                laws = new[] { "law.cannot_cross_salt" };
                bots = 0;
            }
            // an online match started from the office: the driver already has it
            var online = HollowLaws.Game.Online.NetService.Instance != null ? HollowLaws.Game.Online.NetService.Instance.Driver : null;
            if (online != null && online.Phase == NetPhase.Playing) { UseNetwork(online); return; }
            if (Match == null) Begin(seed, humans, bots);
        }

        /// <summary>Run as a view of a networked match (the driver steps or replicates it).</summary>
        public void UseNetwork(NetMatchDriver driver)
        {
            _net = driver;
            _match = null;
            _published = null;
            _eventCursor = 0;
            _commands.Clear();
        }

        public void Begin(ulong matchSeed, int humanCount = 1, int botCount = 3)
        {
            if (matchSeed == 0) matchSeed = (ulong)DateTime.UtcNow.Ticks;   // seed 0 in a scene: a new case every match
            var options = new MatchOptions { Seed = matchSeed, Humans = humanCount, Bots = botCount };
            if (!string.IsNullOrEmpty(mapId)) options.MapId = mapId;
            if (laws != null && laws.Length > 0) options.Laws = new System.Collections.Generic.List<string>(laws);
            if (!string.IsNullOrEmpty(directorId)) options.DirectorId = directorId;
            _net = null;
            _match = new Match(SimContent.Load(), options);
            _published = _match;
            _accumulator = 0f;
            _eventCursor = 0;
            _hasInput = false;
            _commands.Clear();
        }

        /// <summary>The local player's latest input; the newest value wins each step.</summary>
        public void SubmitInput(PlayerInput input)
        {
            if (_net != null) { _net.SubmitLocalInput(input); return; }
            _input = input;
            _hasInput = true;
        }

        private void Update() => Advance(Time.deltaTime);

        /// <summary>How far real time is between the last sim step and the next (0..1): presentation interpolates with it.
        /// Online on a non-master phone: how far we are from the last digest to the next expected one.</summary>
        public float Alpha => _net != null && !_net.Acting ? Mathf.Clamp01(_sinceTick / SimTime.Dt) : Mathf.Clamp01(_accumulator / SimTime.Dt);

        /// <summary>Configure before Awake runs Begin (scene builders and tests).</summary>
        public void Configure(string map, string[] lawIds, int humanCount, int botCount, ulong matchSeed, string director = "")
        {
            directorId = director;
            mapId = map;
            laws = lawIds;
            humans = humanCount;
            bots = botCount;
            seed = matchSeed;
        }

        /// <summary>Restart the same match setup with a new seed (after the player is taken). Not online: the master decides.</summary>
        public void Restart(ulong matchSeed)
        {
            if (_net != null) return;
            Begin(matchSeed, humans, bots);
        }

        /// <summary>
        /// A player action as data (read a clue, hide, a counter, mark a Law). Offline it is applied at the next tick
        /// boundary; online it goes to the master, which checks it and applies it between ticks.
        /// </summary>
        public void Command(MatchCommand command)
        {
            if (_net != null) { _net.SendCommand(command); return; }
            command.PlayerId = LocalPlayerId;
            _commands.Enqueue(m => m.Apply(command));
        }

        /// <summary>A player action for the sim (read a clue, mark a Law). Applied at the next tick boundary, so the sim
        /// stays deterministic; in multiplayer this becomes a networked command.</summary>
        public void Queue(Action<Match> command)
        {
            // online only the master may touch the match directly (dev and test hooks); a replica would be overwritten anyway
            if (_net != null && !_net.Acting) { Debug.LogWarning("[SimRunner] a direct match command on a non-master phone is ignored"); return; }
            _commands.Enqueue(command);
        }

        /// <summary>Advance by real time; returns the number of sim steps taken.</summary>
        public int Advance(float deltaSeconds)
        {
            if (_net != null) return AdvanceOnline(deltaSeconds);
            if (Match == null) return 0;
            _accumulator += deltaSeconds;
            int steps = 0;
            while (_accumulator >= SimTime.Dt && steps < maxStepsPerFrame)
            {
                if (_hasInput && humans > 0) Match.SetInput(LocalPlayerId, _input);
                while (_commands.Count > 0) _commands.Dequeue()(Match);     // player actions land between ticks, in order
                Match.Step();
                _accumulator -= SimTime.Dt;
                steps++;
            }
            if (steps == maxStepsPerFrame) _accumulator = 0f;
            Publish();
            return steps;
        }

        /// <summary>Online: NetService has already updated the driver this frame; apply master-side hooks and publish.</summary>
        private int AdvanceOnline(float deltaSeconds)
        {
            // back from the background: NetService rejoined with a new driver; follow it once it has the match again
            var svc = HollowLaws.Game.Online.NetService.Instance;
            if (svc != null && svc.Driver != _net && svc.Driver != null && svc.Driver.Phase == NetPhase.Playing && svc.Driver.Match != null)
                UseNetwork(svc.Driver);
            var m = _net.Match;
            if (m == null) return 0;
            if (_net.Acting) while (_commands.Count > 0) _commands.Dequeue()(m);
            _sinceTick += deltaSeconds;
            int steps = 0;
            if (m.Tick != _seenTick) { steps = _seenTick < 0 ? 0 : Mathf.Max(0, m.Tick - _seenTick); _seenTick = m.Tick; _sinceTick = 0f; }
            Publish();
            return steps;
        }

        private void Publish()
        {
            if (Match != _published) { _published = Match; _eventCursor = Match != null ? Match.Events.Count : 0; }   // a new match object: start from now
            if (Match == null) return;
            var events = Match.Events;
            while (_eventCursor < events.Count) EventRaised?.Invoke(events[_eventCursor++]);
        }
    }
}
