using System.Collections.Generic;
using System.Linq;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;

namespace HollowLaws.Sim.Tests.Story
{
    /// <summary>
    /// Story tests run on a small fixture map owned here, with Harrow Court's room ids (data/maps/harrow_court.yaml is
    /// built in parallel, P2) but plain geometry: five levels round a stair core, floors 0 (B) to 4 (third floor).
    /// The case data names rooms only, so the same case runs on the fixture and on the real building.
    /// </summary>
    public static class StoryFixture
    {
        public const string MapId = "map.test_harrow";
        public const string CaseId = "scenario.case1_kitchen_2b";

        public const string MapYaml = @"
id: map.test_harrow
name: Harrow Court test fixture
entry_room: room.lobby
hub_room: room.lobby
escape_room: room.lobby
rooms:
  # B (floor 0)
  - {id: room.b_passage, name: Basement passage, floor: 0, rect: [0.3, 6.6, 25.4, 1.8], kind: corridor, light: dim, clue_sockets: 1}
  - {id: room.b_stair, name: Stair B, floor: 0, rect: [10.5, 8.4, 3.4, 6.3], kind: stairs, light: dim}
  - {id: room.laundry, name: Laundry, floor: 0, rect: [15.5, 8.4, 10.2, 6.3], kind: room, light: dim}
  - {id: room.boiler, name: Boiler room, floor: 0, rect: [0.3, 8.4, 10.2, 6.3], kind: room, light: dark, lair_candidate: true, clue_sockets: 1}
  - {id: room.storage_cages, name: Storage cages, floor: 0, rect: [0.3, 0.3, 10.2, 6.3], kind: room, light: dark, clue_sockets: 2, component_sockets: 1}
  # G (floor 1)
  - {id: room.g_hall, name: Ground hall, floor: 1, rect: [0.3, 6.6, 25.4, 1.8], kind: corridor, light: lit}
  - {id: room.g_stair, name: Stair G, floor: 1, rect: [10.5, 8.4, 3.4, 6.3], kind: stairs, light: dim}
  - {id: room.lobby, name: Lobby, floor: 1, rect: [10.5, 0.3, 5.0, 6.3], kind: entry, light: lit}
  - {id: room.g1_living, name: Porter's flat, floor: 1, rect: [15.5, 8.4, 10.2, 6.3], kind: room, light: lit}
  - {id: room.g2_lounge, name: Residents' lounge, floor: 1, rect: [0.3, 8.4, 10.2, 6.3], kind: room, light: dim, clue_sockets: 2}
  # 1 (floor 2)
  - {id: room.1_corridor, name: Corridor 1, floor: 2, rect: [0.3, 6.6, 25.4, 1.8], kind: corridor, light: dim}
  - {id: room.1_stair, name: Stair 1, floor: 2, rect: [10.5, 8.4, 3.4, 6.3], kind: stairs, light: dim}
  - {id: room.1a_hall, name: 1A hall, floor: 2, rect: [4.3, 8.4, 2.5, 2.5], kind: room, light: dim}
  - {id: room.1a_living, name: 1A living room, floor: 2, rect: [0.3, 8.4, 4.0, 6.3], kind: room, light: lit}
  - {id: room.1c_living, name: 1C, floor: 2, rect: [0.3, 0.3, 10.2, 6.3], kind: room, light: dim, clue_sockets: 2}
  # 2 (floor 3)
  - {id: room.2_corridor, name: Corridor 2, floor: 3, rect: [0.3, 6.6, 25.4, 1.8], kind: corridor, light: dim}
  - {id: room.2_stair, name: Stair 2, floor: 3, rect: [10.5, 8.4, 3.4, 6.3], kind: stairs, light: dim}
  - {id: room.2a_hall, name: 2A hall, floor: 3, rect: [4.3, 8.4, 2.5, 2.5], kind: room, light: dim}
  - {id: room.2a_living, name: 2A living room, floor: 3, rect: [0.3, 8.4, 4.0, 6.3], kind: room, light: lit}
  - {id: room.2b_kitchen, name: 2B kitchen, floor: 3, rect: [15.5, 8.4, 3.7, 2.9], kind: room, light: lit}
  - {id: room.2b_hall, name: 2B hall, floor: 3, rect: [19.2, 8.4, 2.5, 2.5], kind: room, light: dim}
  - {id: room.2b_living, name: 2B living room, floor: 3, rect: [21.7, 8.4, 4.0, 6.3], kind: room, light: lit}
  - {id: room.2b_bedroom, name: 2B bedroom, floor: 3, rect: [19.2, 10.9, 2.5, 2.2], kind: room, light: dark}
  - {id: room.2c, name: 2C, floor: 3, rect: [0.3, 0.3, 10.2, 6.3], kind: room, light: dark, clue_sockets: 2}
  # 3 (floor 4)
  - {id: room.3_corridor, name: Corridor 3, floor: 4, rect: [0.3, 6.6, 25.4, 1.8], kind: corridor, light: dim}
  - {id: room.3_stair, name: Stair 3, floor: 4, rect: [10.5, 8.4, 3.4, 6.3], kind: stairs, light: dim}
  - {id: room.3d_hall, name: 3D hall, floor: 4, rect: [19.2, 8.4, 2.5, 2.5], kind: room, light: dim}
  - {id: room.3d_living, name: 3D living room, floor: 4, rect: [21.7, 8.4, 4.0, 6.3], kind: room, light: dim}
  - {id: room.3d_darkroom, name: 3D darkroom, floor: 4, rect: [19.2, 10.9, 2.5, 2.2], kind: room, light: dark}
  - {id: room.3a, name: 3A, floor: 4, rect: [0.3, 0.3, 10.2, 6.3], kind: room, light: dark, clue_sockets: 2, component_sockets: 1}
doors:
  - {id: door.b_stair, a: room.b_passage, b: room.b_stair, pos: [12.2, 8.4], kind: opening}
  - {id: door.g_stair, a: room.g_hall, b: room.g_stair, pos: [12.2, 8.4], kind: opening}
  - {id: door.1_stair, a: room.1_corridor, b: room.1_stair, pos: [12.2, 8.4], kind: opening}
  - {id: door.2_stair, a: room.2_corridor, b: room.2_stair, pos: [12.2, 8.4], kind: opening}
  - {id: door.3_stair, a: room.3_corridor, b: room.3_stair, pos: [12.2, 8.4], kind: opening}
  - {id: door.stairs_bg, a: room.b_stair, b: room.g_stair, pos: [12.2, 13.0], kind: stairs}
  - {id: door.stairs_g1, a: room.g_stair, b: room.1_stair, pos: [12.2, 13.0], kind: stairs}
  - {id: door.stairs_12, a: room.1_stair, b: room.2_stair, pos: [12.2, 13.0], kind: stairs}
  - {id: door.stairs_23, a: room.2_stair, b: room.3_stair, pos: [12.2, 13.0], kind: stairs}
  - {id: door.laundry, a: room.b_passage, b: room.laundry, pos: [20.0, 8.4]}
  - {id: door.boiler, a: room.b_passage, b: room.boiler, pos: [5.0, 8.4]}
  - {id: door.cages, a: room.b_passage, b: room.storage_cages, pos: [5.0, 6.6]}
  - {id: door.lobby, a: room.g_hall, b: room.lobby, pos: [13.0, 6.6], kind: opening}
  - {id: door.g1, a: room.g_hall, b: room.g1_living, pos: [20.0, 8.4]}
  - {id: door.g2, a: room.g_hall, b: room.g2_lounge, pos: [5.0, 8.4], kind: opening}
  - {id: door.1a_front, a: room.1_corridor, b: room.1a_hall, pos: [5.55, 8.4]}
  - {id: door.1a_living, a: room.1a_hall, b: room.1a_living, pos: [4.3, 9.65], kind: opening}
  - {id: door.1c_front, a: room.1_corridor, b: room.1c_living, pos: [5.0, 6.6]}
  - {id: door.2a_front, a: room.2_corridor, b: room.2a_hall, pos: [5.55, 8.4]}
  - {id: door.2a_living, a: room.2a_hall, b: room.2a_living, pos: [4.3, 9.65], kind: opening}
  - {id: door.2b_front, a: room.2_corridor, b: room.2b_hall, pos: [20.45, 8.4]}
  - {id: door.2b_kitchen, a: room.2b_hall, b: room.2b_kitchen, pos: [19.2, 9.65], kind: opening}
  - {id: door.2b_living, a: room.2b_hall, b: room.2b_living, pos: [21.7, 9.65], kind: opening}
  - {id: door.2b_bedroom, a: room.2b_hall, b: room.2b_bedroom, pos: [20.45, 10.9]}
  - {id: door.2c_front, a: room.2_corridor, b: room.2c, pos: [5.0, 6.6]}
  - {id: door.3d_front, a: room.3_corridor, b: room.3d_hall, pos: [20.45, 8.4]}
  - {id: door.3d_living, a: room.3d_hall, b: room.3d_living, pos: [21.7, 9.65], kind: opening}
  - {id: door.3d_darkroom, a: room.3d_hall, b: room.3d_darkroom, pos: [20.45, 10.9]}
  - {id: door.3a_front, a: room.3_corridor, b: room.3a, pos: [5.0, 6.6]}
";

        private static Content? _content;

        /// <summary>The repo's data/ plus the fixture map.</summary>
        public static Content Content
        {
            get
            {
                if (_content != null) return _content;
                var c = ContentLoader.Load();
                var fixture = ContentLoader.LoadFromTexts(new[] { new KeyValuePair<string, string>("maps/test_harrow.yaml", MapYaml) });
                c.Maps[MapId] = fixture.Maps[MapId];
                return _content = c;
            }
        }

        public static Scenario Scenario => ScenarioLoader.Load(Content, CaseId, MapId);

        /// <summary>A case save with every clue read in Tomorrow (so every intervention is known).</summary>
        public static CaseProgress AllClues()
        {
            var p = new CaseProgress(CaseId) { Stage = CaseStage.TomorrowDone };
            foreach (var c in Content.Scenarios[CaseId].Clues) p.Clues.Add(c.Id);
            return p;
        }

        public static StoryMatch Living(IEnumerable<string>? plan = null, int bots = 2, int humans = 0, ulong seed = 1, CaseProgress? progress = null) =>
            new StoryMatch(Content, new StoryOptions
            {
                Seed = seed, MapId = MapId, Stage = Stage.Today, Humans = humans, Bots = bots,
                BotPlan = plan != null ? plan.ToList() : new List<string>(),
            }, progress ?? AllClues());

        public static StoryMatch Tomorrow(int bots = 2, int humans = 0, ulong seed = 1, CaseProgress? progress = null, bool leaveWhenUnderstood = false) =>
            new StoryMatch(Content, new StoryOptions
            {
                Seed = seed, MapId = MapId, Stage = Stage.Tomorrow, Humans = humans, Bots = bots, BotsLeaveWhenUnderstood = leaveWhenUnderstood,
            }, progress);

        /// <summary>Run a living session to the end with this plan; the outcome id.</summary>
        public static string OutcomeOf(params string[] plan)
        {
            var m = Living(plan.Select(p => "intervention." + p));
            m.RunToEnd();
            return m.Outcome!.Id;
        }

        /// <summary>Run until the story clock reads this time (living session).</summary>
        public static void RunUntil(StoryMatch m, string hhmm)
        {
            int t = m.Scenario.TickAt(hhmm);
            while (!m.Finished && m.Tick < t) m.Step();
        }

        /// <summary>Hold a human Warden still at a point (inputs every tick).</summary>
        public static void HoldAt(StoryMatch m, string playerId, Vec2 at, string untilHhmm, bool crouch = false, float voice = 0f)
        {
            int t = m.Scenario.TickAt(untilHhmm);
            var p = m.PlayerById(playerId)!;
            p.Pos = p.PrevPos = at;                       // placed there (tests only), then held by input
            while (!m.Finished && m.Tick < t)
            {
                m.SetInput(playerId, new PlayerInput { Pos = at, Crouching = crouch, VoiceLevel = voice });
                m.Step();
            }
        }

        public static Vec2 Center(StoryMatch m, string roomId) => m.Map.Room(roomId).Center;

        public static bool Has(StoryMatch m, string kind, string? actor = null, string? detailStarts = null) =>
            m.Events.Any(e => e.Kind == kind && (actor == null || e.Actor == actor) && (detailStarts == null || (e.Detail ?? "").StartsWith(detailStarts)));
    }
}
