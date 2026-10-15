using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Rules;
using UnityEngine;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The to-do list for a real case, read straight from the sim: search, mark her Laws, find her lair, carry the
    /// binding items there, bind her, get out. Nothing here changes the match; it only shows where you stand.
    /// </summary>
    public sealed class CaseObjectives : MonoBehaviour, IObjectives, INextStep
    {
        public SimRunner runner;

        private int _version, _lastKey = -1;
        private int _stepKey = int.MinValue, _stepVersion;
        private string _stepShort = "", _stepLong = "";

        /// <summary>The crew list lives beside the to-do list (added here so existing scenes need no rebuild).</summary>
        private void Awake()
        {
            var crew = GetComponent<CaseCrew>();
            if (crew == null) crew = gameObject.AddComponent<CaseCrew>();
            crew.runner = runner;
        }

        public int StepKey => _stepVersion;
        public string StepShort => _stepShort;
        public string StepLong => _stepLong;
        public bool StepShown => !TutorialGuide.Active && runner != null && runner.Match != null && _stepShort.Length > 0;

        public string Header => "CASE 01  ·  SALTMARSH";
        public int Count => 6;
        public int Version => _version;

        public string Title(int i) => i switch
        {
            0 => "Search for clues",
            1 => "Mark her Laws",
            2 => "Find her lair",
            3 => "Bring binding items",
            4 => "Bind her",
            _ => "Get out (ambulance bay)",
        };

        public string Progress(int i)
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return "";
            switch (i)
            {
                case 0:
                    int found = 0, total = 0;
                    foreach (var c in m.Clues) if (!c.NeedsWitness && !c.Decoy && c.AvailableFromStart) { total++; if (c.Found) found++; }
                    return found + "/" + total;
                case 1: return m.MarkedLaws.Count + "/" + m.Laws.Count;
                case 3:
                    int delivered = 0;
                    foreach (var c in m.Components) if (c.Delivered) delivered++;
                    return delivered + "/" + m.Components.Count;
                case 4: return m.BindingStarted ? m.BindStep + "/" + HollowLaws.Sim.Match.BindSteps : "";
                default: return "";
            }
        }

        public bool Done(int i)
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return false;
            switch (i)
            {
                case 0: foreach (var c in m.Clues) if (!c.NeedsWitness && !c.Decoy && c.AvailableFromStart && !c.Found) return false; return true;
                case 1: return m.MarkedLaws.Count >= m.Laws.Count;
                case 2: return m.AnchorFound;
                case 3: foreach (var c in m.Components) if (!c.Delivered) return false; return m.Components.Count > 0;
                case 4: return m.Entity.Bound;
                default: var me = m.PlayerById(runner.LocalPlayerId); return me != null && me.Life == LifeState.Escaped;
            }
        }

        public bool Visited(int roomIndex)
        {
            var m = runner != null ? runner.Match : null;
            var me = m?.PlayerById(runner.LocalPlayerId);
            return me != null && roomIndex >= 0 && roomIndex < m.Map.Rooms.Count && me.VisitedRooms.Contains(m.Map.Rooms[roomIndex].Id);
        }

        private void Update()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            int found = 0, delivered = 0;
            foreach (var c in m.Clues) if (c.Found) found++;
            foreach (var c in m.Components) if (c.Delivered) delivered++;
            var me = m.PlayerById(runner.LocalPlayerId);
            int key = found * 7919 + m.MarkedLaws.Count * 104729 + (m.AnchorFound ? 1 : 0) * 13 + delivered * 1009 + m.BindStep * 31 +
                      (m.Entity.Bound ? 1 : 0) * 17 + (me != null && me.Life == LifeState.Escaped ? 101 : 0) + (m.HiddenLawRevealed ? 99991 : 0);
            // only real progress changes the list (rooms you walk into do not: the list kept popping back up)
            if (key != _lastKey) { _lastKey = key; _version++; }

            // the next step: the sim decides it (CaseGuide, no spoilers); words are made only when it changes
            var step = CaseGuide.Next(m, runner.LocalPlayerId);
            int stepKey = step.Key;
            if (stepKey != _stepKey)
            {
                _stepKey = stepKey;
                _stepVersion++;
                NextStepText.Format(m, step, runner.LocalPlayerId, out _stepShort, out _stepLong);
            }
        }
    }
}
