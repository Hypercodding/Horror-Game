using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// What a hunter calls out while he looks for you (data: a person's <c>hunt.says</c>, in order, round again) and when
    /// he catches someone (<c>hunt.on_catch_says</c>): heard, in his voice from where he is, and subtitled, by the Wardens
    /// on his floor. The first line when he sees whoever carries what he seeks ("hunting"), then one every
    /// <see cref="EveryS"/> while the chase lasts. Presentation only: it reads the story's events and his state, and says
    /// the lines through <see cref="StoryHud.Say"/>. No allocation per frame.
    /// </summary>
    public sealed class StoryHuntLines : MonoBehaviour
    {
        public StoryStage stage;
        public StoryHud hud;

        /// <summary>Seconds between his calls while he hunts; never two closer than <see cref="GapS"/>.</summary>
        public const float EveryS = 9f, GapS = 4f;

        private int[] _next;
        private float[] _last, _due;
        private float _check;

        private void Start()
        {
            if (stage != null) stage.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        private bool Ready(StoryMatch m)
        {
            if (m == null || !m.Living) return false;
            if (_next == null || _next.Length != m.People.Count)
            {
                _next = new int[m.People.Count];
                _last = new float[m.People.Count];
                _due = new float[m.People.Count];
                for (int i = 0; i < _last.Length; i++) _last[i] = -999f;
            }
            return true;
        }

        /// <summary>He is in the building, on the floor this Warden is on.</summary>
        private bool Near(PersonAgent a)
        {
            if (a.Offsite || !stage.PlayerPos(stage.LocalId, out var me)) return false;
            return a.Pos.Floor == me.Floor;
        }

        private void OnEvent(SimEvent e)
        {
            var m = stage.Match;
            if (e.Actor == null || !Ready(m) || !m.Scenario.HasPerson(e.Actor)) return;
            var a = m.Person(e.Actor);
            var hunt = a.Def.Hunt;
            if (hunt == null) return;
            if (e.Kind == "hunting") { if (Near(a)) Call(a, Time.unscaledTime); }
            else if (e.Kind == "caught" && hunt.OnCatchSays != null && (e.Detail == stage.LocalId || Near(a)))
                hud.Say(First(a.Def.Name), hunt.OnCatchSays.Text, hunt.OnCatchSays.Id, a.Id);
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now < _check) return;
            _check = now + 0.5f;
            var m = stage != null ? stage.Match : null;
            if (!Ready(m)) return;
            for (int i = 0; i < m.People.Count; i++)
            {
                var a = m.People[i];
                if (a.HuntTarget == null || a.Def.Hunt == null || now < _due[i] || !Near(a)) continue;
                Call(a, now);
            }
        }

        /// <summary>His next line, unless he spoke a moment ago.</summary>
        private void Call(PersonAgent a, float now)
        {
            var says = a.Def.Hunt.Says;
            int i = a.Index;
            if (says.Count == 0 || i < 0 || i >= _next.Length || now - _last[i] < GapS) return;
            var l = says[_next[i] % says.Count];
            _next[i]++;
            _last[i] = now;
            _due[i] = now + EveryS;
            hud.Say(First(a.Def.Name), l.Text, l.Id, a.Id);
        }

        private static string First(string name) { int s = name.IndexOf(' '); return s > 0 ? name.Substring(0, s) : name; }
    }
}
