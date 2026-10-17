using HollowLaws.Game.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.World;
using UnityEngine;
using UnityEngine.Rendering;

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

        [Tooltip("The core's global grade, and the grade of the Deadline's night (state.today only; D-24).")]
        public Volume volume;
        public VolumeProfile nightProfile;
        [Tooltip("Today's core: the street by day and by night (the jump swaps them), and the night sky.")]
        public GameObject outsideDay, outsideNight;
        public Material nightSky;

        public static HarrowRuntime Instance { get; private set; }

        /// <summary>Which set of level scenes streams in: the state's own ("today", "tomorrow"), or "tonight" after Today's
        /// time jump (the same block at 23:10, every home lit).</summary>
        public string LevelVariant { get; private set; }

        /// <summary>D-24: Today's afternoon ends; the Deadline is at night. Swap the level scenes for their night versions and
        /// the core's grade for the night's. Presentation only (the sim's state.today is unchanged).</summary>
        public bool GoNight()
        {
            if (stateId != "state.today" || LevelVariant == "tonight") return false;
            LevelVariant = "tonight";
            if (volume != null && nightProfile != null) volume.sharedProfile = nightProfile;
            if (outsideDay != null) outsideDay.SetActive(false);
            if (outsideNight != null) outsideNight.SetActive(true);
            if (nightSky != null) RenderSettings.skybox = nightSky;
            // QA H6: the core's settings were the afternoon's (cool sky ambient): the night's warm lamp-lit fill instead
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.28f, 0.25f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.23f, 0.19f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.10f);
            if (HarrowStreamer.Instance != null) HarrowStreamer.Instance.ReloadAll();
            return true;
        }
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
            LevelVariant = StateName;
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
