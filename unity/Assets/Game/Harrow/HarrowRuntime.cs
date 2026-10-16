using HollowLaws.Game.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// Harrow Court's sim side in the greybox (Tomorrow's Files P2): the map from data/maps/harrow_court.yaml and its
    /// LinkState for this scene's state (state.today / state.tomorrow), ticked at the sim's fixed 20 Hz. Adapter only:
    /// the lift's rules, who may use which link, and the state live in HollowLaws.Sim (World/LinkState, LiftCar).
    /// P3 replaces this with the story match; the presentation (LiftView) reads the same LinkState.
    /// </summary>
    public sealed class HarrowRuntime : MonoBehaviour
    {
        public const string MapId = "map.harrow_court";
        [Tooltip("state.today or state.tomorrow")]
        public string stateId = "state.tomorrow";

        public static HarrowRuntime Instance { get; private set; }
        public WorldMap Map { get; private set; }
        public LinkState Links { get; private set; }
        /// <summary>Metres between floors in the scene (the map's storey_height_m).</summary>
        public float Storey => Map != null ? Map.Def.StoreyHeightM : 3f;
        public string StateName => stateId == "state.today" ? "today" : "tomorrow";
        public int Ticks { get; private set; }

        private float _acc;

        private void Awake()
        {
            Instance = this;
            var content = SimContent.Load();
            Map = new WorldMap(content.Maps[MapId]);
            if (content.Obstacles.TryGetValue(MapId, out var furniture)) Map.SetObstacles(furniture);   // the placeholder furniture
            Links = new LinkState(Map, stateId);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _acc += Mathf.Min(Time.deltaTime, 0.25f);
            while (_acc >= SimTime.Dt)
            {
                _acc -= SimTime.Dt;
                Links.Tick();
                Ticks++;
            }
        }

        /// <summary>Unity position of a sim point (x east, y north, floor) on this map's storeys.</summary>
        public Vector3 ToUnity(Vec2 p, float up = 0f) => new Vector3(p.X, p.Floor * Storey + up, p.Y);

        /// <summary>The floor a Unity height stands on (half a metre of slack for stairs and slabs).</summary>
        public int FloorAt(float y) => Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) / Storey), 0, 5);
    }
}
