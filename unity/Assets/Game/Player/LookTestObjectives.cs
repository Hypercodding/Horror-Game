using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The look test's to-do list (it has no case to solve yet): explore the ward, open every door, survive five minutes.
    /// Progress only; nothing here changes what the Matron does. Room visits use the sim map's rooms.
    /// </summary>
    public sealed class LookTestObjectives : MonoBehaviour, IObjectives
    {
        public SimRunner runner;
        public Transform player;
        public float surviveSeconds = 300f;

        private bool[] _visited = new bool[0];
        private readonly System.Collections.Generic.HashSet<DoorView> _opened = new System.Collections.Generic.HashSet<DoorView>();
        private float _alive;
        private int _shownSeconds = -1, _version, _visitedCount;
        private bool _survived;

        public string Header => "THE WARD";
        public int Count => 3;
        public int Version => _version;

        public string Title(int i) => i == 0 ? "Explore the ward" : i == 1 ? "Open every door" : "Survive five minutes";

        public string Progress(int i)
        {
            if (i == 0) return _visitedCount + "/" + _visited.Length;
            if (i == 1) return _opened.Count + "/" + DoorView.All.Count;
            int left = Mathf.Max(0, Mathf.CeilToInt(surviveSeconds - _alive));
            return _survived ? "" : (left / 60) + ":" + (left % 60).ToString("00");
        }

        public bool Done(int i) => i == 0 ? _visited.Length > 0 && _visitedCount == _visited.Length
            : i == 1 ? DoorView.All.Count > 0 && _opened.Count >= DoorView.All.Count : _survived;

        public bool Visited(int roomIndex) => roomIndex >= 0 && roomIndex < _visited.Length && _visited[roomIndex];

        /// <summary>Caught: the survival clock starts again (explored rooms and opened doors stay).</summary>
        public void ResetSurvival()
        {
            _alive = 0f;
            _version++;
        }

        private void Update()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null || player == null) return;
            var rooms = m.Map.Rooms;
            if (_visited.Length != rooms.Count) _visited = new bool[rooms.Count];
            var here = SimSpace.ToSim(player.position);
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i].Def.Rect;
                if (!_visited[i] && here.X >= r[0] && here.X <= r[0] + r[2] && here.Y >= r[1] && here.Y <= r[1] + r[3])
                {
                    _visited[i] = true;
                    _visitedCount++;
                    _version++;
                }
            }
            var doors = DoorView.All;
            for (int i = 0; i < doors.Count; i++)
                if (doors[i].IsOpen && _opened.Add(doors[i])) _version++;
            if (!_survived)
            {
                _alive += Time.deltaTime;
                if (_alive >= surviveSeconds) { _survived = true; _version++; }
                int s = Mathf.CeilToInt(surviveSeconds - _alive);
                if (s != _shownSeconds) { _shownSeconds = s; _version++; }
            }
        }
    }
}
