using System;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Sim
{
    /// <summary>
    /// Thin adapter between Unity and the rules engine (CLAUDE.md rule 2). It feeds Unity time into fixed 20 Hz sim
    /// steps, passes the local player's input in, and publishes sim events out. It contains no game rules.
    /// </summary>
    public sealed class SimRunner : MonoBehaviour
    {
        [SerializeField] private ulong seed = 1;
        [SerializeField] private int humans = 1;
        [SerializeField] private int bots = 3;
        [Tooltip("Catch-up limit; a longer hitch drops sim time rather than freezing the frame.")]
        [SerializeField] private int maxStepsPerFrame = 4;

        public Match Match { get; private set; }
        public string LocalPlayerId => "p1";

        /// <summary>Raised once per new sim event, in order, after the steps of a frame.</summary>
        public event Action<SimEvent> EventRaised;

        private float _accumulator;
        private int _eventCursor;
        private PlayerInput _input;
        private bool _hasInput;

        private void Awake()
        {
            if (Match == null) Begin(seed, humans, bots);
        }

        public void Begin(ulong matchSeed, int humanCount = 1, int botCount = 3)
        {
            Match = new Match(SimContent.Load(), new MatchOptions { Seed = matchSeed, Humans = humanCount, Bots = botCount });
            _accumulator = 0f;
            _eventCursor = 0;
            _hasInput = false;
        }

        /// <summary>The local player's latest input; the newest value wins each step.</summary>
        public void SubmitInput(PlayerInput input)
        {
            _input = input;
            _hasInput = true;
        }

        private void Update() => Advance(Time.deltaTime);

        /// <summary>Advance by real time; returns the number of sim steps taken.</summary>
        public int Advance(float deltaSeconds)
        {
            if (Match == null) return 0;
            _accumulator += deltaSeconds;
            int steps = 0;
            while (_accumulator >= SimTime.Dt && steps < maxStepsPerFrame)
            {
                if (_hasInput && humans > 0) Match.SetInput(LocalPlayerId, _input);
                Match.Step();
                _accumulator -= SimTime.Dt;
                steps++;
            }
            if (steps == maxStepsPerFrame) _accumulator = 0f;
            Publish();
            return steps;
        }

        private void Publish()
        {
            var events = Match.Events;
            while (_eventCursor < events.Count) EventRaised?.Invoke(events[_eventCursor++]);
        }
    }
}
