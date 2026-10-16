using HollowLaws.Game.Player;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The crew as the HUD's CREW tab shows it (owner 2026-10-15: "a small panel with all teammates' names, showing active
    /// and inactive ones"): every Warden in the case, their colour, AI or not, and how they are: OK, hurt, down, lost
    /// connection / away, left, out, gone quiet. Hiding is never shown (the radio says when someone hides; the list must not
    /// give positions away). Reads the sim and the online seats; decides nothing. No per-frame allocations.
    /// </summary>
    public sealed class CaseCrew : MonoBehaviour, ICrew
    {
        public SimRunner runner;

        private static readonly Color Ok = new Color(1f, 1f, 1f, 0.7f), Hurt = WardenHud.Amber, Down = new Color(0.92f, 0.28f, 0.22f),
            Away = new Color(0.6f, 0.68f, 0.78f), Gone = new Color(1f, 1f, 1f, 0.35f), Out = new Color(0.55f, 0.85f, 0.55f);
        /// <summary>Why each seat is away: true = lost connection, false = the app is in the background (from "away" events).</summary>
        private readonly bool[] _lostLink = new bool[8];
        private int _alerts;

        public int CrewAlerts => _alerts;

        private void Start()
        {
            if (runner != null) runner.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            var p = m != null ? m.PlayerById(e.Actor) : null;
            if (p == null) return;
            switch (e.Kind)
            {
                case "away":
                    if (p.Index < _lostLink.Length) _lostLink[p.Index] = e.Detail == "disconnected";
                    _alerts++;
                    break;
                case "returned": case "left": case "slot_claimed": _alerts++; break;
            }
        }

        /// <summary>Online, this phone is not sending its microphone (not agreed, no permission, or no working mic).</summary>
        public bool LocalMicOff => runner != null && runner.Net != null && HollowLaws.Game.Online.NetService.Instance != null
                                   && !HollowLaws.Game.Online.NetService.Instance.MicOn;

        public int CrewCount => runner != null && runner.Match != null ? runner.Match.Players.Count : 0;

        public int CrewKey
        {
            get
            {
                var m = runner != null ? runner.Match : null;
                if (m == null) return 0;
                int key = runner.Net != null ? runner.Net.SlotsVersion * 92821 : 0;
                foreach (var p in m.Players)
                    key = key * 31 + ((int)p.Life * 8 + (p.Away ? 4 : 0) + (p.IsBot ? 2 : 0) + (p.Index < _lostLink.Length && _lostLink[p.Index] ? 1 : 0));
                return (key ^ (runner.LocalPlayerId?.GetHashCode() ?? 0)) + (LocalMicOff ? 7 : 0);
            }
        }

        public void CrewRow(int i, out string name, out Color dot, out string state, out Color stateColor, out bool ai, out bool you)
        {
            var m = runner.Match;
            var p = m.Players[i];
            you = p.Id == runner.LocalPlayerId;
            ai = p.IsBot;
            name = you ? TeammateView.LocalName(m) : TeammateView.NameOf(m, p.Id);
            dot = CrewColors.Of(p.Index);
            if (p.Life == LifeState.Left) { state = "LEFT"; stateColor = Gone; return; }
            if (p.Away) { state = p.Index < _lostLink.Length && _lostLink[p.Index] ? "LOST CONNECTION" : "AWAY"; stateColor = Away; return; }
            switch (p.Life)
            {
                case LifeState.Downed: state = "DOWN"; stateColor = Down; return;
                case LifeState.Echo: state = "GONE QUIET"; stateColor = Gone; return;
                case LifeState.Escaped: state = "GOT OUT"; stateColor = Out; return;
                case LifeState.Injured: state = "HURT"; stateColor = Hurt; return;
                default: state = "OK"; stateColor = Ok; return;
            }
        }
    }
}
